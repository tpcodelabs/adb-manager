using System.Windows;
using ADBManager.Services;
using ADBManager.ViewModels;

namespace ADBManager
{
    public partial class App : Application
    {
        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var settingsService = new SettingsService();
            var adbDetector = new AdbDetector();
            var adbService = new AdbService();

            var mainVm = new MainViewModel(adbService, adbDetector, settingsService);

            var mainWindow = new MainWindow
            {
                DataContext = mainVm
            };

            mainWindow.Show();

            await mainVm.InitializeAsync();
        }
    }
}
