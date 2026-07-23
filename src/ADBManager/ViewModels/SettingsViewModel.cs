using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Input;
using ADBManager.Models;
using ADBManager.Services;
using Microsoft.Win32;

namespace ADBManager.ViewModels
{
    public class SettingsViewModel : ViewModelBase
    {
        private readonly IAdbDetector _adbDetector;
        private readonly ISettingsService _settingsService;
        public ILocalizationService Loc { get; }

        private string? _adbPath;
        public string? AdbPath
        {
            get => _adbPath;
            private set
            {
                if (SetProperty(ref _adbPath, value))
                {
                    OnPropertyChanged(nameof(ShortAdbPath));
                    OnPropertyChanged(nameof(IsAdbReady));
                    OnPropertyChanged(nameof(StatusText));
                    OnAdbPathChanged?.Invoke(value);
                }
            }
        }

        public string ShortAdbPath
        {
            get
            {
                if (string.IsNullOrEmpty(AdbPath)) return Loc["AdbStatusNotFound"];
                if (AdbPath.Length > 45)
                {
                    return "..." + AdbPath.Substring(AdbPath.Length - 42);
                }
                return AdbPath;
            }
        }

        private bool _isAdbReady;
        public bool IsAdbReady
        {
            get => _isAdbReady;
            private set => SetProperty(ref _isAdbReady, value);
        }

        private bool _isSearching;
        public bool IsSearching
        {
            get => _isSearching;
            private set => SetProperty(ref _isSearching, value);
        }

        private string _statusText = "";
        public string StatusText
        {
            get => string.IsNullOrEmpty(_statusText) ? (IsAdbReady ? Loc["AdbStatusReady"] : Loc["AdbStatusNotFound"]) : _statusText;
            private set => SetProperty(ref _statusText, value);
        }

        public Action<string?>? OnAdbPathChanged { get; set; }

        public ICommand DetectAdbCommand { get; }
        public ICommand BrowseAdbCommand { get; }
        public ICommand OpenDocsCommand { get; }

        public SettingsViewModel(IAdbDetector adbDetector, ISettingsService settingsService, ILocalizationService? loc = null)
        {
            _adbDetector = adbDetector;
            _settingsService = settingsService;
            Loc = loc ?? new LocalizationService(settingsService);

            Loc.OnLanguageChanged += (_, _) =>
            {
                OnPropertyChanged(nameof(ShortAdbPath));
                OnPropertyChanged(nameof(StatusText));
            };

            DetectAdbCommand = new AsyncRelayCommand(RunAutoDetectionAsync);
            BrowseAdbCommand = new AsyncRelayCommand(BrowseAdbFileAsync);
            OpenDocsCommand = new RelayCommand(OpenPlatformToolsDocs);
        }

        public async Task InitializeAsync()
        {
            var savedSettings = _settingsService.LoadSettings();
            await RunAutoDetectionAsync(savedSettings.LastAdbPath);
        }

        public async Task RunAutoDetectionAsync()
        {
            await RunAutoDetectionAsync(null);
        }

        public async Task RunAutoDetectionAsync(string? hintPath)
        {
            try
            {
                IsSearching = true;
                StatusText = Loc["AdbStatusSearching"];

                string? detected = await _adbDetector.DetectAdbPathAsync(hintPath);

                if (!string.IsNullOrEmpty(detected))
                {
                    AdbPath = detected;
                    IsAdbReady = true;
                    StatusText = Loc["AdbStatusReady"];

                    var currentSettings = _settingsService.LoadSettings();
                    currentSettings.LastAdbPath = detected;
                    await _settingsService.SaveSettingsAsync(currentSettings);
                }
                else
                {
                    AdbPath = null;
                    IsAdbReady = false;
                    StatusText = Loc["AdbStatusNotFound"];
                }
            }
            catch (Exception ex)
            {
                IsAdbReady = false;
                StatusText = $"Error: {ex.Message}";
            }
            finally
            {
                IsSearching = false;
            }
        }

        public async Task BrowseAdbFileAsync()
        {
            var openFileDialog = new OpenFileDialog
            {
                Title = Loc["SelectAdbFile"],
                Filter = "adb.exe|adb.exe|All Files (*.*)|*.*",
                FileName = "adb.exe"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                string selectedPath = openFileDialog.FileName;

                StatusText = Loc["AdbStatusVerifying"];
                bool isValid = await _adbDetector.ValidateAdbPathAsync(selectedPath);

                if (isValid)
                {
                    AdbPath = selectedPath;
                    IsAdbReady = true;
                    StatusText = Loc["AdbStatusVerified"];

                    var currentSettings = _settingsService.LoadSettings();
                    currentSettings.LastAdbPath = selectedPath;
                    await _settingsService.SaveSettingsAsync(currentSettings);
                }
                else
                {
                    StatusText = Loc["AdbStatusInvalid"];
                }
            }
        }

        private void OpenPlatformToolsDocs()
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "https://developer.android.com/tools/releases/platform-tools",
                    UseShellExecute = true
                });
            }
            catch
            {
                // Ignore if browser launch fails
            }
        }
    }
}
