using Platform.Protocol.enums;

namespace Platform.Protocol.models
{
    /// <summary>
    /// 消息基础实现类（通用逻辑）
    /// </summary>
    public class BaseMessage : IMessage
    {
        public BaseMessage()
        {
            // 初始化唯一ID
            MessageId = $"{Guid.NewGuid():N}";
            CreateTime = DateTime.Now;
            Extensions = new Dictionary<string, object>();
            // 默认值
            State = MessageState.Pending;
            BusinessDataType = DataType.Unknown;
        }

        public BaseMessage(string deviceId, ProtocolType protocolType) : this()
        {
            DeviceId = deviceId;
            ProtocolType = protocolType;
        }

        #region IMessage 实现

        public string MessageId { get; }
        public required string DeviceId { get; set; }
        public required ProtocolType ProtocolType { get; set; }
        public required MessageDirection Direction { get; set; }
        public required MessageType MessageType { get; set; }
        public required string DataAddress { get; set; }
        public required byte[] RawData { get; set; }
        public required object BusinessData { get; set; }
        public required DataType BusinessDataType { get; set; }
        public DateTime CreateTime { get; }
        public required DateTime ProcessTime { get; set; }
        public required MessageState State { get; set; }
        public required string FailureReason { get; set; }
        public Dictionary<string, object> Extensions { get; }

        /// <summary>
        /// 通用验证（子类可重写）
        /// </summary>
        public virtual bool Validate()
        {
            if (string.IsNullOrEmpty(DeviceId))
            {
                FailureReason = "设备ID为空";
                State = MessageState.ValidFailed;
                return false;
            }
            if (RawData == null || RawData.Length == 0)
            {
                FailureReason = "原始数据为空";
                State = MessageState.ValidFailed;
                return false;
            }
            return true;
        }

        /// <summary>
        /// 通用业务数据转原始报文（子类需重写具体协议逻辑）
        /// </summary>
        public virtual void BuildRawDataFromBusinessData()
        {
            // 基础实现：仅支持简单类型转字节数组
            if (BusinessData == null) return;

            RawData = BusinessDataType switch
            {
                DataType.Int16 => BitConverter.GetBytes((short)BusinessData),
                DataType.Int32 => BitConverter.GetBytes((int)BusinessData),
                DataType.Float => BitConverter.GetBytes((float)BusinessData),
                DataType.Boolean => BitConverter.GetBytes((bool)BusinessData),
                DataType.ByteArray => (byte[])BusinessData,
                DataType.String => System.Text.Encoding.UTF8.GetBytes((string)BusinessData),
                _ => throw new NotSupportedException($"不支持的业务数据类型：{BusinessDataType}")
            };
        }

        /// <summary>
        /// 通用原始报文转业务数据（子类需重写具体协议逻辑）
        /// </summary>
        public virtual void ParseBusinessDataFromRawData()
        {
            if (RawData == null || RawData.Length == 0) return;

            BusinessData = BusinessDataType switch
            {
                DataType.Int16 => BitConverter.ToInt16(RawData, 0),
                DataType.Int32 => BitConverter.ToInt32(RawData, 0),
                DataType.Float => BitConverter.ToSingle(RawData, 0),
                DataType.Boolean => BitConverter.ToBoolean(RawData, 0),
                DataType.ByteArray => RawData,
                DataType.String => System.Text.Encoding.UTF8.GetString(RawData),
                _ => throw new NotSupportedException($"不支持的业务数据类型：{BusinessDataType}")
            };
        }

        #endregion IMessage 实现

        #region ICloneable 实现

        public object Clone()
        {
            // 深度克隆（避免引用类型共享）
            var clone = new BaseMessage(DeviceId, ProtocolType)
            {
                Direction = Direction,
                MessageType = MessageType,
                DeviceId = DeviceId,
                ProtocolType = ProtocolType,
                DataAddress = DataAddress,
                RawData = RawData?.ToArray() ?? Array.Empty<byte>(), // 字节数组深度克隆
                BusinessData = BusinessData,
                BusinessDataType = BusinessDataType,
                ProcessTime = ProcessTime,
                State = State,
                FailureReason = FailureReason
            };

            // 扩展字段克隆
            foreach (var kv in Extensions)
            {
                clone.Extensions.Add(kv.Key, kv.Value);
            }

            return clone;
        }

        #endregion ICloneable 实现

        #region ISerializable 实现（简化版，实际可使用Newtonsoft.Json）

        public void GetObjectData(System.Runtime.Serialization.SerializationInfo info, System.Runtime.Serialization.StreamingContext context)
        {
            info.AddValue("MessageId", MessageId);
            info.AddValue("DeviceId", DeviceId);
            info.AddValue("ProtocolType", ProtocolType);
            info.AddValue("RawData", RawData);
            // 其他字段按需添加
        }

        #endregion ISerializable 实现（简化版，实际可使用Newtonsoft.Json）
    }
}