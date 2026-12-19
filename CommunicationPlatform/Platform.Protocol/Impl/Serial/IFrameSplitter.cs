namespace Platform.Protocol.Impl.Serial;

/// <summary>
/// 串口帧分割器：把无边界的串口字节流切分为一帧帧业务报文。
/// <para>裸串口（RS232/RS485 透传）没有标准帧边界，由本策略决定如何分包。</para>
/// <para>调用方在接收循环中：每次读到字节调用 <see cref="Feed"/>；当发生静默超时时调用
/// <see cref="Flush"/> 输出残留缓冲。</para>
/// </summary>
public interface IFrameSplitter
{
    /// <summary>喂入新到达的字节，返回本次能切出的完整帧（0 或多帧）。</summary>
    IEnumerable<byte[]> Feed(ReadOnlySpan<byte> data);

    /// <summary>静默超时触发：把内部残留缓冲作为一帧输出；无残留返回 null。</summary>
    byte[]? Flush();

    /// <summary>重置内部分包状态（重连/断开时调用）。</summary>
    void Reset();
}
