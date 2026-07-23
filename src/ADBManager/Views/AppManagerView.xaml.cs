using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using ADBManager.ViewModels;

namespace ADBManager.Views
{
    public partial class AppManagerView : UserControl
    {
        public AppManagerView()
        {
            InitializeComponent();
            DataContextChanged += AppManagerView_DataContextChanged;
        }

        private void AppManagerView_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (DataContext is MainViewModel mainVM && mainVM.AppManagerVM != null)
            {
                SetupViewModel(mainVM.AppManagerVM);
            }
            else if (DataContext is AppManagerViewModel appVM)
            {
                SetupViewModel(appVM);
            }
        }

        private void SetupViewModel(AppManagerViewModel vm)
        {
            vm.ConfirmUserUninstallHandler = (pkg) =>
            {
                var dialog = new ConfirmUninstallWindow(pkg, vm.Loc);
                var win = Window.GetWindow(this);
                if (win != null)
                {
                    dialog.Owner = win;
                }

                bool? result = dialog.ShowDialog();
                return Task.FromResult(result == true && dialog.IsConfirmed);
            };

            vm.ConfirmSystemUninstallHandler = (pkg) =>
            {
                var dialog = new ConfirmUninstallWindow(pkg, vm.Loc);
                var win = Window.GetWindow(this);
                if (win != null)
                {
                    dialog.Owner = win;
                }

                bool? result = dialog.ShowDialog();
                return Task.FromResult(result == true && dialog.IsConfirmed);
            };
        }
    }
}
