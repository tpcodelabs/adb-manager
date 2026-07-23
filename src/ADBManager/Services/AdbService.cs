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
            var argList = args.ToList();
            string commandText;
            if (argList.Count >= 3 && string.Equals(argList[0], "pair", StringComparison.OrdinalIgnoreCase))
            {
                commandText = $"adb pair {argList[1]} [REDACTED]";
            }
            else
            {
                commandText = $"adb {string.Join(" ", argList)}";
            }

            if (string.IsNullOrWhiteSpace(adbPath) || !File.Exists(adbPath))
            {
                var failResult = new AdbCommandResult
                {
                    Command = commandText,
                    Stderr = "Đường dẫn adb.exe không tồn tại hoặc chưa được chọn.",
                    ExitCode = -1
                };
                LogResult(failResult);
                return failResult;
            }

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

        public async Task<AdbCommandResult> PairDeviceAsync(string adbPath, string ipPort, string pairingCode)
        {
            if (string.IsNullOrWhiteSpace(ipPort) || string.IsNullOrWhiteSpace(pairingCode))
            {
                return new AdbCommandResult
                {
                    Command = "adb pair",
                    Stderr = "Vui lòng nhập đầy đủ địa chỉ IP:port và mã pairing code.",
                    ExitCode = -1
                };
            }

            string cleanedIpPort = ipPort.Trim();
            string code = pairingCode.Trim();

            return await RunAdbAsync(adbPath, new[] { "pair", cleanedIpPort, code });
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
            if (!cleanedIpPort.Contains(':'))
            {
                cleanedIpPort += ":5555";
            }

            if (!Regex.IsMatch(cleanedIpPort, @"^[\w\.\-]+:\d+$"))
            {
                return new AdbCommandResult
                {
                    Command = $"adb connect {cleanedIpPort}",
                    Stderr = "Định dạng IP:port không hợp lệ. Ví dụ đúng: 192.168.1.25 hoặc 192.168.1.25:5555",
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
            if (!cleanedIpPort.Contains(':') && Regex.IsMatch(cleanedIpPort, @"^[\w\.\-]+$"))
            {
                cleanedIpPort += ":5555";
            }

            return await RunAdbAsync(adbPath, new[] { "disconnect", cleanedIpPort });
        }

        public async Task<Dictionary<string, string>> GetPackagesVersionCodesAsync(string adbPath, string serial)
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(serial)) return dict;

            var res = await RunAdbAsync(adbPath, new[] { "-s", serial, "shell", "pm", "list", "packages", "--show-versioncode" });
            if (!res.IsSuccess || string.IsNullOrWhiteSpace(res.Stdout)) return dict;

            string[] lines = res.Stdout.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var rawLine in lines)
            {
                string line = rawLine.Trim();
                if (line.StartsWith("package:", StringComparison.OrdinalIgnoreCase))
                {
                    string content = line.Substring(8).Trim();
                    string[] parts = Regex.Split(content, @"\s+");
                    if (parts.Length >= 1)
                    {
                        string pkg = parts[0];
                        string verCode = string.Empty;
                        for (int i = 1; i < parts.Length; i++)
                        {
                            if (parts[i].StartsWith("versionCode:", StringComparison.OrdinalIgnoreCase))
                            {
                                verCode = parts[i].Substring(12).Trim();
                            }
                        }
                        if (!dict.ContainsKey(pkg))
                        {
                            dict[pkg] = verCode;
                        }
                    }
                }
            }
            return dict;
        }

        public async Task<List<AppPackage>> GetPackagesAsync(string adbPath, string serial, AppFilterType filter)
        {
            if (string.IsNullOrWhiteSpace(serial)) return new List<AppPackage>();

            // Fetch user packages vs system packages and version codes
            List<string> userPkgList = new();
            List<string> sysPkgList = new();
            var verCodes = await GetPackagesVersionCodesAsync(adbPath, serial);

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
                    verCodes.TryGetValue(pkg, out var code);
                    packages.Add(new AppPackage
                    {
                        PackageName = pkg,
                        IsSystemApp = false,
                        VersionCode = code ?? string.Empty,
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
                    verCodes.TryGetValue(pkg, out var code);
                    packages.Add(new AppPackage
                    {
                        PackageName = pkg,
                        IsSystemApp = true,
                        VersionCode = code ?? string.Empty,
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
                    verCodes.TryGetValue(pkg, out var code);

                    packages.Add(new AppPackage
                    {
                        PackageName = pkg,
                        IsSystemApp = isSys,
                        VersionCode = code ?? string.Empty,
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

        public async Task<DeviceInfoData> GetDeviceInfoAsync(string adbPath, string serial)
        {
            var info = new DeviceInfoData
            {
                Serial = serial
            };

            if (string.IsNullOrWhiteSpace(serial) || string.IsNullOrWhiteSpace(adbPath)) return info;

            var propRes = await RunAdbAsync(adbPath, new[] { "-s", serial, "shell", "getprop" });
            if (propRes.IsSuccess && !string.IsNullOrWhiteSpace(propRes.Stdout))
            {
                var props = ParseGetPropOutput(propRes.Stdout);
                
                if (props.TryGetValue("ro.product.manufacturer", out var mfx)) info.Manufacturer = mfx;
                if (props.TryGetValue("ro.product.model", out var model)) info.Model = model;
                
                string chipset = string.Empty;
                if (props.TryGetValue("ro.soc.model", out var soc) && !string.IsNullOrWhiteSpace(soc)) chipset = soc;
                else if (props.TryGetValue("ro.board.platform", out var board) && !string.IsNullOrWhiteSpace(board)) chipset = board;
                else if (props.TryGetValue("ro.hardware", out var hw) && !string.IsNullOrWhiteSpace(hw)) chipset = hw;
                else if (props.TryGetValue("ro.product.board", out var pboard) && !string.IsNullOrWhiteSpace(pboard)) chipset = pboard;
                info.Chipset = string.IsNullOrWhiteSpace(chipset) ? "Chưa rõ" : chipset;

                if (props.TryGetValue("ro.product.cpu.abi", out var cpu)) info.CpuArch = cpu;
                if (props.TryGetValue("ro.build.version.release", out var ver)) info.AndroidVersion = ver;
                if (props.TryGetValue("ro.build.version.sdk", out var sdk)) info.SdkLevel = sdk;
            }

            var memRes = await RunAdbAsync(adbPath, new[] { "-s", serial, "shell", "cat", "/proc/meminfo" });
            if (memRes.IsSuccess && !string.IsNullOrWhiteSpace(memRes.Stdout))
            {
                (long totalRam, long availRam) = ParseMemInfo(memRes.Stdout);
                info.TotalRamBytes = totalRam;
                info.AvailableRamBytes = availRam;
            }

            var dfRes = await RunAdbAsync(adbPath, new[] { "-s", serial, "shell", "df", "/data" });
            if (dfRes.IsSuccess && !string.IsNullOrWhiteSpace(dfRes.Stdout))
            {
                (long totalStor, long availStor) = ParseDfOutput(dfRes.Stdout);
                info.TotalStorageBytes = totalStor;
                info.AvailableStorageBytes = availStor;
            }

            var batRes = await RunAdbAsync(adbPath, new[] { "-s", serial, "shell", "dumpsys", "battery" });
            if (batRes.IsSuccess && !string.IsNullOrWhiteSpace(batRes.Stdout))
            {
                ParseBatteryOutput(batRes.Stdout, info);
            }

            return info;
        }

        public static Dictionary<string, string> ParseGetPropOutput(string output)
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(output)) return dict;

            string[] lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var rawLine in lines)
            {
                string line = rawLine.Trim();
                int colIdx = line.IndexOf("]: [");
                if (line.StartsWith("[") && colIdx > 1)
                {
                    string key = line.Substring(1, colIdx - 1);
                    string val = line.Substring(colIdx + 4).TrimEnd(']');
                    dict[key] = val;
                }
            }
            return dict;
        }

        public static (long Total, long Available) ParseMemInfo(string output)
        {
            long total = 0, avail = 0;
            if (string.IsNullOrWhiteSpace(output)) return (0, 0);

            string[] lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var rawLine in lines)
            {
                string line = rawLine.Trim();
                if (line.StartsWith("MemTotal:", StringComparison.OrdinalIgnoreCase))
                {
                    total = ExtractKbValue(line) * 1024;
                }
                else if (line.StartsWith("MemAvailable:", StringComparison.OrdinalIgnoreCase) || 
                         (avail == 0 && line.StartsWith("MemFree:", StringComparison.OrdinalIgnoreCase)))
                {
                    avail = ExtractKbValue(line) * 1024;
                }
            }
            return (total, avail);
        }

        private static long ExtractKbValue(string line)
        {
            string[] parts = Regex.Split(line, @"\s+");
            if (parts.Length >= 2 && long.TryParse(parts[1], out long kb))
            {
                return kb;
            }
            return 0;
        }

        public static (long Total, long Available) ParseDfOutput(string output)
        {
            long total = 0, avail = 0;
            if (string.IsNullOrWhiteSpace(output)) return (0, 0);

            string[] lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var rawLine in lines)
            {
                string line = rawLine.Trim();
                if (line.StartsWith("Filesystem", StringComparison.OrdinalIgnoreCase) || line.StartsWith("1K-blocks", StringComparison.OrdinalIgnoreCase))
                    continue;

                string[] parts = Regex.Split(line, @"\s+");
                if (parts.Length >= 4)
                {
                    if (long.TryParse(parts[1], out long totalKb)) total = totalKb * 1024;
                    if (long.TryParse(parts[3], out long availKb)) avail = availKb * 1024;
                    if (total > 0) break;
                }
            }
            return (total, avail);
        }

        public static void ParseBatteryOutput(string output, DeviceInfoData info)
        {
            if (string.IsNullOrWhiteSpace(output) || info == null) return;

            string[] lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var rawLine in lines)
            {
                string line = rawLine.Trim();
                if (line.StartsWith("level:", StringComparison.OrdinalIgnoreCase))
                {
                    if (int.TryParse(line.Substring(6).Trim(), out int lvl)) info.BatteryLevel = lvl;
                }
                else if (line.StartsWith("status:", StringComparison.OrdinalIgnoreCase))
                {
                    if (int.TryParse(line.Substring(7).Trim(), out int st))
                    {
                        info.BatteryStatus = st switch
                        {
                            2 => "Đang sạc (Charging)",
                            3 => "Đang dùng pin (Discharging)",
                            4 => "Không sạc (Not Charging)",
                            5 => "Đầy pin (Full)",
                            _ => "Bình thường"
                        };
                    }
                }
                else if (line.StartsWith("temperature:", StringComparison.OrdinalIgnoreCase))
                {
                    if (double.TryParse(line.Substring(12).Trim(), out double temp))
                    {
                        info.BatteryTemp = $"{Math.Round(temp / 10.0, 1)} °C";
                    }
                }
                else if (line.StartsWith("voltage:", StringComparison.OrdinalIgnoreCase))
                {
                    if (double.TryParse(line.Substring(8).Trim(), out double volt))
                    {
                        info.BatteryVoltage = $"{Math.Round(volt / 1000.0, 2)} V";
                    }
                }
            }
        }

        public async Task<List<FileItem>> GetDirectoryFilesAsync(string adbPath, string serial, string path)
        {
            var files = new List<FileItem>();
            if (string.IsNullOrWhiteSpace(serial) || string.IsNullOrWhiteSpace(adbPath)) return files;

            string targetPath = string.IsNullOrWhiteSpace(path) ? "/sdcard" : path.Trim();

            var res = await RunAdbAsync(adbPath, new[] { "-s", serial, "shell", "ls", "-la", targetPath });
            if (res.IsSuccess && !string.IsNullOrWhiteSpace(res.Stdout))
            {
                files = ParseLsOutput(res.Stdout, targetPath);
            }

            return files;
        }

        public static List<FileItem> ParseLsOutput(string lsOutput, string currentPath)
        {
            var list = new List<FileItem>();
            if (string.IsNullOrWhiteSpace(lsOutput)) return list;

            string[] lines = lsOutput.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var rawLine in lines)
            {
                string line = rawLine.Trim();
                if (line.StartsWith("total ", StringComparison.OrdinalIgnoreCase)) continue;

                string[] parts = Regex.Split(line, @"\s+");
                if (parts.Length < 7) continue;

                string permissions = parts[0];
                bool isDir = permissions.StartsWith("d", StringComparison.OrdinalIgnoreCase) || 
                             permissions.StartsWith("l", StringComparison.OrdinalIgnoreCase);

                long size = 0;
                string dateStr = string.Empty;
                int nameIdx = 6;

                for (int i = 3; i < parts.Length; i++)
                {
                    if (long.TryParse(parts[i], out long s) && s > 0 && size == 0)
                    {
                        size = s;
                    }
                    if (parts[i].Length == 10 && parts[i].Contains("-"))
                    {
                        dateStr = parts[i];
                        if (i + 1 < parts.Length && parts[i + 1].Contains(":"))
                        {
                            dateStr += " " + parts[i + 1];
                            nameIdx = i + 2;
                        }
                        else
                        {
                            nameIdx = i + 1;
                        }
                        break;
                    }
                }

                string name = string.Empty;
                if (nameIdx < parts.Length)
                {
                    name = string.Join(" ", parts.Skip(nameIdx));
                }
                else
                {
                    name = parts.Last();
                }

                if (string.IsNullOrWhiteSpace(name) || name == "." || name == "..") continue;

                if (name.Contains(" -> "))
                {
                    name = name.Split(new[] { " -> " }, StringSplitOptions.None)[0];
                }

                string fullPath = currentPath.EndsWith("/") ? $"{currentPath}{name}" : $"{currentPath}/{name}";

                list.Add(new FileItem
                {
                    Name = name,
                    FullPath = fullPath,
                    IsDirectory = isDir,
                    SizeBytes = isDir ? 0 : size,
                    Permissions = permissions,
                    DateModified = dateStr
                });
            }

            return list.OrderByDescending(f => f.IsDirectory).ThenBy(f => f.Name).ToList();
        }

        public async Task<AdbCommandResult> PullFileAsync(string adbPath, string serial, string remotePath, string localPath)
        {
            if (string.IsNullOrWhiteSpace(serial) || string.IsNullOrWhiteSpace(remotePath) || string.IsNullOrWhiteSpace(localPath))
            {
                return new AdbCommandResult
                {
                    Command = "adb pull",
                    Stderr = "Thông tin tệp nguồn hoặc đích không hợp lệ.",
                    ExitCode = -1
                };
            }

            return await RunAdbAsync(adbPath, new[] { "-s", serial, "pull", remotePath, localPath });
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
