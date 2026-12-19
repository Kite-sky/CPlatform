using NModbus;
using NModbus.IO;
using NModbus.Serial;
using Platform.Core.Logger;
using Platform.Protocol.enums;
using Platform.Protocol.Impl.ModbusRtuAndTcp;
using Platform.Protocol.models;
using Platform.Protocol.Models;
using System.IO.Ports;
using ProtocolType = Platform.Protocol.enums.ProtocolType;

namespace Platform.Protocol.Impl.ModbusRtu;

public class ModbusRtuDriver : ModbusDriverBase<ModbusRtuConfig>
{
    #region 字段

    // 串口实例
    private SerialPort? _serialPort;

    // 重连后台循环
    private Task? _reconnectTask;
    private CancellationTokenSource? _reconnectCts;

    private bool _disposing;
    private readonly object _operateLock = new();

    #endregion

    public override ProtocolType CommType => ProtocolType.ModbusRtu;

    protected override string ChannelName => Config.PortName;

    public ModbusRtuDriver(ModbusRtuConfig config) : base(config)
    {
    }

    public override async Task ConnectAsync(CancellationToken token = default)
    {
        if (State == ConnectionState.Connected)
        {
            LoggerFactory.LogInfo(
                $"ModbusRtu {Config.PortName}: already connected");
            return;
        }
        // 防止重复连接
        if (State == ConnectionState.Connecting)
            throw new InvalidOperationException("正在连接中，请勿重复调用ConnectAsync");
        ChangeState(ConnectionState.Connecting);
        try
        {
            // 初始化串口
            _serialPort = CreateSerialPort();
            _serialPort.Open();
            // NModbus 创建RTU Master（经 SerialPortAdapter 接入流，可挂帧嗅探）
            var factory = new ModbusFactory();
            IStreamResource resource = new SerialPortAdapter(_serialPort);
            _modbusMaster = factory.CreateRtuMaster(WrapResource(resource));
            _modbusMaster.Transport.ReadTimeout = Config.Timeout;
            _modbusMaster.Transport.WriteTimeout = Config.Timeout;

            ChangeState(ConnectionState.Connected);
            // 开启断线重连任务（配置开启AutoReconnect才启动）
            if (Config.AutoReconnect)
            {
                StartReconnectLoop(token);
            }
        }
        catch (Exception)
        {
            ChangeState(ConnectionState.Disconnected);
            throw;
        }
        await Task.CompletedTask;
    }

    /// <summary>按配置创建一个串口实例（不打开）</summary>
    private SerialPort CreateSerialPort()
    {
        return new SerialPort
        {
            PortName = Config.PortName,
            BaudRate = Config.BaudRate,
            DataBits = Config.DataBits,
            StopBits = Config.StopBits,
            Parity = Config.Parity,
            ReadTimeout = Config.Timeout,
            WriteTimeout = Config.Timeout
        };
    }

    #region 断线重连后台循环

    /// <summary>
    /// 启动后台重连循环
    /// </summary>
    private void StartReconnectLoop(CancellationToken token)
    {
        _reconnectCts = CancellationTokenSource.CreateLinkedTokenSource(token);
        _reconnectTask = Task.Run(async () =>
        {
            while (!_reconnectCts.Token.IsCancellationRequested)
            {
                // 一旦进入销毁流程，直接退出重连循环，不再尝试重连
                if (_disposing)
                {
                    LoggerFactory.LogInfo($"ModbusRtu {Config.PortName}: 正在销毁，退出重连循环");
                    break;
                }
                try
                {
                    // 当前已连接，休眠后继续检测
                    if (State == ConnectionState.Connected && _serialPort != null && _serialPort.IsOpen)
                    {
                        await Task.Delay(Config.ReconnectInterval, _reconnectCts.Token);
                        continue;
                    }
                    // 已经正在连接，跳过本次
                    if (State == ConnectionState.Connecting)
                    {
                        await Task.Delay(500, _reconnectCts.Token);
                        continue;
                    }
                    // 断开状态，尝试重连
                    ChangeState(ConnectionState.Connecting);
                    // 尝试打开串口
                    var newPort = CreateSerialPort();
                    newPort.Open();
                    // NModbus 创建RTU Master（绑定新串口，可挂帧嗅探）
                    var factory = new ModbusFactory();
                    IStreamResource newResource = new SerialPortAdapter(newPort);
                    var newMaster = factory.CreateRtuMaster(WrapResource(newResource));
                    newMaster.Transport.ReadTimeout = Config.Timeout;
                    newMaster.Transport.WriteTimeout = Config.Timeout;
                    // 释放旧资源
                    _modbusMaster?.Dispose();
                    _serialPort?.Dispose();

                    _serialPort = newPort;
                    _modbusMaster = newMaster;
                    ChangeState(ConnectionState.Connected);
                }
                catch (OperationCanceledException)
                {
                    break; // 任务被取消，退出循环
                }
                catch (Exception)
                {
                    ChangeState(ConnectionState.Disconnected);
                }
                try
                {
                    await Task.Delay(Config.ReconnectInterval, _reconnectCts.Token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }, _reconnectCts.Token);
    }

    private void StopReconnectLoop()
    {
        if (_reconnectCts != null)
        {
            _reconnectCts.Cancel();
            _reconnectCts.Dispose();
            _reconnectCts = null;
        }
        if (_reconnectTask != null)
        {
            try
            {
                _reconnectTask.Wait(1000);
            }
            catch
            {
                // 忽略取消异常
            }
            _reconnectTask = null;
        }
    }

    #endregion

    /// <summary>
    /// 基类执行器发现未连接时的重连入口：等待后台重连循环将连接恢复。
    /// </summary>
    protected internal override async Task<bool> EnsureConnectedAsync(CancellationToken token = default)
    {
        if (State == ConnectionState.Connected && _modbusMaster != null)
            return true;

        for (int i = 0; i < Config.RetryCount; i++)
        {
            if (State == ConnectionState.Connected && _modbusMaster != null)
                return true;
            try
            {
                await Task.Delay(Config.ReconnectInterval, token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
        return State == ConnectionState.Connected && _modbusMaster != null;
    }

    public override async Task DisconnectAsync(CancellationToken token = default)
    {
        lock (_operateLock)
        {
            if (State == ConnectionState.Disconnected) return;
            ChangeState(ConnectionState.Disconnecting);
        }

        StopReconnectLoop();

        try
        {
            if (_modbusMaster != null)
            {
                _modbusMaster.Dispose();
                _modbusMaster = null;
            }
            if (_serialPort != null)
            {
                if (_serialPort.IsOpen)
                    _serialPort.Close();
                _serialPort.Dispose();
                _serialPort = null;
            }
        }
        catch (Exception ex)
        {
            LoggerFactory.LogError(ex, "ModbusRtu disconnect failed");
        }
        finally
        {
            ChangeState(ConnectionState.Disconnected);
        }
        await Task.CompletedTask;
    }

    #region Dispose

    public override void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (_disposing) return;
        if (disposing)
        {
            StopReconnectLoop();
            if (_modbusMaster != null)
            {
                _modbusMaster.Dispose();
                _modbusMaster = null;
            }
            if (_serialPort != null)
            {
                if (_serialPort.IsOpen)
                    _serialPort.Close();
                _serialPort.Dispose();
                _serialPort = null;
            }
        }
        _disposing = true;
    }

    #endregion
}
