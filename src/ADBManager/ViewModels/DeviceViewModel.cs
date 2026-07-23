using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using ADBManager.Models;
using ADBManager.Services;

namespace ADBManager.ViewModels
{
    public class DeviceViewModel : ViewModelBase
    {
        private readonly IAdbService _adbService;
        private string? _adbPath;

        public ObservableCollection<AdbDevice> Devices { get; } = new();

        private AdbDevice? _selectedDevice;
        public AdbDevice? SelectedDevice
        {
            get => _selectedDevice;
            set
            {
                if (SetProperty(ref _selectedDevice, value))
                {
                    OnPropertyChanged(nameof(HasSelectedOnlineDevice));
                    OnDeviceSelected?.Invoke(value);
                }
            }
        }

        public bool HasSelectedOnlineDevice => SelectedDevice?.IsOnline == true;

        private string _ipPortInput = string.Empty;
        public string IpPortInput
        {
            get => _ipPortInput;
            set => SetProperty(ref _ipPortInput, value);
        }

        private bool _isBusy;
        public bool IsBusy
        {
            get => _isBusy;
            set => SetProperty(ref _isBusy, value);
        }

        private string _statusMessage = string.Empty;
        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public Action<AdbDevice?>? OnDeviceSelected { get; set; }

        public ICommand RefreshDevicesCommand { get; }
        public ICommand ConnectCommand { get; }
        public ICommand DisconnectCommand { get; }

        private readonly ISettingsService? _settingsService;
        public ObservableCollection<string> IpHistory { get; } = new();

        public ILocalizationService? Loc { get; }

        public DeviceViewModel(IAdbService adbService, ILocalizationService? loc = null, ISettingsService? settingsService = null)
        {
            _adbService = adbService;
            _settingsService = settingsService;
            Loc = loc;

            LoadHistory();

            if (Loc != null)
            {
                Loc.OnLanguageChanged += (_, _) => OnPropertyChanged(nameof(Devices));
            }

            RefreshDevicesCommand = new AsyncRelayCommand(RefreshDevicesAsync, () => !string.IsNullOrEmpty(_adbPath));
            ConnectCommand = new AsyncRelayCommand(ConnectAsync, () => !string.IsNullOrEmpty(_adbPath) && !string.IsNullOrWhiteSpace(IpPortInput));
            DisconnectCommand = new AsyncRelayCommand(DisconnectAsync, () => !string.IsNullOrEmpty(_adbPath));
        }

        public void LoadHistory()
        {
            if (_settingsService == null) return;
            try
            {
                var settings = _settingsService.LoadSettings();
                IpHistory.Clear();
                foreach (var ip in settings.RecentIpHistory)
                {
                    IpHistory.Add(ip);
                }
            }
            catch { }
        }

        public async Task AddToHistoryAsync(string ipPort)
        {
            if (_settingsService != null)
            {
                await _settingsService.AddIpHistoryAsync(ipPort);
                LoadHistory();
            }
        }

        private System.Windows.Threading.DispatcherTimer? _autoPollTimer;
        private bool _isPolling;

        public void StartAutoPolling()
        {
            if (_autoPollTimer == null)
            {
                _autoPollTimer = new System.Windows.Threading.DispatcherTimer
                {
                    Interval = TimeSpan.FromSeconds(2)
                };
                _autoPollTimer.Tick += async (_, _) => await AutoPollDevicesAsync();
            }
            if (!_autoPollTimer.IsEnabled)
            {
                _autoPollTimer.Start();
            }
        }

        public void StopAutoPolling()
        {
            _autoPollTimer?.Stop();
        }

        private async Task AutoPollDevicesAsync()
        {
            if (string.IsNullOrEmpty(_adbPath) || IsBusy || _isPolling) return;

            try
            {
                _isPolling = true;
                var list = await _adbService.GetDevicesAsync(_adbPath);

                bool countChanged = list.Count != Devices.Count;
                bool stateChanged = false;

                if (!countChanged)
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        var newDev = list[i];
                        var existingDev = Devices.FirstOrDefault(d => d.Serial == newDev.Serial);
                        if (existingDev == null || existingDev.State != newDev.State)
                        {
                            stateChanged = true;
                            break;
                        }
                    }
                }

                if (countChanged || stateChanged)
                {
                    string? previousSerial = SelectedDevice?.Serial;

                    Devices.Clear();
                    foreach (var dev in list)
                    {
                        dev.Loc = Loc;
                        Devices.Add(dev);
                    }

                    if (!string.IsNullOrEmpty(previousSerial))
                    {
                        SelectedDevice = Devices.FirstOrDefault(d => d.Serial == previousSerial) ?? Devices.FirstOrDefault();
                    }
                    else
                    {
                        SelectedDevice = Devices.FirstOrDefault();
                    }

                    if (Loc != null)
                    {
                        StatusMessage = Devices.Count == 0 
                            ? Loc["NoDevicesConnected"] 
                            : Loc.GetString("FoundDevicesCount", Devices.Count);
                    }
                    else
                    {
                        StatusMessage = Devices.Count == 0 ? "Không có thiết bị nào đang kết nối." : $"Đã tìm thấy {Devices.Count} thiết bị.";
                    }
                }
            }
            catch
            {
                // Silently ignore background polling exceptions
            }
            finally
            {
                _isPolling = false;
            }
        }

        public void UpdateAdbPath(string? path)
        {
            _adbPath = path;
            OnPropertyChanged(nameof(RefreshDevicesCommand));
            OnPropertyChanged(nameof(ConnectCommand));
            OnPropertyChanged(nameof(DisconnectCommand));

            if (!string.IsNullOrEmpty(_adbPath))
            {
                _ = RefreshDevicesAsync();
                StartAutoPolling();
            }
            else
            {
                StopAutoPolling();
                Devices.Clear();
                SelectedDevice = null;
            }
        }

        public async Task RefreshDevicesAsync()
        {
            if (string.IsNullOrEmpty(_adbPath)) return;

            try
            {
                IsBusy = true;
                StatusMessage = Loc != null ? Loc["ScanningDevices"] : "Đang quét danh sách thiết bị...";

                string? previousSerial = SelectedDevice?.Serial;

                var list = await _adbService.GetDevicesAsync(_adbPath);

                Devices.Clear();
                foreach (var dev in list)
                {
                    dev.Loc = Loc;
                    Devices.Add(dev);
                }

                if (!string.IsNullOrEmpty(previousSerial))
                {
                    SelectedDevice = Devices.FirstOrDefault(d => d.Serial == previousSerial) ?? Devices.FirstOrDefault();
                }
                else
                {
                    SelectedDevice = Devices.FirstOrDefault();
                }

                if (Loc != null)
                {
                    StatusMessage = Devices.Count == 0 
                        ? Loc["NoDevicesConnected"] 
                        : Loc.GetString("FoundDevicesCount", Devices.Count);
                }
                else
                {
                    StatusMessage = Devices.Count == 0 ? "Không có thiết bị nào đang kết nối." : $"Đã tìm thấy {Devices.Count} thiết bị.";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = Loc != null 
                    ? Loc.GetString("ErrorLoadDevices", ex.Message) 
                    : $"Lỗi khi tải danh sách thiết bị: {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task ConnectAsync()
        {
            if (string.IsNullOrEmpty(_adbPath) || string.IsNullOrWhiteSpace(IpPortInput)) return;

            string targetIpPort = IpPortInput.Trim();
            if (!targetIpPort.Contains(':'))
            {
                targetIpPort += ":5555";
                IpPortInput = targetIpPort;
            }

            try
            {
                IsBusy = true;
                StatusMessage = Loc != null ? Loc.GetString("ConnectingTo", targetIpPort) : $"Đang kết nối tới {targetIpPort}...";

                var res = await _adbService.ConnectDeviceAsync(_adbPath, targetIpPort);
                if (res.IsSuccess)
                {
                    StatusMessage = Loc != null ? Loc.GetString("ConnectSuccess", IpPortInput) : $"Kết nối thành công tới {IpPortInput}!";
                    await AddToHistoryAsync(targetIpPort);
                    await RefreshDevicesAsync();
                }
                else
                {
                    StatusMessage = Loc != null ? Loc.GetString("ConnectFailed", res.RawError.Trim()) : $"Kết nối thất bại: {res.RawError.Trim()}";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = Loc != null ? Loc.GetString("ConnectError", ex.Message) : $"Lỗi kết nối: {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task DisconnectAsync()
        {
            if (string.IsNullOrEmpty(_adbPath)) return;

            try
            {
                IsBusy = true;
                string target = SelectedDevice?.Serial ?? IpPortInput;
                StatusMessage = Loc != null ? Loc.GetString("DisconnectingFrom", target) : $"Đang ngắt kết nối {target}...";

                var res = await _adbService.DisconnectDeviceAsync(_adbPath, target);
                if (Loc != null)
                {
                    StatusMessage = res.IsSuccess ? Loc["DisconnectSuccess"] : Loc.GetString("DisconnectFailed", res.RawError.Trim());
                }
                else
                {
                    StatusMessage = res.IsSuccess ? "Đã ngắt kết nối." : $"Ngắt kết nối thất bại: {res.RawError.Trim()}";
                }

                await RefreshDevicesAsync();
            }
            catch (Exception ex)
            {
                StatusMessage = Loc != null ? Loc.GetString("DisconnectError", ex.Message) : $"Lỗi ngắt kết nối: {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}
