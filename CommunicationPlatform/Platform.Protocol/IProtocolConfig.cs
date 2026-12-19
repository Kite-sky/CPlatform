namespace Platform.Protocol
{
    public interface IProtocolConfig
    {
        //public string Id { get; set; } // 配置ID
        // 读取和写入超时时间
        public int Timeout { get; set; } // 超时时间（毫秒）

        public int RetryCount { get; set; } // 重试次数
        public bool AutoReconnect { get; set; } // 是否自动重连
        public int ReconnectInterval { get; set; } // 重连间隔（毫秒）
    }
}