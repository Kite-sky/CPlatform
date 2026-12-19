using Platform.Protocol.enums;
using System.Runtime.Serialization;
using DataType = Platform.Protocol.enums.DataType;
using ProtocolType = Platform.Protocol.enums.ProtocolType;

namespace Platform.Protocol.models
{
    /// <summary>
    /// 工业通信消息统一抽象接口
    /// </summary>
    public interface IMessage : ICloneable, ISerializable
    {
        #region 基础标识

        /// <summary>
        /// 消息唯一ID（全局唯一，用于追溯）
        /// 格式：设备ID_时间戳_随机数（如 Line1_Device001_20240520100000_123456）
        /// </summary>
        string MessageId { get; }

        /// <summary>
        /// 关联设备ID（如 Line1_Device001）
        /// 用于路由到指定设备的通信客户端
        /// </summary>
        string DeviceId { get; set; }

        /// <summary>
        /// 通信协议类型（ModbusRTU/TCP/UDP/MQTT/SerialPort等）
        /// </summary>
        ProtocolType ProtocolType { get; set; }

        /// <summary>
        /// 消息方向（上行：设备→上位机；下行：上位机→设备）
        /// </summary>
        MessageDirection Direction { get; set; }

        /// <summary>
        /// 消息类型（读请求/写请求/响应/主动上报/心跳等）
        /// </summary>
        MessageType MessageType { get; set; }

        #endregion 基础标识

        #region 消息内容 (工业场景核心）

        /// <summary>
        /// 数据地址（如Modbus寄存器地址40001、OPC UA节点ID、串口报文标识）
        /// 空表示整帧报文（如UDP广播）
        /// </summary>
        string DataAddress { get; set; }

        /// <summary>
        /// 原始报文（字节数组，工业通信核心，用于日志/调试/重发）
        /// 如Modbus RTU的完整帧、TCP的字节流、串口的原始数据
        /// </summary>
        byte[] RawData { get; set; }

        /// <summary>
        /// 解析后的业务数据（如温度值25.5、压力值1.2MPa）
        /// 空表示未解析（仅保留原始报文）
        /// </summary>
        object BusinessData { get; set; }

        /// <summary>
        /// 业务数据类型（整型/浮点型/布尔型/字节数组等）
        /// 用于解析/转换BusinessData
        /// </summary>
        DataType BusinessDataType { get; set; }

        #endregion 消息内容 (工业场景核心）

        #region 生命周期（状态追溯）

        /// <summary>
        /// 消息创建时间（上位机本地时间）
        /// </summary>
        DateTime CreateTime { get; }

        /// <summary>
        /// 发送时间（下行消息）/接收时间（上行消息）
        /// 未发送/未接收则为DateTime.MinValue
        /// </summary>
        DateTime ProcessTime { get; set; }

        /// <summary>
        /// 消息状态（待发送/已发送/已接收/发送失败/接收失败/解析失败）
        /// </summary>
        MessageState State { get; set; }

        /// <summary>
        /// 失败原因（状态为失败时填写，如"CRC校验失败"、"超时"、"寄存器不存在"）
        /// </summary>
        string FailureReason { get; set; }

        #endregion 生命周期（状态追溯）

        #region 扩展属性（兼容非标协议）

        /// <summary>
        /// 自定义扩展字段（如MQTT的Topic、TCP的端口、Modbus的从站地址）
        /// 键值对形式，避免修改IMessage接口适配非标协议
        /// </summary>
        Dictionary<string, object> Extensions { get; }

        #endregion 扩展属性（兼容非标协议）

        #region 核心方法

        /// <summary>
        /// 验证消息合法性（如CRC校验、长度校验、协议格式校验）
        /// 由具体协议实现
        /// </summary>
        /// <returns>是否合法</returns>
        bool Validate();

        /// <summary>
        /// 将业务数据转换为原始报文（如把25.5转换为Modbus寄存器的字节流）
        /// 用于下行消息（上位机→设备）
        /// </summary>
        void BuildRawDataFromBusinessData();

        /// <summary>
        /// 将原始报文解析为业务数据（如把Modbus字节流转换为温度值）
        /// 用于上行消息（设备→上位机）
        /// </summary>
        void ParseBusinessDataFromRawData();

        #endregion 核心方法
    }
}