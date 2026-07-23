using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using ADBManager.Models;
using ADBManager.Services;

namespace ADBManager.ViewModels
{
    public class AppManagerViewModel : ViewModelBase
    {
        private readonly IAdbService _adbService;
        private string? _adbPath;
        private AdbDevice? _activeDevice;

        private List<AppPackage> _allPackagesCache = new();

        public ObservableCollection<AppPackage> FilteredPackages { get; } = new();

        private AppPackage? _selectedPackage;
        public AppPackage? SelectedPackage
        {
            get => _selectedPackage;
            set
            {
                if (SetProperty(ref _selectedPackage, value))
                {
                    OnPropertyChanged(nameof(CanUninstallSelectedPackage));
                    OnPropertyChanged(nameof(IsSystemAppSelected));
                    OnPropertyChanged(nameof(UninstallPackageCommand));
                    OnPropertyChanged(nameof(RestorePackageCommand));
                    (UninstallPackageCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
                    (RestorePackageCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
                    System.Windows.Input.CommandManager.InvalidateRequerySuggested();
                    _ = LoadPackageDetailsAsync(value);
                }
            }
        }

        private AppPackageDetails? _selectedPackageDetails;
        public AppPackageDetails? SelectedPackageDetails
        {
            get => _selectedPackageDetails;
            set => SetProperty(ref _selectedPackageDetails, value);
        }

        private string _searchText = string.Empty;
        public string SearchText
        {
            get => _searchText;
            set
            {
                if (SetProperty(ref _searchText, value))
                {
                    ApplyFilter();
                }
            }
        }

        private AppFilterType _selectedFilter = AppFilterType.All;
        public AppFilterType SelectedFilter
        {
            get => _selectedFilter;
            set
            {
                if (SetProperty(ref _selectedFilter, value))
                {
                    _ = LoadPackagesAsync();
                }
            }
        }

        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        private string _statusMessage = string.Empty;
        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        private bool? _isAllSelected = false;
        public bool? IsAllSelected
        {
            get => _isAllSelected;
            set
            {
                if (SetProperty(ref _isAllSelected, value) && value.HasValue)
                {
                    bool select = value.Value;
                    foreach (var pkg in FilteredPackages)
                    {
                        pkg.IsSelected = select && pkg.CanUninstall;
                    }
                    UpdateSelectedCount();
                }
            }
        }

        private int _selectedCount;
        public int SelectedCount
        {
            get => _selectedCount;
            private set
            {
                if (SetProperty(ref _selectedCount, value))
                {
                    OnPropertyChanged(nameof(HasSelectedPackages));
                    OnPropertyChanged(nameof(UninstallSelectedButtonText));
                    OnPropertyChanged(nameof(UninstallSelectedPackagesCommand));
                }
            }
        }

        public string UninstallSelectedButtonText => Loc != null
            ? Loc.GetString("UninstallSelected", SelectedCount)
            : $"🗑️ Gỡ ứng dụng đã chọn ({SelectedCount})";

        public bool HasSelectedPackages => SelectedCount > 0 && _activeDevice?.IsOnline == true;

        public bool CanUninstallSelectedPackage => SelectedPackage != null && SelectedPackage.CanUninstall && _activeDevice?.IsOnline == true;
        public bool IsSystemAppSelected => SelectedPackage?.IsSystemApp == true;

        // Dialog Handlers
        public Func<AppPackage, Task<bool>>? ConfirmUserUninstallHandler { get; set; }
        public Func<AppPackage, Task<bool>>? ConfirmSystemUninstallHandler { get; set; }

        public ICommand RefreshPackagesCommand { get; }
        public ICommand UninstallPackageCommand { get; }
        public ICommand UninstallSelectedPackagesCommand { get; }
        public ICommand RestorePackageCommand { get; }
        public ICommand InstallApkCommand { get; }

        public ILocalizationService? Loc { get; }

        public AppManagerViewModel(IAdbService adbService, ILocalizationService? loc = null)
        {
            _adbService = adbService;
            Loc = loc;

            if (Loc != null)
            {
                Loc.OnLanguageChanged += (_, _) =>
                {
                    ApplyFilter();
                    OnPropertyChanged(nameof(SelectedPackageDetails));
                    OnPropertyChanged(nameof(UninstallSelectedButtonText));
                };
            }

            RefreshPackagesCommand = new AsyncRelayCommand(LoadPackagesAsync, () => !string.IsNullOrEmpty(_adbPath) && _activeDevice?.IsOnline == true);
            UninstallPackageCommand = new AsyncRelayCommand(UninstallPackageAsync, () => CanUninstallSelectedPackage);
            UninstallSelectedPackagesCommand = new AsyncRelayCommand(UninstallSelectedPackagesAsync, () => HasSelectedPackages);
            RestorePackageCommand = new AsyncRelayCommand(RestorePackageAsync, () => SelectedPackage != null && IsSystemAppSelected && _activeDevice?.IsOnline == true);
            InstallApkCommand = new AsyncRelayCommand(InstallApkAsync, () => !string.IsNullOrEmpty(_adbPath) && _activeDevice?.IsOnline == true);
        }

        public void SetAdbPathAndDevice(string? adbPath, AdbDevice? device)
        {
            _adbPath = adbPath;
            _activeDevice = device;

            OnPropertyChanged(nameof(RefreshPackagesCommand));
            OnPropertyChanged(nameof(UninstallPackageCommand));
            OnPropertyChanged(nameof(UninstallSelectedPackagesCommand));
            OnPropertyChanged(nameof(RestorePackageCommand));
            OnPropertyChanged(nameof(InstallApkCommand));
            OnPropertyChanged(nameof(CanUninstallSelectedPackage));
            OnPropertyChanged(nameof(HasSelectedPackages));

            if (!string.IsNullOrEmpty(_adbPath) && _activeDevice?.IsOnline == true)
            {
                _ = LoadPackagesAsync();
            }
            else
            {
                _allPackagesCache.Clear();
                FilteredPackages.Clear();
                SelectedPackage = null;
                SelectedPackageDetails = null;
                StatusMessage = Loc != null ? Loc["NoValidDeviceSelected"] : "Chưa chọn thiết bị hợp lệ.";
            }
        }

        public async Task LoadPackagesAsync()
        {
            if (string.IsNullOrEmpty(_adbPath) || _activeDevice?.IsOnline != true) return;

            try
            {
                IsLoading = true;
                StatusMessage = Loc != null ? Loc["LoadingPackages"] : "Đang tải danh sách ứng dụng...";
                SelectedPackageDetails = null;

                _allPackagesCache = await _adbService.GetPackagesAsync(_adbPath, _activeDevice.Serial, SelectedFilter);
                ApplyFilter();

                if (Loc != null)
                {
                    StatusMessage = FilteredPackages.Count == 0
                        ? Loc["NoMatchingPackagesFound"]
                        : Loc.GetString("LoadedPackagesCount", FilteredPackages.Count, SelectedFilter);
                }
                else
                {
                    StatusMessage = FilteredPackages.Count == 0
                        ? "Không tìm thấy ứng dụng nào phù hợp."
                        : $"Đã tải {FilteredPackages.Count} ứng dụng ({SelectedFilter}).";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = Loc != null ? Loc.GetString("ErrorLoadPackages", ex.Message) : $"Lỗi khi tải ứng dụng: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void ApplyFilter()
        {
            foreach (var pkg in FilteredPackages)
            {
                pkg.PropertyChanged -= Package_PropertyChanged;
            }

            FilteredPackages.Clear();
            var query = _allPackagesCache.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                string search = SearchText.Trim().ToLowerInvariant();
                query = query.Where(p => p.PackageName.ToLowerInvariant().Contains(search));
            }

            foreach (var pkg in query)
            {
                pkg.Loc = Loc;
                pkg.NotifyLocalizationChanged();
                pkg.PropertyChanged += Package_PropertyChanged;
                FilteredPackages.Add(pkg);
            }

            if (SelectedPackage != null && !FilteredPackages.Contains(SelectedPackage))
            {
                SelectedPackage = FilteredPackages.FirstOrDefault();
            }

            UpdateSelectedCount();
        }

        private void Package_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(AppPackage.IsSelected))
            {
                UpdateSelectedCount();
            }
        }

        private void UpdateSelectedCount()
        {
            SelectedCount = FilteredPackages.Count(p => p.IsSelected);
            if (FilteredPackages.Count == 0)
            {
                _isAllSelected = false;
            }
            else if (SelectedCount == FilteredPackages.Count)
            {
                _isAllSelected = true;
            }
            else if (SelectedCount == 0)
            {
                _isAllSelected = false;
            }
            else
            {
                _isAllSelected = null;
            }
            OnPropertyChanged(nameof(IsAllSelected));
        }

        private async Task UninstallSelectedPackagesAsync()
        {
            var selectedList = FilteredPackages.Where(p => p.IsSelected && !p.IsBlacklisted).ToList();
            if (selectedList.Count == 0 || string.IsNullOrEmpty(_adbPath) || _activeDevice?.IsOnline != true) return;

            int count = selectedList.Count;
            int successCount = 0;

            try
            {
                IsLoading = true;
                StatusMessage = Loc != null ? Loc.GetString("UninstallingSelectedCount", count) : $"Đang gỡ {count} ứng dụng đã chọn...";

                foreach (var pkg in selectedList)
                {
                    StatusMessage = Loc != null ? Loc.GetString("UninstallingPackage", pkg.PackageName) : $"Đang gỡ {pkg.PackageName}...";

                    AdbCommandResult res;
                    if (pkg.IsSystemApp)
                    {
                        res = await _adbService.UninstallSystemAppAsync(_adbPath, _activeDevice.Serial, pkg.PackageName);
                    }
                    else
                    {
                        res = await _adbService.UninstallUserAppAsync(_adbPath, _activeDevice.Serial, pkg.PackageName);
                    }

                    if (res.IsSuccess)
                    {
                        successCount++;
                    }
                }

                StatusMessage = Loc != null 
                    ? Loc.GetString("UninstallSuccessCount", successCount, count) 
                    : $"Đã gỡ thành công {successCount}/{count} ứng dụng.";
                await LoadPackagesAsync();
            }
            catch (Exception ex)
            {
                StatusMessage = Loc != null ? Loc.GetString("ErrorUninstallMultiple", ex.Message) : $"Lỗi khi gỡ nhiều ứng dụng: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task LoadPackageDetailsAsync(AppPackage? package)
        {
            if (package == null || string.IsNullOrEmpty(_adbPath) || _activeDevice?.IsOnline != true)
            {
                SelectedPackageDetails = null;
                return;
            }

            try
            {
                var details = await _adbService.GetPackageDetailsAsync(_adbPath, _activeDevice.Serial, package.PackageName);
                SelectedPackageDetails = details;
                package.ApkPath = details.ApkPath;
                package.VersionName = details.VersionName;
                package.VersionCode = details.VersionCode;
            }
            catch
            {
                // Fallback details if fetch failed
                SelectedPackageDetails = new AppPackageDetails
                {
                    PackageName = package.PackageName,
                    ApkPath = Loc != null ? Loc["Unknown"] : "Chưa rõ",
                    VersionName = Loc != null ? Loc["Unknown"] : "Chưa rõ"
                };
            }
        }

        private async Task UninstallPackageAsync()
        {
            if (SelectedPackage == null || string.IsNullOrEmpty(_adbPath) || _activeDevice?.IsOnline != true) return;

            var pkg = SelectedPackage;

            if (pkg.IsBlacklisted)
            {
                StatusMessage = Loc != null 
                    ? Loc.GetString("BlacklistedPackageCannotUninstall", pkg.BlacklistReason)
                    : $"Ứng dụng bị khóa không thể gỡ: {pkg.BlacklistReason}";
                return;
            }

            try
            {
                bool confirmed = false;
                if (pkg.IsSystemApp)
                {
                    if (ConfirmSystemUninstallHandler != null)
                    {
                        confirmed = await ConfirmSystemUninstallHandler(pkg);
                    }
                    else
                    {
                        confirmed = true;
                    }
                }
                else
                {
                    if (ConfirmUserUninstallHandler != null)
                    {
                        confirmed = await ConfirmUserUninstallHandler(pkg);
                    }
                    else
                    {
                        confirmed = true;
                    }
                }

                if (!confirmed) return;

                IsLoading = true;
                StatusMessage = Loc != null ? Loc.GetString("UninstallingApp", pkg.PackageName) : $"Đang gỡ ứng dụng {pkg.PackageName}...";

                AdbCommandResult res;
                if (pkg.IsSystemApp)
                {
                    res = await _adbService.UninstallSystemAppAsync(_adbPath, _activeDevice.Serial, pkg.PackageName);
                }
                else
                {
                    res = await _adbService.UninstallUserAppAsync(_adbPath, _activeDevice.Serial, pkg.PackageName);
                }

                if (res.IsSuccess)
                {
                    StatusMessage = Loc != null ? Loc.GetString("UninstallSuccessApp", pkg.PackageName) : $"Đã gỡ thành công ứng dụng {pkg.PackageName}.";
                    await LoadPackagesAsync();
                }
                else
                {
                    StatusMessage = Loc != null ? Loc.GetString("UninstallFailedApp", res.RawError.Trim()) : $"Gỡ ứng dụng thất bại: {res.RawError.Trim()}";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = Loc != null ? Loc.GetString("UninstallErrorApp", ex.Message) : $"Lỗi trong quá trình gỡ: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task RestorePackageAsync()
        {
            if (SelectedPackage == null || string.IsNullOrEmpty(_adbPath) || _activeDevice?.IsOnline != true) return;

            var pkg = SelectedPackage;

            try
            {
                IsLoading = true;
                StatusMessage = Loc != null ? Loc.GetString("RestoringSystemApp", pkg.PackageName) : $"Đang khôi phục ứng dụng hệ thống {pkg.PackageName}...";

                var res = await _adbService.RestoreSystemAppAsync(_adbPath, _activeDevice.Serial, pkg.PackageName);

                if (res.IsSuccess)
                {
                    StatusMessage = Loc != null ? Loc.GetString("RestoreSuccessApp", pkg.PackageName) : $"Đã khôi phục thành công ứng dụng {pkg.PackageName}.";
                    await LoadPackagesAsync();
                }
                else
                {
                    StatusMessage = Loc != null ? Loc.GetString("RestoreFailedApp", res.RawError.Trim()) : $"Khôi phục thất bại: {res.RawError.Trim()}";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = Loc != null ? Loc.GetString("RestoreErrorApp", ex.Message) : $"Lỗi khôi phục: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task InstallApkAsync()
        {
            if (string.IsNullOrEmpty(_adbPath) || _activeDevice?.IsOnline != true) return;

            var openFileDialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = Loc != null ? Loc["SelectApkFileTitle"] : "Chọn file APK để cài đặt",
                Filter = Loc != null ? Loc["ApkFileFilter"] : "Gói ứng dụng Android (*.apk)|*.apk|Tất cả tệp (*.*)|*.*"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                string apkPath = openFileDialog.FileName;
                string apkFileName = System.IO.Path.GetFileName(apkPath);

                try
                {
                    IsLoading = true;
                    StatusMessage = Loc != null ? Loc.GetString("InstallingApkFrom", apkFileName) : $"Đang cài đặt ứng dụng từ {apkFileName}...";

                    var res = await _adbService.InstallApkAsync(_adbPath, _activeDevice.Serial, apkPath);

                    if (res.IsSuccess)
                    {
                        StatusMessage = Loc != null ? Loc.GetString("InstallApkSuccess", apkFileName) : $"Cài đặt ứng dụng {apkFileName} thành công!";
                        await LoadPackagesAsync();
                    }
                    else
                    {
                        StatusMessage = Loc != null ? Loc.GetString("InstallApkFailed", res.RawError.Trim()) : $"Cài đặt ứng dụng thất bại: {res.RawError.Trim()}";
                    }
                }
                catch (Exception ex)
                {
                    StatusMessage = Loc != null ? Loc.GetString("InstallApkError", ex.Message) : $"Lỗi khi cài đặt APK: {ex.Message}";
                }
                finally
                {
                    IsLoading = false;
                }
            }
        }
    }
}
