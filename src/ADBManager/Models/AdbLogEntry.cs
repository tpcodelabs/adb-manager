using System;

namespace ADBManager.Models
{
    public class AdbLogEntry
    {
        public DateTime Timestamp { get; set; } = DateTime.Now;
        public string Command { get; set; } = string.Empty;
        public string Stdout { get; set; } = string.Empty;
        public string Stderr { get; set; } = string.Empty;
        public int ExitCode { get; set; }
        public bool IsSuccess => ExitCode == 0;

        public string FormattedTime => Timestamp.ToString("HH:mm:ss");

        public string DisplaySummary => $"[{FormattedTime}] exit:{ExitCode} | {Command}";
    }
}
