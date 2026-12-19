namespace Platform.Protocol.Impl.Siemens;

/// <summary>
/// 西门子 S7 PLC 配置接口。
/// 复用 <see cref="ITcpConfig"/> 的 IP/端口，额外扩展机架号、槽号与 CPU 型号。
/// </summary>
public interface IPLCConfig : IProtocolConfig, ITcpConfig
{
    /// <summary>CPU 型号字符串，须为 <see cref="S7.Net.CpuType"/> 的枚举名（如 S71200 / S71500 / S7300）。</summary>
    public string CpuType { get; set; }

    /// <summary>机架号（Rack），S7-1200/1500 通常为 0。</summary>
    public short Rack { get; set; }

    /// <summary>槽号（Slot），S7-1200/1500 通常为 1；S7-300 通常为 2。</summary>
    public short Slot { get; set; }
}
