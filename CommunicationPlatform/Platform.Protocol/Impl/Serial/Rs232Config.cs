using System.IO.Ports;

namespace Platform.Protocol.Impl.Serial;

/// <summary>
/// RS232 串口通信配置。实现 <see cref="ISerialConfig"/>（含 <see cref="IProtocolConfig"/>）。
/// </summary>
public class Rs232Config : ISerialConfig
{
    private string _portName = "COM1";
    private int _baudRate = 9600;
    private int _dataBits = 8;
    private StopBits _stopBits = StopBits.One;
    private Parity _parity = Parity.None;
    private int _timeout = 3000;
    private int _retryCount = 3;
    private bool _autoReconnect = true;
    private int _reconnectInterval = 5000;

    /// <summary>合法波特率集合</summary>
    private static readonly int[] AllowBaudRates = { 1200, 2400, 4800, 9600, 19200, 38400, 57600, 115200, 230400, 460800, 921600 };

    public string PortName
    {
        get => _portName;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("串口名不能为空", nameof(PortName));
            _portName = value;
        }
    }

    public int BaudRate
    {
        get => _baudRate;
        set
        {
            if (!AllowBaudRates.Contains(value))
                throw new ArgumentException($"非法波特率：{value}", nameof(BaudRate));
            _baudRate = value;
        }
    }

    public int DataBits
    {
        get => _dataBits;
        set
        {
            if (value is < 5 or > 8)
                throw new ArgumentOutOfRangeException(nameof(DataBits), "数据位范围 5~8");
            _dataBits = value;
        }
    }

    public StopBits StopBits { get => _stopBits; set => _stopBits = value; }

    public Parity Parity { get => _parity; set => _parity = value; }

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
