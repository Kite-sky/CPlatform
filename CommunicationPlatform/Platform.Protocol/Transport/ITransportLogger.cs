namespace Platform.Protocol.Transport;

/// <summary>
/// 传输数据帧记录器（与协议无关）。
/// 所有通信方式共用此契约：注入实现即可记录收发原始字节。
/// 可替换为自定义实现（写库、上报、过滤等）。
/// </summary>
public interface ITransportLogger
{
    /// <summary>是否启用记录（false 时应零开销跳过）。</summary>
    bool Enabled { get; }

    /// <summary>记录一条数据帧。</summary>
    void Log(FrameLog frame);
}
