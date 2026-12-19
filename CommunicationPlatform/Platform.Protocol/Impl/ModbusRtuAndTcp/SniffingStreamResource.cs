using NModbus.IO;
using Platform.Protocol.Transport;

namespace Platform.Protocol.Impl.ModbusRtuAndTcp;

/// <summary>
/// IStreamResource 嗅探装饰器：拦截 Read/Write 字节，记录原始数据帧。
/// 适用于 RTU（SerialPortAdapter）与 TCP（TcpClientAdapter）等所有基于 IStreamResource 的传输。
/// </summary>
internal class SniffingStreamResource : IStreamResource
{
    private readonly IStreamResource _inner;
    private readonly string _channel;
    private readonly ITransportLogger _logger;

    public SniffingStreamResource(IStreamResource inner, string channel, ITransportLogger logger)
    {
        _inner = inner;
        _channel = channel;
        _logger = logger;
    }

    public int Read(byte[] buffer, int offset, int count)
    {
        int read = _inner.Read(buffer, offset, count);
        if (read > 0) SafeLog(FrameDirection.Rx, buffer, offset, read);
        return read;
    }

    public void Write(byte[] buffer, int offset, int count)
    {
        _inner.Write(buffer, offset, count);
        SafeLog(FrameDirection.Tx, buffer, offset, count);
    }

    public void DiscardInBuffer() => _inner.DiscardInBuffer();

    public int ReadTimeout
    {
        get => _inner.ReadTimeout;
        set => _inner.ReadTimeout = value;
    }

    public int WriteTimeout
    {
        get => _inner.WriteTimeout;
        set => _inner.WriteTimeout = value;
    }

    public int InfiniteTimeout => _inner.InfiniteTimeout;

    public void Dispose() => _inner.Dispose();

    private void SafeLog(FrameDirection direction, byte[] buffer, int offset, int count)
    {
        try
        {
            var data = new byte[count];
            Array.Copy(buffer, offset, data, 0, count);
            _logger.Log(new FrameLog(direction, _channel, data, DateTime.Now));
        }
        catch
        {
            // 帧记录是旁路能力，任何异常都不得影响通信主链路
        }
    }
}
