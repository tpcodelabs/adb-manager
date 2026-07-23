using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ADBManager.Models;

namespace ADBManager.Services
{
    public class AdbCommandResult
    {
        public string Command { get; set; } = string.Empty;
        public string Stdout { get; set; } = string.Empty;
        public string Stderr { get; set; } = string.Empty;
        public int ExitCode { get; set; }
        public bool IsSuccess => ExitCode == 0 && !Stderr.Contains("Failure [", StringComparison.OrdinalIgnoreCase);
        public string RawError => !string.IsNullOrWhiteSpace(Stderr) ? Stderr : Stdout;
    }

    public class AppPackageDetails
    {
        public string PackageName { get; set; } = string.Empty;
        public string ApkPath { get; set; } = "Chưa rõ";
        public string VersionName { get; set; } = "Chưa rõ";
        public string VersionCode { get; set; } = string.Empty;
    }

    public interface IAdbService
    {
        event EventHandler<AdbLogEntry>? OnLogAdded;

        Task<AdbCommandResult> RunAdbAsync(string adbPath, IEnumerable<string> args, CancellationToken ct = default);
        Task<List<AdbDevice>> GetDevicesAsync(string adbPath);
        Task<AdbCommandResult> ConnectDeviceAsync(string adbPath, string ipPort);
        Task<AdbCommandResult> DisconnectDeviceAsync(string adbPath, string ipPort);
        Task<AdbCommandResult> PairDeviceAsync(string adbPath, string ipPort, string pairingCode);
        Task<List<AppPackage>> GetPackagesAsync(string adbPath, string serial, AppFilterType filter);
        Task<Dictionary<string, string>> GetPackagesVersionCodesAsync(string adbPath, string serial);
        Task<AppPackageDetails> GetPackageDetailsAsync(string adbPath, string serial, string packageName);
        Task<AdbCommandResult> UninstallUserAppAsync(string adbPath, string serial, string packageName);
        Task<AdbCommandResult> UninstallSystemAppAsync(string adbPath, string serial, string packageName);
        Task<AdbCommandResult> RestoreSystemAppAsync(string adbPath, string serial, string packageName);
        Task<AdbCommandResult> InstallApkAsync(string adbPath, string serial, string apkPath);
        Task<DeviceInfoData> GetDeviceInfoAsync(string adbPath, string serial);
        Task<List<FileItem>> GetDirectoryFilesAsync(string adbPath, string serial, string path);
        Task<AdbCommandResult> PullFileAsync(string adbPath, string serial, string remotePath, string localPath);
    }
}
