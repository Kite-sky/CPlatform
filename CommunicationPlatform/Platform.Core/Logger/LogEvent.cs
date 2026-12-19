namespace Platform.Core.Logger
{
    public class LogEvent
    {
        public DateTime Timestamp { get; set; }
        public LogLevel Level { get; set; }
        public string? LoggerName { get; set; }
        public string? Message { get; set; }
        public Exception? Exception { get; set; }
        public string? MachineName { get; set; }
        public string? ThreadId { get; set; }
        public string FormattedTime => Timestamp.ToString("yyyy-MM-dd HH:mm:ss.fff");

        public override string ToString()
        {
            return $"{FormattedTime} [{Level}] {LoggerName} - {Message}";
        }
    }
}