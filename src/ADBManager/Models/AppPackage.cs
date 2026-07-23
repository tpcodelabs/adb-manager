using System.ComponentModel;
using System.Runtime.CompilerServices;
using ADBManager.Services;

namespace ADBManager.Models
{
    public enum AppFilterType
    {
        All,
        User,
        System
    }

    public class AppPackage : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public ILocalizationService? Loc { get; set; }

        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;
                    OnPropertyChanged();
                }
            }
        }

        public string PackageName { get; set; } = string.Empty;
        public bool IsSystemApp { get; set; }
        private string _versionName = string.Empty;
        public string VersionName
        {
            get => _versionName;
            set
            {
                if (_versionName != value)
                {
                    _versionName = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(DisplayVersion));
                }
            }
        }

        private string _versionCode = string.Empty;
        public string VersionCode
        {
            get => _versionCode;
            set
            {
                if (_versionCode != value)
                {
                    _versionCode = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(DisplayVersion));
                }
            }
        }

        public string ApkPath { get; set; } = string.Empty;
        public bool IsBlacklisted { get; set; }

        private string _blacklistReason = string.Empty;
        public string BlacklistReason
        {
            get
            {
                if (IsBlacklisted)
                {
                    SystemAppBlacklist.IsBlacklisted(PackageName, out var reason, Loc);
                    return reason;
                }
                return _blacklistReason;
            }
            set => _blacklistReason = value;
        }

        public bool IsInstalledForUser { get; set; } = true;

        public string TypeLabel => Loc != null
            ? (IsSystemApp ? Loc["TypeSystem"] : Loc["TypeUser"])
            : (IsSystemApp ? "Hệ thống" : "Người dùng");

        public string DisplayVersion
        {
            get
            {
                bool hasName = !string.IsNullOrWhiteSpace(VersionName) && VersionName != "Chưa rõ" && VersionName != "Unknown";
                bool hasCode = !string.IsNullOrWhiteSpace(VersionCode) && VersionCode != "Chưa rõ" && VersionCode != "Unknown";

                if (hasName && hasCode)
                    return $"{VersionName} ({VersionCode})";
                if (hasName)
                    return VersionName;
                if (hasCode)
                    return $"v{VersionCode}";

                return Loc != null ? Loc["Unknown"] : "Chưa rõ";
            }
        }

        public bool CanUninstall => !IsSystemApp && !IsBlacklisted;

        public void NotifyLocalizationChanged()
        {
            OnPropertyChanged(nameof(TypeLabel));
            OnPropertyChanged(nameof(DisplayVersion));
            OnPropertyChanged(nameof(BlacklistReason));
        }

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
