using ADBManager.Services;

namespace ADBManager.Models
{
    public class AdbDevice
    {
        public string Serial { get; set; } = string.Empty;
        public string State { get; set; } = "unknown";
        public string Model { get; set; } = string.Empty;
        public string Product { get; set; } = string.Empty;
        public string DeviceCode { get; set; } = string.Empty;
        public string TransportId { get; set; } = string.Empty;
        public ILocalizationService? Loc { get; set; }

        public bool IsOnline => string.Equals(State, "device", System.StringComparison.OrdinalIgnoreCase);
        public bool IsUnauthorized => string.Equals(State, "unauthorized", System.StringComparison.OrdinalIgnoreCase);
        public bool IsOffline => string.Equals(State, "offline", System.StringComparison.OrdinalIgnoreCase);

        /// <summary>WiFi if serial looks like an IP:port address (e.g. 192.168.1.5:5555)</summary>
        public bool IsWifi => Serial.Contains('.') || Serial.Contains(':');

        public string ConnectionIcon => IsWifi ? "📶" : "🔌";
        public string ConnectionType => IsWifi ? "Wi-Fi" : "USB";

        public string DisplayName => !string.IsNullOrWhiteSpace(Model) ? Model : Serial;


        public string StatusLabel => Loc != null
            ? State.ToLowerInvariant() switch
            {
                "device" => Loc["DeviceConnected"],
                "unauthorized" => Loc["DeviceUnauthorized"],
                "offline" => Loc["DeviceOffline"],
                _ => State
            }
            : State.ToLowerInvariant() switch
            {
                "device" => "Đã kết nối",
                "unauthorized" => "Chưa xác thực",
                "offline" => "Ngoại tuyến",
                _ => State
            };
    }
}
