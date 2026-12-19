using NLog;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace Platform.Core.Logger
{
    internal class NLogLogger : ILogger
    {
        private readonly NLog.ILogger _logger;
        private readonly string _name;

        public string Name => _name;

        public NLogLogger(string name)
        {
            _name = name;
            _logger = LogManager.GetLogger(name);
        }

        public bool IsEnabled(LogLevel level)
        {
            return level switch
            {
                LogLevel.Trace => _logger.IsTraceEnabled,
                LogLevel.Debug => _logger.IsDebugEnabled,
                LogLevel.Info => _logger.IsInfoEnabled,
                LogLevel.Warn => _logger.IsWarnEnabled,
                LogLevel.Error => _logger.IsErrorEnabled,
                LogLevel.Fatal => _logger.IsFatalEnabled,
                _ => false
            };
        }

        public void Trace(string message, params object[] args)
        {
            if (IsEnabled(LogLevel.Trace))
                _logger.Trace(message, args);
        }

        public void Debug(string message, params object[] args)
        {
            if (IsEnabled(LogLevel.Debug))
                _logger.Debug(message, args);
        }

        public void Info(string message, params object[] args)
        {
            if (IsEnabled(LogLevel.Info))
                _logger.Info(message, args);
        }

        public void Warn(string message, params object[] args)
        {
            if (IsEnabled(LogLevel.Warn))
                _logger.Warn(message, args);
        }

        public void Error(string message, params object[] args)
        {
            if (IsEnabled(LogLevel.Error))
                _logger.Error(message, args);
        }

        public void Fatal(string message, params object[] args)
        {
            if (IsEnabled(LogLevel.Fatal))
                _logger.Fatal(message, args);
        }

        public void Error(Exception exception, string? message = null, params object[] args)
        {
            if (IsEnabled(LogLevel.Error))
            {
                if (string.IsNullOrEmpty(message))
                    _logger.Error(exception);
                else
                    _logger.Error(exception, message, args);
            }
        }

        public IDisposable Measure(string operationName)
        {
            return new PerformanceTracker(operationName, this);
        }

        public void Log(LogLevel level, string message, IDictionary<string, object>? properties = null)
        {
            var logEvent = new LogEventInfo(GetNLogLevel(level), _name, message);

            if (properties != null)
            {
                foreach (var prop in properties)
                {
                    logEvent.Properties[prop.Key] = prop.Value;
                }
            }

            _logger.Log(logEvent);
        }

        private NLog.LogLevel GetNLogLevel(LogLevel level)
        {
            return level switch
            {
                LogLevel.Trace => NLog.LogLevel.Trace,
                LogLevel.Debug => NLog.LogLevel.Debug,
                LogLevel.Info => NLog.LogLevel.Info,
                LogLevel.Warn => NLog.LogLevel.Warn,
                LogLevel.Error => NLog.LogLevel.Error,
                LogLevel.Fatal => NLog.LogLevel.Fatal,
                _ => NLog.LogLevel.Info
            };
        }

        /// <summary>
        /// 性能跟踪器
        /// </summary>
        private class PerformanceTracker : IDisposable
        {
            private readonly string _operationName;
            private readonly NLogLogger _logger;
            private readonly Stopwatch _stopwatch;

            public PerformanceTracker(string operationName, NLogLogger logger)
            {
                _operationName = operationName;
                _logger = logger;
                _stopwatch = Stopwatch.StartNew();

                _logger.Debug($"开始执行: {operationName}");
            }

            public void Dispose()
            {
                _stopwatch.Stop();
                var elapsedMs = _stopwatch.ElapsedMilliseconds;

                if (elapsedMs > 1000)
                    _logger.Warn($"完成: {_operationName} (耗时: {elapsedMs}ms)");
                else if (elapsedMs > 100)
                    _logger.Info($"完成: {_operationName} (耗时: {elapsedMs}ms)");
                else
                    _logger.Debug($"完成: {_operationName} (耗时: {elapsedMs}ms)");
            }
        }
    }
}