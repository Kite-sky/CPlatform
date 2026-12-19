using System.Threading.Channels;
using Platform.Core.Logger;

namespace Platform.Protocol.Transport;

/// <summary>
/// 默认的传输帧记录器：基于现有 NLog，以十六进制输出原始字节。
/// <para>设计要点：日志落盘是磁盘 IO，若在通信线程同步执行会阻塞收发、造成 CPU 抖动。
/// 本类采用「有界队列 + 单后台线程」模式——通信线程仅入队（纳秒级、零阻塞、无磁盘 IO），
/// 真正的格式化与写文件全部在后台线程完成，从根本上保证不影响通信实时性。</para>
/// 输出格式：[时间戳][TX][通道] len=N 00-01-02-...
/// </summary>
public class TransportLogger : ITransportLogger, IDisposable
{
    private readonly ILogger _logger;
    private readonly Channel<FrameLog> _queue;
    private readonly Task _consumer;
    private int _enabled = 1;

    /// <summary>总开关。默认开启。线程安全。</summary>
    public bool Enabled
    {
        get => Volatile.Read(ref _enabled) == 1;
        set => Volatile.Write(ref _enabled, value ? 1 : 0);
    }

    public TransportLogger(string loggerName = "TransportFrame")
    {
        _logger = LoggerFactory.CreateLogger(loggerName);
        // 有界队列：防止日志洪泛导致内存暴涨；队列满时丢弃最旧帧，确保永不阻塞通信线程
        _queue = Channel.CreateBounded<FrameLog>(new BoundedChannelOptions(10000)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true
        });
        _consumer = Task.Run(ConsumeAsync);
    }

    /// <summary>
    /// 通信线程调用：仅做入队，立即返回，不执行任何磁盘 IO，绝不阻塞通信。
    /// </summary>
    public void Log(FrameLog frame)
    {
        if (Volatile.Read(ref _enabled) == 0 || frame.Length == 0) return;
        _queue.Writer.TryWrite(frame);
    }

    /// <summary>后台消费线程：独占磁盘 IO，慢了也只影响日志、不影响通信。</summary>
    private async Task ConsumeAsync()
    {
        await foreach (var frame in _queue.Reader.ReadAllAsync().ConfigureAwait(false))
        {
            try
            {
                var tag = frame.Direction == FrameDirection.Tx ? "TX" : "RX";
                _logger.Info($"[{frame.Timestamp:yyyy-MM-dd HH:mm:ss.fff}][{tag}][{frame.Channel}] len={frame.Length} {BitConverter.ToString(frame.Data)}");
            }
            catch
            {
                // 日志失败不影响后台循环，更不影响通信
            }
        }
    }

    public void Dispose()
    {
        _queue.Writer.TryComplete();
        try { _consumer.Wait(500); } catch { }
    }
}
