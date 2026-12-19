using System;
using System.Collections.Generic;
using System.Text;

namespace Platform.Client.Configuration
{
    /// <summary>
    /// 应用程序主配置
    /// </summary>
    public class AppSetting
    {
        public string Name { get; set; } = "Communication Platform";
        public string Version { get; set; } = "1.0.0";
        public string Company { get; set; } = "Your Company";
        public string Copyright { get; set; } = "Copyright © 2024";
        public string Environment { get; set; } = "Development";
        public string SupportEmail { get; set; } = "support@example.com";
        public ApiConfig Api { get; set; } = new ApiConfig();
        public DatabaseConfig Database { get; set; } = new DatabaseConfig();

        //public LoggingConfig Logging { get; set; } = new LoggingConfig();
        //public UiConfig Ui { get; set; } = new UiConfig();
        public SecurityConfig Security { get; set; } = new SecurityConfig();

        public CacheConfig Cache { get; set; } = new CacheConfig();
        public NotificationConfig Notifications { get; set; } = new NotificationConfig();
    }

    /// <summary>
    /// API接口配置
    /// </summary>
    public class ApiConfig
    {
        public string BaseUrl { get; set; } = "http://localhost:5000";
        public int Timeout { get; set; } = 30;
        public int RetryCount { get; set; } = 3;
        public int RetryInterval { get; set; } = 1000;
        public bool EnableCompression { get; set; } = true;
        public string ApiKey { get; set; } = string.Empty;
        public List<EndpointConfig> Endpoints { get; set; } = new List<EndpointConfig>();
    }

    public class EndpointConfig
    {
        public string Name { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string Method { get; set; } = "GET";
        public int Timeout { get; set; } = 30;
    }

    /// <summary>
    /// 数据库配置
    /// </summary>
    public class DatabaseConfig
    {
        public string ConnectionString { get; set; } = "Database=platformdb;Data Source=localhost;Port=3306;User Id=root;Password=root;Charset=utf8;TreatTinyAsBoolean=false;\r\n";
        public string Provider { get; set; } = "MySQL";
        public int Timeout { get; set; } = 30;
        public int RetryCount { get; set; } = 3;
        public bool EnablePooling { get; set; } = true;
        public int MinPoolSize { get; set; } = 1;
        public int MaxPoolSize { get; set; } = 100;
    }

    /// <summary>
    /// 日志配置
    /// </summary>
    public class LoggingConfig
    {
        public string LogLevel { get; set; } = "Information";
        public string LogPath { get; set; } = "Logs";
        public string LogFormat { get; set; } = "txt";
        public int RetentionDays { get; set; } = 30;
        public bool EnableFileLogging { get; set; } = true;
        public bool EnableConsoleLogging { get; set; } = true;
        public bool EnableDatabaseLogging { get; set; } = false;
        public bool EnableExceptionTracking { get; set; } = true;
        public List<string> SensitiveData { get; set; } = new List<string>();
    }

    /// <summary>
    /// 界面配置
    /// </summary>
    public class UiConfig
    {
        public string Theme { get; set; } = "Light";
        public string Language { get; set; } = "zh-CN";
        public string FontFamily { get; set; } = "Microsoft YaHei UI";
        public double FontSize { get; set; } = 14;
        public string WindowStartupLocation { get; set; } = "CenterScreen";
        public double WindowWidth { get; set; } = 1280;
        public double WindowHeight { get; set; } = 800;
        public bool RememberWindowSize { get; set; } = true;
        public bool EnableAnimations { get; set; } = true;
        public int AnimationDuration { get; set; } = 200;
        public List<string> RecentFiles { get; set; } = new List<string>();
    }

    /// <summary>
    /// 安全配置
    /// </summary>
    public class SecurityConfig
    {
        public bool EnableEncryption { get; set; } = true;
        public string EncryptionKey { get; set; } = "YourEncryptionKeyHere";
        public string EncryptionAlgorithm { get; set; } = "AES256";
        public int SessionTimeoutMinutes { get; set; } = 30;
        public bool RememberMe { get; set; } = false;
        public int MaxLoginAttempts { get; set; } = 5;
        public int LockoutMinutes { get; set; } = 10;
        public bool EnableTwoFactorAuth { get; set; } = false;
    }

    /// <summary>
    /// 缓存配置
    /// </summary>
    public class CacheConfig
    {
        public bool EnableCaching { get; set; } = true;
        public string Provider { get; set; } = "Memory";
        public int DefaultExpirationMinutes { get; set; } = 60;
        public int MaxCacheSizeMB { get; set; } = 100;
        public bool EnableCacheCompression { get; set; } = false;
    }

    /// <summary>
    /// 通知配置
    /// </summary>
    public class NotificationConfig
    {
        public bool EnableNotifications { get; set; } = true;
        public bool SoundNotification { get; set; } = true;
        public bool PopupNotification { get; set; } = true;
        public string SoundFile { get; set; } = "notification.wav";
        public int PopupDuration { get; set; }
        public bool ShowNotificationCenter { get; set; } = true;
    }
}