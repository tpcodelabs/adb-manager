using ADBManager.Services;
using Xunit;

namespace ADBManager.Tests
{
    public class AdbParserTests
    {
        [Fact]
        public void ParseDevicesOutput_ShouldParseMultipleDevicesCorrectly()
        {
            // Arrange
            string adbOutput = @"List of devices attached
192.168.1.25:5555    device product:sdk_gphone64_x86_64 model:Pixel_6 device:oriental transport_id:1
emulator-5554        unauthorized
12345678            offline
";

            // Act
            var devices = AdbService.ParseDevicesOutput(adbOutput);

            // Assert
            Assert.Equal(3, devices.Count);

            // Device 1
            Assert.Equal("192.168.1.25:5555", devices[0].Serial);
            Assert.Equal("device", devices[0].State);
            Assert.True(devices[0].IsOnline);
            Assert.Equal("Pixel 6", devices[0].Model);
            Assert.Equal("1", devices[0].TransportId);

            // Device 2
            Assert.Equal("emulator-5554", devices[1].Serial);
            Assert.Equal("unauthorized", devices[1].State);
            Assert.True(devices[1].IsUnauthorized);

            // Device 3
            Assert.Equal("12345678", devices[2].Serial);
            Assert.Equal("offline", devices[2].State);
            Assert.True(devices[2].IsOffline);
        }

        [Fact]
        public void ParsePackagesList_ShouldParsePackageNamesCleanly()
        {
            // Arrange
            string output = @"package:com.example.app1
package:com.google.android.gms
package:com.android.settings
";

            // Act
            var packages = AdbService.ParsePackagesList(output);

            // Assert
            Assert.Equal(3, packages.Count);
            Assert.Equal("com.example.app1", packages[0]);
            Assert.Equal("com.google.android.gms", packages[1]);
            Assert.Equal("com.android.settings", packages[2]);
        }

        [Fact]
        public void ParseDumpsysVersion_ShouldExtractVersionNameAndCode()
        {
            // Arrange
            string dumpsysOutput = @"Packages:
  Package [com.example.app] (123456):
    userId=10089
    pkg=Package{789123 com.example.app}
    versionCode=105 targetSdk=34
    versionName=1.2.5-release
    signatures=PackageSignatures{...}
";

            // Act
            (string versionName, string versionCode) = AdbService.ParseDumpsysVersion(dumpsysOutput);

            // Assert
            Assert.Equal("1.2.5-release", versionName);
            Assert.Equal("105", versionCode);
        }
    }
}
