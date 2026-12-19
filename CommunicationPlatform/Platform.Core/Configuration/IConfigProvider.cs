using System;
using System.Collections.Generic;
using System.Text;

namespace Platform.Core.Configuration
{
    public interface IConfigProvider : IDisposable
    {
        /// <summary>
        /// 获取配置的物理路径
        /// </summary>
        /// <returns></returns>
        string ConfigPath { get; }

        /// <summary>
        /// 是否正在监视文件变化
        /// </summary>
        bool IsWatching { get; }

        /// <summary>
        /// 开始监视文件变化
        /// </summary>
        void StartWatch();

        /// <summary>
        /// 重新加载配置：无文件则自动创建+写入默认配置，有文件则加载，开启热重载监听
        /// </summary>
        void Reload();

        /// <summary>
        /// 停止监视文件变化
        /// </summary>
        void StopWatch();
    }

    /// <summary>
    /// 配置提供者接口
    /// 定义配置管理的接口，提供读取、写入和重新加载配置的功能。
    /// 约束：自动创建配置文件、读取配置、配置热重载的统一规范
    /// </summary>
    public interface IConfigProvider<T> : IConfigProvider where T : class, new()
    {
        /// <summary>
        /// 当前配置
        /// </summary>
        T Current { get; }

        /// <summary>
        /// 根据指定的键获取值
        /// </summary>
        /// <typeparam name="T">配置值的类型</typeparam>
        /// <param name="key">配置项的键</param>
        /// <returns>键对应的配置值</returns>
        //T Read(string key);
        T Read();

        /// <summary>
        /// 写入配置到文件
        /// </summary>
        /// <param name="config">配置</param>
        void Write(T config);

        /// <summary>
        /// 将指定的值写入配置中
        /// </summary>
        /// <typeparam name="T">配置值的类型</typeparam>
        /// <param name="key">配置项的键</param>
        /// <param name="value">要写入的值</param>
        //void Write(string key, T value);

        void Update(Action<T> updateAction);

        void SetValue<TValue>(Action<T, TValue> setter, TValue? value);

        TValue? GetValue<TValue>(Func<T, TValue> selector, TValue? defaultValue);

        /// <summary>
        /// 配置变更事件
        /// </summary>
        event Action<T, T> OnConfigChanged;
    }
}