using System;
using System.Collections.Generic;
using System.Text;

namespace Platform.Protocol.Models;

/// <summary>
/// 通信错误类型
/// </summary>
public enum CommErrorType
{
    ConnectFailed,
    DisconnectFailed,
    SendFailed,
    ReceiveFailed,
    ParseFailed,
    Timeout,
    Unknown
}
/// <summary>
/// 连接状态
/// </summary>
public enum ConnectionState
{
    Disconnected,
    Connecting,
    Connected,
    Disconnecting,
    Error
}

