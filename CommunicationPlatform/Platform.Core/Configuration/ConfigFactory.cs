using System.Collections.Concurrent;

namespace Platform.Core.Configuration
{
    /// <summary>
    /// 配置工厂（管理多个配置实例）
    /// </summary>
    public static class ConfigFactory
    {
        private static readonly ConcurrentDictionary<string, IConfigProvider> _providers = new();
        private static readonly object _factoryLock = new object();

        /// <summary>
        /// 获取或创建配置提供者
        /// </summary>
        public static IConfigProvider<T> GetOrCreate<T>(string configPath, bool autoWatch = true)
            where T : class, new()
        {
            if (string.IsNullOrEmpty(configPath))
                throw new ArgumentNullException(nameof(configPath));

            var fullPath = Path.GetFullPath(configPath);
            var key = GetProviderKey<T>(fullPath);

            lock (_factoryLock)
            {
                if (_providers.TryGetValue(key, out var existing))
                {
                    return (IConfigProvider<T>)existing;
                }

                var provider = new JsonConfig<T>(fullPath, autoWatch);
                _providers[key] = provider;
                return provider;
            }
        }

        /// <summary>
        /// 获取配置提供者
        /// </summary>
        public static IConfigProvider<T>? Get<T>(string configPath) where T : class, new()
        {
            var fullPath = Path.GetFullPath(configPath);
            var key = GetProviderKey<T>(fullPath);

            if (_providers.TryGetValue(key, out var provider))
            {
                return (IConfigProvider<T>)provider;
            }

            return null;
        }

        /// <summary>
        /// 创建新的配置提供者
        /// </summary>
        public static IConfigProvider<T> Create<T>(string configPath, bool autoWatch = true)
            where T : class, new()
        {
            return new JsonConfig<T>(configPath, autoWatch);
        }

        /// <summary>
        /// 注册配置提供者
        /// </summary>
        public static void Register<T>(string configPath, IConfigProvider<T> provider)
            where T : class, new()
        {
            var fullPath = Path.GetFullPath(configPath);
            var key = GetProviderKey<T>(fullPath);

            lock (_factoryLock)
            {
                _providers[key] = (IConfigProvider<object>)provider;
            }
        }

        /// <summary>
        /// 移除配置提供者
        /// </summary>
        public static bool Remove<T>(string configPath) where T : class, new()
        {
            var fullPath = Path.GetFullPath(configPath);
            var key = GetProviderKey<T>(fullPath);

            if (_providers.TryRemove(key, out var provider))
            {
                provider.Dispose();
                return true;
            }

            return false;
        }

        /// <summary>
        /// 清理所有配置提供者
        /// </summary>
        public static void ClearAll()
        {
            lock (_factoryLock)
            {
                foreach (var provider in _providers.Values)
                {
                    provider.Dispose();
                }
                _providers.Clear();
            }

            Console.WriteLine("🧹 清理所有配置提供者");
        }

        /// <summary>
        /// 重新加载所有配置
        /// </summary>
        public static void ReloadAll()
        {
            lock (_factoryLock)
            {
                foreach (var provider in _providers.Values)
                {
                    try
                    {
                        provider.Reload();
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"❌ 重新加载配置失败: {ex.Message}");
                    }
                }
            }
        }

        /// <summary>
        /// 获取所有配置提供者数量
        /// </summary>
        public static int GetCount()
        {
            return _providers.Count;
        }

        /// <summary>
        /// 获取配置提供者状态
        /// </summary>
        public static string GetStatus()
        {
            return $"总配置数: {_providers.Count}";
        }

        private static string GetProviderKey<T>(string configPath) where T : class, new()
        {
            return $"{typeof(T).FullName}:{configPath}";
        }
    }
}