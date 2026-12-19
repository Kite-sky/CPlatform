using Platform.Core.Logger;
using Platform.Protocol.enums;
using Platform.Protocol.models;
using Platform.Protocol.Models;
using System.Net;
using System.Net.Sockets;
using ProtocolType = Platform.Protocol.enums.ProtocolType;

namespace Platform.Protocol.Impl.TCPAndUDP;

/// <summary>
/// UDP 透传驱动：面向报文，一次收发即一个数据报。
/// 接收的数据报直接作为一帧经 <see cref="MessageReceived"/> 上报（UDP 报文自带边界，无需分包）。
/// </summary>
public class UdpDriver : ProtocolDriverBase<UdpConfig>
{
    private UdpClient? _udpClient;
    private CancellationTokenSource? _receiveCts;
    private Task? _receiveTask;
    private CancellationTokenSource? _reconnectCts;
    private Task? _reconnectTask;
    private bool _disposing;
    private readonly object _operateLock = new();

    public override ProtocolType CommType => ProtocolType.Udp;

    protected override string ChannelName => $"{Config.IpAddress}:{Config.Port}";

    /// <summary>就绪判定：状态已连接且 UdpClient 可用。</summary>
    protected internal override bool IsReady
        => State == ConnectionState.Connected && _udpClient != null;

    public UdpDriver(UdpConfig config) : base(config)
    {
    }

    #region Connect / Disconnect

    public override async Task ConnectAsync(CancellationToken token = default)
    {
        if (State == ConnectionState.Connected)
        {
            LoggerFactory.LogInfo($"UDP {ChannelName}: already connected");
            return;
        }
        if (State == ConnectionState.Connecting)
            throw new InvalidOperationException("正在连接中，请勿重复调用ConnectAsync");

        ChangeState(ConnectionState.Connecting);
        try
        {
            OpenClient();
            ChangeState(ConnectionState.Connected);
            StartReceiveLoop();
            if (Config.AutoReconnect) StartReconnectLoop(token);
        }
        catch (Exception)
        {
            ChangeState(ConnectionState.Disconnected);
            throw;
        }
        await Task.CompletedTask;
    }

    /// <summary>创建 UdpClient：绑定本地端口并关联远程端点。</summary>
    private void OpenClient()
    {
        _udpClient = Config.LocalPort > 0
            ? new UdpClient(Config.LocalPort)
            : new UdpClient();
        _udpClient.Client.SendTimeout = Config.Timeout;
        _udpClient.Client.ReceiveTimeout = Config.Timeout;
        // 关联默认远程端点：之后 Send/Receive 都针对该端点
        _udpClient.Connect(Config.IpAddress, Config.Port);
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
        try { _udpClient?.Close(); _udpClient?.Dispose(); _udpClient = null; }
        catch (Exception ex) { LoggerFactory.LogError(ex, $"UDP {ChannelName} disconnect failed"); }
        finally { ChangeState(ConnectionState.Disconnected); }
        await Task.CompletedTask;
    }

    #endregion

    #region 发送钩子（供 TcpUdpDriverExtensions 调用）

    /// <summary>发送一个 UDP 数据报。</summary>
    internal async Task SendRawAsync(byte[] data, CancellationToken token)
        => await _udpClient!.SendAsync(data, data.Length);

    /// <summary>上报已发送帧（经 MessageSent 事件）。</summary>
    internal void NotifySent(byte[] data)
        => RaiseMessageSent(BuildMessage(data, MessageDirection.Downstream, MessageState.Sent));

    #endregion

    #region 接收循环

    private void StartReceiveLoop()
    {
        _receiveCts = new CancellationTokenSource();
        _receiveTask = Task.Run(() => ReceiveLoopAsync(_receiveCts.Token));
    }

    private async Task ReceiveLoopAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                // UDP：一个数据报即一帧
                var result = await _udpClient!.ReceiveAsync();
                RaiseFrame(result.Buffer);
            }
            catch (ObjectDisposedException) { break; }
            catch (SocketException) { break; } // 客户端关闭/出错
            catch (Exception ex)
            {
                if (token.IsCancellationRequested) break;
                LoggerFactory.LogError(ex, $"UDP 接收循环异常");
                RaiseError(ex.Message, ex, CommErrorType.ReceiveFailed);
                break;
            }
        }
        if (!token.IsCancellationRequested && State == ConnectionState.Connected)
            ChangeState(ConnectionState.Disconnected);
    }

    private void RaiseFrame(byte[] frame)
    {
        LoggerFactory.LogDebug($"UDP 接收 {frame.Length} 字节");
        RaiseMessageReceived(BuildMessage(frame, MessageDirection.Upstream, MessageState.Received));
    }

    private void StopReceiveLoop()
    {
        if (_receiveCts != null)
        {
            _receiveCts.Cancel();
            // 关闭 socket 以中断阻塞的 ReceiveAsync
            try { _udpClient?.Close(); } catch { }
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

    #region 断线重连（重建 UdpClient）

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
                    if (State == ConnectionState.Connected)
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
                    _udpClient?.Close();
                    _udpClient?.Dispose();

                    OpenClient();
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
        try { _udpClient?.Close(); _udpClient?.Dispose(); } catch { }
        GC.SuppressFinalize(this);
    }

    #endregion
}
