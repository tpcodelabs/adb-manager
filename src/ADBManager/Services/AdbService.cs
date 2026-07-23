using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using ADBManager.Models;

namespace ADBManager.Services
{
    public class AdbService : IAdbService
    {
        public event EventHandler<AdbLogEntry>? OnLogAdded;

        public async Task<AdbCommandResult> RunAdbAsync(string adbPath, IEnumerable<string> args, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(adbPath) || !File.Exists(adbPath))
            {
                var failResult = new AdbCommandResult
                {
                    Command = $"adb {string.Join(" ", args)}",
                    Stderr = "Đường dẫn adb.exe không tồn tại hoặc chưa được chọn.",
                    ExitCode = -1
                };
                LogResult(failResult);
                return failResult;
            }

            var argList = args.ToList();
            string commandText = $"adb {string.Join(" ", argList)}";

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = adbPath,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                foreach (var arg in argList)
                {
                    psi.ArgumentList.Add(arg);
                }

                using var process = new Process { StartInfo = psi };
                process.Start();

                var stdoutTask = process.StandardOutput.ReadToEndAsync(ct);
                var stderrTask = process.StandardError.ReadToEndAsync(ct);

                await Task.WhenAll(stdoutTask, stderrTask);
                await process.WaitForExitAsync(ct);

                string stdout = await stdoutTask;
                string stderr = await stderrTask;

                var result = new AdbCommandResult
                {
                    Command = commandText,
                    Stdout = stdout,
                    Stderr = stderr,
                    ExitCode = process.ExitCode
                };

                LogResult(result);
                return result;
            }
            catch (Exception ex)
            {
                var exResult = new AdbCommandResult
                {
                    Command = commandText,
                    Stderr = $"Lỗi khi thực thi lệnh ADB: {ex.Message}",
                    ExitCode = -99
                };
                LogResult(exResult);
                return exResult;
            }
        }

        public async Task<List<AdbDevice>> GetDevicesAsync(string adbPath)
        {
            var result = await RunAdbAsync(adbPath, new[] { "devices", "-l" });
            var devices = ParseDevicesOutput(result.Stdout);
            return devices;
        }

        public static List<AdbDevice> ParseDevicesOutput(string output)
        {
            var devices = new List<AdbDevice>();
            if (string.IsNullOrWhiteSpace(output)) return devices;

            string[] lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var rawLine in lines)
            {
                string line = rawLine.Trim();
                if (line.StartsWith("List of devices attached", StringComparison.OrdinalIgnoreCase))
                    continue;

                string[] parts = Regex.Split(line, @"\s+");
                if (parts.Length < 2) continue;

                string serial = parts[0];
                string state = parts[1];

                string model = string.Empty;
                string product = string.Empty;
                string deviceCode = string.Empty;
                string transportId = string.Empty;

                for (int i = 2; i < parts.Length; i++)
                {
                    string p = parts[i];
                    if (p.StartsWith("model:", StringComparison.OrdinalIgnoreCase))
                    {
                        model = p.Substring(6).Replace("_", " ");
                    }
                    else if (p.StartsWith("product:", StringComparison.OrdinalIgnoreCase))
                    {
                        product = p.Substring(8);
                    }
                    else if (p.StartsWith("device:", StringComparison.OrdinalIgnoreCase))
                    {
                        deviceCode = p.Substring(7);
                    }
                    else if (p.StartsWith("transport_id:", StringComparison.OrdinalIgnoreCase))
                    {
                        transportId = p.Substring(13);
                    }
                }

                devices.Add(new AdbDevice
                {
                    Serial = serial,
                    State = state,
                    Model = model,
                    Product = product,
                    DeviceCode = deviceCode,
                    TransportId = transportId
                });
            }

            return devices;
        }

        public async Task<AdbCommandResult> ConnectDeviceAsync(string adbPath, string ipPort)
        {
            if (string.IsNullOrWhiteSpace(ipPort))
            {
                return new AdbCommandResult
                {
                    Command = "adb connect",
                    Stderr = "Vui lòng nhập địa chỉ IP:port (ví dụ 192.168.1.25:5555).",
                    ExitCode = -1
                };
            }

            string cleanedIpPort = ipPort.Trim();
            if (!Regex.IsMatch(cleanedIpPort, @"^[\w\.\-]+:\d+$"))
            {
                return new AdbCommandResult
                {
                    Command = $"adb connect {cleanedIpPort}",
                    Stderr = "Định dạng IP:port không hợp lệ. Ví dụ đúng: 192.168.1.25:5555",
                    ExitCode = -1
                };
            }

            return await RunAdbAsync(adbPath, new[] { "connect", cleanedIpPort });
        }

        public async Task<AdbCommandResult> DisconnectDeviceAsync(string adbPath, string ipPort)
        {
            if (string.IsNullOrWhiteSpace(ipPort))
            {
                return await RunAdbAsync(adbPath, new[] { "disconnect" });
            }

            string cleanedIpPort = ipPort.Trim();
            return await RunAdbAsync(adbPath, new[] { "disconnect", cleanedIpPort });
        }

        public async Task<List<AppPackage>> GetPackagesAsync(string adbPath, string serial, AppFilterType filter)
        {
            if (string.IsNullOrWhiteSpace(serial)) return new List<AppPackage>();

            // Fetch user packages vs system packages
            List<string> userPkgList = new();
            List<string> sysPkgList = new();

            if (filter == AppFilterType.User || filter == AppFilterType.All)
            {
                var userRes = await RunAdbAsync(adbPath, new[] { "-s", serial, "shell", "pm", "list", "packages", "-3" });
                userPkgList = ParsePackagesList(userRes.Stdout);
            }

            if (filter == AppFilterType.System || filter == AppFilterType.All)
            {
                var sysRes = await RunAdbAsync(adbPath, new[] { "-s", serial, "shell", "pm", "list", "packages", "-s" });
                sysPkgList = ParsePackagesList(sysRes.Stdout);
            }

            var userPkgSet = new HashSet<string>(userPkgList, StringComparer.OrdinalIgnoreCase);
            var sysPkgSet = new HashSet<string>(sysPkgList, StringComparer.OrdinalIgnoreCase);

            var packages = new List<AppPackage>();

            if (filter == AppFilterType.User)
            {
                foreach (var pkg in userPkgList)
                {
                    bool isBlacklisted = SystemAppBlacklist.IsBlacklisted(pkg, out var reason);
                    packages.Add(new AppPackage
                    {
                        PackageName = pkg,
                        IsSystemApp = false,
                        IsBlacklisted = isBlacklisted,
                        BlacklistReason = reason
                    });
                }
            }
            else if (filter == AppFilterType.System)
            {
                foreach (var pkg in sysPkgList)
                {
                    bool isBlacklisted = SystemAppBlacklist.IsBlacklisted(pkg, out var reason);
                    packages.Add(new AppPackage
                    {
                        PackageName = pkg,
                        IsSystemApp = true,
                        IsBlacklisted = isBlacklisted,
                        BlacklistReason = reason
                    });
                }
            }
            else // All
            {
                var allSet = new HashSet<string>(userPkgList.Concat(sysPkgList), StringComparer.OrdinalIgnoreCase);

                // In case some packages weren't listed by -3 or -s
                var allRes = await RunAdbAsync(adbPath, new[] { "-s", serial, "shell", "pm", "list", "packages" });
                foreach (var pkg in ParsePackagesList(allRes.Stdout))
                {
                    allSet.Add(pkg);
                }

                foreach (var pkg in allSet.OrderBy(x => x))
                {
                    bool isSys = sysPkgSet.Contains(pkg) || !userPkgSet.Contains(pkg);
                    bool isBlacklisted = SystemAppBlacklist.IsBlacklisted(pkg, out var reason);

                    packages.Add(new AppPackage
                    {
                        PackageName = pkg,
                        IsSystemApp = isSys,
                        IsBlacklisted = isBlacklisted,
                        BlacklistReason = reason
                    });
                }
            }

            return packages.OrderBy(p => p.PackageName).ToList();
        }

        public static List<string> ParsePackagesList(string output)
        {
            var result = new List<string>();
            if (string.IsNullOrWhiteSpace(output)) return result;

            string[] lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var rawLine in lines)
            {
                string line = rawLine.Trim();
                if (line.StartsWith("package:", StringComparison.OrdinalIgnoreCase))
                {
                    string pkgName = line.Substring(8).Trim();
                    if (!string.IsNullOrEmpty(pkgName))
                    {
                        result.Add(pkgName);
                    }
                }
            }

            return result;
        }

        public async Task<AppPackageDetails> GetPackageDetailsAsync(string adbPath, string serial, string packageName)
        {
            var details = new AppPackageDetails
            {
                PackageName = packageName
            };

            if (string.IsNullOrWhiteSpace(serial) || string.IsNullOrWhiteSpace(packageName))
                return details;

            // Lấy APK path
            var pathRes = await RunAdbAsync(adbPath, new[] { "-s", serial, "shell", "pm", "path", packageName });
            if (pathRes.IsSuccess && !string.IsNullOrWhiteSpace(pathRes.Stdout))
            {
                string[] lines = pathRes.Stdout.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var line in lines)
                {
                    string trimmed = line.Trim();
                    if (trimmed.StartsWith("package:", StringComparison.OrdinalIgnoreCase))
                    {
                        details.ApkPath = trimmed.Substring(8).Trim();
                        break;
                    }
                }
            }

            // Lấy Version từ dumpsys package
            var dumpRes = await RunAdbAsync(adbPath, new[] { "-s", serial, "shell", "dumpsys", "package", packageName });
            if (dumpRes.IsSuccess && !string.IsNullOrWhiteSpace(dumpRes.Stdout))
            {
                (string verName, string verCode) = ParseDumpsysVersion(dumpRes.Stdout);
                if (!string.IsNullOrEmpty(verName)) details.VersionName = verName;
                if (!string.IsNullOrEmpty(verCode)) details.VersionCode = verCode;
            }

            return details;
        }

        public static (string VersionName, string VersionCode) ParseDumpsysVersion(string dumpsysOutput)
        {
            string versionName = "Chưa rõ";
            string versionCode = string.Empty;

            if (string.IsNullOrWhiteSpace(dumpsysOutput))
                return (versionName, versionCode);

            string[] lines = dumpsysOutput.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var rawLine in lines)
            {
                string line = rawLine.Trim();

                if (versionName == "Chưa rõ" && line.StartsWith("versionName=", StringComparison.OrdinalIgnoreCase))
                {
                    versionName = line.Substring(12).Trim();
                }
                else if (string.IsNullOrEmpty(versionCode) && line.StartsWith("versionCode=", StringComparison.OrdinalIgnoreCase))
                {
                    string codePart = line.Substring(12).Trim();
                    int spaceIdx = codePart.IndexOf(' ');
                    if (spaceIdx > 0)
                    {
                        codePart = codePart.Substring(0, spaceIdx);
                    }
                    versionCode = codePart;
                }

                if (versionName != "Chưa rõ" && !string.IsNullOrEmpty(versionCode))
                    break;
            }

            return (versionName, versionCode);
        }

        public async Task<AdbCommandResult> UninstallUserAppAsync(string adbPath, string serial, string packageName)
        {
            if (SystemAppBlacklist.IsBlacklisted(packageName, out var reason))
            {
                return new AdbCommandResult
                {
                    Command = $"adb uninstall {packageName}",
                    Stderr = $"Không thể gỡ: {reason}",
                    ExitCode = -1
                };
            }

            return await RunAdbAsync(adbPath, new[] { "-s", serial, "uninstall", packageName });
        }

        public async Task<AdbCommandResult> UninstallSystemAppAsync(string adbPath, string serial, string packageName)
        {
            if (SystemAppBlacklist.IsBlacklisted(packageName, out var reason))
            {
                return new AdbCommandResult
                {
                    Command = $"adb shell pm uninstall --user 0 {packageName}",
                    Stderr = $"Không thể gỡ: {reason}",
                    ExitCode = -1
                };
            }

            return await RunAdbAsync(adbPath, new[] { "-s", serial, "shell", "pm", "uninstall", "--user", "0", packageName });
        }

        public async Task<AdbCommandResult> RestoreSystemAppAsync(string adbPath, string serial, string packageName)
        {
            return await RunAdbAsync(adbPath, new[] { "-s", serial, "shell", "cmd", "package", "install-existing", packageName });
        }

        public async Task<AdbCommandResult> InstallApkAsync(string adbPath, string serial, string apkPath)
        {
            if (string.IsNullOrWhiteSpace(apkPath) || !File.Exists(apkPath))
            {
                return new AdbCommandResult
                {
                    Command = $"adb install {apkPath}",
                    Stderr = "File APK không tồn tại hoặc đường dẫn không hợp lệ.",
                    ExitCode = -1
                };
            }

            return await RunAdbAsync(adbPath, new[] { "-s", serial, "install", "-r", apkPath });
        }

        private void LogResult(AdbCommandResult result)
        {
            var logEntry = new AdbLogEntry
            {
                Timestamp = DateTime.Now,
                Command = result.Command,
                Stdout = result.Stdout,
                Stderr = result.Stderr,
                ExitCode = result.ExitCode
            };

            OnLogAdded?.Invoke(this, logEntry);
        }
    }
}
