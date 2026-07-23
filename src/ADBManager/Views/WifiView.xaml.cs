using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using ADBManager.ViewModels;

namespace ADBManager.Views
{
    public partial class WifiView : UserControl
    {
        public WifiView()
        {
            InitializeComponent();
            DataContextChanged += WifiView_DataContextChanged;
        }

        private void WifiView_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (DataContext is MainViewModel mainVM && mainVM.WifiVM != null)
            {
                SetupViewModel(mainVM.WifiVM);
            }
            else if (DataContext is WifiViewModel wifiVM)
            {
                SetupViewModel(wifiVM);
            }
        }

        private void SetupViewModel(WifiViewModel vm)
        {
            vm.ShowPairingDialogFunc = async (device) =>
            {
                var dialog = new PairingCodeDialog(vm.Loc)
                {
                    Owner = Window.GetWindow(this)
                };

                bool? result = dialog.ShowDialog();
                if (result == true)
                {
                    return await Task.FromResult(dialog.PairingCode);
                }

                return await Task.FromResult<string?>(null);
            };

            vm.ConfirmActionFunc = (message) =>
            {
                var res = MessageBox.Show(message, "Xác nhận quét Subnet", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                return res == MessageBoxResult.Yes;
            };
        }
    }
}
