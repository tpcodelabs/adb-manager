using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using ADBManager.Models;

namespace ADBManager.Services
{
    public class MdnsWifiService : IMdnsWifiService
    {
        private readonly IAdbService _adbService;

        public MdnsWifiService(IAdbService adbService)
        {
            _adbService = adbService;
        }

        public async Task StartScanAsync(
            string adbPath,
            Action<WifiDevice> onDeviceDiscovered,
            Action<string> onDeviceLost,
            CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(adbPath) || !File.Exists(adbPath)) return;

            // 1. Initial instant query via `adb mdns services`
            try
            {
                var initialRes = await _adbService.RunAdbAsync(adbPath, new[] { "mdns", "services" }, ct);
                if (initialRes.IsSuccess && !string.IsNullOrWhiteSpace(initialRes.Stdout))
                {
                    var initialDevices = ParseMdnsServicesOutput(initialRes.Stdout);
                    foreach (var dev in initialDevices)
                    {
                        onDeviceDiscovered(dev);
                    }
                }
            }
            catch { }

            // 2. Realtime continuous tracking via `adb mdns track-services --proto-text`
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

                psi.ArgumentList.Add("mdns");
                psi.ArgumentList.Add("track-services");
                psi.ArgumentList.Add("--proto-text");

                using var process = new Process { StartInfo = psi };
                process.Start();

                using (ct.Register(() =>
                {
                    try
                    {
                        if (!process.HasExited)
                        {
                            process.Kill();
                        }
                    }
                    catch { }
                }))
                {
                    string? currentInstance = null;
                    string? currentService = null;
                    string? currentIp = null;
                    int currentPort = 0;
                    string? currentModel = null;

                    while (!ct.IsCancellationRequested && !process.HasExited)
                    {
                        string? line = await process.StandardOutput.ReadLineAsync(ct);
                        if (line == null) break;

                        line = line.Trim();
                        if (string.IsNullOrWhiteSpace(line)) continue;

                        if (line.StartsWith("instance:", StringComparison.OrdinalIgnoreCase) ||
                            line.StartsWith("instance_name:", StringComparison.OrdinalIgnoreCase))
                        {
                            currentInstance = ExtractQuotedValue(line);
                        }
                        else if (line.StartsWith("service:", StringComparison.OrdinalIgnoreCase) ||
                                 line.StartsWith("service_name:", StringComparison.OrdinalIgnoreCase))
                        {
                            currentService = ExtractQuotedValue(line);
                        }
                        else if (line.StartsWith("ipv4:", StringComparison.OrdinalIgnoreCase) ||
                                 line.StartsWith("ip_address:", StringComparison.OrdinalIgnoreCase) ||
                                 line.StartsWith("ip:", StringComparison.OrdinalIgnoreCase))
                        {
                            currentIp = ExtractQuotedValue(line);
                        }
                        else if (line.StartsWith("port:", StringComparison.OrdinalIgnoreCase))
                        {
                            var match = Regex.Match(line, @"\d+");
                            if (match.Success && int.TryParse(match.Value, out int p))
                            {
                                currentPort = p;
                            }
                        }
                        else if (line.StartsWith("product_model:", StringComparison.OrdinalIgnoreCase))
                        {
                            currentModel = ExtractQuotedValue(line);
                        }

                        // Block completion trigger
                        if (line == "}" || line == "service {" || line == "tcp {" || line == "tls {")
                        {
                            if (!string.IsNullOrEmpty(currentIp) && currentPort > 0 && !string.IsNullOrEmpty(currentService))
                            {
                                EmitDevice(currentInstance, currentService, currentIp, currentPort, currentModel, onDeviceDiscovered);

                                currentInstance = null;
                                currentService = null;
                                currentIp = null;
                                currentPort = 0;
                                currentModel = null;
                            }
                        }

                        // Also handle tabular fallback lines if track-services emits plain text
                        var tabParts = line.Split(new[] { '\t' }, StringSplitOptions.RemoveEmptyEntries);
                        if (tabParts.Length >= 3)
                        {
                            string possibleSvc = tabParts.FirstOrDefault(p => p.Contains("_adb")) ?? string.Empty;
                            string possibleIpPort = tabParts.LastOrDefault(p => p.Contains(":")) ?? string.Empty;

                            if (!string.IsNullOrEmpty(possibleSvc) && possibleIpPort.Contains(":"))
                            {
                                var ipPortParts = possibleIpPort.Split(':');
                                if (ipPortParts.Length == 2 && int.TryParse(ipPortParts[1], out int p))
                                {
                                    EmitDevice(tabParts[0].Trim(), possibleSvc.Trim(), ipPortParts[0].Trim(), p, null, onDeviceDiscovered);
                                }
                            }
                        }

                        if (!string.IsNullOrEmpty(currentIp) && currentPort > 0 && !string.IsNullOrEmpty(currentService) && line.StartsWith("hostname:", StringComparison.OrdinalIgnoreCase))
                        {
                            EmitDevice(currentInstance, currentService, currentIp, currentPort, currentModel, onDeviceDiscovered);

                            currentInstance = null;
                            currentService = null;
                            currentIp = null;
                            currentPort = 0;
                            currentModel = null;
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Normal cancellation when scan is stopped
            }
            catch (Exception)
            {
                // Silently handle exit or stream errors
            }
        }

        public static List<WifiDevice> ParseMdnsServicesOutput(string output)
        {
            var list = new List<WifiDevice>();
            if (string.IsNullOrWhiteSpace(output)) return list;

            string[] lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var rawLine in lines)
            {
                string line = rawLine.Trim();
                if (line.StartsWith("mdns daemon", StringComparison.OrdinalIgnoreCase) ||
                    line.StartsWith("List of discovered", StringComparison.OrdinalIgnoreCase))
                    continue;

                string[] parts = line.Split('\t');
                if (parts.Length < 3)
                {
                    parts = Regex.Split(line, @"\s+");
                }

                if (parts.Length >= 3)
                {
                    string instance = parts[0].Trim();
                    string service = parts[1].Trim();
                    string ipPort = parts[2].Trim();

                    if (ipPort.Contains(":"))
                    {
                        var ipParts = ipPort.Split(':');
                        if (ipParts.Length == 2 && int.TryParse(ipParts[1], out int port))
                        {
                            MdnsServiceType type = MdnsServiceType.AdbTlsConnect;
                            if (service.Contains("_adb-tls-pairing")) type = MdnsServiceType.AdbTlsPairing;
                            else if (service.Contains("_adb._tcp")) type = MdnsServiceType.AdbLegacy;

                            list.Add(new WifiDevice
                            {
                                InstanceName = instance,
                                ServiceName = service,
                                ServiceType = type,
                                IpAddress = ipParts[0],
                                Port = port
                            });
                        }
                    }
                }
            }
            return list;
        }

        private static string ExtractQuotedValue(string line)
        {
            int first = line.IndexOf('"');
            int last = line.LastIndexOf('"');
            if (first >= 0 && last > first)
            {
                return line.Substring(first + 1, last - first - 1);
            }
            string[] parts = line.Split(new[] { ':', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return parts.Length > 1 ? parts[1].Trim('"') : string.Empty;
        }

        private static void EmitDevice(
            string? instanceName,
            string serviceName,
            string ip,
            int port,
            string? model,
            Action<WifiDevice> onDeviceDiscovered)
        {
            MdnsServiceType type = MdnsServiceType.AdbTlsConnect;
            if (serviceName.Contains("_adb-tls-pairing")) type = MdnsServiceType.AdbTlsPairing;
            else if (serviceName.Contains("_adb._tcp")) type = MdnsServiceType.AdbLegacy;

            var dev = new WifiDevice
            {
                InstanceName = !string.IsNullOrWhiteSpace(instanceName) ? instanceName : $"{ip}:{port}",
                ServiceName = serviceName,
                ServiceType = type,
                IpAddress = ip,
                Port = port,
                Model = !string.IsNullOrWhiteSpace(model) ? model : string.Empty
            };

            onDeviceDiscovered(dev);
        }

        public async Task<AdbCommandResult> PairDeviceAsync(string adbPath, string ipPort, string pairingCode)
        {
            return await _adbService.PairDeviceAsync(adbPath, ipPort, pairingCode);
        }

        public async Task<List<WifiDevice>> LegacyPortScanAsync(
            string adbPath,
            string subnetPrefix,
            IProgress<int> progress,
            CancellationToken ct)
        {
            var foundDevices = new ConcurrentBag<WifiDevice>();
            string cleanSubnet = subnetPrefix.Trim().TrimEnd('.');

            // Ensure valid subnet prefix e.g. 192.168.1
            if (!Regex.IsMatch(cleanSubnet, @"^\d{1,3}\.\d{1,3}\.\d{1,3}$"))
            {
                return foundDevices.ToList();
            }

            int total = 254;
            int scanned = 0;
            using var semaphore = new SemaphoreSlim(10); // Max 10 concurrent probes

            var tasks = Enumerable.Range(1, total).Select(async host =>
            {
                await semaphore.WaitAsync(ct);
                try
                {
                    if (ct.IsCancellationRequested) return;

                    string targetIp = $"{cleanSubnet}.{host}";
                    using var tcpClient = new TcpClient();
                    
                    var connectTask = tcpClient.ConnectAsync(targetIp, 5555);
                    var delayTask = Task.Delay(500, ct);

                    var completed = await Task.WhenAny(connectTask, delayTask);
                    if (completed == connectTask && tcpClient.Connected)
                    {
                        foundDevices.Add(new WifiDevice
                        {
                            InstanceName = $"Legacy ADB ({targetIp}:5555)",
                            ServiceName = "_adb._tcp",
                            ServiceType = MdnsServiceType.AdbLegacy,
                            IpAddress = targetIp,
                            Port = 5555
                        });
                    }
                }
                catch { }
                finally
                {
                    semaphore.Release();
                    int currentScanned = Interlocked.Increment(ref scanned);
                    progress?.Report(currentScanned * 100 / total);
                }
            });

            await Task.WhenAll(tasks);
            return foundDevices.OrderBy(d => d.IpAddress).ToList();
        }
    }
}
