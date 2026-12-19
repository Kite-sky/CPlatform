using NModbus;
using NModbus.IO;
using Platform.Protocol.Models;

namespace Platform.Protocol.Impl.ModbusRtuAndTcp;

/// <summary>
/// Modbus 驱动抽象基类。
/// 继承公共基类 <see cref="ProtocolDriverBase{TConfig}"/>，自动获得与协议无关的
/// 「传输数据帧记录」与「通用操作执行器（连接校验→重连→加锁→日志/错误上报）」能力；
/// 本类仅封装 Modbus 特有的主站实例与 IStreamResource 嗅探包装。
/// TCP / RTU 子类只需实现「建连 / 断开 / 按需重连」。
/// </summary>
/// <typeparam name="TConfig">协议配置类型（须同时满足连接配置与 Modbus 从站配置）</typeparam>
public abstract class ModbusDriverBase<TConfig> : ProtocolDriverBase<TConfig>
    where TConfig : IProtocolConfig, IModbusConfig
{
    /// <summary>
    /// NModbus 主站实例。
    /// TCP 侧为 <see cref="IModbusMaster"/>，RTU 侧为 <see cref="IModbusSerialMaster"/>，
    /// 二者均继承 <see cref="IModbusMaster"/>，因此读写 API 完全通用。
    /// </summary>
    internal IModbusMaster? _modbusMaster;

    protected ModbusDriverBase(TConfig config) : base(config)
    {
    }

    /// <summary>
    /// 为 IStreamResource 套上帧嗅探（RTU 经 SerialPortAdapter 接入时使用）；
    /// 未注入记录器时原样返回。基于 Stream 的 TCP 侧请直接用基类的 WrapStream。
    /// </summary>
    protected IStreamResource WrapResource(IStreamResource inner)
        => TransportLogger is null ? inner : new SniffingStreamResource(inner, ChannelName, TransportLogger);

    /// <summary>就绪判定：状态已连接且主站实例存在。</summary>
    protected internal override bool IsReady
        => State == ConnectionState.Connected && _modbusMaster != null;

    /// <summary>
    /// 按需重连：当基类执行器发现未连接时调用，由子类触发重连并返回最终是否已连接。
    /// </summary>
    protected internal abstract override Task<bool> EnsureConnectedAsync(CancellationToken token = default);
}
