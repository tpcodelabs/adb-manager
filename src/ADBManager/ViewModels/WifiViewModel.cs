using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using ADBManager.Models;
using ADBManager.Services;

namespace ADBManager.ViewModels
{
    public class WifiViewModel : ViewModelBase
    {
        private readonly IMdnsWifiService _mdnsService;
        private readonly IAdbService _adbService;
        private string? _adbPath;
        private CancellationTokenSource? _scanCts;
        private System.Windows.Threading.DispatcherTimer? _autoStopTimer;

        public ObservableCollection<WifiDevice> DiscoveredDevices { get; } = new();

        private WifiDevice? _selectedDevice;
        public WifiDevice? SelectedDevice
        {
            get => _selectedDevice;
            set => SetProperty(ref _selectedDevice, value);
        }

        private bool _isScanning;
        public bool IsScanning
        {
            get => _isScanning;
            set
            {
                if (SetProperty(ref _isScanning, value))
                {
                    OnPropertyChanged(nameof(CanStartScan));
                    OnPropertyChanged(nameof(CanStopScan));
                }
            }
        }

        private bool _isContinuousMode;
        public bool IsContinuousMode
        {
            get => _isContinuousMode;
            set => SetProperty(ref _isContinuousMode, value);
        }

        private int _scanCountdownSeconds = 15;
        public int ScanCountdownSeconds
        {
            get => _scanCountdownSeconds;
            set => SetProperty(ref _scanCountdownSeconds, value);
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

        private string _manualIpPort = string.Empty;
        public string ManualIpPort
        {
            get => _manualIpPort;
            set => SetProperty(ref _manualIpPort, value);
        }

        // Legacy 5555 scanning options
        private bool _showLegacyScanPanel;
        public bool ShowLegacyScanPanel
        {
            get => _showLegacyScanPanel;
            set => SetProperty(ref _showLegacyScanPanel, value);
        }

        private string _legacySubnet = "192.168.1";
        public string LegacySubnet
        {
            get => _legacySubnet;
            set => SetProperty(ref _legacySubnet, value);
        }

        private bool _isLegacyScanning;
        public bool IsLegacyScanning
        {
            get => _isLegacyScanning;
            set => SetProperty(ref _isLegacyScanning, value);
        }

        private int _legacyScanProgress;
        public int LegacyScanProgress
        {
            get => _legacyScanProgress;
            set => SetProperty(ref _legacyScanProgress, value);
        }

        public bool CanStartScan => !IsScanning && !string.IsNullOrEmpty(_adbPath);
        public bool CanStopScan => IsScanning;

        public Action? OnDeviceConnectedCallback { get; set; }
        public Func<WifiDevice, Task<string?>>? ShowPairingDialogFunc { get; set; }
        public Func<string, bool>? ConfirmActionFunc { get; set; }

        public ICommand StartScanCommand { get; }
        public ICommand StopScanCommand { get; }
        public ICommand ConnectCommand { get; }
        public ICommand PairCommand { get; }
        public ICommand ManualConnectCommand { get; }
        public ICommand LegacyScanCommand { get; }

        public ILocalizationService? Loc { get; }
        private readonly ISettingsService? _settingsService;
        public ObservableCollection<string> IpHistory { get; } = new();

        public WifiViewModel(
            IMdnsWifiService mdnsService,
            IAdbService adbService,
            ILocalizationService? loc = null,
            ISettingsService? settingsService = null)
        {
            _mdnsService = mdnsService;
            _adbService = adbService;
            _settingsService = settingsService;
            Loc = loc;

            LoadHistory();

            if (Loc != null)
            {
                Loc.OnLanguageChanged += (_, _) =>
                {
                    OnPropertyChanged(nameof(DiscoveredDevices));
                    UpdateStatusOnCount();
                };
            }

            StartScanCommand = new AsyncRelayCommand(StartScanAsync, () => CanStartScan);
            StopScanCommand = new RelayCommand(StopScan, () => CanStopScan);
            ConnectCommand = new AsyncRelayCommand(async (param) => await ConnectAsync(param as WifiDevice));
            PairCommand = new AsyncRelayCommand(async (param) => await PairAsync(param as WifiDevice));
            ManualConnectCommand = new AsyncRelayCommand(ManualConnectAsync, () => !string.IsNullOrEmpty(_adbPath) && !string.IsNullOrWhiteSpace(ManualIpPort));
            LegacyScanCommand = new AsyncRelayCommand(StartLegacyScanAsync, () => !string.IsNullOrEmpty(_adbPath) && !IsLegacyScanning);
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

        public void UpdateAdbPath(string? path)
        {
            _adbPath = path;
            OnPropertyChanged(nameof(CanStartScan));
            OnPropertyChanged(nameof(CanStopScan));
            OnPropertyChanged(nameof(ManualConnectCommand));
            OnPropertyChanged(nameof(LegacyScanCommand));
        }

        public async Task StartScanAsync()
        {
            if (string.IsNullOrEmpty(_adbPath) || IsScanning) return;

            StopScan(); // Reset previous scan if any

            IsScanning = true;
            ScanCountdownSeconds = 15;
            StatusMessage = Loc != null ? Loc.GetString("WifiScanning", ScanCountdownSeconds) : $"Đang quét mDNS... ({ScanCountdownSeconds}s)";

            _scanCts = new CancellationTokenSource();

            // Set auto 15-second countdown timer unless Continuous Mode is enabled
            _autoStopTimer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            _autoStopTimer.Tick += (_, _) =>
            {
                if (!IsContinuousMode)
                {
                    ScanCountdownSeconds--;
                    if (ScanCountdownSeconds <= 0)
                    {
                        StopScan();
                        return;
                    }
                    StatusMessage = Loc != null 
                        ? Loc.GetString("WifiScanning", ScanCountdownSeconds) 
                        : $"Đang quét mDNS... ({ScanCountdownSeconds}s)";
                }
                else
                {
                    StatusMessage = Loc != null 
                        ? (DiscoveredDevices.Count == 0 ? Loc["WifiNoDevices"] : Loc.GetString("WifiFoundCount", DiscoveredDevices.Count)) + " (Continuous)"
                        : $"Đã tìm thấy {DiscoveredDevices.Count} thiết bị (Theo dõi liên tục)";
                }
            };
            _autoStopTimer.Start();

            try
            {
                await _mdnsService.StartScanAsync(
                    _adbPath,
                    onDeviceDiscovered: dev =>
                    {
                        System.Windows.Application.Current?.Dispatcher.Invoke(() =>
                        {
                            dev.Loc = Loc;
                            var existing = DiscoveredDevices.FirstOrDefault(d => d.IpPort == dev.IpPort && d.ServiceType == dev.ServiceType);
                            if (existing == null)
                            {
                                DiscoveredDevices.Add(dev);
                                UpdateStatusOnCount();
                            }
                        });
                    },
                    onDeviceLost: ipPort =>
                    {
                        System.Windows.Application.Current?.Dispatcher.Invoke(() =>
                        {
                            var existing = DiscoveredDevices.FirstOrDefault(d => d.IpPort == ipPort);
                            if (existing != null)
                            {
                                DiscoveredDevices.Remove(existing);
                                UpdateStatusOnCount();
                            }
                        });
                    },
                    ct: _scanCts.Token);
            }
            catch
            {
                // Silently handle scan stop
            }
        }

        public void StopScan()
        {
            _autoStopTimer?.Stop();
            _autoStopTimer = null;

            if (_scanCts != null && !_scanCts.IsCancellationRequested)
            {
                _scanCts.Cancel();
                _scanCts.Dispose();
                _scanCts = null;
            }

            IsScanning = false;
            UpdateStatusOnCount();
        }

        private void UpdateStatusOnCount()
        {
            if (IsScanning) return;

            if (DiscoveredDevices.Count == 0)
            {
                StatusMessage = Loc != null ? Loc["WifiNoDevices"] : "Không tìm thấy thiết bị nào qua mDNS.";
            }
            else
            {
                StatusMessage = Loc != null 
                    ? Loc.GetString("WifiFoundCount", DiscoveredDevices.Count) 
                    : $"Tìm thấy {DiscoveredDevices.Count} thiết bị Wi-Fi.";
            }
        }

        public async Task ConnectAsync(WifiDevice? device)
        {
            if (device == null || string.IsNullOrEmpty(_adbPath)) return;

            string target = device.IpPort;
            if (string.IsNullOrEmpty(target)) return;

            try
            {
                IsBusy = true;
                StatusMessage = Loc != null ? Loc.GetString("WifiConnecting", target) : $"Đang kết nối {target}...";

                var res = await _adbService.ConnectDeviceAsync(_adbPath, target);
                if (res.IsSuccess)
                {
                    StatusMessage = Loc != null ? Loc.GetString("WifiConnectSuccess", target) : $"Đã kết nối {target}!";
                    await AddToHistoryAsync(target);
                    OnDeviceConnectedCallback?.Invoke();
                }
                else
                {
                    StatusMessage = Loc != null ? Loc.GetString("WifiConnectFailed", res.RawError.Trim()) : $"Kết nối thất bại: {res.RawError.Trim()}";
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

        public async Task PairAsync(WifiDevice? device)
        {
            if (device == null || string.IsNullOrEmpty(_adbPath)) return;

            string target = device.IpPort;
            if (string.IsNullOrEmpty(target)) return;

            string? code = null;
            if (ShowPairingDialogFunc != null)
            {
                code = await ShowPairingDialogFunc(device);
            }

            if (string.IsNullOrWhiteSpace(code)) return;

            try
            {
                IsBusy = true;
                StatusMessage = Loc != null ? Loc.GetString("ConnectingTo", target) : $"Đang thực hiện Pair {target}...";

                var res = await _mdnsService.PairDeviceAsync(_adbPath, target, code);
                if (res.IsSuccess)
                {
                    StatusMessage = Loc != null ? Loc["WifiPairingSuccess"] : "Pair thành công! Đang tự động kết nối...";
                    // Auto connect after pairing (FR-WIFI-06)
                    await ConnectAsync(device);
                }
                else
                {
                    StatusMessage = Loc != null ? Loc.GetString("WifiPairingFailed", res.RawError.Trim()) : $"Pair thất bại: {res.RawError.Trim()}";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = Loc != null ? Loc.GetString("WifiPairingFailed", ex.Message) : $"Lỗi Pair: {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task ManualConnectAsync()
        {
            if (string.IsNullOrEmpty(_adbPath) || string.IsNullOrWhiteSpace(ManualIpPort)) return;

            string target = ManualIpPort.Trim();
            if (!target.Contains(':')) target += ":5555";

            try
            {
                IsBusy = true;
                StatusMessage = Loc != null ? Loc.GetString("WifiConnecting", target) : $"Đang kết nối thủ công {target}...";

                var res = await _adbService.ConnectDeviceAsync(_adbPath, target);
                if (res.IsSuccess)
                {
                    StatusMessage = Loc != null ? Loc.GetString("WifiConnectSuccess", target) : $"Đã kết nối {target}!";
                    await AddToHistoryAsync(target);
                    OnDeviceConnectedCallback?.Invoke();
                }
                else
                {
                    StatusMessage = Loc != null ? Loc.GetString("WifiConnectFailed", res.RawError.Trim()) : $"Kết nối thất bại: {res.RawError.Trim()}";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = Loc != null ? Loc.GetString("ConnectError", ex.Message) : $"Lỗi: {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task StartLegacyScanAsync()
        {
            if (string.IsNullOrEmpty(_adbPath) || IsLegacyScanning) return;

            string subnet = LegacySubnet.Trim().TrimEnd('.');
            string confirmPrompt = Loc != null
                ? Loc.GetString("WifiLegacyConfirm", subnet)
                : $"Xác nhận quét dải mạng {subnet}.0/24? Thao tác này sẽ thử mở cổng 5555 trên 254 IP.";

            if (ConfirmActionFunc != null && !ConfirmActionFunc(confirmPrompt))
            {
                return;
            }

            try
            {
                IsLegacyScanning = true;
                LegacyScanProgress = 0;
                StatusMessage = Loc != null ? Loc.GetString("WifiLegacyProgress", 0) : "Đang quét dải subnet... 0%";

                var progressReporter = new Progress<int>(percent =>
                {
                    LegacyScanProgress = percent;
                    StatusMessage = Loc != null ? Loc.GetString("WifiLegacyProgress", percent) : $"Đang quét dải subnet... {percent}%";
                });

                using var cts = new CancellationTokenSource();
                var found = await _mdnsService.LegacyPortScanAsync(_adbPath, subnet, progressReporter, cts.Token);

                foreach (var dev in found)
                {
                    dev.Loc = Loc;
                    var existing = DiscoveredDevices.FirstOrDefault(d => d.IpPort == dev.IpPort);
                    if (existing == null)
                    {
                        DiscoveredDevices.Add(dev);
                    }
                }

                StatusMessage = Loc != null
                    ? Loc.GetString("WifiFoundCount", DiscoveredDevices.Count)
                    : $"Quét hoàn tất! Tìm thấy {found.Count} thiết bị legacy port 5555.";
            }
            catch (Exception ex)
            {
                StatusMessage = Loc != null ? Loc.GetString("ConnectError", ex.Message) : $"Lỗi khi quét legacy: {ex.Message}";
            }
            finally
            {
                IsLegacyScanning = false;
            }
        }
    }
}
