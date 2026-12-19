using NModbus;
using NModbus.IO;
using Platform.Core.Logger;
using Platform.Protocol.enums;
using Platform.Protocol.models;
using Platform.Protocol.Models;
using System.Net.Sockets;
using ProtocolType = Platform.Protocol.enums.ProtocolType;

namespace Platform.Protocol.Impl.ModbusRtuAndTcp
{
    public class ModbusTcpDriver : ModbusDriverBase<ModbusTcpConfig>
    {
        public override ProtocolType CommType => ProtocolType.ModbusTcp;

        protected override string ChannelName => $"{Config.IpAddress}:{Config.Port}";

        private CancellationTokenSource? _cts;
        private TcpClient? _tcpClient;

        public ModbusTcpDriver(ModbusTcpConfig config) : base(config)
        {
            State = ConnectionState.Disconnecting; // 初始状态为断开
        }

        #region 链接，销毁

        /// <summary>
        /// ModbusTcp 链接
        /// </summary>
        public override async Task ConnectAsync(CancellationToken token = default)
        {
            try
            {
                if (State == ConnectionState.Connected)
                {
                    LoggerFactory.LogInfo(
                        $"ModbusTCP {Config.IpAddress}:{Config.Port} already connected");
                    return;
                }
                // 防止重复连接
                if (State == ConnectionState.Connecting)
                    throw new InvalidOperationException("正在连接中，请勿重复调用ConnectAsync");
                ChangeState(ConnectionState.Connecting);
                //1.创建 TCP 客户端
                _cts = CancellationTokenSource.CreateLinkedTokenSource(token);
                _tcpClient = new TcpClient();
                _tcpClient.SendTimeout = Config.Timeout;
                _tcpClient.ReceiveTimeout = Config.Timeout;
                // 重新连接
                for (int retry = 0; retry < Config.RetryCount; retry++)
                {
                    var connectTask = _tcpClient.ConnectAsync(Config.IpAddress, Config.Port);
                    if (await Task.WhenAny(connectTask, Task.Delay(Config.Timeout, _cts.Token)) == connectTask)
                    {
                        if (connectTask.IsCompletedSuccessfully)
                        {
                            //2.创建Modbus主站实例（经 TcpClientAdapter 接入 IStreamResource，可挂帧嗅探）
                            var factory = new ModbusFactory();
                            IStreamResource tcpResource = new TcpClientAdapter(_tcpClient);
                            _modbusMaster = factory.CreateIpMaster(WrapResource(tcpResource));
                            //3.链接成功，更新状态
                            ChangeState(ConnectionState.Connected);
                            LoggerFactory.LogInfo(
                                $"ModbusTCP Connected To {Config.IpAddress}:{Config.Port}");
                            break;
                        }
                    }
                    else
                    {
                        LoggerFactory.LogWarn($"{Config.IpAddress}:{Config.Port}，连接超时{retry + 1}次：");
                    }
                    // 最后一次失败不等待
                    if (retry < Config.RetryCount - 1)
                    {
                        await Task.Delay(Config.Timeout, _cts.Token);
                    }
                }
            }
            catch (Exception ex)
            {
                _tcpClient?.Close();
                _tcpClient?.Dispose();
                _modbusMaster?.Dispose();
                ChangeState(ConnectionState.Disconnected);
                LoggerFactory.LogError(
                    ex,
                    $"Failed to connect ModbusTCP {Config.IpAddress}:{Config.Port}");
                RaiseError(ex.Message, ex, CommErrorType.ConnectFailed);
            }
        }

        public override async Task DisconnectAsync(CancellationToken token = default)
        {
            try
            {
                if (State == ConnectionState.Disconnected)
                    return;
                ChangeState(ConnectionState.Disconnecting);
                _tcpClient?.Close();
                _tcpClient?.Dispose();
                _modbusMaster?.Dispose();
                _cts?.Cancel();
                ChangeState(ConnectionState.Disconnected);
                LoggerFactory.LogInfo($"ModbusTCP {Config.IpAddress}:{Config.Port} disconnected");
            }
            catch (Exception ex)
            {
                LoggerFactory.LogError($"{ex.Message}");
            }
            await Task.CompletedTask;
        }

        public override void Dispose()
        {
            try
            {
                _tcpClient?.Close();
                _tcpClient?.Dispose();
                _modbusMaster?.Dispose();
                _cts?.Cancel();
            }
            catch (Exception ex)
            {
                LoggerFactory.LogError($"{ex.Message}");
            }
            finally
            {
                GC.SuppressFinalize(this);
            }
        }

        #endregion 链接，销毁

        /// <summary>
        /// 基类执行器发现未连接时的重连入口。
        /// </summary>
        protected internal override Task<bool> EnsureConnectedAsync(CancellationToken token = default)
            => TryReconnectAsync();

        /// <summary>
        /// 尝试重新连接
        /// </summary>
        /// <returns>是否重连成功</returns>
        private async Task<bool> TryReconnectAsync()
        {
            if (!Config.AutoReconnect)
            {
                LoggerFactory.LogDebug("AutoReconnect is disabled, skip reconnect");
                return false;
            }
            LoggerFactory.LogInfo($"Starting reconnect to {Config.IpAddress}:{Config.Port}...");
            try
            {
                for (int retry = 0; retry < Config.RetryCount; retry++)
                {
                    try
                    {
                        ChangeState(ConnectionState.Connecting);

                        _tcpClient = new TcpClient();
                        _tcpClient.SendTimeout = Config.Timeout;
                        _tcpClient.ReceiveTimeout = Config.Timeout;

                        var connectTask = _tcpClient.ConnectAsync(Config.IpAddress, Config.Port);
                        if (await Task.WhenAny(connectTask, Task.Delay(Config.Timeout, _cts!.Token)) == connectTask)
                        {
                            if (connectTask.IsCompletedSuccessfully)
                            {
                                var factory = new ModbusFactory();
                                IStreamResource tcpResource = new TcpClientAdapter(_tcpClient);
                                _modbusMaster = factory.CreateIpMaster(WrapResource(tcpResource));
                                _modbusMaster.ReadHoldingRegisters(1, 0, 4);

                                ChangeState(ConnectionState.Connected);
                                LoggerFactory.LogInfo($"Reconnect successful to {Config.IpAddress}:{Config.Port}");
                                return true;
                            }
                        }

                        LoggerFactory.LogWarn($"Reconnect attempt {retry + 1} failed, timeout");
                    }
                    catch (Exception ex)
                    {
                        LoggerFactory.LogWarn($"Reconnect attempt {retry + 1} failed: {ex.Message}");
                        _tcpClient?.Close();
                        _tcpClient?.Dispose();
                        _tcpClient = null;
                        _modbusMaster = null;
                    }

                    if (retry < Config.RetryCount - 1)
                    {
                        await Task.Delay(Config.ReconnectInterval, _cts!.Token);
                    }
                }

                LoggerFactory.LogError($"Reconnect failed after {Config.RetryCount} attempts");
                ChangeState(ConnectionState.Disconnected);
                return false;
            }
            catch (Exception ex)
            {
                LoggerFactory.LogError(ex, "Exception during reconnect");
                ChangeState(ConnectionState.Disconnected);
                return false;
            }
        }
    }
}
