//using System;
//using System.Collections.Generic;
//using System.Text;

//namespace Platform.Core.Logger
//{
//    internal class LogManager : ILogManager
//    {
//        private static readonly Lazy<LogManager> _instance = new(() => new LogManager());
//        public static LogManager Instance => _instance.Value;

//        private readonly LoggerFactory _loggerFactory;
//        private readonly ILogger _logger;

//        public event EventHandler<LogEventArgs> LogEventRaised;

//        private LogManager()
//        {
//            _loggerFactory = new LoggerFactory();
//            _logger = _loggerFactory.CreateLogger<LogManager>();

//            // 订阅NLog事件
//            NLog.Common.InternalLogger.LogEvent += OnInternalLogEvent;
//        }

//        public ILogger GetLogger(string name)
//        {
//            return _loggerFactory.CreateLogger(name);
//        }

//        public ILogger GetLogger<T>()
//        {
//            return _loggerFactory.CreateLogger<T>();
//        }

//        public void SetLogLevel(string loggerName, LogLevel level)
//        {
//            var nlogLevel = ConvertToNLogLevel(level);
//            var rule = NLog.LogManager.Configuration?.FindRuleByName(loggerName);

//            if (rule != null)
//            {
//                rule.SetLoggingLevels(nlogLevel, NLog.LogLevel.Fatal);
//                NLog.LogManager.ReconfigExistingLoggers();
//                _logger.Info($"已更改日志级别: {loggerName} -> {level}");
//            }
//        }

//        public async Task<IEnumerable<LogEvent>> GetMemoryLogsAsync(int maxCount = 100)
//        {
//            return await Task.Run(() =>
//            {
//                var memoryTarget = NLog.LogManager.Configuration?.FindTargetByName<NLog.Targets.MemoryTarget>("memory");
//                if (memoryTarget != null)
//                {
//                    return memoryTarget.Logs
//                        .Take(maxCount)
//                        .Select(log => ParseLogEvent(log))
//                        .ToList();
//                }
//                return Enumerable.Empty<LogEvent>();
//            });
//        }

//        public void ClearMemoryLogs()
//        {
//            var memoryTarget = NLog.LogManager.Configuration?.FindTargetByName<NLog.Targets.MemoryTarget>("memory");
//            memoryTarget?.Logs?.Clear();
//            _logger.Debug("已清空内存日志");
//        }

//        public async Task ExportLogsAsync(string filePath, DateTime? startDate = null, DateTime? endDate = null)
//        {
//            await Task.Run(() =>
//            {
//                try
//                {
//                    var logs = new List<string>();
//                    var logDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");

//                    if (Directory.Exists(logDir))
//                    {
//                        var logFiles = Directory.GetFiles(logDir, "*.log", SearchOption.AllDirectories);

//                        foreach (var logFile in logFiles)
//                        {
//                            var fileDate = File.GetCreationTime(logFile);

//                            if ((!startDate.HasValue || fileDate >= startDate.Value) &&
//                                (!endDate.HasValue || fileDate <= endDate.Value))
//                            {
//                                logs.AddRange(File.ReadAllLines(logFile));
//                            }
//                        }
//                    }

//                    File.WriteAllLines(filePath, logs);
//                    _logger.Info($"日志已导出到: {filePath}");
//                }
//                catch (Exception ex)
//                {
//                    _logger.Error(ex, "导出日志失败");
//                    throw;
//                }
//            });
//        }

//        public async Task<LogStatistics> GetStatisticsAsync(DateTime? startDate = null, DateTime? endDate = null)
//        {
//            return await Task.Run(() =>
//            {
//                var stats = new LogStatistics();
//                var logDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");

//                if (Directory.Exists(logDir))
//                {
//                    var logFiles = Directory.GetFiles(logDir, "*.log", SearchOption.AllDirectories);

//                    foreach (var logFile in logFiles)
//                    {
//                        var fileDate = File.GetCreationTime(logFile);

//                        if ((!startDate.HasValue || fileDate >= startDate.Value) &&
//                            (!endDate.HasValue || fileDate <= endDate.Value))
//                        {
//                            var lines = File.ReadLines(logFile);

//                            foreach (var line in lines)
//                            {
//                                stats.TotalLogs++;

//                                if (line.Contains("[ERROR]")) stats.ErrorCount++;
//                                else if (line.Contains("[WARN]")) stats.WarnCount++;
//                                else if (line.Contains("[INFO]")) stats.InfoCount++;
//                                else if (line.Contains("[DEBUG]")) stats.DebugCount++;
//                                else if (line.Contains("[TRACE]")) stats.TraceCount++;
//                                else if (line.Contains("[FATAL]")) stats.FatalCount++;
//                            }
//                        }
//                    }
//                }

//                return stats;
//            });
//        }

//        private LogEvent ParseLogEvent(string logEntry)
//        {
//            try
//            {
//                var parts = logEntry.Split(new[] { " [" }, 2, StringSplitOptions.None);
//                if (parts.Length == 2)
//                {
//                    var timePart = parts[0];
//                    var rest = parts[1];

//                    var levelEnd = rest.IndexOf(']');
//                    if (levelEnd > 0)
//                    {
//                        var levelStr = rest.Substring(0, levelEnd);
//                        var message = rest.Substring(levelEnd + 2);

//                        var loggerEnd = message.IndexOf(" - ");
//                        var loggerName = loggerEnd > 0 ? message.Substring(0, loggerEnd) : "Unknown";
//                        var logMessage = loggerEnd > 0 ? message.Substring(loggerEnd + 3) : message;

//                        return new LogEvent
//                        {
//                            Timestamp = DateTime.Parse(timePart.Trim()),
//                            Level = ParseLogLevel(levelStr),
//                            LoggerName = loggerName,
//                            Message = logMessage.Trim(),
//                            MachineName = Environment.MachineName
//                        };
//                    }
//                }
//            }
//            catch
//            {
//                // 解析失败
//            }

//            return new LogEvent
//            {
//                Timestamp = DateTime.Now,
//                Level = LogLevel.Info,
//                Message = logEntry
//            };
//        }

//        private LogLevel ParseLogLevel(string levelStr)
//        {
//            return levelStr.ToUpper() switch
//            {
//                "TRACE" => LogLevel.Trace,
//                "DEBUG" => LogLevel.Debug,
//                "INFO" => LogLevel.Info,
//                "WARN" => LogLevel.Warn,
//                "ERROR" => LogLevel.Error,
//                "FATAL" => LogLevel.Fatal,
//                _ => LogLevel.Info
//            };
//        }

//        private NLog.LogLevel ConvertToNLogLevel(LogLevel level)
//        {
//            return level switch
//            {
//                LogLevel.Trace => NLog.LogLevel.Trace,
//                LogLevel.Debug => NLog.LogLevel.Debug,
//                LogLevel.Info => NLog.LogLevel.Info,
//                LogLevel.Warn => NLog.LogLevel.Warn,
//                LogLevel.Error => NLog.LogLevel.Error,
//                LogLevel.Fatal => NLog.LogLevel.Fatal,
//                _ => NLog.LogLevel.Info
//            };
//        }

//        private void OnInternalLogEvent(object sender, NLog.Common.InternalLogEventArgs e)
//        {
//            var logEvent = new LogEvent
//            {
//                Timestamp = DateTime.Now,
//                Level = ConvertFromNLogLevel(e.Level),
//                LoggerName = e.LoggerName,
//                Message = e.Message,
//                Exception = e.Exception
//            };

//            LogEventRaised?.Invoke(this, new LogEventArgs(logEvent));
//        }

//        private LogLevel ConvertFromNLogLevel(NLog.LogLevel level)
//        {
//            if (level == NLog.LogLevel.Trace) return LogLevel.Trace;
//            if (level == NLog.LogLevel.Debug) return LogLevel.Debug;
//            if (level == NLog.LogLevel.Info) return LogLevel.Info;
//            if (level == NLog.LogLevel.Warn) return LogLevel.Warn;
//            if (level == NLog.LogLevel.Error) return LogLevel.Error;
//            if (level == NLog.LogLevel.Fatal) return LogLevel.Fatal;
//            return LogLevel.Info;
//        }

//        public void Dispose()
//        {
//            NLog.Common.InternalLogger.LogEvent -= OnInternalLogEvent;
//            _loggerFactory.Shutdown();
//        }
//    }
//}
