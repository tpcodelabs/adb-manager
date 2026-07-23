using System.Threading.Tasks;
using System.Windows.Input;
using ADBManager.Services;

namespace ADBManager.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        public ILocalizationService Loc { get; }
        public SettingsViewModel SettingsVM { get; }
        public DeviceViewModel DeviceVM { get; }
        public AppManagerViewModel AppManagerVM { get; }
        public DeviceInfoViewModel DeviceInfoVM { get; }
        public ExplorerViewModel ExplorerVM { get; }
        public WifiViewModel WifiVM { get; }
        public LogViewModel LogVM { get; }

        private int _selectedTabIndex;
        public int SelectedTabIndex
        {
            get => _selectedTabIndex;
            set => SetProperty(ref _selectedTabIndex, value);
        }

        public bool IsVietnamese => Loc.CurrentLanguage == "vi";
        public bool IsEnglish => Loc.CurrentLanguage == "en";

        public ICommand OpenSettingsDialogCommand { get; }
        public ICommand SwitchLanguageCommand { get; }

        public MainViewModel(
            IAdbService adbService,
            IAdbDetector adbDetector,
            ISettingsService settingsService,
            ILocalizationService? localizationService = null,
            IMdnsWifiService? mdnsService = null)
        {
            Loc = localizationService ?? new LocalizationService(settingsService);
            LogVM = new LogViewModel();
            SettingsVM = new SettingsViewModel(adbDetector, settingsService, Loc);
            DeviceVM = new DeviceViewModel(adbService, Loc, settingsService);
            AppManagerVM = new AppManagerViewModel(adbService, Loc);
            DeviceInfoVM = new DeviceInfoViewModel(adbService, Loc);
            ExplorerVM = new ExplorerViewModel(adbService, Loc);

            var mdns = mdnsService ?? new MdnsWifiService(adbService);
            WifiVM = new WifiViewModel(mdns, adbService, Loc, settingsService);
            WifiVM.OnDeviceConnectedCallback = () => _ = DeviceVM.RefreshDevicesAsync();

            Loc.OnLanguageChanged += (_, _) =>
            {
                OnPropertyChanged(nameof(IsVietnamese));
                OnPropertyChanged(nameof(IsEnglish));
            };

            // Wiring log listener
            adbService.OnLogAdded += (_, log) => LogVM.AddLog(log);

            // Wiring ADB path changes
            SettingsVM.OnAdbPathChanged += path =>
            {
                DeviceVM.UpdateAdbPath(path);
                AppManagerVM.SetAdbPathAndDevice(path, DeviceVM.SelectedDevice);
                DeviceInfoVM.SetAdbPathAndDevice(path, DeviceVM.SelectedDevice);
                ExplorerVM.SetAdbPathAndDevice(path, DeviceVM.SelectedDevice);
                WifiVM.UpdateAdbPath(path);
            };

            // Wiring Device Selection
            DeviceVM.OnDeviceSelected += device =>
            {
                AppManagerVM.SetAdbPathAndDevice(SettingsVM.AdbPath, device);
                DeviceInfoVM.SetAdbPathAndDevice(SettingsVM.AdbPath, device);
                ExplorerVM.SetAdbPathAndDevice(SettingsVM.AdbPath, device);
            };

            OpenSettingsDialogCommand = new RelayCommand(() => SelectedTabIndex = 5);
            SwitchLanguageCommand = new RelayCommand(lang =>
            {
                if (lang is string langStr && !string.IsNullOrEmpty(langStr))
                {
                    Loc.SetLanguage(langStr);
                }
            });
        }

        public async Task InitializeAsync()
        {
            await SettingsVM.InitializeAsync();
        }
    }
}
