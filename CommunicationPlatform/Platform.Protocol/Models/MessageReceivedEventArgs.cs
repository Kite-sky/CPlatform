using Platform.Protocol.models;

namespace Platform.Protocol
{
    /// <summary>
    /// 消息接收事件参数
    /// </summary>
    public class MessageReceivedEventArgs : EventArgs
    {
        public IMessage Message { get; }

        public MessageReceivedEventArgs(IMessage message)
        {
            Message = message;
        }
    }
}
