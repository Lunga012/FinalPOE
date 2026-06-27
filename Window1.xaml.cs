using System.Windows;
using System.Windows.Input;

namespace CybersecurityBot
{
    public partial class Window1 : Window
    {
        public string ResponseText { get; private set; }

        public Window1(string prompt)
        {
            InitializeComponent();
            lblPrompt.Text = prompt;
            txtInput.Focus();
        }

        private void BtnOK_Click(object sender, RoutedEventArgs e)
        {
            ConfirmInput();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void TxtInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                ConfirmInput();
            }
        }

        private void ConfirmInput()
        {
            ResponseText = txtInput.Text.Trim();
            if (string.IsNullOrEmpty(ResponseText))
            {
                MessageBox.Show("Please enter a valid value.", "Input Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            DialogResult = true;
            Close();
        }
    }
}
