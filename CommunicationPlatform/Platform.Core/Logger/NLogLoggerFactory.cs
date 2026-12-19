using NLog;
using NLog.Config;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;

namespace Platform.Core.Logger
{
    /// <summary>
    /// NLog 日志工厂实现
    /// </summary>
    internal class NLogLoggerFactory : ILoggerFactory
    {
        private readonly ConcurrentDictionary<string, ILogger> _loggers = new();
        private LogConfiguration _configuration = new();
        private bool _isConfigured;

        /// <summary>
        /// 创建日志记录器
        /// </summary>
        public ILogger CreateLogger(string name)
        {
            if (!_isConfigured)
            {
                ConfigureDefault();
            }

            return _loggers.GetOrAdd(name, n => new NLogLogger(n));
        }

        /// <summary>
        /// 创建泛型日志记录器
        /// </summary>
        public ILogger CreateLogger<T>()
        {
            return CreateLogger(typeof(T).FullName ?? typeof(T).Name);
        }

        /// <summary>
        /// 配置日志系统
        /// </summary>
        public void Configure(Action<LogConfiguration> configure)
        {
            var config = new LogConfiguration();
            configure(config);
            _configuration = config;

            ApplyConfiguration();
            _isConfigured = true;
        }

        /// <summary>
        /// 获取所有日志记录器
        /// </summary>
        public IEnumerable<ILogger> GetLoggers()
        {
            return _loggers.Values;
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Shutdown()
        {
            LogManager.Shutdown();
            _loggers.Clear();
        }

        /// <summary>
        /// 应用配置
        /// </summary>
        private void ApplyConfiguration()
        {
            // 确保日志目录存在
            if (!string.IsNullOrEmpty(_configuration.LogDirectory))
            {
                Directory.CreateDirectory(_configuration.LogDirectory);
            }

            // 如果存在配置文件，则加载配置文件
            if (!string.IsNullOrEmpty(_configuration.ConfigPath) && File.Exists(_configuration.ConfigPath))
            {
                var config = new XmlLoggingConfiguration(_configuration.ConfigPath);
                LogManager.Configuration = config;
            }
            else
            {
                // 使用代码配置
                LogManager.Configuration = CreateDefaultConfiguration();
            }
        }

        /// <summary>
        /// 配置默认设置
        /// </summary>
        private void ConfigureDefault()
        {
            var config = new LogConfiguration
            {
                ConfigPath = "nlog.config",
                AutoReload = true,
                LogDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs"),
                DefaultLevel = LogLevel.Info,
                EnableConsole = true,
                EnableFile = true,
                EnableMemory = true,
                MaxArchiveFiles = 30,
                Layout = "${longdate} [${level}] ${logger} - ${message}"
            };

            _configuration = config;
            ApplyConfiguration();
            _isConfigured = true;
        }

        /// <summary>
        /// 创建默认 NLog 配置
        /// </summary>
        private LoggingConfiguration CreateDefaultConfiguration()
        {
            var config = new LoggingConfiguration();

            // 控制台目标
            if (_configuration.EnableConsole)
            {
                var consoleTarget = new NLog.Targets.ConsoleTarget("console")
                {
                    Layout = _configuration.Layout
                };
                config.AddTarget(consoleTarget);
                config.AddRule(GetNLogLevel(_configuration.DefaultLevel), NLog.LogLevel.Fatal, consoleTarget);
            }

            // 文件目标
            if (_configuration.EnableFile)
            {
                var fileTarget = new NLog.Targets.FileTarget("file")
                {
                    FileName = Path.Combine(_configuration.LogDirectory, "${shortdate}.log"),
                    Layout = _configuration.Layout,
                    ArchiveFileName = Path.Combine(_configuration.LogDirectory, "archive", "${shortdate}.log"),
                    ArchiveEvery = NLog.Targets.FileArchivePeriod.Day,
                    MaxArchiveFiles = _configuration.MaxArchiveFiles,
                    KeepFileOpen = false
                };
                config.AddTarget(fileTarget);
                config.AddRule(GetNLogLevel(_configuration.DefaultLevel), NLog.LogLevel.Fatal, fileTarget);
            }

            // 内存目标（用于日志查看器）
            if (_configuration.EnableMemory)
            {
                var memoryTarget = new NLog.Targets.MemoryTarget("memory")
                {
                    Layout = _configuration.Layout
                };
                config.AddTarget(memoryTarget);
                config.AddRule(GetNLogLevel(_configuration.DefaultLevel), NLog.LogLevel.Fatal, memoryTarget);
            }

            return config;
        }

        /// <summary>
        /// 转换日志级别
        /// </summary>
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
    }
}