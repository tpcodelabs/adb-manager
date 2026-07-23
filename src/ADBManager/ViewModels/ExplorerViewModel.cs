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
    public class ExplorerViewModel : ViewModelBase
    {
        private readonly IAdbService _adbService;
        private string? _adbPath;
        private AdbDevice? _activeDevice;

        public ILocalizationService Loc { get; }

        private string _currentPath = "/sdcard";
        public string CurrentPath
        {
            get => _currentPath;
            set => SetProperty(ref _currentPath, value);
        }

        private List<FileItem> _allFiles = new();

        public ObservableCollection<FileItem> FilteredFiles { get; } = new();

        private FileItem? _selectedFile;
        public FileItem? SelectedFile
        {
            get => _selectedFile;
            set => SetProperty(ref _selectedFile, value);
        }

        private string _searchQuery = string.Empty;
        public string SearchQuery
        {
            get => _searchQuery;
            set
            {
                if (SetProperty(ref _searchQuery, value))
                {
                    ApplyFilter();
                }
            }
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

        public ICommand GoUpCommand { get; }
        public ICommand GoHomeCommand { get; }
        public ICommand GoRootCommand { get; }
        public ICommand RefreshCommand { get; }
        public ICommand NavigateToPathCommand { get; }
        public ICommand OpenItemCommand { get; }

        public ExplorerViewModel(IAdbService adbService, ILocalizationService loc)
        {
            _adbService = adbService;
            Loc = loc;

            Loc.OnLanguageChanged += (_, _) =>
            {
                OnPropertyChanged(nameof(FilteredFiles));
                OnPropertyChanged(nameof(StatusMessage));
            };

            GoUpCommand = new AsyncRelayCommand(GoUpAsync, () => HasActiveDevice && CurrentPath != "/");
            GoHomeCommand = new AsyncRelayCommand(() => LoadDirectoryAsync("/sdcard"), () => HasActiveDevice);
            GoRootCommand = new AsyncRelayCommand(() => LoadDirectoryAsync("/"), () => HasActiveDevice);
            RefreshCommand = new AsyncRelayCommand(() => LoadDirectoryAsync(CurrentPath), () => HasActiveDevice);
            NavigateToPathCommand = new AsyncRelayCommand(() => LoadDirectoryAsync(CurrentPath), () => HasActiveDevice);
            OpenItemCommand = new AsyncRelayCommand(OpenSelectedAsync, () => HasActiveDevice && SelectedFile != null);
        }

        public void SetAdbPathAndDevice(string? adbPath, AdbDevice? device)
        {
            _adbPath = adbPath;
            _activeDevice = device;
            OnPropertyChanged(nameof(HasActiveDevice));
            OnPropertyChanged(nameof(GoUpCommand));
            OnPropertyChanged(nameof(GoHomeCommand));
            OnPropertyChanged(nameof(GoRootCommand));
            OnPropertyChanged(nameof(RefreshCommand));
            OnPropertyChanged(nameof(NavigateToPathCommand));

            if (HasActiveDevice)
            {
                _ = LoadDirectoryAsync("/sdcard");
            }
            else
            {
                _allFiles.Clear();
                FilteredFiles.Clear();
                StatusMessage = Loc["NoDeviceSelectedInfo"];
            }
        }

        public async Task LoadDirectoryAsync(string targetPath)
        {
            if (!HasActiveDevice || string.IsNullOrEmpty(_adbPath) || _activeDevice == null) return;

            string path = string.IsNullOrWhiteSpace(targetPath) ? "/sdcard" : targetPath.Trim();

            try
            {
                IsLoading = true;
                StatusMessage = Loc["LoadingFiles"];

                var list = await _adbService.GetDirectoryFilesAsync(_adbPath, _activeDevice.Serial, path);
                CurrentPath = path;
                _allFiles = list;

                ApplyFilter();

                if (FilteredFiles.Count == 0)
                {
                    StatusMessage = Loc["EmptyDirectory"];
                }
                else
                {
                    StatusMessage = string.Empty;
                }
            }
            catch (Exception ex)
            {
                StatusMessage = Loc.GetString("ErrorLoadingExplorer", ex.Message);
            }
            finally
            {
                IsLoading = false;
                OnPropertyChanged(nameof(GoUpCommand));
            }
        }

        public async Task GoUpAsync()
        {
            if (CurrentPath == "/" || string.IsNullOrWhiteSpace(CurrentPath)) return;

            string parent = System.IO.Path.GetDirectoryName(CurrentPath.TrimEnd('/'))?.Replace("\\", "/") ?? "/";
            if (string.IsNullOrWhiteSpace(parent)) parent = "/";

            await LoadDirectoryAsync(parent);
        }

        private async Task OpenSelectedAsync()
        {
            if (SelectedFile == null) return;

            if (SelectedFile.IsDirectory)
            {
                await LoadDirectoryAsync(SelectedFile.FullPath);
            }
        }

        private void ApplyFilter()
        {
            FilteredFiles.Clear();
            var query = SearchQuery?.Trim();

            IEnumerable<FileItem> items = _allFiles;
            if (!string.IsNullOrEmpty(query))
            {
                items = items.Where(f => f.Name.Contains(query, StringComparison.OrdinalIgnoreCase));
            }

            foreach (var item in items)
            {
                FilteredFiles.Add(item);
            }
        }
    }
}
