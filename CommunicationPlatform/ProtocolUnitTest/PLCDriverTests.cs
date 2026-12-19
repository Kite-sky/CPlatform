using Platform.Protocol;
using Platform.Protocol.Impl.ModbusRtuAndTcp;
using Platform.Protocol.Impl.Siemens;
using Platform.Protocol.Impl.TCPAndUDP;
using S7.Net;
using System;
using System.Collections.Generic;
using System.Text;


namespace ProtocolUnitTest;

[TestClass]
public class PLCDriverTests
{
    [TestMethod]
    public async Task TestMethod1()
    {
        SiemensPlcConfig siemensPlcConfig = new SiemensPlcConfig()
        {
            IpAddress = "127.0.0.1",
            Port = 102,
            CpuType = "S71500",
        };
        var driver = ProtocolFactory.Create<SiemensPlcDriver>(siemensPlcConfig);
        driver.ConnectAsync().Wait();

        // 读：按变量名 / 按数据区原始字节
        var v = await driver.ReadAsync("DB1.DBD6");
        Assert.IsNotNull(v);
        var bytes = await driver.ReadBytesAsync(DataType.DataBlock, 1, 0, 10);
        Assert.IsNotNull(bytes);

        // 写：按变量名写入（写回刚读到的值，值类型与地址后缀天然匹配）
        var writeResult = await driver.WriteAsync("DB1.DBD6", 123);
        Assert.IsTrue(writeResult);
        var v1 = await driver.ReadAsync("DB1.DBD6");
        Assert.IsNotNull(v1);
        byte[] newBytes = { 0X00, 0XD4, 0X42, 0XF6, 0XE9, 0X79, 0XD4, 0X00, 0X00, 0X00 };
        // 写：向数据区写原始字节（写回刚读到的 10 字节）
        var writeBytesResult = await driver.WriteBytesAsync(DataType.DataBlock, 1, 0, newBytes);
        Assert.IsTrue(writeBytesResult);
        var bytes1 = await driver.ReadBytesAsync(DataType.DataBlock, 1, 0, 10);
        Assert.IsNotNull(bytes1);
    }
}
