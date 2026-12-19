namespace Platform.Protocol.Impl.Serial;

/// <summary>
/// 静默超时分包器（默认）：把到达的字节全部缓存，直到静默超时后由调用方触发 <see cref="Flush"/>，
/// 将缓存作为一帧输出。适用于大多数非标准串口协议——设备连续发完一帧后会有总线空闲。
/// </summary>
public class SilenceFrameSplitter : IFrameSplitter
{
    private readonly List<byte> _buffer = new();

    public IEnumerable<byte[]> Feed(ReadOnlySpan<byte> data)
    {
        foreach (var b in data)
            _buffer.Add(b);
        // 静默模式下无法在 Feed 阶段判定帧结束，由 Flush 输出
        return Array.Empty<byte[]>();
    }

    public byte[]? Flush()
    {
        if (_buffer.Count == 0) return null;
        var frame = _buffer.ToArray();
        _buffer.Clear();
        return frame;
    }

    public void Reset() => _buffer.Clear();
}
