using System;
using System.Collections.Generic;
using System.Text;

namespace Platform.Core.Logger
{
    /// <summary>
    /// 日志配置
    /// </summary>
    internal class LogConfiguration
    {
        public string ConfigPath { get; set; } = "nlog.config";
        public bool AutoReload { get; set; } = true;
        public string LogDirectory { get; set; } = "logs";
        public LogLevel DefaultLevel { get; set; } = LogLevel.Info;
        public bool EnableConsole { get; set; } = true;
        public bool EnableFile { get; set; } = true;
        public bool EnableMemory { get; set; } = true;
        public int MaxArchiveFiles { get; set; } = 30;
        public string Layout { get; set; } = "${longdate} [${level}] ${logger} - ${message}";
    }
}
