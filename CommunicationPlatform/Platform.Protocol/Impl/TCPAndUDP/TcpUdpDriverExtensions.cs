namespace Platform.Protocol.Impl.TCPAndUDP;

/// <summary>
/// TCP / UDP 透传读写扩展方法。
/// 发送复用基类执行器（连接校验 → 自动重连 → 加锁 → 日志/错误上报）；
/// 接收为被动模式，由驱动内部接收循环经 MessageReceived 上报，无需主动读取 API。
/// </summary>
public static class TcpUdpDriverExtensions
{
    /// <summary>TCP 透传发送原始字节。未连接时抛 <see cref="InvalidOperationException"/>。</summary>
    public static async Task SendAsync(
        this TcpDriver driver,
        byte[] data,
        CancellationToken token = default)
    {
        if (data == null || data.Length == 0)
            throw new ArgumentException("发送数据不能为空", nameof(data));
        if (!driver.IsReady)
            throw new InvalidOperationException($"TCP {driver.Config.IpAddress}:{driver.Config.Port} 未连接");

        await driver.ExecuteAsync("Send", async () =>
        {
            await driver.SendRawAsync(data, token);
            driver.NotifySent(data);
            return true;
        }, token);
    }

    /// <summary>发送一个 UDP 数据报。未连接时抛 <see cref="InvalidOperationException"/>。</summary>
    public static async Task SendAsync(
        this UdpDriver driver,
        byte[] data,
        CancellationToken token = default)
    {
        if (data == null || data.Length == 0)
            throw new ArgumentException("发送数据不能为空", nameof(data));
        if (!driver.IsReady)
            throw new InvalidOperationException($"UDP {driver.Config.IpAddress}:{driver.Config.Port} 未连接");

        await driver.ExecuteAsync("Send", async () =>
        {
            await driver.SendRawAsync(data, token);
            driver.NotifySent(data);
            return true;
        }, token);
    }
}
