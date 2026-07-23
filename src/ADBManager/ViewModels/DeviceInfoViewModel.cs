using System;
using System.Threading.Tasks;
using System.Windows.Input;
using ADBManager.Models;
using ADBManager.Services;

namespace ADBManager.ViewModels
{
    public class DeviceInfoViewModel : ViewModelBase
    {
        private readonly IAdbService _adbService;
        private string? _adbPath;
        private AdbDevice? _activeDevice;

        public ILocalizationService Loc { get; }

        private DeviceInfoData? _deviceInfo;
        public DeviceInfoData? DeviceInfo
        {
            get => _deviceInfo;
            private set => SetProperty(ref _deviceInfo, value);
        }

        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            private set => SetProperty(ref _isLoading, value);
        }

        private string _statusMessage = string.Empty;
        public string StatusMessage
        {
            get => _statusMessage;
            private set => SetProperty(ref _statusMessage, value);
        }

        public bool HasActiveDevice => _activeDevice != null && _activeDevice.IsOnline;

        public ICommand RefreshInfoCommand { get; }

        public DeviceInfoViewModel(IAdbService adbService, ILocalizationService loc)
        {
            _adbService = adbService;
            Loc = loc;

            Loc.OnLanguageChanged += (_, _) =>
            {
                OnPropertyChanged(nameof(DeviceInfo));
                OnPropertyChanged(nameof(StatusMessage));
            };

            RefreshInfoCommand = new AsyncRelayCommand(LoadDeviceInfoAsync, () => HasActiveDevice);
        }

        public void SetAdbPathAndDevice(string? adbPath, AdbDevice? device)
        {
            _adbPath = adbPath;
            _activeDevice = device;
            OnPropertyChanged(nameof(HasActiveDevice));
            OnPropertyChanged(nameof(RefreshInfoCommand));

            if (HasActiveDevice)
            {
                _ = LoadDeviceInfoAsync();
            }
            else
            {
                DeviceInfo = null;
                StatusMessage = Loc["NoDeviceSelectedInfo"];
            }
        }

        public async Task LoadDeviceInfoAsync()
        {
            if (!HasActiveDevice || string.IsNullOrEmpty(_adbPath) || _activeDevice == null)
            {
                DeviceInfo = null;
                StatusMessage = Loc["NoDeviceSelectedInfo"];
                return;
            }

            try
            {
                IsLoading = true;
                StatusMessage = Loc["LoadingDeviceInfo"];

                var data = await _adbService.GetDeviceInfoAsync(_adbPath, _activeDevice.Serial);
                DeviceInfo = data;
                StatusMessage = string.Empty;
            }
            catch (Exception ex)
            {
                StatusMessage = $"Lỗi: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }
    }
}
