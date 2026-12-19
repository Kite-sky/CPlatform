using NLog;
using NLog.Extensions.Logging;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;

namespace Platform.Core.Logger
{
    /// <summary>
    /// 日志工厂（主入口点）
    /// </summary>
    public class LoggerFactory
    {
        private static readonly Lazy<ILoggerFactory> _factory = new(() => new NLogLoggerFactory());
        private static readonly ConcurrentDictionary<string, ILogger> _loggers = new();

        /// <summary>
        /// 默认日志工厂
        /// </summary>
        internal static ILoggerFactory Default => _factory.Value;

        /// <summary>
        /// 创建日志记录器
        /// </summary>
        public static ILogger CreateLogger(string name)
        {
            return Default.CreateLogger(name);
        }

        /// <summary>
        /// 创建泛型日志记录器
        /// </summary>
        public static ILogger CreateLogger<T>()
        {
            return Default.CreateLogger<T>();
        }

        ///// <summary>
        ///// 获取日志管理器
        ///// </summary>
        //public static ILogManager GetLogManager()
        //{
        //    return LogManager.Instance;
        //}

        /// <summary>
        /// 初始化日志系统
        /// </summary>
        public static void Initialize(string configPath = "nlog.config")
        {
            Default.Configure(config =>
            {
                config.ConfigPath = configPath;
                config.AutoReload = true;
                config.LogDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");
            });
        }

        /// <summary>
        /// 快速日志记录方法
        /// </summary>
        public static void LogTrace(string message, params object[] args)
        {
            GetLogger("Global").Trace(message, args);
        }

        public static void LogDebug(string message, params object[] args)
        {
            GetLogger("Global").Debug(message, args);
        }

        public static void LogInfo(string message, params object[] args)
        {
            GetLogger("Global").Info(message, args);
        }

        public static void LogWarn(string message, params object[] args)
        {
            GetLogger("Global").Warn(message, args);
        }

        public static void LogError(string message, params object[] args)
        {
            GetLogger("Global").Error(message, args);
        }

        public static void LogError(Exception exception, string? message, params object[] args)
        {
            GetLogger("Global").Error(exception, message, args);
        }

        public static void LogFatal(string message, params object[] args)
        {
            GetLogger("Global").Fatal(message, args);
        }

        private static ILogger GetLogger(string name)
        {
            return _loggers.GetOrAdd(name, n => CreateLogger(n));
        }
    }
}