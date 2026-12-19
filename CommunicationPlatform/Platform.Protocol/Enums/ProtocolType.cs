namespace Platform.Protocol.enums
{
    /// <summary>
    /// 通信类型枚举类
    /// </summary>
    public enum ProtocolType
    {
        Tcp = 0,
        Udp = 1,
        Http = 2,
        Mqtt = 3,
        WebSocket = 4,
        SerialPort232 = 5,
        SerialPort485 = 6,
        CanBus = 7,
        ModbusTcp = 8,
        ModbusRtu = 9,
        OpcUa = 10,
        SiemensS7 = 11,
    }

    /// <summary>
    /// 消息方向
    /// </summary>
    public enum MessageDirection
    {
        Upstream, // 设备→上位机（上行）
        Downstream // 上位机→设备（下行）
    }

    /// <summary>
    /// 消息类型
    /// </summary>
    public enum MessageType
    {
        ReadRequest,    // 读请求（如Modbus读寄存器）
        ReadResponse,   // 读响应
        WriteRequest,   // 写请求（如Modbus写寄存器）
        WriteResponse,  // 写响应
        Report,         // 设备主动上报
        Heartbeat,      // 心跳包
        Command,        // 控制指令（如启动/停止）
        Unknown         // 未知类型
    }

    /// <summary>
    /// 消息状态
    /// </summary>
    public enum MessageState
    {
        Pending,        // 待发送
        Sent,           // 已发送（无响应类消息）
        Received,       // 已接收
        SendFailed,     // 发送失败
        ReceiveFailed,  // 接收失败（如超时）
        ParseFailed,    // 解析失败（原始报文→业务数据失败）
        ValidFailed     // 校验失败（如CRC错误）
    }

    /// <summary>
    /// 业务数据类型
    /// </summary>
    public enum DataType
    {
        Int16,
        Int32,
        Int64,
        UInt16,
        UInt32,
        UInt64,
        Float,
        Double,
        Boolean,
        ByteArray,
        String,
        Unknown
    }
}