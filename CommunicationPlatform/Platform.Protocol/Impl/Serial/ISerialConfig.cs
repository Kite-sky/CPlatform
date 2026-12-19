using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Text;

namespace Platform.Protocol.Impl.Serial;

/// <summary>
/// 串口通信基础配置接口，所有串口类协议实现该接口
/// </summary>
public interface ISerialConfig: IProtocolConfig
{
    /// <summary>串口号 COM1 / COM2</summary>
    string PortName { get; set; }

    /// <summary>波特率：9600、19200、38400</summary>
    int BaudRate { get; set; }

    /// <summary>数据位 7 / 8</summary>
    int DataBits { get; set; }

    /// <summary>停止位</summary>
    StopBits StopBits { get; set; }

    /// <summary>校验位</summary>
    Parity Parity { get; set; }

}
