namespace Platform.Protocol.Impl.Siemens;

/// <summary>
/// 西门子 S7 PLC 连接配置。
/// </summary>
public class SiemensPlcConfig : IPLCConfig
{
    public int Timeout { get; set; } = 3000;
    public int RetryCount { get; set; } = 3;
    public bool AutoReconnect { get; set; } = true;
    public int ReconnectInterval { get; set; } = 5000;

    /// <summary>S7 通信端口固定为 102。</summary>
    public string IpAddress { get; set; } = "192.168.0.1";
    public int Port { get; set; } = 102;

    public string CpuType { get; set; } = "S71200";
    public short Rack { get; set; } = 0;
    public short Slot { get; set; } = 1;
}
