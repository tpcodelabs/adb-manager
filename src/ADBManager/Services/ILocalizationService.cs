using System;
using System.ComponentModel;

namespace ADBManager.Services
{
    public interface ILocalizationService : INotifyPropertyChanged
    {
        string CurrentLanguage { get; set; }
        string this[string key] { get; }
        event EventHandler? OnLanguageChanged;
        void SetLanguage(string langCode);
        string GetString(string key, params object[] args);
    }
}
