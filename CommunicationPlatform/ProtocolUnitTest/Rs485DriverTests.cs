using Platform.Protocol;
using Platform.Protocol.enums;
using Platform.Protocol.Impl.Serial;
using Platform.Protocol.Models;

namespace ProtocolUnitTest;

/// <summary>
/// Rs485Driver 测试。RS485 复用 RS232 的绝大部分逻辑，这里重点验证差异点：
/// 工厂路由、CommType、继承关系、RTS 方向控制开关。
/// </summary>
[TestClass]
public class Rs485DriverTests
{
    private static Rs485Config CreateConfig(string port = "COM9") => new()
    {
        PortName = port,
        BaudRate = 9600,
        Timeout = 1000,
        AutoReconnect = false
    };

    #region 配置

    [TestMethod]
    public void Config_InheritsRs232Settings()
    {
        var cfg = new Rs485Config();
        Assert.AreEqual("COM1", cfg.PortName);
        Assert.AreEqual(9600, cfg.BaudRate);
        Assert.AreEqual(8, cfg.DataBits);
    }

    [TestMethod]
    public void Config_DefaultRtsDirectionControl_IsFalse()
    {
        var cfg = new Rs485Config();
        Assert.IsFalse(cfg.RtsDirectionControl);
    }

    [TestMethod]
    public void Config_RtsDirectionControl_CanBeSet()
    {
        var cfg = new Rs485Config { RtsDirectionControl = true };
        Assert.IsTrue(cfg.RtsDirectionControl);
    }

    [TestMethod]
    public void Config_InvalidBaudRate_Throws()
    {
        var cfg = new Rs485Config();
        TestAssert.Throws<ArgumentException>(() => cfg.BaudRate = 77777);
    }

    #endregion

    #region 工厂与类型

    [TestMethod]
    public void Factory_CreateRs485Config_ReturnsRs485Driver()
    {
        var driver = ProtocolFactory.Create(CreateConfig());
        Assert.IsInstanceOfType<Rs485Driver>(driver);
        driver.Dispose();
    }

    [TestMethod]
    public void Factory_Rs485IsNotRs232()
    {
        // Rs485Config 继承自 Rs232Config，工厂必须优先匹配 Rs485
        var driver = ProtocolFactory.Create(CreateConfig());
        Assert.IsInstanceOfType<Rs485Driver>(driver);
        driver.Dispose();
    }

    [TestMethod]
    public void Driver_CommType_IsSerialPort485()
    {
        using var driver = new Rs485Driver(CreateConfig());
        Assert.AreEqual(ProtocolType.SerialPort485, driver.CommType);
    }

    [TestMethod]
    public void Driver_DifferentFromRs232_CommType()
    {
        using var rs485 = new Rs485Driver(CreateConfig());
        using var rs232 = new Rs232Driver(new Rs232Config { PortName = "COM98", AutoReconnect = false });
        Assert.AreNotEqual(rs232.CommType, rs485.CommType);
    }

    [TestMethod]
    public void Driver_HasSendApi()
    {
        // RS485 复用 RS232 的发送 API
        using var driver = new Rs485Driver(CreateConfig());
        Assert.IsNotNull(driver.GetType().GetMethod("SendAsync"));
    }

    #endregion

    #region 串口集成测试（需真实串口）

    [TestMethod]
    [TestCategory("RequireSerialPort")]
    public async Task Driver_ConnectRealPort_StateFlow()
    {
        var ports = System.IO.Ports.SerialPort.GetPortNames();
        if (ports.Length == 0)
        {
            Assert.Inconclusive("未检测到可用串口，跳过");
            return;
        }
        var cfg = CreateConfig(ports[0]);
        cfg.AutoReconnect = false;
        using var driver = new Rs485Driver(cfg);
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

    #endregion
}
