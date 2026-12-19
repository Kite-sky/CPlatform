using Platform.Protocol.enums;
using Platform.Protocol.models;
using Platform.Protocol.Models;

namespace Platform.Protocol;

/// <summary>
/// 所有通信协议的接口，所有通信协议都必须实现此接口，以确保它们可以被正确地管理和使用。
/// </summary>
public interface IProtocol : IDisposable
{
    // 唯一标识（用于区分不同通道）
    //public string ProtocolId { get; }

    // 通信类型（TCP/UDP/MQTT/SerialPort等）
    public ProtocolType CommType { get; }

    // 当前连接状态（连接中、已连接、断开等）
    public ConnectionState State { get; }

    // 配置信息
    public IProtocolConfig Config { get; }

    // 链接/断开
    public Task ConnectAsync(CancellationToken token = default);

    public Task DisconnectAsync(CancellationToken token = default);

    //// 发送消息（同步/异步）
    //public Task SendAsync(IMessage message, CancellationToken token = default);

    //public void Send(IMessage message); // 同步（仅推荐短链接场景）

    // 接收消息事件
    public event EventHandler<MessageReceivedEventArgs> MessageReceived;

    // 消息发送事件
    public event EventHandler<MessageReceivedEventArgs> MessageSent;
    // 链接状态变化事件
    public event EventHandler<StateChangedEventArgs> StateChanged;
    // 错误事件
    public event EventHandler<CommunicationErrorEventArgs> ErrorOccurred;

}

// 泛型协变接口：驱动内部使用，获取强类型Config，out支持协变
public interface IProtocol<out TConfig> : IProtocol where TConfig : IProtocolConfig
{
    new TConfig Config { get; }
}