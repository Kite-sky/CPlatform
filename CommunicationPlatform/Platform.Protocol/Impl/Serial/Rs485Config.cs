namespace Platform.Protocol.Impl.Serial;

/// <summary>
/// RS485 串口通信配置。在 RS232 基础上增加半双工方向控制选项。
/// </summary>
public class Rs485Config : Rs232Config
{
    /// <summary>
    /// 是否启用 RTS 方向控制。默认 false——绝大多数 USB 转 485 芯片（CH340/FT232/CP2102）
    /// 自动控制收发方向，软件无需干预。仅当硬件需要显式拉 RTS 切换发送时设为 true。
    /// </summary>
    public bool RtsDirectionControl { get; set; } = false;
}
