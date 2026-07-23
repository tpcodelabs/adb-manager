using System.Threading.Tasks;
using ADBManager.Models;
using ADBManager.Services;
using ADBManager.ViewModels;
using Xunit;

namespace ADBManager.Tests
{
    public class ExplorerTests
    {
        [Fact]
        public async Task SaveFileToPcAsync_UpdatesStatusMessage()
        {
            var fakeSettings = new FakeSettingsService();
            var loc = new LocalizationService(fakeSettings);
            var adbService = new AdbService();

            var vm = new ExplorerViewModel(adbService, loc);
            vm.SetAdbPathAndDevice("fake_adb.exe", new AdbDevice { Serial = "12345", State = "device" });

            vm.SaveFileDialogFunc = (item) => "C:\\Users\\Test\\Downloads\\test.txt";
            var fileItem = new FileItem { Name = "test.txt", FullPath = "/sdcard/test.txt" };

            await vm.SaveFileToPcAsync(fileItem);

            Assert.False(string.IsNullOrWhiteSpace(vm.StatusMessage));
        }
    }
}
