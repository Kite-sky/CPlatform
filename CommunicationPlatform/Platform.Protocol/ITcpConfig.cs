using System;
using System.Collections.Generic;
using System.Text;

namespace Platform.Protocol
{
    public interface ITcpConfig : IProtocolConfig
    {
        /// <summary>
        /// IP地址
        /// </summary>
        public string IpAddress { get; set; }

        /// <summary>
        /// 端口
        /// </summary>
        public int Port { get; set; }
    }
}
