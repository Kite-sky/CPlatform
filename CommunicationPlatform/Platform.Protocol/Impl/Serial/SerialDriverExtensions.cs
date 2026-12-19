using Platform.Protocol.enums;

namespace Platform.Protocol.Impl.Serial;

/// <summary>
/// 串口透传读写扩展方法（覆盖 RS232 / RS485，因 <see cref="Rs485Driver"/> 继承 <see cref="Rs232Driver"/>）。
/// 发送复用基类执行器（连接校验 → 自动重连 → 加锁 → 日志/错误上报）；
/// 接收为被动模式，由驱动内部接收循环经 <see cref="ProtocolDriverBase{TConfig}.MessageReceived"/> 上报，无需主动读取 API。
/// </summary>
public static class SerialDriverExtensions
{
    /// <summary>透传发送原始字节。未连接时抛 <see cref="InvalidOperationException"/>。</summary>
    public static async Task SendAsync(
        this Rs232Driver driver,
        byte[] data,
        CancellationToken token = default)
    {
        if (data == null || data.Length == 0)
            throw new ArgumentException("发送数据不能为空", nameof(data));
        if (!driver.IsReady)
            throw new InvalidOperationException($"{driver.CommType} {driver.Config.PortName} 未连接");

        await driver.ExecuteAsync("Send", async () =>
        {
            await driver.SendRawAsync(data, token);
            driver.NotifySent(data);
            return true;
        }, token);
    }
}
