using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using ADBManager.Models;

namespace ADBManager.ViewModels
{
    public class LogViewModel : ViewModelBase
    {
        public ObservableCollection<AdbLogEntry> Logs { get; } = new();

        private AdbLogEntry? _selectedLog;
        public AdbLogEntry? SelectedLog
        {
            get => _selectedLog;
            set => SetProperty(ref _selectedLog, value);
        }

        public ICommand ClearLogsCommand { get; }

        public LogViewModel()
        {
            ClearLogsCommand = new RelayCommand(ClearLogs);
        }

        public void AddLog(AdbLogEntry entry)
        {
            if (Application.Current != null)
            {
                Application.Current.Dispatcher.Invoke(() => Logs.Add(entry));
            }
            else
            {
                Logs.Add(entry);
            }
        }

        private void ClearLogs()
        {
            Logs.Clear();
            SelectedLog = null;
        }
    }
}
