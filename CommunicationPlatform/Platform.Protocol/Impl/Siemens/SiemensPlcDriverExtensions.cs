using S7.Net;

namespace Platform.Protocol.Impl.Siemens;

/// <summary>
/// 西门子 S7 PLC 读写扩展方法。
/// 针对 <see cref="PlcDriver"/> 扩展，所有读写均复用基类
/// <see cref="ProtocolDriverBase{IPLCConfig}.ExecuteAsync{TResult}"/>
/// （连接校验 → 自动重连 → 加锁 → 日志/错误上报），驱动类本身只负责连接生命周期。
/// </summary>
public static class SiemensPlcDriverExtensions
{
    #region 读

    /// <summary>按变量名读取，例如 "DB1.DBD4" / "DB1.DBX0.0" / "DB1.DBW2"。返回值类型由地址后缀决定。</summary>
    public static Task<object?> ReadAsync(
        this SiemensPlcDriver driver,
        string variable,
        CancellationToken token = default)
        => driver.ExecuteAsync<object?>(
            $"Read({variable})",
            () => driver._plc!.ReadAsync(variable),
            token);

    /// <summary>读取指定数据区的原始字节。</summary>
    public static Task<byte[]> ReadBytesAsync(
        this SiemensPlcDriver driver,
        DataType dataType,
        int db,
        int startByteAdr,
        int count,
        CancellationToken token = default)
        => driver.ExecuteAsync<byte[]>(
            $"ReadBytes({dataType} DB{db}+{startByteAdr}x{count})",
            () => driver._plc!.ReadBytesAsync(dataType, db, startByteAdr, count),
            token);

    #endregion

    #region 写

    /// <summary>按变量名写入，例如 "DB1.DBD4" 写 float / "DB1.DBX0.0" 写 bool。</summary>
    public static Task<bool> WriteAsync(
        this SiemensPlcDriver driver,
        string variable,
        object value,
        CancellationToken token = default)
        => driver.TryExecuteAsync(
            $"Write({variable})",
            () => driver._plc!.WriteAsync(variable, value),
            token);

    /// <summary>写入原始字节到指定数据区。</summary>
    public static Task<bool> WriteBytesAsync(
        this SiemensPlcDriver driver,
        DataType dataType,
        int db,
        int startByteAdr,
        byte[] value,
        CancellationToken token = default)
        => driver.TryExecuteAsync(
            $"WriteBytes({dataType} DB{db}+{startByteAdr})",
            () => driver._plc!.WriteBytesAsync(dataType, db, startByteAdr, value),
            token);

    #endregion
}
