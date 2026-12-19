using Platform.Protocol;
using Platform.Protocol.Impl.ModbusRtuAndTcp;
using Platform.Protocol.models;

namespace ProtocolUnitTest
{
    [TestClass]
    public sealed class Test1
    {
        [TestMethod]
        public async Task TestMethod1()
        {
            var tcpConfig = new ModbusTcpConfig
            {
                IpAddress = "127.0.0.1" ,
                Port = 502 ,
                SlaveId = 1 ,
                Timeout = 3000 ,
                AutoReconnect = true ,
                ReconnectInterval = 2000 ,
                RetryCount = 2
            };
            // 工厂创建，无需 new ModbusTcpDriver
            var modbusTcpClient = ProtocolFactory.Create<ModbusTcpDriver>(tcpConfig);
            modbusTcpClient.ConnectAsync().Wait();
            modbusTcpClient.ErrorOccurred += (sender , e) =>
            {
                if (e is CommunicationErrorEventArgs errorEventArgs)
                {
                    Assert.Fail($"类型：{errorEventArgs.ErrorType}，通信错误: {errorEventArgs.ErrorMessage}, 异常: {errorEventArgs.Exception}");
                }
            };
            var v = await modbusTcpClient.ReadHoldingRegistersAsync(1 , 0 , 10);
            Assert.IsNotNull(v);
            // 写入寄存器测试，假设地址2
            var writeResult = await modbusTcpClient.WriteSingleRegisterAsync(1 , 1 , 10);
            Assert.IsTrue(writeResult);
            var writeResult2 = await modbusTcpClient.WriteMultipleRegistersAsync(1 , 2 , new ushort[] { 10 , 20 , 30 });
            Assert.IsTrue(writeResult2);
            var writeCoilResult = await modbusTcpClient.WriteSingleCoilAsync(2 , 0 , true);
            Assert.IsTrue(writeCoilResult);
            var writeCoilResult2 = await modbusTcpClient.WriteMultipleCoilsAsync(2 , 1 , new bool[] { true , false });
            Assert.IsTrue(writeCoilResult2);
        }
    }

}