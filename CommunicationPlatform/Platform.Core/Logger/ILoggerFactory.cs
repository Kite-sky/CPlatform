using System;
using System.Collections.Generic;
using System.Text;

namespace Platform.Core.Logger
{
    /// <summary>
    /// 日志工厂接口
    /// </summary>
    internal interface ILoggerFactory
    {
        /// <summary>
        /// 创建日志记录器
        /// </summary>
        ILogger CreateLogger(string name);

        /// <summary>
        /// 创建泛型日志记录器
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        ILogger CreateLogger<T>();

        /// <summary>
        /// 配置日志系统
        /// </summary>
        void Configure(Action<LogConfiguration> configure);

        /// <summary>
        /// 获取所有日志记录器
        /// </summary>
        IEnumerable<ILogger> GetLoggers();

        /// <summary>
        /// 释放资源
        /// </summary>
        void Shutdown();
    }
}
