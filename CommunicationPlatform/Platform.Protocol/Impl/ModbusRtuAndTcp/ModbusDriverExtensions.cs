namespace Platform.Protocol.Impl.ModbusRtuAndTcp;

/// <summary>
/// Modbus 读写扩展方法（TCP / RTU 共用）。
/// 针对 <see cref="ModbusDriverBase{TConfig}"/> 扩展，所有读写均复用基类
/// <see cref="ProtocolDriverBase{TConfig}.ExecuteAsync{TResult}"/> / TryExecuteAsync
/// （连接校验 → 自动重连 → 加锁 → 日志/错误上报），各协议驱动共享同一套执行逻辑。
/// </summary>
public static class ModbusDriverExtensions
{
    #region 读单个数据

    /// <summary>读单个保持寄存器（功能码 03，长度 1），返回该寄存器的 ushort 值。</summary>
    public static async Task<ushort> ReadHoldingRegisterAsync<TConfig>(
        this ModbusDriverBase<TConfig> client,
        byte slaveId,
        ushort address,
        CancellationToken token = default)
        where TConfig : IProtocolConfig, IModbusConfig
    {
        var registers = await client.ExecuteAsync<ushort[]>(
            $"ReadHoldingRegister(从站:{slaveId} 地址:{address})",
            () => client._modbusMaster!.ReadHoldingRegistersAsync(slaveId, address, 1),
            token);
        return registers is { Length: > 0 } ? registers[0] : default;
    }

    /// <summary>读单个线圈（功能码 01，长度 1），返回该线圈的 bool 值。</summary>
    public static async Task<bool> ReadCoilAsync<TConfig>(
        this ModbusDriverBase<TConfig> client,
        byte slaveId,
        ushort address,
        CancellationToken token = default)
        where TConfig : IProtocolConfig, IModbusConfig
    {
        var coils = await client.ExecuteAsync<bool[]>(
            $"ReadCoil(从站:{slaveId} 地址:{address})",
            () => client._modbusMaster!.ReadCoilsAsync(slaveId, address, 1),
            token);
        return coils is { Length: > 0 } && coils[0];
    }

    #endregion

    #region 读批量数据

    /// <summary>批量读保持寄存器（功能码 03）。</summary>
    public static Task<ushort[]> ReadHoldingRegistersAsync<TConfig>(
        this ModbusDriverBase<TConfig> client,
        byte slaveId,
        ushort startAddress,
        ushort length,
        CancellationToken token = default)
        where TConfig : IProtocolConfig, IModbusConfig
        => client.ExecuteAsync<ushort[]>(
            $"ReadHoldingRegisters(从站:{slaveId} 地址:{startAddress} 长度:{length})",
            () => client._modbusMaster!.ReadHoldingRegistersAsync(slaveId, startAddress, length),
            token);

    /// <summary>批量读输入寄存器（功能码 04）。</summary>
    public static Task<ushort[]> ReadInputRegistersAsync<TConfig>(
        this ModbusDriverBase<TConfig> client,
        byte slaveId,
        ushort startAddress,
        ushort length,
        CancellationToken token = default)
        where TConfig : IProtocolConfig, IModbusConfig
        => client.ExecuteAsync<ushort[]>(
            $"ReadInputRegisters(从站:{slaveId} 地址:{startAddress} 长度:{length})",
            () => client._modbusMaster!.ReadInputRegistersAsync(slaveId, startAddress, length),
            token);

    /// <summary>批量读线圈（功能码 01）。</summary>
    public static Task<bool[]> ReadCoilsAsync<TConfig>(
        this ModbusDriverBase<TConfig> client,
        byte slaveId,
        ushort startAddress,
        ushort length,
        CancellationToken token = default)
        where TConfig : IProtocolConfig, IModbusConfig
        => client.ExecuteAsync<bool[]>(
            $"ReadCoils(从站:{slaveId} 地址:{startAddress} 长度:{length})",
            () => client._modbusMaster!.ReadCoilsAsync(slaveId, startAddress, length),
            token);

    /// <summary>批量读离散输入（功能码 02）。</summary>
    public static Task<bool[]> ReadInputsAsync<TConfig>(
        this ModbusDriverBase<TConfig> client,
        byte slaveId,
        ushort startAddress,
        ushort length,
        CancellationToken token = default)
        where TConfig : IProtocolConfig, IModbusConfig
        => client.ExecuteAsync<bool[]>(
            $"ReadInputs(从站:{slaveId} 地址:{startAddress} 长度:{length})",
            () => client._modbusMaster!.ReadInputsAsync(slaveId, startAddress, length),
            token);

    #endregion

    #region 写单个数据

    /// <summary>写单个保持寄存器（功能码 06）。</summary>
    public static Task<bool> WriteSingleRegisterAsync<TConfig>(
        this ModbusDriverBase<TConfig> client,
        byte slaveId,
        ushort registerAddress,
        ushort value,
        CancellationToken token = default)
        where TConfig : IProtocolConfig, IModbusConfig
        => client.TryExecuteAsync(
            $"WriteSingleRegister(从站:{slaveId} 地址:{registerAddress} 值:{value})",
            () => client._modbusMaster!.WriteSingleRegisterAsync(slaveId, registerAddress, value),
            token);

    /// <summary>写单个线圈（功能码 05）。</summary>
    public static Task<bool> WriteSingleCoilAsync<TConfig>(
        this ModbusDriverBase<TConfig> client,
        byte slaveId,
        ushort coilAddress,
        bool value,
        CancellationToken token = default)
        where TConfig : IProtocolConfig, IModbusConfig
        => client.TryExecuteAsync(
            $"WriteSingleCoil(从站:{slaveId} 地址:{coilAddress} 值:{value})",
            () => client._modbusMaster!.WriteSingleCoilAsync(slaveId, coilAddress, value),
            token);

    #endregion

    #region 写批量数据

    /// <summary>批量写保持寄存器（功能码 16）。</summary>
    public static Task<bool> WriteMultipleRegistersAsync<TConfig>(
        this ModbusDriverBase<TConfig> client,
        byte slaveId,
        ushort startAddress,
        ushort[] data,
        CancellationToken token = default)
        where TConfig : IProtocolConfig, IModbusConfig
        => client.TryExecuteAsync(
            $"WriteMultipleRegisters(从站:{slaveId} 地址:{startAddress} 数量:{data.Length})",
            () => client._modbusMaster!.WriteMultipleRegistersAsync(slaveId, startAddress, data),
            token);

    /// <summary>批量写线圈（功能码 15）。</summary>
    public static Task<bool> WriteMultipleCoilsAsync<TConfig>(
        this ModbusDriverBase<TConfig> client,
        byte slaveId,
        ushort startAddress,
        bool[] data,
        CancellationToken token = default)
        where TConfig : IProtocolConfig, IModbusConfig
        => client.TryExecuteAsync(
            $"WriteMultipleCoils(从站:{slaveId} 地址:{startAddress} 数量:{data.Length})",
            () => client._modbusMaster!.WriteMultipleCoilsAsync(slaveId, startAddress, data),
            token);

    #endregion
}
