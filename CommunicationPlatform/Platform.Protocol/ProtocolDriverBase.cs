using Platform.Core.Logger;
using Platform.Protocol.enums;
using Platform.Protocol.models;
using Platform.Protocol.Models;
using Platform.Protocol.Transport;

namespace Platform.Protocol;

/// <summary>
/// 所有通信协议驱动的公共基类。
/// <para>统一管理：连接状态、四大事件、状态流转，以及与协议无关的
/// 「传输数据帧记录」能力——注入 <see cref="TransportLogger"/> 即可记录收发原始字节。</para>
/// <para>新增通信方式（TCP/UDP/MQTT/串口…）只需继承本类，建连时用
/// <see cref="WrapStream"/> 包装底层流，即可零成本获得帧记录。</para>
/// </summary>
public abstract class ProtocolDriverBase<TConfig> : IProtocol<TConfig> where TConfig : IProtocolConfig
{
    public TConfig Config { get; }

    public abstract ProtocolType CommType { get; }

    public ConnectionState State { get; protected set; } = ConnectionState.Disconnected;

    IProtocolConfig IProtocol.Config => Config;

    #region 传输数据帧记录（协议无关）

    /// <summary>传输数据帧记录器。为 null 时不记录（零开销）。</summary>
    public ITransportLogger? TransportLogger { get; set; }

    /// <summary>通道标识，用于日志区分不同连接（如 "127.0.0.1:502" / "COM3"）。</summary>
    protected abstract string ChannelName { get; }

    /// <summary>
    /// 包装底层 Stream：注入记录器后自动嗅探收发字节。
    /// 适用于基于 Stream 的传输（TCP、串口、Modbus 等）。
    /// </summary>
    protected Stream WrapStream(Stream inner)
        => TransportLogger is null ? inner : new SniffingStream(inner, ChannelName, TransportLogger);

    /// <summary>便捷钩子：非 Stream 传输（如 UDP）在发送处主动调用。</summary>
    protected void LogTx(byte[] data)
        => TransportLogger?.Log(new FrameLog(FrameDirection.Tx, ChannelName, data, DateTime.UtcNow));

    /// <summary>便捷钩子：非 Stream 传输（如 UDP）在接收处主动调用。</summary>
    protected void LogRx(byte[] data)
        => TransportLogger?.Log(new FrameLog(FrameDirection.Rx, ChannelName, data, DateTime.UtcNow));

    #endregion

    #region 事件与状态

    public event EventHandler<MessageReceivedEventArgs>? MessageReceived;
    public event EventHandler<MessageReceivedEventArgs>? MessageSent;
    public event EventHandler<StateChangedEventArgs>? StateChanged;
    public event EventHandler<CommunicationErrorEventArgs>? ErrorOccurred;

    protected void ChangeState(ConnectionState newState)
    {
        if (State == newState) return;
        var old = State;
        State = newState;
        StateChanged?.Invoke(this, new StateChangedEventArgs(old, newState));
    }

    /// <summary>上报通信错误。exception 不可为空，未提供时用 message 构造一个。</summary>
    protected void RaiseError(string message, Exception? ex = null, CommErrorType type = CommErrorType.Unknown)
        => ErrorOccurred?.Invoke(this, new CommunicationErrorEventArgs(type, ex ?? new Exception(message), message));

    /// <summary>触发 <see cref="MessageReceived"/>（子类收到数据时调用）。</summary>
    protected void RaiseMessageReceived(IMessage message)
        => MessageReceived?.Invoke(this, new MessageReceivedEventArgs(message));

    /// <summary>触发 <see cref="MessageSent"/>（子类发出数据时调用）。</summary>
    protected void RaiseMessageSent(IMessage message)
        => MessageSent?.Invoke(this, new MessageReceivedEventArgs(message));

    #endregion

    #region 通用操作执行器（协议无关）

    /// <summary>
    /// 所有协议共享的操作锁，防止并发读写导致底层连接异常（Modbus / S7 / 透传均共用）。
    /// </summary>
    protected internal SemaphoreSlim OperationLock { get; } = new(1, 1);

    /// <summary>
    /// 当前是否可执行业务操作。默认仅按 <see cref="State"/> 判断；
    /// 子类应叠加底层连接对象校验（如 _modbusMaster != null、_plc.IsConnected）。
    /// </summary>
    protected internal virtual bool IsReady => State == ConnectionState.Connected;

    /// <summary>
    /// 按需重连入口：执行器发现 <see cref="IsReady"/> 为 false 时调用。
    /// 默认不做重连，直接返回 <see cref="IsReady"/>；
    /// 子类（Modbus / S7 / TCP…）重写以触发自身的重连流程并返回最终是否就绪。
    /// </summary>
    protected internal virtual Task<bool> EnsureConnectedAsync(CancellationToken token = default)
        => Task.FromResult(IsReady);

    /// <summary>
    /// 通用操作执行器（有返回值）：连接校验 → 自动重连 → 加锁 → 执行 → 日志/错误上报。
    /// <list type="bullet">
    /// <item>未连接且重连失败：上报 <see cref="CommErrorType.ConnectFailed"/>，返回 default（不抛异常）。</item>
    /// <item>业务执行异常：上报 <see cref="CommErrorType.SendFailed"/> 后重新抛出。</item>
    /// </list>
    /// </summary>
    /// <typeparam name="TResult">返回值类型</typeparam>
    /// <param name="operation">操作名称（用于日志/错误定位）</param>
    /// <param name="func">实际业务委托</param>
    protected internal async Task<TResult> ExecuteAsync<TResult>(
        string operation,
        Func<Task<TResult>> func,
        CancellationToken token = default)
    {
        if (!IsReady)
        {
            LoggerFactory.LogWarn($"{CommType} {operation}: 未连接，尝试重连...");
            if (!await EnsureConnectedAsync(token))
            {
                var ex = new InvalidOperationException($"{CommType} {ChannelName} 未连接且重连失败");
                RaiseError(ex.Message, ex, CommErrorType.ConnectFailed);
                return default!;
            }
        }

        await OperationLock.WaitAsync(token);
        try
        {
            var result = await func();
            LoggerFactory.LogDebug($"{CommType} {operation} 成功 | {ChannelName}");
            return result;
        }
        catch (Exception ex)
        {
            LoggerFactory.LogError(ex, $"{CommType} {operation} 异常 | {ChannelName}");
            RaiseError(ex.Message, ex, CommErrorType.SendFailed);
            throw;
        }
        finally
        {
            OperationLock.Release();
        }
    }

    /// <summary>
    /// 通用操作执行器（无返回值）：执行成功返回 true，重连失败或业务异常均返回 false。
    /// 错误仍会经 <see cref="ErrorOccurred"/> 上报，适用于「写操作只关心成败」的场景。
    /// </summary>
    protected internal async Task<bool> TryExecuteAsync(
        string operation,
        Func<Task> func,
        CancellationToken token = default)
    {
        try
        {
            await ExecuteAsync(operation, async () => { await func(); return true; }, token);
            return true;
        }
        catch
        {
            return false;
        }
    }

    #endregion

    protected ProtocolDriverBase(TConfig config)
    {
        Config = config;
    }

    public abstract Task ConnectAsync(CancellationToken token = default);
    public abstract Task DisconnectAsync(CancellationToken token = default);
    public abstract void Dispose();
}
