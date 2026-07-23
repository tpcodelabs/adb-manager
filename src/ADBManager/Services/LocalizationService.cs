using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using ADBManager.Models;

namespace ADBManager.Services
{
    public class LocalizationService : ILocalizationService
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        public event EventHandler? OnLanguageChanged;

        private readonly ISettingsService _settingsService;
        private string _currentLanguage = "vi";

        public string CurrentLanguage
        {
            get => _currentLanguage;
            set => SetLanguage(value);
        }

        private static readonly Dictionary<string, Dictionary<string, string>> Translations = new(StringComparer.OrdinalIgnoreCase)
        {
            ["vi"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["AppTitle"] = "ADB Manager",
                ["AppSubtitle"] = "Android Debug Bridge Manager",
                ["AppFullTitle"] = "ADB Manager - Android Debug Bridge Manager",
                ["AdbStatusReady"] = "ADB sẵn sàng",
                ["AdbStatusSearching"] = "Đang tìm kiếm adb.exe...",
                ["AdbStatusNotFound"] = "Chưa tìm thấy adb.exe",
                ["AdbStatusVerifying"] = "Đang xác minh file adb.exe...",
                ["AdbStatusVerified"] = "ADB sẵn sàng (Xác minh thành công)",
                ["AdbStatusInvalid"] = "File đã chọn không phải adb.exe hợp lệ!",
                ["Settings"] = "⚙️ Cài đặt ADB",
                ["TabApps"] = "📱 Ứng dụng",
                ["TabWifi"] = "📶 Wi-Fi",
                ["TabDeviceInfo"] = "📊 Thông tin thiết bị",
                ["TabExplorer"] = "📁 Duyệt tệp",
                ["TabLogs"] = "📋 Nhật ký",
                ["TabSettings"] = "⚙️ Cài đặt",
                ["WifiScanTitle"] = "Quét & Kết nối Thiết bị Wi-Fi (mDNS)",
                ["WifiScanStart"] = "🔍 Quét thiết bị",
                ["WifiScanStop"] = "⏹ Dừng quét",
                ["WifiScanning"] = "Đang quét mDNS... ({0}s)",
                ["WifiFoundCount"] = "Tìm thấy {0} thiết bị Wi-Fi.",
                ["WifiNoDevices"] = "Không tìm thấy thiết bị nào qua mDNS.",
                ["WifiBadgePaired"] = "Wi-Fi · Paired",
                ["WifiBadgeNeedsPairing"] = "Cần pair",
                ["WifiBadgeLegacy"] = "Legacy ADB",
                ["WifiConnect"] = "Kết nối",
                ["WifiPair"] = "Pair",
                ["WifiConnecting"] = "Đang kết nối {0}...",
                ["WifiConnectSuccess"] = "Đã kết nối {0}!",
                ["WifiConnectFailed"] = "Kết nối thất bại: {0}",
                ["WifiPairingTitle"] = "Nhập mã Pair Wi-Fi",
                ["WifiPairingDesc"] = "Xem mã 6 chữ số trên điện thoại: Developer Options → Wireless debugging → Pair device with pairing code",
                ["WifiPairingSuccess"] = "Pair thành công! Đang tự động kết nối...",
                ["WifiPairingFailed"] = "Pair thất bại: {0}",
                ["WifiManualTitle"] = "🌐 Kết nối qua IP:port thủ công:",
                ["WifiNoMdnsGuide"] = "Bật Wireless Debugging trên Android: Vào Cài đặt nhà phát triển (Developer options) → Wireless debugging → Bật ON. Cả máy tính và điện thoại phải cùng kết nối một mạng Wi-Fi/LAN.",
                ["WifiLegacyScan"] = "🔎 Quét nâng cao ADB Port 5555 (Subnet Probe)",
                ["WifiLegacyConfirm"] = "Xác nhận quét dải mạng {0}.0/24? Thao tác này sẽ thử kết nối cổng 5555 trên 254 địa chỉ IP trong mạng nội bộ.",
                ["WifiLegacyProgress"] = "Đang quét dải subnet... {0}%",
                ["WifiContinuousMode"] = "🔁 Chế độ quét liên tục",
                ["WifiScanSubtitle"] = "Tìm kiếm tự động thiết bị Android đang quảng bá qua mDNS trong cùng mạng Wi-Fi/LAN",
                ["WifiContinuousToolTip"] = "Giữ việc quét mDNS mở liên tục thay vì tự ngắt sau 15 giây",
                ["ColDeviceInstance"] = "Thiết bị / Instance",
                ["ColIpPort"] = "IP : Port",
                ["ColServiceType"] = "Loại Service",
                ["ColActions"] = "Thao tác",
                ["WifiGuideTitle"] = "💡 Hướng dẫn bật Wireless Debugging trên Android:",
                ["WifiLegacyDesc"] = "Mặc định ADB Manager không tự quét toàn bộ IP trong LAN. Tùy chọn nâng cao này quét thử cổng 5555 (Legacy ADB) trong subnet chọn trước.",
                ["WifiSubnetLabel"] = "Subnet IP:",
                ["WifiSubnetToolTip"] = "Nhập 3 octet đầu của IP (ví dụ: 192.168.1)",
                ["WifiScanSubnetBtn"] = "🚀 Bắt đầu dò Subnet",
                ["DevicesTitle"] = "Danh sách thiết bị",
                ["IpPortLabel"] = "Kết nối qua IP:port",
                ["IpPortPlaceholder"] = "🌐 Nhập IP:port (vd 192.168.1.25:5555)",
                ["Connect"] = "Kết nối",
                ["Disconnect"] = "Ngắt kết nối",
                ["Refresh"] = "Tải lại",
                ["InstallApk"] = "📦 Cài đặt APK",
                ["FilterAll"] = "Tất cả ứng dụng",
                ["FilterUser"] = "Ứng dụng người dùng",
                ["FilterSystem"] = "Ứng dụng hệ thống",
                ["SearchPlaceholder"] = "🔍 Nhập tên package để tìm kiếm...",
                ["ColPackageName"] = "Tên Package",
                ["ColType"] = "Loại",
                ["ColVersion"] = "Phiên bản",
                ["ColStatus"] = "Bảo vệ / Gỡ",
                ["TypeUser"] = "Người dùng",
                ["TypeSystem"] = "Hệ thống",
                ["Unknown"] = "Chưa rõ",
                ["UninstallSelected"] = "🗑️ Gỡ ứng dụng đã chọn ({0})",
                ["UninstallSingle"] = "🗑️ Gỡ ứng dụng này",
                ["RestoreSystemApp"] = "↩️ Khôi phục",
                ["SelectAdbFile"] = "📂 Chọn adb.exe",
                ["AutoDetect"] = "🔍 Tìm lại tự động",
                ["OpenGuide"] = "🌐 Hướng dẫn cài Platform Tools",
                ["LanguageLabel"] = "Ngôn ngữ giao diện (Interface Language):",
                ["LangVietnamese"] = "Tiếng Việt 🇻🇳",
                ["LangEnglish"] = "English 🇬🇧",
                ["LangVietnameseDesc"] = "Giao diện Tiếng Việt",
                ["LangEnglishDesc"] = "English Interface",
                ["ClearLogs"] = "🗑️ Xóa nhật ký",
                ["LogTitle"] = "Nhật ký Lệnh ADB",
                ["LogTime"] = "Thời gian",
                ["LogCommand"] = "Lệnh",
                ["LogExitCode"] = "Exit Code",
                ["LogOutputDetails"] = "Chi tiết đầu ra (stdout & stderr):",
                ["DeviceConnected"] = "Đã kết nối",
                ["DeviceUnauthorized"] = "Chưa xác thực",
                ["DeviceOffline"] = "Ngoại tuyến",
                ["UnauthorizedWarningTitle"] = "⚠️ Chưa xác thực USB Debugging",
                ["UnauthorizedWarningDesc"] = "Vui lòng kiểm tra màn hình điện thoại và nhấn 'Cho phép USB Debugging'.",
                ["SelectPackagePrompt"] = "💡 Chọn một ứng dụng trong bảng danh sách phía trên để xem chi tiết & thực hiện gỡ / khôi phục.",
                ["SettingsTitle"] = "Cài đặt ADB (Android Debug Bridge)",
                ["CurrentPathLabel"] = "Đường dẫn adb.exe đang dùng:",
                ["ActionsTitle"] = "Thao tác cấu hình:",
                ["DetectionOrderTitle"] = "💡 Thứ tự tự động phát hiện adb.exe:",
                ["DetectionOrder1"] = "1. Đường dẫn đã lưu từ lần chọn trước đó của bạn.",
                ["DetectionOrder2"] = "2. Biến môi trường ANDROID_HOME và ANDROID_SDK_ROOT.",
                ["DetectionOrder3"] = "3. Thư mục mặc định: LocalAppData\\Android\\Sdk\\platform-tools\\adb.exe",
                ["DetectionOrder4"] = "4. Lệnh system PATH ('where adb').",
                ["ConfirmUninstallUserTitle"] = "Xác nhận gỡ ứng dụng",
                ["ConfirmUninstallSystemTitle"] = "⚠️ Xác nhận gỡ ứng dụng Hệ thống",
                ["ConfirmSystemWarningHeader"] = "⚠️ CẢNH BÁO NGUY HIỂM",
                ["ConfirmSystemWarningDesc"] = "Đây là ứng dụng hệ thống. Lệnh sẽ chạy 'pm uninstall --user 0'. Việc gỡ ứng dụng hệ thống có thể gây ảnh hưởng đến sự ổn định của hệ điều hành trên thiết bị!",
                ["ConfirmUnderstandRisk"] = "Tôi hiểu rủi ro khi gỡ ứng dụng hệ thống này",
                ["BtnCancel"] = "Hủy bỏ",
                ["BtnConfirmUninstall"] = "Gỡ ứng dụng",
                ["ApkPathLabel"] = "Đường dẫn APK: ",
                // Dynamic Status Strings
                ["BlacklistInvalidName"] = "Tên package không hợp lệ",
                ["BlacklistCoreSystemApp"] = "Ứng dụng hệ thống cốt lõi (Khóa bảo vệ để tránh hỏng thiết bị)",
                ["BlacklistKeywordMatch"] = "Gói quan trọng chứa từ khóa '{0}' (Khóa bảo vệ hệ thống)",
                ["ScanningDevices"] = "Đang quét danh sách thiết bị...",
                ["NoDevicesConnected"] = "Không có thiết bị nào đang kết nối.",
                ["FoundDevicesCount"] = "Đã tìm thấy {0} thiết bị.",
                ["ErrorLoadDevices"] = "Lỗi khi tải danh sách thiết bị: {0}",
                ["ConnectingTo"] = "Đang kết nối tới {0}...",
                ["ConnectSuccess"] = "Kết nối thành công tới {0}!",
                ["ConnectFailed"] = "Kết nối thất bại: {0}",
                ["ConnectError"] = "Lỗi kết nối: {0}",
                ["DisconnectingFrom"] = "Đang ngắt kết nối {0}...",
                ["DisconnectSuccess"] = "Đã ngắt kết nối.",
                ["DisconnectFailed"] = "Ngắt kết nối thất bại: {0}",
                ["DisconnectError"] = "Lỗi ngắt kết nối: {0}",
                ["NoValidDeviceSelected"] = "Chưa chọn thiết bị hợp lệ.",
                ["LoadingPackages"] = "Đang tải danh sách ứng dụng...",
                ["NoMatchingPackagesFound"] = "Không tìm thấy ứng dụng nào phù hợp.",
                ["LoadedPackagesCount"] = "Đã tải {0} ứng dụng ({1}).",
                ["ErrorLoadPackages"] = "Lỗi khi tải ứng dụng: {0}",
                ["UninstallingSelectedCount"] = "Đang gỡ {0} ứng dụng đã chọn...",
                ["UninstallingPackage"] = "Đang gỡ {0}...",
                ["UninstallSuccessCount"] = "Đã gỡ thành công {0}/{1} ứng dụng.",
                ["ErrorUninstallMultiple"] = "Lỗi khi gỡ nhiều ứng dụng: {0}",
                ["BlacklistedPackageCannotUninstall"] = "Ứng dụng bị khóa không thể gỡ: {0}",
                ["UninstallingApp"] = "Đang gỡ ứng dụng {0}...",
                ["UninstallSuccessApp"] = "Đã gỡ thành công ứng dụng {0}.",
                ["UninstallFailedApp"] = "Gỡ ứng dụng thất bại: {0}",
                ["UninstallErrorApp"] = "Lỗi trong quá trình gỡ: {0}",
                ["RestoringSystemApp"] = "Đang khôi phục ứng dụng hệ thống {0}...",
                ["RestoreSuccessApp"] = "Đã khôi phục thành công ứng dụng {0}.",
                ["RestoreFailedApp"] = "Khôi phục thất bại: {0}",
                ["RestoreErrorApp"] = "Lỗi khôi phục: {0}",
                ["SelectApkFileTitle"] = "Chọn file APK để cài đặt",
                ["ApkFileFilter"] = "Gói ứng dụng Android (*.apk)|*.apk|Tất cả tệp (*.*)|*.*",
                ["InstallingApkFrom"] = "Đang cài đặt ứng dụng từ {0}...",
                ["InstallApkSuccess"] = "Cài đặt ứng dụng {0} thành công!",
                ["InstallApkFailed"] = "Cài đặt ứng dụng thất bại: {0}",
                ["InstallApkError"] = "Lỗi khi cài đặt APK: {0}",

                // Device Info
                ["DeviceInfoTitle"] = "Thông tin Phần cứng & Hệ thống",
                ["CardHardware"] = "⚡ Phần cứng & Chipset",
                ["CardSystem"] = "🤖 Hệ điều hành & Hệ thống",
                ["CardMemory"] = "📊 Bộ nhớ RAM",
                ["CardStorage"] = "💾 Bộ nhớ trong (Storage)",
                ["CardBattery"] = "🔋 Thông tin Pin",
                ["Manufacturer"] = "Nhà sản xuất",
                ["Model"] = "Model thiết bị",
                ["Chipset"] = "Vi xử lý (SoC)",
                ["CpuArch"] = "Kiến trúc CPU",
                ["AndroidVersion"] = "Phiên bản Android",
                ["SdkLevel"] = "API Level (SDK)",
                ["Serial"] = "Số Seri",
                ["TotalRam"] = "Tổng RAM",
                ["AvailableRam"] = "RAM Trống",
                ["UsedRam"] = "RAM Đã dùng",
                ["TotalStorage"] = "Tổng dung lượng",
                ["AvailableStorage"] = "Dung lượng trống",
                ["UsedStorage"] = "Đã sử dụng",
                ["BatteryLevel"] = "Mức pin",
                ["BatteryStatus"] = "Trạng thái pin",
                ["BatteryTemp"] = "Nhiệt độ",
                ["BatteryVoltage"] = "Điện áp",
                ["LoadingDeviceInfo"] = "Đang tải thông tin thiết bị...",
                ["NoDeviceSelectedInfo"] = "Vui lòng chọn một thiết bị đang kết nối để xem thông tin.",

                // Explorer
                ["ExplorerTitle"] = "Trình duyệt Tệp tin Thiết bị",
                ["AddressPath"] = "Đường dẫn:",
                ["GoUp"] = "⬆ Lên thư mục cha",
                ["HomeFolder"] = "🏠 Internal Storage (/sdcard)",
                ["RootFolder"] = "📁 System Root (/)",
                ["ColFileName"] = "Tên Tệp / Thư mục",
                ["ColFileSize"] = "Kích thước",
                ["ColFileType"] = "Loại",
                ["ColFileDate"] = "Ngày sửa đổi",
                ["ColFilePermissions"] = "Quyền",
                ["FolderType"] = "Thư mục",
                ["FileType"] = "Tệp tin",
                ["LoadingFiles"] = "Đang tải danh sách tệp tin...",
                ["EmptyDirectory"] = "Thư mục trống",
                ["ErrorLoadingExplorer"] = "Lỗi khi tải danh sách tệp: {0}",
                ["SaveToPc"] = "📥 Lưu tệp về PC/Laptop",
                ["SavingFileToPc"] = "Đang lưu tệp {0} về PC/Laptop...",
                ["SaveFileSuccess"] = "Đã lưu thành công {0} về PC!",
                ["SaveFileError"] = "Lỗi khi lưu tệp: {0}"
            },
            ["en"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["AppTitle"] = "ADB Manager",
                ["AppSubtitle"] = "Android Debug Bridge Manager",
                ["AppFullTitle"] = "ADB Manager - Android Debug Bridge Manager",
                ["AdbStatusReady"] = "ADB Ready",
                ["AdbStatusSearching"] = "Searching for adb.exe...",
                ["AdbStatusNotFound"] = "adb.exe Not Found",
                ["AdbStatusVerifying"] = "Verifying adb.exe file...",
                ["AdbStatusVerified"] = "ADB Ready (Verified successfully)",
                ["AdbStatusInvalid"] = "Selected file is not a valid adb.exe!",
                ["Settings"] = "⚙️ ADB Settings",
                ["TabApps"] = "📱 Applications",
                ["TabWifi"] = "📶 Wi-Fi",
                ["TabDeviceInfo"] = "📊 Device Info",
                ["TabExplorer"] = "📁 File Explorer",
                ["TabLogs"] = "📋 Activity Logs",
                ["TabSettings"] = "⚙️ Settings",
                ["WifiScanTitle"] = "Scan & Connect Wi-Fi Devices (mDNS)",
                ["WifiScanStart"] = "🔍 Scan Devices",
                ["WifiScanStop"] = "⏹ Stop Scan",
                ["WifiScanning"] = "Scanning mDNS... ({0}s)",
                ["WifiFoundCount"] = "Found {0} Wi-Fi devices.",
                ["WifiNoDevices"] = "No devices found via mDNS.",
                ["WifiBadgePaired"] = "Wi-Fi · Paired",
                ["WifiBadgeNeedsPairing"] = "Needs Pairing",
                ["WifiBadgeLegacy"] = "Legacy ADB",
                ["WifiConnect"] = "Connect",
                ["WifiPair"] = "Pair",
                ["WifiConnecting"] = "Connecting to {0}...",
                ["WifiConnectSuccess"] = "Connected to {0}!",
                ["WifiConnectFailed"] = "Connection failed: {0}",
                ["WifiPairingTitle"] = "Enter Pairing Code",
                ["WifiPairingDesc"] = "Enter the 6-digit code shown on phone: Developer options → Wireless debugging → Pair device with pairing code",
                ["WifiPairingSuccess"] = "Paired successfully! Connecting automatically...",
                ["WifiPairingFailed"] = "Pairing failed: {0}",
                ["WifiManualTitle"] = "🌐 Connect via IP:port manually:",
                ["WifiNoMdnsGuide"] = "Enable Wireless Debugging on Android: Go to Developer options → Wireless debugging → Turn ON. Computer and phone must be connected to the same Wi-Fi network.",
                ["WifiLegacyScan"] = "🔎 Advanced Scan ADB Port 5555 (Subnet Probe)",
                ["WifiLegacyConfirm"] = "Confirm scan network range {0}.0/24? This will probe port 5555 across 254 local IP addresses.",
                ["WifiLegacyProgress"] = "Scanning subnet range... {0}%",
                ["WifiContinuousMode"] = "🔁 Continuous Mode",
                ["WifiScanSubtitle"] = "Auto-discover Android devices broadcasting via mDNS on the same Wi-Fi/LAN network",
                ["WifiContinuousToolTip"] = "Keep mDNS scanning running continuously instead of auto-stopping after 15 seconds",
                ["ColDeviceInstance"] = "Device / Instance",
                ["ColIpPort"] = "IP : Port",
                ["ColServiceType"] = "Service Type",
                ["ColActions"] = "Actions",
                ["WifiGuideTitle"] = "💡 Wireless Debugging Setup Guide for Android:",
                ["WifiLegacyDesc"] = "By default ADB Manager does not scan all LAN IPs. This advanced option probes port 5555 (Legacy ADB) across the chosen subnet.",
                ["WifiSubnetLabel"] = "Subnet IP:",
                ["WifiSubnetToolTip"] = "Enter first 3 octets of IP (e.g. 192.168.1)",
                ["WifiScanSubnetBtn"] = "🚀 Probe Subnet",
                ["DevicesTitle"] = "Device List",
                ["IpPortLabel"] = "Connect via IP:port",
                ["IpPortPlaceholder"] = "🌐 Enter IP:port (e.g. 192.168.1.25:5555)",
                ["Connect"] = "Connect",
                ["Disconnect"] = "Disconnect",
                ["Refresh"] = "Refresh",
                ["InstallApk"] = "📦 Install APK",
                ["FilterAll"] = "All Applications",
                ["FilterUser"] = "User Applications",
                ["FilterSystem"] = "System Applications",
                ["SearchPlaceholder"] = "🔍 Search package name...",
                ["ColPackageName"] = "Package Name",
                ["ColType"] = "Type",
                ["ColVersion"] = "Version",
                ["ColStatus"] = "Protection / Uninstall",
                ["TypeUser"] = "User",
                ["TypeSystem"] = "System",
                ["Unknown"] = "Unknown",
                ["UninstallSelected"] = "🗑️ Uninstall Selected ({0})",
                ["UninstallSingle"] = "🗑️ Uninstall Package",
                ["RestoreSystemApp"] = "↩️ Restore App",
                ["SelectAdbFile"] = "📂 Select adb.exe",
                ["AutoDetect"] = "🔍 Auto-Detect",
                ["OpenGuide"] = "🌐 Platform Tools Guide",
                ["LanguageLabel"] = "Language:",
                ["LangVietnamese"] = "Tiếng Việt 🇻🇳",
                ["LangEnglish"] = "English 🇬🇧",
                ["LangVietnameseDesc"] = "Vietnamese Interface",
                ["LangEnglishDesc"] = "English Interface",
                ["ClearLogs"] = "🗑️ Clear Logs",
                ["LogTitle"] = "ADB Command Logs",
                ["LogTime"] = "Timestamp",
                ["LogCommand"] = "Command",
                ["LogExitCode"] = "Exit Code",
                ["LogOutputDetails"] = "Output Details (stdout & stderr):",
                ["DeviceConnected"] = "Connected",
                ["DeviceUnauthorized"] = "Unauthorized",
                ["DeviceOffline"] = "Offline",
                ["UnauthorizedWarningTitle"] = "⚠️ USB Debugging Unauthorized",
                ["UnauthorizedWarningDesc"] = "Please check your phone screen and tap 'Allow USB Debugging'.",
                ["SelectPackagePrompt"] = "💡 Select an application from the table above to view details & perform uninstall / restore.",
                ["SettingsTitle"] = "ADB Settings (Android Debug Bridge)",
                ["CurrentPathLabel"] = "Currently used adb.exe path:",
                ["ActionsTitle"] = "Configuration Actions:",
                ["DetectionOrderTitle"] = "💡 Auto-detection priority order:",
                ["DetectionOrder1"] = "1. Saved path from your previous selection.",
                ["DetectionOrder2"] = "2. ANDROID_HOME and ANDROID_SDK_ROOT environment variables.",
                ["DetectionOrder3"] = "3. Popular default path: LocalAppData\\Android\\Sdk\\platform-tools\\adb.exe",
                ["DetectionOrder4"] = "4. System PATH command ('where adb').",
                ["ConfirmUninstallUserTitle"] = "Confirm Uninstall Application",
                ["ConfirmUninstallSystemTitle"] = "⚠️ Confirm System App Uninstall",
                ["ConfirmSystemWarningHeader"] = "⚠️ DANGER WARNING",
                ["ConfirmSystemWarningDesc"] = "This is a system application. The command will run 'pm uninstall --user 0'. Removing system apps may impact OS stability!",
                ["ConfirmUnderstandRisk"] = "I understand the risks of removing this system application",
                ["BtnCancel"] = "Cancel",
                ["BtnConfirmUninstall"] = "Uninstall",
                ["ApkPathLabel"] = "APK Path: ",
                // Dynamic Status Strings
                ["BlacklistInvalidName"] = "Invalid package name",
                ["BlacklistCoreSystemApp"] = "Core system application (Locked to prevent device damage)",
                ["BlacklistKeywordMatch"] = "Critical package containing keyword '{0}' (System protected)",
                ["ScanningDevices"] = "Scanning device list...",
                ["NoDevicesConnected"] = "No devices connected.",
                ["FoundDevicesCount"] = "Found {0} device(s).",
                ["ErrorLoadDevices"] = "Error loading device list: {0}",
                ["ConnectingTo"] = "Connecting to {0}...",
                ["ConnectSuccess"] = "Successfully connected to {0}!",
                ["ConnectFailed"] = "Connection failed: {0}",
                ["ConnectError"] = "Connection error: {0}",
                ["DisconnectingFrom"] = "Disconnecting from {0}...",
                ["DisconnectSuccess"] = "Disconnected successfully.",
                ["DisconnectFailed"] = "Disconnection failed: {0}",
                ["DisconnectError"] = "Disconnection error: {0}",
                ["NoValidDeviceSelected"] = "No valid device selected.",
                ["LoadingPackages"] = "Loading application list...",
                ["NoMatchingPackagesFound"] = "No matching applications found.",
                ["LoadedPackagesCount"] = "Loaded {0} application(s) ({1}).",
                ["ErrorLoadPackages"] = "Error loading applications: {0}",
                ["UninstallingSelectedCount"] = "Uninstalling {0} selected application(s)...",
                ["UninstallingPackage"] = "Uninstalling {0}...",
                ["UninstallSuccessCount"] = "Successfully uninstalled {0}/{1} application(s).",
                ["ErrorUninstallMultiple"] = "Error uninstalling multiple applications: {0}",
                ["BlacklistedPackageCannotUninstall"] = "Protected application cannot be uninstalled: {0}",
                ["UninstallingApp"] = "Uninstalling application {0}...",
                ["UninstallSuccessApp"] = "Successfully uninstalled application {0}.",
                ["UninstallFailedApp"] = "Failed to uninstall application: {0}",
                ["UninstallErrorApp"] = "Error during uninstallation: {0}",
                ["RestoringSystemApp"] = "Restoring system application {0}...",
                ["RestoreSuccessApp"] = "Successfully restored application {0}.",
                ["RestoreFailedApp"] = "Restore failed: {0}",
                ["RestoreErrorApp"] = "Restore error: {0}",
                ["SelectApkFileTitle"] = "Select APK File to Install",
                ["ApkFileFilter"] = "Android Package (*.apk)|*.apk|All Files (*.*)|*.*",
                ["TabApps"] = "📱 Applications",
                ["TabDeviceInfo"] = "📊 Device Info",
                ["TabExplorer"] = "📁 Explorer",
                ["TabLogs"] = "📋 Logs",
                ["TabSettings"] = "⚙️ Settings",
                ["InstallingApkFrom"] = "Installing application from {0}...",
                ["InstallApkSuccess"] = "Successfully installed application {0}!",
                ["InstallApkFailed"] = "Application installation failed: {0}",
                ["InstallApkError"] = "Error installing APK: {0}",

                // Device Info
                ["DeviceInfoTitle"] = "Hardware & System Information",
                ["CardHardware"] = "⚡ Hardware & Chipset",
                ["CardSystem"] = "🤖 OS & Android System",
                ["CardMemory"] = "📊 RAM Memory",
                ["CardStorage"] = "💾 Internal Storage",
                ["CardBattery"] = "🔋 Battery Status",
                ["Manufacturer"] = "Manufacturer",
                ["Model"] = "Device Model",
                ["Chipset"] = "SoC / Chipset",
                ["CpuArch"] = "CPU Architecture",
                ["AndroidVersion"] = "Android Version",
                ["SdkLevel"] = "SDK Level (API)",
                ["Serial"] = "Serial Number",
                ["TotalRam"] = "Total RAM",
                ["AvailableRam"] = "Available RAM",
                ["UsedRam"] = "Used RAM",
                ["TotalStorage"] = "Total Storage",
                ["AvailableStorage"] = "Free Storage",
                ["UsedStorage"] = "Used Storage",
                ["BatteryLevel"] = "Battery Level",
                ["BatteryStatus"] = "Battery Status",
                ["BatteryTemp"] = "Temperature",
                ["BatteryVoltage"] = "Voltage",
                ["LoadingDeviceInfo"] = "Loading device specifications...",
                ["NoDeviceSelectedInfo"] = "Please select an online device to view specifications.",

                // Explorer
                ["ExplorerTitle"] = "Device File Explorer",
                ["AddressPath"] = "Path:",
                ["GoUp"] = "⬆ Parent Directory",
                ["HomeFolder"] = "🏠 Internal Storage (/sdcard)",
                ["RootFolder"] = "📁 System Root (/)",
                ["ColFileName"] = "Name",
                ["ColFileSize"] = "Size",
                ["ColFileType"] = "Type",
                ["ColFileDate"] = "Date Modified",
                ["ColFilePermissions"] = "Permissions",
                ["FolderType"] = "Folder",
                ["FileType"] = "File",
                ["LoadingFiles"] = "Loading directory contents...",
                ["EmptyDirectory"] = "Directory is empty",
                ["ErrorLoadingExplorer"] = "Error loading directory contents: {0}",
                ["SaveToPc"] = "📥 Save File to PC/Laptop",
                ["SavingFileToPc"] = "Saving file {0} to PC/Laptop...",
                ["SaveFileSuccess"] = "Successfully saved {0} to PC!",
                ["SaveFileError"] = "Error saving file: {0}"
            }
        };

        public LocalizationService(ISettingsService settingsService)
        {
            _settingsService = settingsService;
            var settings = _settingsService.LoadSettings();
            if (!string.IsNullOrWhiteSpace(settings.Language) && Translations.ContainsKey(settings.Language))
            {
                _currentLanguage = settings.Language.ToLowerInvariant();
            }
        }

        public string this[string key]
        {
            get
            {
                if (Translations.TryGetValue(_currentLanguage, out var dict) && dict.TryGetValue(key, out var val))
                {
                    return val;
                }
                // Fallback to Vietnamese
                if (Translations["vi"].TryGetValue(key, out var defaultVal))
                {
                    return defaultVal;
                }
                return key;
            }
        }

        public string GetString(string key, params object[] args)
        {
            string template = this[key];
            try
            {
                return string.Format(template, args);
            }
            catch
            {
                return template;
            }
        }

        public void SetLanguage(string langCode)
        {
            if (string.IsNullOrWhiteSpace(langCode)) return;
            string code = langCode.Trim().ToLowerInvariant();
            if (code != _currentLanguage && Translations.ContainsKey(code))
            {
                _currentLanguage = code;

                // Save to user settings
                var settings = _settingsService.LoadSettings();
                settings.Language = code;
                _ = _settingsService.SaveSettingsAsync(settings);

                OnPropertyChanged(string.Empty); // Notifies all indexers
                OnLanguageChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
