using Platform.Protocol.enums;
using ProtocolType = Platform.Protocol.enums.ProtocolType;

namespace Platform.Protocol.Impl.Serial;

/// <summary>
/// RS485 串口透传驱动。RS485 为半双工，默认硬件自动控制方向；
/// 当 <see cref="Rs485Config.RtsDirectionControl"/> 为 true 时，由软件拉 RTS 切换发送方向。
/// </summary>
public class Rs485Driver : Rs232Driver
{
    public override ProtocolType CommType => ProtocolType.SerialPort485;

    /// <summary>强类型配置（基类 Config 为 Rs232Config）。</summary>
    public new Rs485Config Config => (Rs485Config)base.Config;

    public Rs485Driver(Rs485Config config) : base(config)
    {
    }

    protected override async Task WriteToPortAsync(Stream stream, byte[] data, CancellationToken token)
    {
        if (!Config.RtsDirectionControl || SerialPort == null)
        {
            await base.WriteToPortAsync(stream, data, token);
            return;
        }

        var port = SerialPort;
        port.RtsEnable = true;
        try
        {
            await stream.WriteAsync(data, 0, data.Length, token);
            await stream.FlushAsync(token);
            // 等待硬件把缓存数据真正发完，再释放方向
            while (port.BytesToWrite > 0 && !token.IsCancellationRequested)
                await Task.Delay(1, token);
        }
        finally
        {
            port.RtsEnable = false;
        }
    }
}
