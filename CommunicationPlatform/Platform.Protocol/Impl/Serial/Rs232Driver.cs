using Platform.Core.Logger;
using Platform.Protocol.enums;
using Platform.Protocol.models;
using Platform.Protocol.Models;
using System.IO.Ports;
using ProtocolType = Platform.Protocol.enums.ProtocolType;

namespace Platform.Protocol.Impl.Serial;

/// <summary>
/// RS232 串口透传驱动：直接收发原始字节流，不绑定具体协议。
/// 接收端通过 <see cref="IFrameSplitter"/> 把字节流切成帧，经 <see cref="MessageReceived"/> 上报。
/// </summary>
public class Rs232Driver : SerialDriverBase<Rs232Config>
{
    private CancellationTokenSource? _receiveCts;
    private Task? _receiveTask;

    public override ProtocolType CommType => ProtocolType.SerialPort232;

    /// <summary>帧分割策略，默认静默超时分包。可替换为固定长度/分隔符等实现。</summary>
    public IFrameSplitter FrameSplitter { get; set; } = new SilenceFrameSplitter();

    /// <summary>静默超时（毫秒）：超过该时间无新数据则认为一帧结束。默认 50ms。</summary>
    public int FrameSilenceTimeout { get; set; } = 50;

    public Rs232Driver(Rs232Config config) : base(config)
    {
    }

    #region SerialDriverBase 钩子

    protected override void OnPortOpened(SerialPort port)
    {
        FrameSplitter.Reset();
        _receiveCts = new CancellationTokenSource();
        var stream = WrapStream(port.BaseStream); // 套帧嗅探
        _receiveTask = Task.Run(() => ReceiveLoopAsync(stream, _receiveCts.Token));
    }

    protected override void OnPortReplacing(SerialPort oldPort, SerialPort newPort)
    {
        StopReceiveLoop();
        OnPortOpened(newPort);
    }

    protected override void OnDisposing()
    {
        StopReceiveLoop();
    }

    #endregion

    #region 发送钩子（供 SerialDriverExtensions 调用）

    /// <summary>原始字节写入串口（经 <see cref="WriteToPortAsync"/>，RS485 可覆写加 RTS 方向控制）。</summary>
    internal Task SendRawAsync(byte[] data, CancellationToken token)
        => WriteToPortAsync(SerialPort!.BaseStream, data, token);

    /// <summary>上报已发送帧（经 MessageSent 事件）。</summary>
    internal void NotifySent(byte[] data)
        => RaiseMessageSent(BuildMessage(data, MessageDirection.Downstream, MessageState.Sent));

    /// <summary>实际写串口的钩子，RS485 覆写以加入 RTS 方向控制。</summary>
    protected virtual async Task WriteToPortAsync(Stream stream, byte[] data, CancellationToken token)
    {
        await stream.WriteAsync(data, 0, data.Length, token);
        await stream.FlushAsync(token);
    }

    #endregion

    #region 接收循环

    private async Task ReceiveLoopAsync(Stream stream, CancellationToken token)
    {
        var buffer = new byte[4096];
        var splitter = FrameSplitter;
        while (!token.IsCancellationRequested)
        {
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(token);
            linked.CancelAfter(FrameSilenceTimeout);
            try
            {
                int read = await stream.ReadAsync(buffer, 0, buffer.Length, linked.Token);
                if (read > 0)
                {
                    foreach (var frame in splitter.Feed(buffer.AsSpan(0, read)))
                        RaiseFrame(frame);
                }
            }
            catch (OperationCanceledException) when (linked.IsCancellationRequested && !token.IsCancellationRequested)
            {
                // 静默超时：输出残留缓冲
                var frame = splitter.Flush();
                if (frame != null) RaiseFrame(frame);
            }
            catch (OperationCanceledException)
            {
                break; // 整体停止
            }
            catch (TimeoutException)
            {
                // 串口底层读超时，继续下一轮
            }
            catch (Exception ex)
            {
                if (token.IsCancellationRequested) break;
                LoggerFactory.LogError(ex, $"{CommType} 接收循环异常");
                RaiseError(ex.Message, ex, CommErrorType.ReceiveFailed);
                break; // 异常退出，靠后台重连恢复
            }
        }
    }

    private void RaiseFrame(byte[] frame)
    {
        LoggerFactory.LogDebug($"{CommType} 接收 {frame.Length} 字节");
        RaiseMessageReceived(BuildMessage(frame, MessageDirection.Upstream, MessageState.Received));
    }

    private BaseMessage BuildMessage(byte[] raw, MessageDirection direction, MessageState state)
    {
        return new BaseMessage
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

    #endregion
}
