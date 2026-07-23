using System;

namespace ADBManager.Models
{
    public class DeviceInfoData
    {
        public string Manufacturer { get; set; } = "Chưa rõ";
        public string Model { get; set; } = "Chưa rõ";
        public string Chipset { get; set; } = "Chưa rõ";
        public string CpuArch { get; set; } = "Chưa rõ";
        public string AndroidVersion { get; set; } = "Chưa rõ";
        public string SdkLevel { get; set; } = "Chưa rõ";
        public string Serial { get; set; } = "Chưa rõ";

        public long TotalRamBytes { get; set; }
        public long AvailableRamBytes { get; set; }
        public double RamPercentage => TotalRamBytes > 0 
            ? Math.Round((double)(TotalRamBytes - AvailableRamBytes) / TotalRamBytes * 100, 1) 
            : 0;

        public string TotalRamFormatted => FormatBytes(TotalRamBytes);
        public string AvailableRamFormatted => FormatBytes(AvailableRamBytes);
        public string UsedRamFormatted => FormatBytes(Math.Max(0, TotalRamBytes - AvailableRamBytes));

        public long TotalStorageBytes { get; set; }
        public long AvailableStorageBytes { get; set; }
        public double StoragePercentage => TotalStorageBytes > 0 
            ? Math.Round((double)(TotalStorageBytes - AvailableStorageBytes) / TotalStorageBytes * 100, 1) 
            : 0;

        public string TotalStorageFormatted => FormatBytes(TotalStorageBytes);
        public string AvailableStorageFormatted => FormatBytes(AvailableStorageBytes);
        public string UsedStorageFormatted => FormatBytes(Math.Max(0, TotalStorageBytes - AvailableStorageBytes));

        public int BatteryLevel { get; set; }
        public string BatteryStatus { get; set; } = "Chưa rõ";
        public string BatteryTemp { get; set; } = "Chưa rõ";
        public string BatteryVoltage { get; set; } = "Chưa rõ";

        public static string FormatBytes(long bytes)
        {
            if (bytes <= 0) return "0 B";
            string[] suf = { "B", "KB", "MB", "GB", "TB" };
            int place = Convert.ToInt32(Math.Floor(Math.Log(bytes, 1024)));
            place = Math.Clamp(place, 0, suf.Length - 1);
            double num = Math.Round(bytes / Math.Pow(1024, place), 1);
            return $"{num} {suf[place]}";
        }
    }
}
