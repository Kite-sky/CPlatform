using System;
using System.Collections.Generic;
using System.Text;

namespace Platform.Core.Logger
{
    /// <summary>
    /// 日志管理器接口
    /// </summary>
    public interface ILogManager
    {
        /// <summary>
        /// 获取日志记录器
        /// </summary>
        ILogger GetLogger(string name);

        /// <summary>
        /// 获取泛型日志记录器
        /// </summary>
        ILogger GetLogger<T>();

        /// <summary>
        /// 更改日志级别
        /// </summary>
        void SetLogLevel(string loggerName, LogLevel level);

        /// <summary>
        /// 获取内存中的日志
        /// </summary>
        Task<IEnumerable<LogEvent>> GetMemoryLogsAsync(int maxCount = 100);

        /// <summary>
        /// 清空内存日志
        /// </summary>
        void ClearMemoryLogs();

        /// <summary>
        /// 导出日志
        /// </summary>
        Task ExportLogsAsync(string filePath, DateTime? startDate = null, DateTime? endDate = null);

        /// <summary>
        /// 获取日志统计信息
        /// </summary>
        Task<LogStatistics> GetStatisticsAsync(DateTime? startDate = null, DateTime? endDate = null);

        /// <summary>
        /// 日志事件
        /// </summary>
        event EventHandler<LogEventArgs> LogEventRaised;
    }
    /// <summary>
    /// 日志事件参数
    /// </summary>
    public class LogEventArgs : EventArgs
    {
        public LogEvent LogEvent { get; }

        public LogEventArgs(LogEvent logEvent)
        {
            LogEvent = logEvent;
        }
    }
}
