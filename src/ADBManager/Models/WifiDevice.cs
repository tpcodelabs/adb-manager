using System;
using ADBManager.Services;

namespace ADBManager.Models
{
    public enum MdnsServiceType
    {
        AdbTlsConnect,
        AdbTlsPairing,
        AdbLegacy
    }

    public class WifiDevice
    {
        public string InstanceName { get; set; } = string.Empty;
        public string ServiceName { get; set; } = string.Empty; // e.g. _adb-tls-connect._tcp
        public MdnsServiceType ServiceType { get; set; } = MdnsServiceType.AdbTlsConnect;
        
        public string IpAddress { get; set; } = string.Empty;
        public int Port { get; set; }
        public string Serial { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        
        public string IpPort => !string.IsNullOrEmpty(IpAddress) && Port > 0 ? $"{IpAddress}:{Port}" : string.Empty;
        public string DisplayName => !string.IsNullOrWhiteSpace(Model) ? Model : (!string.IsNullOrWhiteSpace(InstanceName) ? InstanceName : IpPort);
        
        public bool IsPaired => ServiceType == MdnsServiceType.AdbTlsConnect;
        public bool NeedsPairing => ServiceType == MdnsServiceType.AdbTlsPairing;

        public ILocalizationService? Loc { get; set; }

        public string ServiceTypeLabel => ServiceType switch
        {
            MdnsServiceType.AdbTlsConnect => "_adb-tls-connect._tcp",
            MdnsServiceType.AdbTlsPairing => "_adb-tls-pairing._tcp",
            MdnsServiceType.AdbLegacy => "_adb._tcp (legacy)",
            _ => ServiceName
        };

        public string BadgeLabel => Loc != null
            ? ServiceType switch
            {
                MdnsServiceType.AdbTlsConnect => Loc["WifiBadgePaired"],
                MdnsServiceType.AdbTlsPairing => Loc["WifiBadgeNeedsPairing"],
                MdnsServiceType.AdbLegacy => Loc["WifiBadgeLegacy"],
                _ => ServiceType.ToString()
            }
            : ServiceType switch
            {
                MdnsServiceType.AdbTlsConnect => "Wi-Fi · Paired",
                MdnsServiceType.AdbTlsPairing => "Cần pair",
                MdnsServiceType.AdbLegacy => "Legacy ADB",
                _ => ServiceType.ToString()
            };

        public string BadgeBackground => ServiceType switch
        {
            MdnsServiceType.AdbTlsConnect => "#D1FAE5", // Soft Green
            MdnsServiceType.AdbTlsPairing => "#FEF3C7", // Soft Amber
            MdnsServiceType.AdbLegacy => "#E2E8F0",    // Soft Gray
            _ => "#E2E8F0"
        };

        public string BadgeForeground => ServiceType switch
        {
            MdnsServiceType.AdbTlsConnect => "#059669",
            MdnsServiceType.AdbTlsPairing => "#D97706",
            MdnsServiceType.AdbLegacy => "#475569",
            _ => "#475569"
        };
    }
}
