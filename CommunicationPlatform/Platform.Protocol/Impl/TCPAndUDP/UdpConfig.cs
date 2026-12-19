namespace Platform.Protocol.Impl.TCPAndUDP;

/// <summary>
/// UDP 透传通信配置。UDP 面向报文，一次收发即一个数据报。
/// </summary>
public class UdpConfig : IProtocolConfig
{
    private string _ipAddress = "127.0.0.1";
    private int _port = 8080;
    private int _localPort;
    private int _timeout = 3000;
    private int _retryCount = 3;
    private bool _autoReconnect = true;
    private int _reconnectInterval = 5000;

    /// <summary>远程 IP 地址</summary>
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

    /// <summary>远程端口</summary>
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

    /// <summary>本地绑定端口（用于接收）。0 表示由系统自动分配。</summary>
    public int LocalPort
    {
        get => _localPort;
        set
        {
            if (value is < 0 or > 65535)
                throw new ArgumentOutOfRangeException(nameof(LocalPort), "本地端口范围 0~65535");
            _localPort = value;
        }
    }

    public int Timeout
    {
        get => _timeout;
        set { if (value < 0) throw new ArgumentOutOfRangeException(nameof(Timeout)); _timeout = value; }
    }

    public int RetryCount
    {
        get => _retryCount;
        set { if (value < 0) throw new ArgumentOutOfRangeException(nameof(RetryCount)); _retryCount = value; }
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
