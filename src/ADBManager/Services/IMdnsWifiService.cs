using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ADBManager.Models;

namespace ADBManager.Services
{
    public interface IMdnsWifiService
    {
        Task StartScanAsync(string adbPath, Action<WifiDevice> onDeviceDiscovered, Action<string> onDeviceLost, CancellationToken ct);
        Task<AdbCommandResult> PairDeviceAsync(string adbPath, string ipPort, string pairingCode);
        Task<List<WifiDevice>> LegacyPortScanAsync(string adbPath, string subnetPrefix, IProgress<int> progress, CancellationToken ct);
    }
}
