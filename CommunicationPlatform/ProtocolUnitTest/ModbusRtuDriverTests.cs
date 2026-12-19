using Platform.Protocol;
using Platform.Protocol.enums;
using Platform.Protocol.Impl.ModbusRtu;
using Platform.Protocol.Models;

namespace ProtocolUnitTest;

/// <summary>
/// ModbusRtu 驱动与配置测试。
/// 纯逻辑部分不依赖硬件；标注 [TestCategory("RequireSerialPort")] 的用例需真实串口，
/// 无串口时自动 Inconclusive 跳过，不会导致测试失败。
/// </summary>
[TestClass]
public class ModbusRtuDriverTests
{
    #region 配置校验

    [TestMethod]
    public void Config_ValidValues_DoesNotThrow()
    {
        var cfg = new ModbusRtuConfig
        {
            PortName = "COM3",
            BaudRate = 9600,
            DataBits = 8,
            StopBits = System.IO.Ports.StopBits.One,
            Parity = System.IO.Ports.Parity.None,
            SlaveId = 1,
            Timeout = 3000,
            RetryCount = 3,
            AutoReconnect = true,
            ReconnectInterval = 5000
        };
        Assert.AreEqual("COM3", cfg.PortName);
        Assert.AreEqual(1, cfg.SlaveId);
    }

    [TestMethod]
    public void Config_InvalidBaudRate_Throws()
    {
        var cfg = new ModbusRtuConfig();
        TestAssert.Throws<ArgumentException>(() => cfg.BaudRate = 12345);
    }

    [TestMethod]
    public void Config_SlaveIdOutOfRange_Throws()
    {
        var cfg = new ModbusRtuConfig();
        TestAssert.Throws<ArgumentOutOfRangeException>(() => cfg.SlaveId = 0);
        TestAssert.Throws<ArgumentOutOfRangeException>(() => cfg.SlaveId = 248);
    }

    [TestMethod]
    public void Config_ReconnectIntervalTooSmall_Throws()
    {
        var cfg = new ModbusRtuConfig();
        TestAssert.Throws<ArgumentException>(() => cfg.ReconnectInterval = 50);
    }

    [TestMethod]
    public void Config_NegativeTimeout_Throws()
    {
        var cfg = new ModbusRtuConfig();
        TestAssert.Throws<ArgumentOutOfRangeException>(() => cfg.Timeout = -1);
    }

    #endregion

    #region 驱动基础（无硬件）

    private static ModbusRtuConfig CreateConfig() => new()
    {
        PortName = "COM99", // 不存在的串口，仅用于不连接的测试
        BaudRate = 9600,
        SlaveId = 1,
        Timeout = 1000,
        AutoReconnect = false
    };

    [TestMethod]
    public void Factory_CreateModbusRtuConfig_ReturnsModbusRtuDriver()
    {
        var driver = ProtocolFactory.Create(CreateConfig());
        Assert.IsInstanceOfType<ModbusRtuDriver>(driver);
        driver.Dispose();
    }

    [TestMethod]
    public void Driver_CommType_IsModbusRtu()
    {
        using var driver = new ModbusRtuDriver(CreateConfig());
        Assert.AreEqual(ProtocolType.ModbusRtu, driver.CommType);
    }

    [TestMethod]
    public void Driver_InitialState_IsDisconnected()
    {
        using var driver = new ModbusRtuDriver(CreateConfig());
        Assert.AreEqual(ConnectionState.Disconnected, driver.State);
    }

    [TestMethod]
    public async Task Driver_ConnectToNonExistentPort_ThrowsAndStateDisconnected()
    {
        using var driver = new ModbusRtuDriver(CreateConfig());
        await TestAssert.ThrowsAsync<Exception>(() => driver.ConnectAsync());
        Assert.AreEqual(ConnectionState.Disconnected, driver.State);
    }

    #endregion

    #region 串口集成测试（需真实串口）

    /// <summary>获取一个可用串口名，无则返回 null。</summary>
    private static string? GetAvailablePort()
    {
        var ports = System.IO.Ports.SerialPort.GetPortNames();
        return ports.Length > 0 ? ports[0] : null;
    }

    [TestMethod]
    [TestCategory("RequireSerialPort")]
    public async Task Driver_ConnectRealPort_StateBecomesConnected()
    {
        var port = GetAvailablePort();
        if (port == null)
        {
            Assert.Inconclusive("未检测到可用串口，跳过本集成测试");
            return;
        }

        var cfg = CreateConfig();
        cfg.PortName = port;
        cfg.AutoReconnect = false;
        using var driver = new ModbusRtuDriver(cfg);

        // 某些虚拟串口对打开即成功；真实串口若被占用会抛异常
        try
        {
            await driver.ConnectAsync();
            Assert.AreEqual(ConnectionState.Connected, driver.State);
        }
        catch (UnauthorizedAccessException)
        {
            Assert.Inconclusive($"串口 {port} 被占用，跳过");
            return;
        }

        await driver.DisconnectAsync();
        Assert.AreEqual(ConnectionState.Disconnected, driver.State);
    }

    #endregion
}
