using System.Threading.Tasks;
using ADBManager.Models;
using ADBManager.Services;
using ADBManager.ViewModels;
using Xunit;

namespace ADBManager.Tests
{
    public class AppManagerTests
    {
        [Fact]
        public async Task UninstallPackageAsync_ExecutesSuccessfullyForUserApp()
        {
            var fakeSettings = new FakeSettingsService();
            var loc = new LocalizationService(fakeSettings);
            var adbService = new AdbService();

            var vm = new AppManagerViewModel(adbService, loc);
            var device = new AdbDevice { Serial = "12345", State = "device" };
            vm.SetAdbPathAndDevice("fake_adb.exe", device);

            var pkg = new AppPackage { PackageName = "com.example.app", IsSystemApp = false, IsBlacklisted = false };
            vm.SelectedPackage = pkg;

            Assert.True(vm.CanUninstallSelectedPackage);

            // Handler returns true
            vm.ConfirmUserUninstallHandler = (p) => Task.FromResult(true);

            vm.UninstallPackageCommand.Execute(null);
            await Task.Delay(100);

            Assert.NotNull(vm.StatusMessage);
        }

        [Fact]
        public void SystemApp_CanUninstall_ShouldBeFalse()
        {
            var fakeSettings = new FakeSettingsService();
            var loc = new LocalizationService(fakeSettings);
            var adbService = new AdbService();

            var vm = new AppManagerViewModel(adbService, loc);
            var device = new AdbDevice { Serial = "12345", State = "device" };
            vm.SetAdbPathAndDevice("fake_adb.exe", device);

            var sysPkg = new AppPackage { PackageName = "com.android.system.app", IsSystemApp = true };
            vm.SelectedPackage = sysPkg;

            Assert.False(sysPkg.CanUninstall);
            Assert.False(vm.CanUninstallSelectedPackage);
        }
    }
}
