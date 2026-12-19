using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Platform.Core.Configuration
{
    public class JsonConfig<T> : IConfigProvider<T> where T : class, new()
    {
        private readonly string _configPath;
        private readonly JsonSerializerOptions _options;
        private T _currentConfig = Activator.CreateInstance<T>()!;
        private FileSystemWatcher? _watcher;
        private Timer _debounceTimer;// 防抖
        private bool _isDisposed;
        private readonly object _lock = new object();
        private DateTime _lastWriteTime;
        private long _lastFileSize;

        // IConfigProvider 中的属性
        public string ConfigPath => _configPath;

        public T Current => _currentConfig;
        public bool IsWatching => _watcher?.EnableRaisingEvents ?? false;

        // 核心修复：初始化事件为空委托（delegate { }）
        public event Action<T, T> OnConfigChanged = delegate { };

        /// <summary>
        /// 创建JSON配置实例
        /// </summary>
        /// <param name="configPath">配置文件路径</param>
        /// <param name="autoWatch">是否自动监视文件变化</param>
        public JsonConfig(string configPath, bool autoWatch = true)
        {
            if (string.IsNullOrEmpty(configPath))
                throw new ArgumentNullException(nameof(configPath));
            _configPath = Path.GetFullPath(configPath);
            // 配置JSON序列化选项
            _options = new JsonSerializerOptions()
            {
                DefaultIgnoreCondition = JsonIgnoreCondition.Never,
                WriteIndented = true, // 缩进写
                PropertyNameCaseInsensitive = true, // 忽略大小写
                //DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, // 忽略null值
                Converters = { new JsonStringEnumConverter() },
                ReadCommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true
            };

            // 确保配置文件存在并读取
            EnsureFileExists();
            Read();

            // 记录初始文件状态
            UpdateFileInfo();

            // 初始化防抖计时器
            _debounceTimer = new Timer(OnFileChangedDebounced, null, Timeout.Infinite, Timeout.Infinite);

            // 自动开始监视
            if (autoWatch)
            {
                StartWatch();
            }
        }

        /// <summary>
        /// 确保配置文件存在
        /// </summary>
        private void EnsureFileExists()
        {
            try
            {
                var directory = Path.GetDirectoryName(_configPath);
                // 如果文件不存在创建文件
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }
                // 创建默认配置文件
                if (!File.Exists(_configPath))
                {
                    var defaultConfig = new T();
                    WriteToFile(defaultConfig);
                }
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"无法创建配置文件: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 从文件读取配置
        /// </summary>
        public T Read()
        {
            lock (_lock)
            {
                try
                {
                    if (!File.Exists(_configPath))
                    {
                        EnsureFileExists();
                    }
                    var json = File.ReadAllText(_configPath);
                    var newConfig = JsonSerializer.Deserialize<T>(json, _options) ?? new T();
                    // 触发变更事件
                    var oldConfig = _currentConfig;
                    _currentConfig = newConfig;
                    if (oldConfig != null)
                    {
                        OnConfigChanged?.Invoke(oldConfig, newConfig);
                    }
                    return newConfig;
                }
                catch (JsonException ex)
                {
                    Console.WriteLine($"❌ JSON解析错误，创建新配置: {ex.Message}");
                    var defaultConfig = new T();
                    WriteToFile(defaultConfig);
                    _currentConfig = defaultConfig;
                    return defaultConfig;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"❌ 读取配置文件失败: {ex.Message}");
                    throw;
                }
            }
        }

        /// <summary>
        /// 写入配置到文件
        /// </summary>
        public void Write(T config)
        {
            if (config == null)
                throw new ArgumentNullException(nameof(config));
            lock (_lock)
            {
                try
                {
                    // 停止监视避免循环触发
                    var wasWatching = IsWatching;
                    if (wasWatching) StopWatch();
                    WriteToFile(config);
                    // 触发变更事件
                    var oldConfig = _currentConfig;
                    _currentConfig = config;
                    OnConfigChanged?.Invoke(oldConfig, config);
                    Console.WriteLine($"💾 保存配置文件: {_configPath}");
                    // 恢复监视
                    if (wasWatching) StartWatch();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"❌ 写入配置文件失败: {ex.Message}");
                    throw;
                }
            }
        }

        /// <summary>
        /// 重新加载配置
        /// </summary>
        public void Reload()
        {
            Console.WriteLine($"🔄 重新加载配置: {_configPath}");
            Read();
        }

        /// <summary>
        /// 更新文件信息
        /// </summary>
        private void UpdateFileInfo()
        {
            try
            {
                if (File.Exists(_configPath))
                {
                    var info = new FileInfo(_configPath);
                    _lastWriteTime = info.LastWriteTime;
                    _lastFileSize = info.Length;
                }
            }
            catch
            {
                // 忽略错误
            }
        }

        /// <summary>
        /// 开始监视文件变化
        /// </summary>
        public void StartWatch()
        {
            if (_isDisposed || _watcher != null)
                return;
            try
            {
                var directory = Path.GetDirectoryName(_configPath);
                var fileName = Path.GetFileName(_configPath);
                if (string.IsNullOrEmpty(directory))
                    return;
                _watcher = new FileSystemWatcher(directory, fileName)
                {
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName |
                                  NotifyFilters.Size | NotifyFilters.CreationTime,
                    EnableRaisingEvents = true
                };
                _watcher.Changed += OnFileChanged;
                _watcher.Created += OnFileChanged;
                //_watcher.Deleted += OnFileDeleted;
                //_watcher.Renamed += OnFileRenamed;
                //_watcher.Error += OnWatcherError;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️ 启动文件监视失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 文件变化事件处理
        /// </summary>
        private void OnFileChanged(object sender, FileSystemEventArgs e)
        {
            // 使用防抖机制，延迟500ms处理
            _debounceTimer.Change(500, Timeout.Infinite);
        }

        /// <summary>
        /// 防抖后的文件变化处理
        /// </summary>
        private void OnFileChangedDebounced(object? state)
        {
            try
            {
                // 确保文件写入完成
                Thread.Sleep(100);

                if (HasFileChanged())
                {
                    Console.WriteLine($"📝 检测到文件变化: {_configPath}");
                    UpdateFileInfo();
                    Read();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️ 文件变化处理失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 检查文件是否真的发生了变化
        /// </summary>
        private bool HasFileChanged()
        {
            try
            {
                if (!File.Exists(_configPath))
                    return false;

                var info = new FileInfo(_configPath);
                return info.LastWriteTime != _lastWriteTime || info.Length != _lastFileSize;
            }
            catch
            {
                return false;
            }
        }

        //private void OnFileDeleted(object sender, FileSystemEventArgs e)
        //{
        //    throw new NotImplementedException();
        //}

        //private void OnFileRenamed(object sender, RenamedEventArgs e)
        //{
        //    throw new NotImplementedException();
        //}

        //private void OnWatcherError(object sender, ErrorEventArgs e)
        //{
        //    throw new NotImplementedException();
        //}

        public void StopWatch()
        {
            _watcher?.Dispose();
            _watcher = null;
            _debounceTimer.Change(Timeout.Infinite, Timeout.Infinite);
            Console.WriteLine($"👋 停止监视文件: {_configPath}");
        }

        /// <summary>
        /// 写入文件（内部方法）
        /// </summary>
        private void WriteToFile(T config)
        {
            var json = JsonSerializer.Serialize(config, _options);
            File.WriteAllText(_configPath, json);
            UpdateFileInfo();
        }/// <summary>

         /// 修改配置文件（原子操作）
         /// </summary>
        public void Update(Action<T> updateAction)
        {
            if (updateAction == null)
                throw new ArgumentNullException(nameof(updateAction));

            lock (_lock)
            {
                var config = Read();
                updateAction(config);
                Write(config);
            }
        }

        /// <summary>
        /// 获取配置值
        /// </summary>
        public TValue? GetValue<TValue>(Func<T, TValue> selector, TValue? defaultValue)
        {
            try
            {
                // 1. 检查 Current 是否为 null（核心修复：避免解引用 null）
                var config = Current;
                if (config == null)
                {
                    return defaultValue; // Current 为空时直接返回默认值
                }
                // 2. 调用 selector，返回其结果（可空类型兼容）
                TValue? result = selector(config);
                return result ?? defaultValue; // 额外兜底：selector 返回 null 时用默认值
            }
            catch
            {
                // 3. 异常时返回默认值，可空性匹配
                return defaultValue;
            }
        }

        /// <summary>
        /// 设置配置值
        /// </summary>
        public void SetValue<TValue>(Action<T, TValue> setter, TValue? value)
        {
            // 1. 检查 setter 委托是否为 null（必加，避免空引用）
            if (setter == null)
            {
                throw new ArgumentNullException(nameof(setter));
            }
            // 2. 修复 lambda 可空性警告：显式标注参数可空性
            Update((T config) =>
            {
                // 3. 检查 config 是否为 null（避免调用 setter 时传 null）
                if (config == null)
                {
                    throw new InvalidOperationException("配置实例不能为空");
                }
                // 4. 若 TValue 是引用类型，可额外检查 value（按需）
                if (value == null && !typeof(TValue).IsValueType && Nullable.GetUnderlyingType(typeof(TValue)) == null)
                {
                    throw new ArgumentNullException(nameof(value), "值不能为空（非可空引用类型）");
                }
            }
            );
        }

        public void Dispose()
        {
            if (_isDisposed)
                return;

            _isDisposed = true;
            StopWatch();
            _debounceTimer?.Dispose();
            GC.SuppressFinalize(this);
        }

        ~JsonConfig()
        {
            Dispose();
        }
    }
}