namespace Platform.Protocol.Impl.TCPAndUDP;

/// <summary>
/// TCP 透传通信配置（不绑定具体协议，仅收发原始字节流）。实现 <see cref="ITcpConfig"/>。
/// </summary>
public class TcpConfig : ITcpConfig
{
    private string _ipAddress = "127.0.0.1";
    private int _port = 8080;
    private int _timeout = 3000;
    private int _retryCount = 3;
    private bool _autoReconnect = true;
    private int _reconnectInterval = 5000;

    public string IpAddress
    {
        get => _ipAddress;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("IP 地址不能为空", nameof(IpAddress));
            _ipAddress = value;
        }
    }

    public int Port
    {
        get => _port;
        set
        {
            if (value is < 1 or > 65535)
                throw new ArgumentOutOfRangeException(nameof(Port), "端口范围 1~65535");
            _port = value;
        }
    }

    public int Timeout
    {
        get => _timeout;
        set
        {
            if (value < 0) throw new ArgumentOutOfRangeException(nameof(Timeout));
            _timeout = value;
        }
    }

    public int RetryCount
    {
        get => _retryCount;
        set
        {
            if (value < 0) throw new ArgumentOutOfRangeException(nameof(RetryCount));
            _retryCount = value;
        }
    }

    public bool AutoReconnect { get => _autoReconnect; set => _autoReconnect = value; }

    public int ReconnectInterval
    {
        get => _reconnectInterval;
        set
        {
            if (value < 100) throw new ArgumentException("重连间隔不能小于 100ms", nameof(ReconnectInterval));
            _reconnectInterval = value;
        }
    }
}
