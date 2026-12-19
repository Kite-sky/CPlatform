using System;
using System.Collections.Generic;
using System.Text;

namespace Platform.Core.Logger
{
    /// <summary>
    /// 日志扩展方法
    /// </summary>
    public static class LoggerExtensions
    {
        /// <summary>
        /// 记录性能日志（带返回值）
        /// </summary>
        public static T Measure<T>(this ILogger logger, string operationName, Func<T> operation)
        {
            using (logger.Measure(operationName))
            {
                return operation();
            }
        }

        /// <summary>
        /// 记录性能日志（无返回值）
        /// </summary>
        public static void Measure(this ILogger logger, string operationName, Action operation)
        {
            using (logger.Measure(operationName))
            {
                operation();
            }
        }

        /// <summary>
        /// 记录异步性能日志（带返回值）
        /// </summary>
        public static async Task<T> MeasureAsync<T>(this ILogger logger, string operationName, Func<Task<T>> operation)
        {
            using (logger.Measure(operationName))
            {
                return await operation();
            }
        }

        /// <summary>
        /// 记录异步性能日志（无返回值）
        /// </summary>
        public static async Task MeasureAsync(this ILogger logger, string operationName, Func<Task> operation)
        {
            using (logger.Measure(operationName))
            {
                await operation();
            }
        }

        /// <summary>
        /// 记录带有属性的结构化日志
        /// </summary>
        public static void LogWithProperties(this ILogger logger, LogLevel level, string message,
            object? properties)
        {
            var dict = new Dictionary<string, object>();

            if (properties != null)
            {
                // 修复2：缓存 Type，避免重复调用 GetType()
                Type propType = properties.GetType();
                foreach (var prop in propType.GetProperties())
                {
                    dict[prop.Name] = prop.GetValue(properties) ?? DBNull.Value;
                }
            }

            logger.Log(level, message, dict);
        }

        /// <summary>
        /// 记录业务日志
        /// </summary>
        public static void LogBusiness(this ILogger logger, string businessType, string operation,
            string userId, object? data = null)
        {
            var properties = new Dictionary<string, object>
            {
                ["BusinessType"] = businessType,
                ["Operation"] = operation,
                ["UserId"] = userId,
                ["Timestamp"] = DateTime.UtcNow
            };

            if (data != null)
            {
                properties["Data"] = data;
            }

            logger.Log(LogLevel.Info, $"业务操作: {businessType}.{operation}", properties);
        }

        /// <summary>
        /// 记录安全审计日志
        /// </summary>
        public static void LogSecurity(this ILogger logger, string action, string userId,
            bool success, string? details)
        {
            var properties = new Dictionary<string, object>
            {
                ["Action"] = action,
                ["UserId"] = userId,
                ["Success"] = success,
                ["Timestamp"] = DateTime.UtcNow,
                ["IPAddress"] = GetClientIp()
            };

            if (!string.IsNullOrEmpty(details))
            {
                properties["Details"] = details;
            }

            var level = success ? LogLevel.Info : LogLevel.Warn;
            logger.Log(level, $"安全审计: {action} - {(success ? "成功" : "失败")}", properties);
        }

        /// <summary>
        /// 记录API请求日志
        /// </summary>
        public static void LogApiRequest(this ILogger logger, string method, string path,
            int statusCode, long durationMs)
        {
            var properties = new Dictionary<string, object>
            {
                ["Method"] = method,
                ["Path"] = path,
                ["StatusCode"] = statusCode,
                ["DurationMs"] = durationMs,
                ["Timestamp"] = DateTime.UtcNow
            };

            var level = statusCode >= 400 ? LogLevel.Warn : LogLevel.Info;
            logger.Log(level, $"API请求: {method} {path} - {statusCode} ({durationMs}ms)", properties);
        }

        /// <summary>
        /// 记录数据库操作日志
        /// </summary>
        public static void LogDatabase(this ILogger logger, string operation, string table,
            int affectedRows, long durationMs)
        {
            var properties = new Dictionary<string, object>
            {
                ["Operation"] = operation,
                ["Table"] = table,
                ["AffectedRows"] = affectedRows,
                ["DurationMs"] = durationMs,
                ["Timestamp"] = DateTime.UtcNow
            };

            var level = durationMs > 1000 ? LogLevel.Warn : LogLevel.Debug;
            logger.Log(level, $"数据库操作: {operation} {table} - 影响行数: {affectedRows} ({durationMs}ms)", properties);
        }

        private static string GetClientIp()
        {
            try
            {
                // 这里可以根据实际情况获取客户端IP
                return System.Net.Dns.GetHostName();
            }
            catch
            {
                return "Unknown";
            }
        }
    }
}