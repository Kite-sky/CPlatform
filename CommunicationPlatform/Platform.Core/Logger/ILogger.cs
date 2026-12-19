using System;
using System.Collections.Generic;
using System.Text;

namespace Platform.Core.Logger
{
    /// <summary>
    /// 日志记录器接口
    /// </summary>
    public interface ILogger
    {
        /// <summary>
        /// 记录器名称
        /// </summary>
        string Name { get; }

        /// <summary>
        /// 是否启用指定级别
        /// </summary>
        bool IsEnabled(LogLevel level);

        /// <summary>
        /// 记录跟踪日志
        /// </summary>
        void Trace(string message, params object[] args);

        /// <summary>
        /// 记录调试日志
        /// </summary>
        void Debug(string message, params object[] args);

        /// <summary>
        /// 记录信息日志
        /// </summary>
        void Info(string message, params object[] args);

        /// <summary>
        /// 记录警告日志
        /// </summary>
        void Warn(string message, params object[] args);

        /// <summary>
        /// 记录错误日志
        /// </summary>
        void Error(string message, params object[] args);

        /// <summary>
        /// 记录严重错误日志
        /// </summary>
        void Fatal(string message, params object[] args);

        /// <summary>
        /// 记录异常日志
        /// </summary>
        void Error(Exception exception, string? message = default, params object[] args);

        /// <summary>
        /// 记录性能日志
        /// </summary>
        IDisposable Measure(string operationName);

        /// <summary>
        /// 记录结构化日志
        /// </summary>
        void Log(LogLevel level, string message, IDictionary<string, object>? properties = default);
    }
}