using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ADBManager.Models;
using ADBManager.Services;
using Xunit;

namespace ADBManager.Tests
{
    public class WifiServiceTests
    {
        [Fact]
        public void WifiDevice_Properties_ReturnExpectedValues()
        {
            var device = new WifiDevice
            {
                InstanceName = "adb-serial-123",
                IpAddress = "192.168.1.100",
                Port = 37123,
                ServiceType = MdnsServiceType.AdbTlsConnect
            };

            Assert.Equal("192.168.1.100:37123", device.IpPort);
            Assert.True(device.IsPaired);
            Assert.False(device.NeedsPairing);
            Assert.Equal("Wi-Fi · Paired", device.BadgeLabel);
        }

        [Fact]
        public void WifiDevice_NeedsPairing_BadgeLabel()
        {
            var device = new WifiDevice
            {
                InstanceName = "adb-serial-456",
                IpAddress = "192.168.1.101",
                Port = 42123,
                ServiceType = MdnsServiceType.AdbTlsPairing
            };

            Assert.False(device.IsPaired);
            Assert.True(device.NeedsPairing);
            Assert.Equal("Cần pair", device.BadgeLabel);
        }

        [Fact]
        public async Task PairDeviceAsync_RedactsCodeInLog()
        {
            var loggedEntries = new List<AdbLogEntry>();
            var adbService = new AdbService();
            adbService.OnLogAdded += (_, entry) => loggedEntries.Add(entry);

            // Calling with dummy non-existent adb path triggers log result with redacted command
            var result = await adbService.PairDeviceAsync("non_existent_adb.exe", "192.168.1.50:37123", "123456");

            Assert.NotNull(result);
            Assert.Single(loggedEntries);
            Assert.Contains("[REDACTED]", loggedEntries[0].Command);
            Assert.DoesNotContain("123456", loggedEntries[0].Command);
        }
        [Fact]
        public void ParseMdnsServicesOutput_ParsesRealAdbOutputCorrectly()
        {
            string output = @"mdns daemon version [adb discovery 0.0.0]
List of discovered mdns services
adb-R52X40DJ19K	_adb._tcp	10.144.210.176:5555
adb-R5CT210A44X-IFaDnQ	_adb-tls-connect._tcp	10.144.210.124:39569
adb-R5CW32YA4EP-mjSgeN	_adb-tls-connect._tcp	10.144.210.157:46819
adb-R5CT210A44X	_adb._tcp	10.144.210.124:5555";

            var list = MdnsWifiService.ParseMdnsServicesOutput(output);

            Assert.Equal(4, list.Count);
            Assert.Equal("adb-R52X40DJ19K", list[0].InstanceName);
            Assert.Equal("_adb._tcp", list[0].ServiceName);
            Assert.Equal("10.144.210.176", list[0].IpAddress);
            Assert.Equal(5555, list[0].Port);

            Assert.Equal("adb-R5CT210A44X-IFaDnQ", list[1].InstanceName);
            Assert.Equal("_adb-tls-connect._tcp", list[1].ServiceName);
            Assert.Equal("10.144.210.124", list[1].IpAddress);
            Assert.Equal(39569, list[1].Port);
        }
    }
}
