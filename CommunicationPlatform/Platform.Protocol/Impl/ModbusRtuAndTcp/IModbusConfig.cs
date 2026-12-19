using System;
using System.Collections.Generic;
using System.Text;

namespace Platform.Protocol.Impl.ModbusRtuAndTcp;

public interface IModbusConfig
{
    /// <summary>
    /// 从站ID
    /// </summary>
    public int SlaveId { get; set; }
}
