namespace Platform.Protocol.Impl.ModbusRtuAndTcp
{
    /// <summary>
    /// Represents the configuration settings for a Modbus TCP protocol connection.
    /// </summary>
    /// <remarks>This class provides properties to configure connection parameters such as timeouts, retry
    /// behavior, and automatic reconnection for Modbus TCP communication. It is intended to be used as part of protocol
    /// configuration management within the application.</remarks>
    public class ModbusTcpConfig : ITcpConfig, IModbusConfig
    {
        //public required string Id { get; set; }
        public int Timeout { get; set; } = 3000;

        public int RetryCount { get; set; } = 3;
        public bool AutoReconnect { get; set; } = true;
        public int ReconnectInterval { get; set; } = 5000;

        public string IpAddress { get; set; } = "12.0.0.1";

        public int Port { get; set; } = 502; 

        public int SlaveId { get; set; } = 1;
    }
}