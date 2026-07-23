using System.Windows;
using ADBManager.Models;

namespace ADBManager.Views
{
    public partial class ConfirmUninstallWindow : Window
    {
        public bool IsConfirmed { get; private set; }
        private readonly bool _isSystemApp;

        public ConfirmUninstallWindow(AppPackage package, Services.ILocalizationService? loc = null)
        {
            InitializeComponent();
            _isSystemApp = package.IsSystemApp;

            TxtPackageName.Text = package.PackageName;

            if (loc != null)
            {
                Title = _isSystemApp ? loc["ConfirmUninstallSystemTitle"] : loc["ConfirmUninstallUserTitle"];
                TxtTitle.Text = Title;
                TxtHeaderWarning.Text = loc["ConfirmSystemWarningHeader"];
                TxtDescWarning.Text = loc["ConfirmSystemWarningDesc"];
                ChkUnderstandRisk.Content = loc["ConfirmUnderstandRisk"];
                BtnCancel.Content = loc["BtnCancel"];
                BtnConfirm.Content = loc["BtnConfirmUninstall"];
            }

            if (_isSystemApp)
            {
                BorderSystemWarning.Visibility = Visibility.Visible;
                ChkUnderstandRisk.Visibility = Visibility.Visible;
                BtnConfirm.IsEnabled = false;
            }
            else
            {
                BorderSystemWarning.Visibility = Visibility.Collapsed;
                ChkUnderstandRisk.Visibility = Visibility.Collapsed;
                BtnConfirm.IsEnabled = true;
            }
        }

        private void ChkUnderstandRisk_Changed(object sender, RoutedEventArgs e)
        {
            if (_isSystemApp)
            {
                BtnConfirm.IsEnabled = ChkUnderstandRisk.IsChecked == true;
            }
        }

        private void BtnConfirm_Click(object sender, RoutedEventArgs e)
        {
            IsConfirmed = true;
            DialogResult = true;
            Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            IsConfirmed = false;
            DialogResult = false;
            Close();
        }
    }
}
