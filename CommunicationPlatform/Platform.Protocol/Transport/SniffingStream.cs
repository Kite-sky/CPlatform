namespace Platform.Protocol.Transport;

/// <summary>
/// 通用流嗅探装饰器：在不改变底层 Stream 行为的前提下，拦截所有读写字节，
/// 转发给 <see cref="ITransportLogger"/> 记录原始数据帧。
/// <para>适用于任何基于 Stream 的传输：TCP 网络流、串口 BaseStream、Modbus TCP/RTU 等。</para>
/// <para>非 Stream 传输（如 UdpClient）请改用基类的 LogTx/LogRx 钩子。</para>
/// <para>设计原则：记录是旁路能力——先完成真实收发，再记录；任何记录异常都被吞掉，绝不影响通信主链路。</para>
/// </summary>
public class SniffingStream : Stream
{
    private readonly Stream _inner;
    private readonly string _channel;
    private readonly ITransportLogger _logger;

    public SniffingStream(Stream inner, string channel, ITransportLogger logger)
    {
        _inner = inner;
        _channel = channel;
        _logger = logger;
    }

    #region 转发属性

    public override bool CanRead => _inner.CanRead;
    public override bool CanSeek => _inner.CanSeek;
    public override bool CanWrite => _inner.CanWrite;
    public override long Length => _inner.Length;
    public override long Position { get => _inner.Position; set => _inner.Position = value; }
    public override bool CanTimeout => _inner.CanTimeout;
    public override int ReadTimeout { get => _inner.ReadTimeout; set => _inner.ReadTimeout = value; }
    public override int WriteTimeout { get => _inner.WriteTimeout; set => _inner.WriteTimeout = value; }

    #endregion

    #region 同步读写（先真实收发，再旁路记录）

    public override int Read(byte[] buffer, int offset, int count)
    {
        int read = _inner.Read(buffer, offset, count);
        if (read > 0) SafeLog(FrameDirection.Rx, buffer, offset, read);
        return read;
    }

    public override void Write(byte[] buffer, int offset, int count)
    {
        _inner.Write(buffer, offset, count);
        SafeLog(FrameDirection.Tx, buffer, offset, count);
    }

    #endregion

    #region 异步读写（先真实收发，再旁路记录）

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        => ReadAsyncCore(_inner.ReadAsync(buffer, offset, count, cancellationToken), buffer, offset);

    public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        => ReadAsyncCore(_inner.ReadAsync(buffer, cancellationToken), buffer);

    public override async Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
    {
        await _inner.WriteAsync(buffer, offset, count, cancellationToken).ConfigureAwait(false);
        SafeLog(FrameDirection.Tx, buffer, offset, count);
    }

    public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
    {
        await _inner.WriteAsync(buffer, cancellationToken).ConfigureAwait(false);
        SafeLog(FrameDirection.Tx, buffer.Span);
    }

    #endregion

    public override void Flush() => _inner.Flush();
    public override long Seek(long offset, SeekOrigin origin) => _inner.Seek(offset, origin);
    public override void SetLength(long value) => _inner.SetLength(value);
    public override void Close() => _inner.Close();

    #region 记录辅助（旁路，任何异常都不影响通信）

    private void SafeLog(FrameDirection direction, byte[] buffer, int offset, int count)
    {
        try { _logger.Log(new FrameLog(direction, _channel, Capture(buffer, offset, count), DateTime.Now)); }
        catch { /* 记录失败不得影响通信 */ }
    }

    private void SafeLog(FrameDirection direction, ReadOnlySpan<byte> span)
    {
        if (span.Length == 0) return;
        try { _logger.Log(new FrameLog(direction, _channel, span.ToArray(), DateTime.Now)); }
        catch { /* 记录失败不得影响通信 */ }
    }

    /// <summary>拷贝到独立数组，避免底层缓冲区被复用导致日志错乱。</summary>
    private static byte[] Capture(byte[] buffer, int offset, int count)
    {
        var data = new byte[count];
        Array.Copy(buffer, offset, data, 0, count);
        return data;
    }

    private async Task<int> ReadAsyncCore(Task<int> task, byte[] buffer, int offset)
    {
        int read = await task.ConfigureAwait(false);
        if (read > 0) SafeLog(FrameDirection.Rx, buffer, offset, read);
        return read;
    }

    private async ValueTask<int> ReadAsyncCore(ValueTask<int> task, Memory<byte> buffer)
    {
        int read = await task.ConfigureAwait(false);
        if (read > 0)
        {
            var data = new byte[read];
            buffer.Span.Slice(0, read).CopyTo(data);
            try { _logger.Log(new FrameLog(FrameDirection.Rx, _channel, data, DateTime.Now)); }
            catch { /* 记录失败不得影响通信 */ }
        }
        return read;
    }

    #endregion
}
