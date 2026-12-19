using System.IO.Ports;
using Platform.Core.Logger;
using Platform.Protocol.Models;
using Platform.Protocol.enums;

namespace Platform.Protocol.Impl.Serial;

/// <summary>
/// 串口驱动公共基类：统一管理 <see cref="SerialPort"/> 的生命周期、断线重连、状态流转，
/// 并通过 <see cref="ProtocolDriverBase{TConfig}.WrapStream"/> 零成本接入帧嗅探。
/// <para>子类（ModbusRtu / Rs232 / Rs485）只需实现：</para>
/// <list type="bullet">
/// <item><see cref="OnPortOpened"/>：串口打开后挂接协议层（创建 NModbus master / 启动接收循环）</item>
/// <item><see cref="OnPortReplacing"/>：重连时把协议层从旧串口切到新串口</item>
/// <item><see cref="OnDisposing"/>：释放协议层自身资源</item>
/// </list>
/// </summary>
public abstract class SerialDriverBase<TConfig> : ProtocolDriverBase<TConfig>
    where TConfig : IProtocolConfig, ISerialConfig
{
    /// <summary>当前串口实例。连接成功后非 null，断开后置 null。</summary>
    protected SerialPort? SerialPort { get; private set; }

    private Task? _reconnectTask;
    private CancellationTokenSource? _reconnectCts;
    private bool _disposing;
    private readonly object _operateLock = new();

    protected override string ChannelName => Config.PortName;

    /// <summary>就绪判定：状态已连接且串口已打开。</summary>
    protected internal override bool IsReady
        => State == ConnectionState.Connected && SerialPort != null && SerialPort.IsOpen;

    protected SerialDriverBase(TConfig config) : base(config)
    {
    }

    /// <summary>按配置创建一个串口实例（不打开）。</summary>
    protected SerialPort CreateSerialPort() => new()
    {
        PortName = Config.PortName,
        BaudRate = Config.BaudRate,
        DataBits = Config.DataBits,
        StopBits = Config.StopBits,
        Parity = Config.Parity,
        ReadTimeout = Config.Timeout,
        WriteTimeout = Config.Timeout
    };

    #region Connect / Disconnect

    public override async Task ConnectAsync(CancellationToken token = default)
    {
        if (State == ConnectionState.Connected)
        {
            LoggerFactory.LogInfo($"{CommType} {Config.PortName}: already connected");
            return;
        }
        if (State == ConnectionState.Connecting)
            throw new InvalidOperationException("正在连接中，请勿重复调用ConnectAsync");

        ChangeState(ConnectionState.Connecting);
        try
        {
            var port = CreateSerialPort();
            port.Open();
            SerialPort = port;
            OnPortOpened(port);
            ChangeState(ConnectionState.Connected);

            if (Config.AutoReconnect)
                StartReconnectLoop(token);
        }
        catch (Exception)
        {
            ChangeState(ConnectionState.Disconnected);
            throw;
        }
        await Task.CompletedTask;
    }

    public override async Task DisconnectAsync(CancellationToken token = default)
    {
        lock (_operateLock)
        {
            if (State == ConnectionState.Disconnected) return;
            ChangeState(ConnectionState.Disconnecting);
        }

        StopReconnectLoop();
        OnDisposing();

        try
        {
            if (SerialPort != null)
            {
                if (SerialPort.IsOpen)
                    SerialPort.Close();
                SerialPort.Dispose();
                SerialPort = null;
            }
        }
        catch (Exception ex)
        {
            LoggerFactory.LogError(ex, $"{CommType} {Config.PortName} disconnect failed");
        }
        finally
        {
            ChangeState(ConnectionState.Disconnected);
        }
        await Task.CompletedTask;
    }

    #endregion

    #region 子类钩子

    /// <summary>串口打开成功后调用：子类在此创建协议层（NModbus master / 启动接收循环等）。</summary>
    protected abstract void OnPortOpened(SerialPort port);

    /// <summary>重连成功、旧串口即将释放前调用：子类在此把协议层切换到新串口。</summary>
    protected abstract void OnPortReplacing(SerialPort oldPort, SerialPort newPort);

    /// <summary>断开/销毁前调用：子类在此释放协议层自身资源（如 master、接收循环 CTS）。</summary>
    protected virtual void OnDisposing()
    {
    }

    #endregion

    #region 断线重连后台循环

    private void StartReconnectLoop(CancellationToken token)
    {
        _reconnectCts = CancellationTokenSource.CreateLinkedTokenSource(token);
        _reconnectTask = Task.Run(async () =>
        {
            while (!_reconnectCts.Token.IsCancellationRequested)
            {
                if (_disposing)
                {
                    LoggerFactory.LogInfo($"{CommType} {Config.PortName}: 正在销毁，退出重连循环");
                    break;
                }
                try
                {
                    // 已连接：休眠后继续检测
                    if (State == ConnectionState.Connected && SerialPort != null && SerialPort.IsOpen)
                    {
                        await Task.Delay(Config.ReconnectInterval, _reconnectCts.Token);
                        continue;
                    }
                    // 正在连接：跳过本次
                    if (State == ConnectionState.Connecting)
                    {
                        await Task.Delay(500, _reconnectCts.Token);
                        continue;
                    }
                    // 断开：尝试重连
                    ChangeState(ConnectionState.Connecting);
                    var newPort = CreateSerialPort();
                    newPort.Open();

                    var old = SerialPort;
                    OnPortReplacing(old!, newPort);
                    old?.Dispose();

                    SerialPort = newPort;
                    ChangeState(ConnectionState.Connected);
                }
                catch (OperationCanceledException)
                {
                    break;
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
                // 忽略取消/等待异常
            }
            _reconnectTask = null;
        }
    }

    #endregion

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
            OnDisposing();
            if (SerialPort != null)
            {
                try
                {
                    if (SerialPort.IsOpen) SerialPort.Close();
                }
                catch
                {
                    // 忽略关闭异常
                }
                SerialPort.Dispose();
                SerialPort = null;
            }
        }
        _disposing = true;
    }

    #endregion
}
