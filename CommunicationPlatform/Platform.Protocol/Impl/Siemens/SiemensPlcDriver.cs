using Platform.Core.Logger;
using Platform.Protocol.Models;
using S7.Net;
using ProtocolType = Platform.Protocol.enums.ProtocolType;

namespace Platform.Protocol.Impl.Siemens;

/// <summary>
/// 西门子 S7 PLC 驱动，基于 S7NetPlus 实现。
/// 继承 <see cref="ProtocolDriverBase{TConfig}"/>，统一获得状态机与事件能力；
/// 本类负责 S7 连接管理、线程安全读写执行与断线重连。
/// </summary>
public class SiemensPlcDriver : ProtocolDriverBase<IPLCConfig>
{
    /// <summary>S7 主站实例，internal 供 <see cref="SiemensPlcDriverExtensions"/> 访问。</summary>
    internal S7.Net.Plc? _plc;
    private CancellationTokenSource? _reconnectCts;
    private Task? _reconnectTask;
    private bool _disposing;
    private readonly object _operateLock = new();

    public override ProtocolType CommType => ProtocolType.SiemensS7;

    protected override string ChannelName => $"{Config.IpAddress}:{Config.Port}";

    public SiemensPlcDriver(IPLCConfig config) : base(config)
    {
    }

    #region 连接 / 断开

    public override async Task ConnectAsync(CancellationToken token = default)
    {
        if (State == ConnectionState.Connected)
        {
            LoggerFactory.LogInfo($"S7 PLC {ChannelName}: already connected");
            return;
        }
        if (State == ConnectionState.Connecting)
            throw new InvalidOperationException("正在连接中，请勿重复调用 ConnectAsync");

        ChangeState(ConnectionState.Connecting);
        try
        {
            await OpenPlcAsync(token);
            ChangeState(ConnectionState.Connected);
            if (Config.AutoReconnect) StartReconnectLoop(token);
        }
        catch (Exception)
        {
            ChangeState(ConnectionState.Disconnected);
            throw;
        }
    }

    /// <summary>创建并打开 S7 连接（带超时与重试）。</summary>
    private async Task OpenPlcAsync(CancellationToken token)
    {
        var cpuType = ParseCpuType(Config.CpuType);
        Exception? last = null;
        for (int retry = 0; retry < Math.Max(1, Config.RetryCount); retry++)
        {
            try
            {
                _plc?.Close();
                if (_plc != null) ((IDisposable)_plc).Dispose();
                _plc = new S7.Net.Plc(cpuType, Config.IpAddress, Config.Rack, Config.Slot)
                {
                    // S7NetPlus 读超时（毫秒）
                };
                var openTask = _plc.OpenAsync();
                if (await Task.WhenAny(openTask, Task.Delay(Config.Timeout, token)) == openTask
                    && openTask.IsCompletedSuccessfully
                    && _plc.IsConnected)
                {
                    LoggerFactory.LogInfo($"S7 PLC Connected To {ChannelName} ({Config.CpuType} Rack={Config.Rack} Slot={Config.Slot})");
                    return;
                }
                last = new TimeoutException($"连接 S7 PLC {ChannelName} 超时");
            }
            catch (Exception ex) { last = ex; }

            if (retry < Config.RetryCount - 1)
                await Task.Delay(Config.Timeout, token);
        }
        throw last ?? new Exception($"连接 S7 PLC {ChannelName} 失败");
    }

    private static CpuType ParseCpuType(string cpuType)
    {
        if (!Enum.TryParse<CpuType>(cpuType, true, out var cpu))
            throw new ArgumentException($"不支持的 S7 CPU 型号：{cpuType}，可选值：{string.Join(", ", Enum.GetNames<CpuType>())}");
        return cpu;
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
            if (_plc != null)
            {
                _plc.Close();
                ((IDisposable)_plc).Dispose();
                _plc = null;
            }
        }
        catch (Exception ex) { LoggerFactory.LogError(ex, $"S7 PLC {ChannelName} disconnect failed"); }
        finally { ChangeState(ConnectionState.Disconnected); }
        await Task.CompletedTask;
    }

    #endregion

    #region 执行器钩子（复用基类 ExecuteAsync）

    /// <summary>就绪判定：状态已连接且 S7 连接在线。</summary>
    protected internal override bool IsReady
        => State == ConnectionState.Connected && _plc != null && _plc.IsConnected;

    /// <summary>按需重连：基类执行器发现未连接时触发。</summary>
    protected internal override async Task<bool> EnsureConnectedAsync(CancellationToken token = default)
    {
        if (IsReady) return true;
        if (!Config.AutoReconnect) return false;

        try
        {
            await OpenPlcAsync(token);
            ChangeState(ConnectionState.Connected);
            return true;
        }
        catch (Exception)
        {
            ChangeState(ConnectionState.Disconnected);
            return false;
        }
    }

    #endregion

    #region 断线重连

    private void StartReconnectLoop(CancellationToken token)
    {
        _reconnectCts = CancellationTokenSource.CreateLinkedTokenSource(token);
        _reconnectTask = Task.Run(async () =>
        {
            while (!_reconnectCts.Token.IsCancellationRequested)
            {
                if (_disposing) break;
                try
                {
                    if (State == ConnectionState.Connected && _plc != null && _plc.IsConnected)
                    {
                        await Task.Delay(Config.ReconnectInterval, _reconnectCts.Token);
                        continue;
                    }
                    if (State == ConnectionState.Connecting)
                    {
                        await Task.Delay(500, _reconnectCts.Token);
                        continue;
                    }
                    ChangeState(ConnectionState.Connecting);
                    await OpenPlcAsync(_reconnectCts.Token);
                    ChangeState(ConnectionState.Connected);
                }
                catch (OperationCanceledException) { break; }
                catch (Exception) { ChangeState(ConnectionState.Disconnected); }
                try { await Task.Delay(Config.ReconnectInterval, _reconnectCts.Token); }
                catch (OperationCanceledException) { break; }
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
            try { _reconnectTask.Wait(1000); } catch { }
            _reconnectTask = null;
        }
    }

    #endregion

    #region Dispose

    public override void Dispose()
    {
        if (_disposing) return;
        _disposing = true;
        StopReconnectLoop();
        try
        {
            _plc?.Close();
            if (_plc != null) ((IDisposable)_plc).Dispose();
            _plc = null;
        }
        catch { }
        GC.SuppressFinalize(this);
    }

    #endregion
}
