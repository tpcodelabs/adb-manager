using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using ADBManager.Models;

namespace ADBManager.Services
{
    public class SettingsService : ISettingsService
    {
        private readonly string _settingsFilePath;

        public SettingsService()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string appFolder = Path.Combine(appData, "ADBManager");
            if (!Directory.Exists(appFolder))
            {
                Directory.CreateDirectory(appFolder);
            }
            _settingsFilePath = Path.Combine(appFolder, "settings.json");
        }

        public AppSettings LoadSettings()
        {
            try
            {
                if (File.Exists(_settingsFilePath))
                {
                    string json = File.ReadAllText(_settingsFilePath);
                    var settings = JsonSerializer.Deserialize<AppSettings>(json);
                    return settings ?? new AppSettings();
                }
            }
            catch
            {
                // Fallback to default on read failure
            }

            return new AppSettings();
        }

        public async Task SaveSettingsAsync(AppSettings settings)
        {
            try
            {
                var options = new JsonSerializerOptions { WriteIndented = true };
                string json = JsonSerializer.Serialize(settings, options);
                await File.WriteAllTextAsync(_settingsFilePath, json);
            }
            catch
            {
                // Ignore save errors
            }
        }

        public async Task AddIpHistoryAsync(string ipPort)
        {
            if (string.IsNullOrWhiteSpace(ipPort)) return;
            string clean = ipPort.Trim();

            var settings = LoadSettings();
            settings.RecentIpHistory.RemoveAll(x => string.Equals(x, clean, StringComparison.OrdinalIgnoreCase));
            settings.RecentIpHistory.Insert(0, clean);

            if (settings.RecentIpHistory.Count > 15)
            {
                settings.RecentIpHistory = settings.RecentIpHistory.GetRange(0, 15);
            }

            await SaveSettingsAsync(settings);
        }
    }
}
