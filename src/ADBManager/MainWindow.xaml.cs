using System.Threading.Tasks;
using System.Windows;
using ADBManager.Models;
using ADBManager.ViewModels;
using ADBManager.Views;

namespace ADBManager
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            DataContextChanged += MainWindow_DataContextChanged;
        }

        private void MainWindow_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (DataContext is MainViewModel mainVm)
            {
                mainVm.AppManagerVM.ConfirmUserUninstallHandler = ShowConfirmUninstallDialogAsync;
                mainVm.AppManagerVM.ConfirmSystemUninstallHandler = ShowConfirmUninstallDialogAsync;
            }
        }

        private Task<bool> ShowConfirmUninstallDialogAsync(AppPackage package)
        {
            var tcs = new TaskCompletionSource<bool>();

            Dispatcher.Invoke(() =>
            {
                try
                {
                    var mainVm = DataContext as MainViewModel;
                    var dialog = new ConfirmUninstallWindow(package, mainVm?.Loc)
                    {
                        Owner = this
                    };

                    bool? result = dialog.ShowDialog();
                    tcs.SetResult(result == true && dialog.IsConfirmed);
                }
                catch (System.Exception ex)
                {
                    tcs.SetResult(false);
                }
            });

            return tcs.Task;
        }
    }
}