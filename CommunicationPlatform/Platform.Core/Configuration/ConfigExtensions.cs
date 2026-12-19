using System;
using System.Collections.Generic;
using System.Text;

namespace Platform.Core.Configuration
{
    public static class ConfigExtensions
    {
        /// <summary>
        /// 快速获取配置值
        /// </summary>
        public static TValue? Get<T, TValue>(this IConfigProvider<T> provider,
            Func<T, TValue> selector, TValue? defaultValue = default)
            where T : class, new()
        {
            return provider.GetValue(selector, defaultValue);
        }

        /// <summary>
        /// 快速设置配置值
        /// </summary>
        public static void Set<T, TValue>(this IConfigProvider<T> provider,
            Action<T, TValue> setter, TValue? value)
            where T : class, new()
        {
            provider.SetValue(setter, value);
        }

        /// <summary>
        /// 安全修改配置
        /// </summary>
        public static void SafeUpdate<T>(this IConfigProvider<T> provider,
            Action<T> updateAction, Action<Exception>? onError = default)
            where T : class, new()
        {
            try
            {
                provider.Update(updateAction);
            }
            catch (Exception ex)
            {
                onError?.Invoke(ex);
                Console.WriteLine($"配置更新失败: {ex.Message}");
            }
        }
    }
}