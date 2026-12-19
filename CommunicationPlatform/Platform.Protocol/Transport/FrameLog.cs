namespace Platform.Protocol.Transport;

/// <summary>
/// 一次传输数据帧的记录项（协议无关）。
/// 无论上层是 Modbus / TCP / UDP / MQTT 还是串口，底层都是字节收发，
/// 因此统一用 方向 + 通道 + 原始字节 + 时间戳 描述一条记录。
/// </summary>
public readonly record struct FrameLog(
    FrameDirection Direction,
    string Channel,
    byte[] Data,
    DateTime Timestamp)
{
    /// <summary>字节长度</summary>
    public int Length => Data?.Length ?? 0;
}
