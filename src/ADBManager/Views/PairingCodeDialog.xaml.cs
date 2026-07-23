using System.Windows;
using ADBManager.Services;

namespace ADBManager.Views
{
    public partial class PairingCodeDialog : Window
    {
        public string PairingCode { get; private set; } = string.Empty;

        public PairingCodeDialog(ILocalizationService? loc = null)
        {
            InitializeComponent();
            if (loc != null)
            {
                Title = loc["WifiPairingTitle"];
                TxtTitle.Text = $"🔐 {loc["WifiPairingTitle"]}";
                TxtDesc.Text = loc["WifiPairingDesc"];
                BtnCancel.Content = loc["BtnCancel"];
                BtnPair.Content = loc["WifiPair"];
            }
            Loaded += (_, _) => TxtCode.Focus();
        }

        private void TxtCode_GotFocus(object sender, RoutedEventArgs e)
        {
            TxtCode.SelectAll();
        }

        private void BtnPair_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtCode.Text))
            {
                MessageBox.Show("Vui lòng nhập mã pairing code!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            PairingCode = TxtCode.Text.Trim();
            DialogResult = true;
            Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
