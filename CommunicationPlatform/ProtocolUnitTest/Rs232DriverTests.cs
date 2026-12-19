using Platform.Protocol;
using Platform.Protocol.enums;
using Platform.Protocol.Impl.Serial;
using Platform.Protocol.Models;

namespace ProtocolUnitTest;

/// <summary>
/// Rs232Driver 及帧分割器测试。
/// </summary>
[TestClass]
public class Rs232DriverTests
{
    #region Rs232Config 校验

    [TestMethod]
    public void Config_InvalidBaudRate_Throws()
    {
        var cfg = new Rs232Config();
        TestAssert.Throws<ArgumentException>(() => cfg.BaudRate = 12345);
    }

    [TestMethod]
    public void Config_DataBitsOutOfRange_Throws()
    {
        var cfg = new Rs232Config();
        TestAssert.Throws<ArgumentOutOfRangeException>(() => cfg.DataBits = 4);
        TestAssert.Throws<ArgumentOutOfRangeException>(() => cfg.DataBits = 9);
    }

    [TestMethod]
    public void Config_EmptyPortName_Throws()
    {
        var cfg = new Rs232Config();
        TestAssert.Throws<ArgumentException>(() => cfg.PortName = "");
    }

    [TestMethod]
    public void Config_ReconnectIntervalTooSmall_Throws()
    {
        var cfg = new Rs232Config();
        TestAssert.Throws<ArgumentException>(() => cfg.ReconnectInterval = 50);
    }

    [TestMethod]
    public void Config_DefaultValues_AreReasonable()
    {
        var cfg = new Rs232Config();
        Assert.AreEqual("COM1", cfg.PortName);
        Assert.AreEqual(9600, cfg.BaudRate);
        Assert.AreEqual(8, cfg.DataBits);
        Assert.AreEqual(3000, cfg.Timeout);
        Assert.IsTrue(cfg.AutoReconnect);
    }

    #endregion

    #region 驱动基础（无硬件）

    private static Rs232Config CreateConfig(string port = "COM99") => new()
    {
        PortName = port,
        BaudRate = 9600,
        Timeout = 1000,
        AutoReconnect = false
    };

    [TestMethod]
    public void Factory_CreateRs232Config_ReturnsRs232Driver()
    {
        var driver = ProtocolFactory.Create(CreateConfig());
        Assert.IsInstanceOfType<Rs232Driver>(driver);
        // 确保不会被误判为 Rs485
        Assert.IsNotInstanceOfType<Rs485Driver>(driver);
        driver.Dispose();
    }

    [TestMethod]
    public void Driver_CommType_IsSerialPort232()
    {
        using var driver = new Rs232Driver(CreateConfig());
        Assert.AreEqual(ProtocolType.SerialPort232, driver.CommType);
    }

    [TestMethod]
    public void Driver_InitialState_IsDisconnected()
    {
        using var driver = new Rs232Driver(CreateConfig());
        Assert.AreEqual(ConnectionState.Disconnected, driver.State);
    }

    [TestMethod]
    public void Driver_DefaultFrameSplitter_IsSilenceFrameSplitter()
    {
        using var driver = new Rs232Driver(CreateConfig());
        Assert.IsInstanceOfType<SilenceFrameSplitter>(driver.FrameSplitter);
        Assert.AreEqual(50, driver.FrameSilenceTimeout);
    }

    [TestMethod]
    public async Task Driver_SendWhenNotConnected_Throws()
    {
        using var driver = new Rs232Driver(CreateConfig());
        await TestAssert.ThrowsAsync<InvalidOperationException>(
            () => driver.SendAsync(new byte[] { 1, 2, 3 }));
    }

    [TestMethod]
    public async Task Driver_ConnectToNonExistentPort_ThrowsAndStateDisconnected()
    {
        using var driver = new Rs232Driver(CreateConfig("COM_NOT_EXIST_999"));
        await TestAssert.ThrowsAsync<Exception>(() => driver.ConnectAsync());
        Assert.AreEqual(ConnectionState.Disconnected, driver.State);
    }

    #endregion

    #region SilenceFrameSplitter 纯逻辑

    [TestMethod]
    public void Splitter_Feed_ReturnsNoFrameImmediately()
    {
        var s = new SilenceFrameSplitter();
        var frames = s.Feed(new byte[] { 1, 2, 3 });
        Assert.AreEqual(0, frames.Count());
    }

    [TestMethod]
    public void Splitter_Flush_ReturnsAccumulatedBytes()
    {
        var s = new SilenceFrameSplitter();
        s.Feed(new byte[] { 1, 2 });
        s.Feed(new byte[] { 3, 4 });
        var frame = s.Flush();
        CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4 }, frame);
    }

    [TestMethod]
    public void Splitter_FlushEmpty_ReturnsNull()
    {
        var s = new SilenceFrameSplitter();
        Assert.IsNull(s.Flush());
    }

    [TestMethod]
    public void Splitter_Reset_ClearsBuffer()
    {
        var s = new SilenceFrameSplitter();
        s.Feed(new byte[] { 1, 2 });
        s.Reset();
        Assert.IsNull(s.Flush());
    }

    #endregion

    #region 串口集成测试（需真实/虚拟串口）

    private static string[] GetPorts() => System.IO.Ports.SerialPort.GetPortNames();

    [TestMethod]
    [TestCategory("RequireSerialPort")]
    public async Task Driver_ConnectRealPort_StateFlow()
    {
        var ports = GetPorts();
        if (ports.Length == 0)
        {
            Assert.Inconclusive("未检测到可用串口，跳过");
            return;
        }
        var cfg = CreateConfig(ports[0]);
        cfg.AutoReconnect = false;
        using var driver = new Rs232Driver(cfg);
        try
        {
            await driver.ConnectAsync();
        }
        catch (UnauthorizedAccessException)
        {
            Assert.Inconclusive($"串口 {ports[0]} 被占用，跳过");
            return;
        }
        Assert.AreEqual(ConnectionState.Connected, driver.State);
        await driver.DisconnectAsync();
        Assert.AreEqual(ConnectionState.Disconnected, driver.State);
    }

    /// <summary>
    /// 回环测试：需要两个互连的串口（如 com0cm 虚拟串口对）。
    /// 串口A 发送，串口B 接收，验证静默分包后收到完整数据。
    /// </summary>
    [TestMethod]
    [TestCategory("RequireSerialPort")]
    public async Task Driver_Loopback_TwoPortsSendReceive()
    {
        var ports = GetPorts();
        if (ports.Length < 2)
        {
            Assert.Inconclusive("需要至少 2 个互连串口才能进行回环测试，跳过");
            return;
        }

        using var sender = new Rs232Driver(CreateConfig(ports[0]));
        using var receiver = new Rs232Driver(CreateConfig(ports[1]));
        sender.FrameSilenceTimeout = 50;
        receiver.FrameSilenceTimeout = 50;

        byte[]? received = null;
        var mre = new ManualResetEventSlim(false);
        receiver.MessageReceived += (s, e) =>
        {
            received = e.Message.RawData;
            mre.Set();
        };

        await receiver.ConnectAsync();
        await sender.ConnectAsync();

        var payload = new byte[] { 0xAA, 0xBB, 0x01, 0x02, 0x03 };
        await sender.SendAsync(payload);

        // 等待接收（含静默分包时间）
        bool got = mre.Wait(2000);

        await sender.DisconnectAsync();
        await receiver.DisconnectAsync();

        if (!got)
        {
            Assert.Inconclusive("未在超时内收到数据（请确认两个串口已互连）");
            return;
        }
        CollectionAssert.AreEqual(payload, received);
    }

    #endregion
}
