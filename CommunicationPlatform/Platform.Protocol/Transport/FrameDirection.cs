namespace Platform.Protocol.Transport;

/// <summary>
/// 传输方向。与具体协议无关，统一描述一次数据帧的收发。
/// </summary>
public enum FrameDirection
{
    /// <summary>发送帧（本端 → 对端）</summary>
    Tx,

    /// <summary>接收帧（对端 → 本端）</summary>
    Rx
}
