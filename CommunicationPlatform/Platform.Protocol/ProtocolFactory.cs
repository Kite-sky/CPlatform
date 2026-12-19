using Platform.Protocol.Impl.ModbusRtu;
using Platform.Protocol.Impl.ModbusRtuAndTcp;
using Platform.Protocol.Impl.Serial;
using Platform.Protocol.Impl.Siemens;
using Platform.Protocol.Impl.TCPAndUDP;

namespace Platform.Protocol;

/// <summary>
/// 核心，根据配置实例创建驱动
/// </summary>
public static class ProtocolFactory
{
    public static IProtocol Create(IProtocolConfig config)
    {
        return config switch
        {
            ModbusTcpConfig modbusCfg => new ModbusTcpDriver(modbusCfg),
            ModbusRtuConfig modbusRtuCfg => new ModbusRtuDriver(modbusRtuCfg),
            // Rs485 继承 Rs232，须放在前面优先匹配
            Rs485Config rs485Cfg => new Rs485Driver(rs485Cfg),
            Rs232Config rs232Cfg => new Rs232Driver(rs232Cfg),
            TcpConfig tcpCfg => new TcpDriver(tcpCfg),
            UdpConfig udpCfg => new UdpDriver(udpCfg),
            SiemensPlcConfig plcCfg => new SiemensPlcDriver(plcCfg),
            _ => throw new NotSupportedException()
        };
    }

    public static T Create<T>(IProtocolConfig config) where T : IProtocol
    {
        IProtocol instance = Create(config);
        if (instance is T t)
        {
            return t;
        }
        throw new InvalidCastException($"协议实例无法转换成 {typeof(T).Name}，实际创建类型：{instance.GetType().Name}");
    }
}
