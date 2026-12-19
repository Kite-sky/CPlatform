using System;
using System.Collections.Generic;
using System.Text;

namespace Platform.Core.Logger
{
    /// <summary>
    /// 日志统计信息
    /// </summary>
    public class LogStatistics
    {
        public int TotalLogs { get; set; }
        public int TraceCount { get; set; }
        public int DebugCount { get; set; }
        public int InfoCount { get; set; }
        public int WarnCount { get; set; }
        public int ErrorCount { get; set; }
        public int FatalCount { get; set; }

        public double ErrorPercentage => TotalLogs > 0 ? (ErrorCount + FatalCount) * 100.0 / TotalLogs : 0;

        public override string ToString()
        {
            return $"总计: {TotalLogs}, 错误: {ErrorCount}, 警告: {WarnCount}, 信息: {InfoCount}, 错误率: {ErrorPercentage:F2}%";
        }
    }
}
