using Platform.Protocol.Impl.ModbusRtuAndTcp;
using Platform.Protocol.Impl.Serial;
using System.IO.Ports;

namespace Platform.Protocol.Impl.ModbusRtu;

public class ModbusRtuConfig : ISerialConfig, IModbusConfig
{
    private string _portName = "COM1";
    private int _baudRate;
    private int _dataBits;
    private StopBits _stopBits;
    private Parity _parity;
    private int _slaveId;
    private int _timeout;
    private int _retryCount;
    private bool _autoReconnect;
    private int _reconnectInterval;
    public string PortName { get => _portName; set => _portName = value; }
    public int BaudRate
    {
        get => _baudRate;
        set
        {
            int[] allowBaud = { 2400, 4800, 9600, 19200, 38400, 115200 };
            if (!allowBaud.Contains(value))
                throw new ArgumentException("非法波特率");
            _baudRate = value;
        }
    }
    public int DataBits { get => _dataBits; set => _dataBits = value; }
    public StopBits StopBits { get => _stopBits; set => _stopBits = value; }
    public Parity Parity { get => _parity; set => _parity = value; }
    public int SlaveId
    {
        get => _slaveId;
        set
        {
            // Modbus从站地址 1~247
            if (value < 1 || value > 247)
                throw new ArgumentOutOfRangeException(nameof(SlaveId), "从站ID范围1~247");
            _slaveId = value;
        }
    }
    public int Timeout
    {
        get => _timeout; set
        {
            if (value < 0) throw new ArgumentOutOfRangeException();
            _timeout = value;
        }
    }
    public int RetryCount
    {
        get => _retryCount; set
        {
            if (value < 0) throw new ArgumentOutOfRangeException();
            _retryCount = value;
        }
    }
    public bool AutoReconnect { get => _autoReconnect; set => _autoReconnect = value; }
    public int ReconnectInterval
    {
        get => _reconnectInterval; set
        {
            if (value < 100) throw new ArgumentException("重连间隔不能小于100ms");
            _reconnectInterval = value;
        }
    }
}
