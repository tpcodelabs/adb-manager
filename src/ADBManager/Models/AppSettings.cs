using System.Collections.Generic;

namespace ADBManager.Models
{
    public class AppSettings
    {
        public string? LastAdbPath { get; set; }
        public string Language { get; set; } = "vi";
        public List<string> RecentIpHistory { get; set; } = new();
    }
}
