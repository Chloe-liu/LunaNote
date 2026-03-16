using System.Windows;
using LunaNote.Services;

namespace LunaNote.Views
{
    public partial class ConfirmActionWindow : Window
    {
        public ConfirmActionWindow(
            string title,
            string message,
            string? confirmButtonText = null,
            string? cancelButtonText = null)
        {
            InitializeComponent();
            TitleTextBlock.Text = title;
            MessageTextBlock.Text = message;
            ConfirmButton.Content = string.IsNullOrWhiteSpace(confirmButtonText)
                ? LocalizationService.ResolveString("Confirm.Button.Confirm")
                : confirmButtonText;
            CancelButton.Content = string.IsNullOrWhiteSpace(cancelButtonText)
                ? LocalizationService.ResolveString("Confirm.Button.Cancel")
                : cancelButtonText;
        }

        private void OnConfirmClick(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }
    }
}
