using Platform.Core.Logger;
using Platform.Protocol.enums;
using Platform.Protocol.Impl.Serial;
using Platform.Protocol.models;
using Platform.Protocol.Models;
using System.Net.Sockets;
using ProtocolType = Platform.Protocol.enums.ProtocolType;

namespace Platform.Protocol.Impl.TCPAndUDP;

/// <summary>
/// TCP 透传驱动：直接收发原始字节流，不绑定具体协议。
/// 接收端通过 <see cref="IFrameSplitter"/> 把字节流切成帧，经 <see cref="MessageReceived"/> 上报。
/// </summary>
public class TcpDriver : ProtocolDriverBase<TcpConfig>
{
    private TcpClient? _tcpClient;
    private NetworkStream? _stream;
    private CancellationTokenSource? _receiveCts;
    private Task? _receiveTask;
    private CancellationTokenSource? _reconnectCts;
    private Task? _reconnectTask;
    private bool _disposing;
    private readonly object _operateLock = new();

    public override ProtocolType CommType => ProtocolType.Tcp;

    protected override string ChannelName => $"{Config.IpAddress}:{Config.Port}";

    /// <summary>就绪判定：状态已连接且底层流可用。</summary>
    protected internal override bool IsReady
        => State == ConnectionState.Connected && _stream != null;

    /// <summary>帧分割策略，默认静默超时分包。</summary>
    public IFrameSplitter FrameSplitter { get; set; } = new SilenceFrameSplitter();

    /// <summary>静默超时（毫秒）：超过该时间无新数据则认为一帧结束。默认 50ms。</summary>
    public int FrameSilenceTimeout { get; set; } = 50;

    public TcpDriver(TcpConfig config) : base(config)
    {
    }

    #region Connect / Disconnect

    public override async Task ConnectAsync(CancellationToken token = default)
    {
        if (State == ConnectionState.Connected)
        {
            LoggerFactory.LogInfo($"TCP {ChannelName}: already connected");
            return;
        }
        if (State == ConnectionState.Connecting)
            throw new InvalidOperationException("正在连接中，请勿重复调用ConnectAsync");

        ChangeState(ConnectionState.Connecting);
        try
        {
            await OpenConnectionAsync(token);
            ChangeState(ConnectionState.Connected);
            StartReceiveLoop();
            if (Config.AutoReconnect) StartReconnectLoop(token);
        }
        catch (Exception)
        {
            ChangeState(ConnectionState.Disconnected);
            throw;
        }
    }

    /// <summary>建立 TCP 连接（带超时与重试）。</summary>
    private async Task OpenConnectionAsync(CancellationToken token)
    {
        _tcpClient = new TcpClient
        {
            SendTimeout = Config.Timeout,
            ReceiveTimeout = Config.Timeout
        };
        Exception? last = null;
        for (int retry = 0; retry < Math.Max(1, Config.RetryCount); retry++)
        {
            try
            {
                var connectTask = _tcpClient.ConnectAsync(Config.IpAddress, Config.Port);
                if (await Task.WhenAny(connectTask, Task.Delay(Config.Timeout, token)) == connectTask
                    && connectTask.IsCompletedSuccessfully)
                {
                    _stream = _tcpClient.GetStream();
                    return;
                }
                last = new TimeoutException($"连接 {ChannelName} 超时");
            }
            catch (Exception ex) { last = ex; }

            if (retry < Config.RetryCount - 1)
                await Task.Delay(Config.Timeout, token);
        }
        throw last ?? new Exception($"连接 {ChannelName} 失败");
    }

    public override async Task DisconnectAsync(CancellationToken token = default)
    {
        lock (_operateLock)
        {
            if (State == ConnectionState.Disconnected) return;
            ChangeState(ConnectionState.Disconnecting);
        }
        StopReconnectLoop();
        StopReceiveLoop();
        try
        {
            _stream?.Dispose();
            if (_tcpClient != null)
            {
                _tcpClient.Close();
                _tcpClient.Dispose();
                _tcpClient = null;
            }
        }
        catch (Exception ex) { LoggerFactory.LogError(ex, $"TCP {ChannelName} disconnect failed"); }
        finally { ChangeState(ConnectionState.Disconnected); }
        await Task.CompletedTask;
    }

    #endregion

    #region 发送钩子（供 TcpUdpDriverExtensions 调用）

    /// <summary>原始字节写入网络流。</summary>
    internal async Task SendRawAsync(byte[] data, CancellationToken token)
    {
        await _stream!.WriteAsync(data, 0, data.Length, token);
        await _stream.FlushAsync(token);
    }

    /// <summary>上报已发送帧（经 MessageSent 事件）。</summary>
    internal void NotifySent(byte[] data)
        => RaiseMessageSent(BuildMessage(data, MessageDirection.Downstream, MessageState.Sent));

    #endregion

    #region 接收循环

    private void StartReceiveLoop()
    {
        FrameSplitter.Reset();
        _receiveCts = new CancellationTokenSource();
        var stream = WrapStream(_stream!); // 套帧嗅探
        _receiveTask = Task.Run(() => ReceiveLoopAsync(stream, _receiveCts.Token));
    }

    private async Task ReceiveLoopAsync(Stream stream, CancellationToken token)
    {
        var buffer = new byte[8192];
        var splitter = FrameSplitter;
        while (!token.IsCancellationRequested)
        {
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(token);
            linked.CancelAfter(FrameSilenceTimeout);
            try
            {
                int read = await stream.ReadAsync(buffer, 0, buffer.Length, linked.Token);
                if (read == 0)
                {
                    // 对端关闭连接
                    LoggerFactory.LogWarn($"TCP {ChannelName} 对端关闭连接");
                    break;
                }
                foreach (var frame in splitter.Feed(buffer.AsSpan(0, read)))
                    RaiseFrame(frame);
            }
            catch (OperationCanceledException) when (linked.IsCancellationRequested && !token.IsCancellationRequested)
            {
                var frame = splitter.Flush();
                if (frame != null) RaiseFrame(frame);
            }
            catch (OperationCanceledException) { break; }
            catch (IOException) { break; } // 连接断开
            catch (Exception ex)
            {
                if (token.IsCancellationRequested) break;
                LoggerFactory.LogError(ex, $"TCP 接收循环异常");
                RaiseError(ex.Message, ex, CommErrorType.ReceiveFailed);
                break;
            }
        }
        // 接收循环退出 → 连接已断，交由重连循环处理
        if (!token.IsCancellationRequested && State == ConnectionState.Connected)
            ChangeState(ConnectionState.Disconnected);
    }

    private void RaiseFrame(byte[] frame)
    {
        LoggerFactory.LogDebug($"TCP 接收 {frame.Length} 字节");
        RaiseMessageReceived(BuildMessage(frame, MessageDirection.Upstream, MessageState.Received));
    }

    private void StopReceiveLoop()
    {
        if (_receiveCts != null)
        {
            _receiveCts.Cancel();
            try { _receiveTask?.Wait(1000); } catch { }
            _receiveCts.Dispose();
            _receiveCts = null;
            _receiveTask = null;
        }
    }

    private BaseMessage BuildMessage(byte[] raw, MessageDirection direction, MessageState state)
        => new()
        {
            DeviceId = ChannelName,
            ProtocolType = CommType,
            Direction = direction,
            MessageType = direction == MessageDirection.Upstream ? MessageType.Report : MessageType.Command,
            DataAddress = string.Empty,
            RawData = raw,
            BusinessData = raw,
            BusinessDataType = DataType.ByteArray,
            ProcessTime = DateTime.Now,
            State = state,
            FailureReason = string.Empty
        };

    #endregion

    #region 断线重连

    private void StartReconnectLoop(CancellationToken token)
    {
        _reconnectCts = CancellationTokenSource.CreateLinkedTokenSource(token);
        _reconnectTask = Task.Run(async () =>
        {
            while (!_reconnectCts.Token.IsCancellationRequested)
            {
                if (_disposing) break;
                try
                {
                    if (State == ConnectionState.Connected && _tcpClient?.Connected == true)
                    {
                        await Task.Delay(Config.ReconnectInterval, _reconnectCts.Token);
                        continue;
                    }
                    if (State == ConnectionState.Connecting)
                    {
                        await Task.Delay(500, _reconnectCts.Token);
                        continue;
                    }
                    ChangeState(ConnectionState.Connecting);
                    StopReceiveLoop();
                    _stream?.Dispose();
                    _tcpClient?.Close();
                    _tcpClient?.Dispose();

                    await OpenConnectionAsync(_reconnectCts.Token);
                    StartReceiveLoop();
                    ChangeState(ConnectionState.Connected);
                }
                catch (OperationCanceledException) { break; }
                catch (Exception) { ChangeState(ConnectionState.Disconnected); }
                try { await Task.Delay(Config.ReconnectInterval, _reconnectCts.Token); }
                catch (OperationCanceledException) { break; }
            }
        }, _reconnectCts.Token);
    }

    private void StopReconnectLoop()
    {
        if (_reconnectCts != null)
        {
            _reconnectCts.Cancel();
            _reconnectCts.Dispose();
            _reconnectCts = null;
        }
        if (_reconnectTask != null)
        {
            try { _reconnectTask.Wait(1000); } catch { }
            _reconnectTask = null;
        }
    }

    #endregion

    #region Dispose

    public override void Dispose()
    {
        if (_disposing) return;
        _disposing = true;
        StopReconnectLoop();
        StopReceiveLoop();
        try
        {
            _stream?.Dispose();
            if (_tcpClient != null) { _tcpClient.Close(); _tcpClient.Dispose(); }
        }
        catch { }
        GC.SuppressFinalize(this);
    }

    #endregion
}
