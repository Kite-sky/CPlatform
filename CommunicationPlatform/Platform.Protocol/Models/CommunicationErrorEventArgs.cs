using Platform.Protocol.Models;

namespace Platform.Protocol.models;

/// <summary>
/// 通信错误事件参数（包含异常信息、错误类型和上下文）
/// </summary>
public class CommunicationErrorEventArgs : EventArgs
{
    /// <summary>
    /// 错误对应的异常实例（不可为空，至少是基础 Exception）
    /// </summary>
    public Exception Exception { get; }

    /// <summary>
    /// 错误发生时间（UTC时间）
    /// </summary>
    public DateTime ErrorTime { get; }

    /// <summary>
    /// 所属协议ID
    /// </summary>
    //public string ProtocolId { get; }

    /// <summary>
    /// 错误发生时的连接状态
    /// </summary>
    public CommErrorType ErrorType { get; }

    /// <summary>
    /// 自定义错误描述（可选，补充异常信息）
    /// </summary>
    public string? ErrorMessage { get; }

    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="protocolId">协议唯一标识</param>
    /// <param name="exception">错误异常（不可为空）</param>
    /// <param name="currentState">错误发生时的连接状态</param>
    /// <param name="customMessage">自定义错误描述（可选）</param>
    /// <param name="errorTime">错误发生时间（默认当前UTC时间）</param>
    public CommunicationErrorEventArgs(CommErrorType errorType, Exception exception, string? errorMessage = null, DateTime? errorTime = null)
    {
        //ProtocolId = protocolId ?? throw new ArgumentNullException(nameof(protocolId));
        Exception = exception ?? throw new ArgumentNullException(nameof(exception), "异常实例不能为空");
        ErrorType = errorType;
        ErrorMessage = errorMessage;
        ErrorTime = errorTime ?? DateTime.UtcNow;
    }
}
