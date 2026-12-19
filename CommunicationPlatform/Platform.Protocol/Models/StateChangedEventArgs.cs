using Platform.Protocol.Models;

namespace Platform.Protocol.models;

/// <summary>
/// 连接状态改变事件参数（包含旧状态、新状态和变更时间）
/// </summary>
public class StateChangedEventArgs : EventArgs
{
    /// <summary>
    /// 变更前的状态
    /// </summary>
    public ConnectionState OldState { get; }

    /// <summary>
    /// 变更后的状态
    /// </summary>
    public ConnectionState NewState { get; }

    /// <summary>
    /// 状态变更时间（UTC时间）
    /// </summary>
    public DateTime ChangedTime { get; }

    /// <summary>
    /// 状态变更原因（可选，如"手动断开"、"网络异常"等）
    /// </summary>
    public string? Reason { get; }

    /// <summary>
    /// 所属协议ID
    /// </summary>
    //public string? ProtocolId { get; }

    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="protocolId">协议唯一标识</param>
    /// <param name="oldState">旧状态</param>
    /// <param name="newState">新状态</param>
    /// <param name="reason">变更原因（可选）</param>
    /// <param name="changedTime">变更时间（默认当前UTC时间）</param>
    public StateChangedEventArgs(ConnectionState oldState, ConnectionState newState, string? reason = null, DateTime? changedTime = null)
    {
        OldState = oldState;
        NewState = newState;
        ChangedTime = changedTime ?? DateTime.Now;
        Reason = reason;
        //ProtocolId = protocolId ?? throw new ArgumentNullException(nameof(protocolId));
    }
}
