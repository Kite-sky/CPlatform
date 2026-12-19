using Platform.Model.Repository;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Platform.Model.Model
{
    /// <summary>
    /// 设备实体
    /// </summary>
    [Table("device")]
    public class Device : EntityBase
    {
        [Description("设备名称")]
        [Browsable(true)]
        [Column("name", TypeName = "varchar(20)")]
        [Required]
        public string? Name { get; set; }

        [Description("IP地址")]
        [Browsable(true)]
        [Column("ip_address", TypeName = "varchar(20)")]
        public string? IpAddress { get; set; }

        [Description("端口号")]
        [Browsable(true)]
        [Column("port", TypeName = "int")]
        public ushort? Port { get; set; }

        [Description("设备类型")]
        [Browsable(true)]
        // AcquisitionCardDevice 转字符串有 21 个字符，原 varchar(20) 存不下
        [Column("device_type", TypeName = "varchar(32)")]
        public DeviceTypes DeviceType { get; set; }

        [Description("通信协议")]
        [Browsable(true)]
        [Column("protocol_type", TypeName = "varchar(20)")]
        public ProtocolTypes ProtocolType { get; set; }

        [Description("备注")]
        [Browsable(true)]
        [Column("comments", TypeName = "varchar(255)")]
        public string? Comments { get; set; }

        /// <summary>设备的信号配置，随设备删除级联删除</summary>
        public List<DeviceSignal> Signals { get; set; } = new();
    }

    public enum ProtocolTypes
    {
        [Description("Tcp")]
        Tcp = 0,

        [Description("Udp")]
        Udp = 1,

        [Description("Http")]
        Http = 2,

        [Description("Mqtt")]
        Mqtt = 3,

        [Description("WebSocket")]
        WebSocket = 4,

        [Description("串口")]
        SerialPort = 5,

        [Description("CanBus")]
        CanBus = 6,

        [Description("ModbusTcp")]
        ModbusTcp = 7,

        [Description("ModbusUdp")]
        ModbusUdp = 8,

        [Description("OpcUa")]
        OpcUa = 9,
    }

    public enum DeviceTypes
    {
        [Description("水冷机")]
        WaterCoolDevice = 0,

        [Description("NVH")]
        NVHDevice = 1,

        [Description("台架")]
        RackDevice = 2,

        [Description("Can卡")]
        CanBusCardDevice = 3,

        [Description("高压电源")]
        HighVoltageDevice = 4,

        [Description("低压电源")]
        LowVoltageDevice = 5,

        [Description("变频器")]
        InverterVoltage = 6,

        [Description("采集卡")]
        AcquisitionCardDevice = 7,
    }
}