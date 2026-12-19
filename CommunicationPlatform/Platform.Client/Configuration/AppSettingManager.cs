using Microsoft.Extensions.Configuration;
using Platform.Core.Logger;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Platform.Client.Configuration
{
    /// <summary>
    /// 应用程序配置管理器 - 负责配置的加载、保存和自动生成
    /// </summary>
    public static class AppSettingManager
    {
        private static readonly string _configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AppSettings.json");
        public static IConfiguration Configuration { get; private set; } = default!;
        public static AppSetting AppSetting { get; private set; } = default!;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase, // 小驼峰命名
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        /// <summary>
        /// 初始化配置管理器
        /// </summary>
        public static void Initialize()
        {
            //1、从目录中查找AppSetting.json文件；若没有将默认的配置写入到目录中
            try
            {
                if (!File.Exists(_configPath))
                {
                    // 将AppSetting对象序列化为JSON字符串，并写入到配置文件中
                    var configJson = JsonSerializer.Serialize(new AppSetting(), JsonOptions);
                    File.WriteAllText(_configPath, configJson);
                }
                // 2. 用 IConfiguration 加载配置
                Configuration = new ConfigurationBuilder()
                    .SetBasePath(AppContext.BaseDirectory)
                    .AddJsonFile("AppSettings.json", optional: false, reloadOnChange: true)
                    .Build();
                AppSetting = Configuration.Get<AppSetting>() ?? new AppSetting();
                LoggerFactory.LogInfo("配置加载成功：{0}", _configPath);
            }
            catch (Exception ex)
            {
                LoggerFactory.LogInfo("配置加载失败，使用默认配置：{0}", ex.Message);
            }
        }
    }
}