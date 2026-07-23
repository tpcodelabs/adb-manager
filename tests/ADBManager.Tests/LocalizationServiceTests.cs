using System.Threading.Tasks;
using ADBManager.Models;
using ADBManager.Services;
using Xunit;

namespace ADBManager.Tests
{
    public class FakeSettingsService : ISettingsService
    {
        public AppSettings Settings { get; set; } = new AppSettings { Language = "vi" };

        public AppSettings LoadSettings() => Settings;

        public Task SaveSettingsAsync(AppSettings settings)
        {
            Settings = settings;
            return Task.CompletedTask;
        }

        public Task AddIpHistoryAsync(string ipPort)
        {
            if (!Settings.RecentIpHistory.Contains(ipPort))
            {
                Settings.RecentIpHistory.Insert(0, ipPort);
            }
            return Task.CompletedTask;
        }
    }

    public class LocalizationServiceTests
    {
        private readonly FakeSettingsService _fakeSettingsService;

        public LocalizationServiceTests()
        {
            _fakeSettingsService = new FakeSettingsService();
        }

        [Fact]
        public void DefaultLanguage_IsVietnamese()
        {
            var loc = new LocalizationService(_fakeSettingsService);

            Assert.Equal("vi", loc.CurrentLanguage);
            Assert.Equal("Android Debug Bridge Manager", loc["AppSubtitle"]);
            Assert.Equal("Tất cả ứng dụng", loc["FilterAll"]);
        }

        [Fact]
        public void SwitchLanguage_ToEnglish_UpdatesStringsAndPersists()
        {
            var loc = new LocalizationService(_fakeSettingsService);

            bool eventFired = false;
            loc.OnLanguageChanged += (_, _) => eventFired = true;

            loc.SetLanguage("en");

            Assert.True(eventFired);
            Assert.Equal("en", loc.CurrentLanguage);
            Assert.Equal("Android Debug Bridge Manager", loc["AppSubtitle"]);
            Assert.Equal("All Applications", loc["FilterAll"]);
            Assert.Equal("Device List", loc["DevicesTitle"]);
            Assert.Equal("en", _fakeSettingsService.Settings.Language);
        }

        [Fact]
        public void FallbackKey_ReturnsKey_WhenKeyNotFound()
        {
            var loc = new LocalizationService(_fakeSettingsService);

            string unknown = loc["NonExistentKey123"];

            Assert.Equal("NonExistentKey123", unknown);
        }
    }
}
