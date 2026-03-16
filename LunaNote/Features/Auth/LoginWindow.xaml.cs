using LunaNote.Services;
using System.Windows;
using System.Windows.Input;

namespace LunaNote.Views
{
    public partial class LoginWindow : Window
    {
        private readonly IUserAuthService _userAuthService;
        private readonly IUserSession _userSession;
        public string? InitialUsername { get; set; }

        public LoginWindow(IUserAuthService userAuthService, IUserSession userSession)
        {
            InitializeComponent();
            _userAuthService = userAuthService;
            _userSession = userSession;
            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            UsernameTextBox.Text = InitialUsername?.Trim() ?? string.Empty;
            PasswordBox.Password = string.Empty;

            if (string.IsNullOrWhiteSpace(UsernameTextBox.Text))
            {
                UsernameTextBox.Focus();
                return;
            }

            PasswordBox.Focus();
        }

        private void OnLoginClick(object sender, RoutedEventArgs e)
        {
            ErrorTextBlock.Text = string.Empty;

            if (!_userAuthService.TryLogin(UsernameTextBox.Text, PasswordBox.Password, out var user, out var errorMessage) || user == null)
            {
                ErrorTextBlock.Text = errorMessage;
                return;
            }

            _userSession.SetSession(user.Id, user.Username);
            DialogResult = true;
            Close();
        }

        private void OnRegisterClick(object sender, RoutedEventArgs e)
        {
            ErrorTextBlock.Text = string.Empty;

            if (!_userAuthService.TryRegister(UsernameTextBox.Text, PasswordBox.Password, out var user, out var errorMessage) || user == null)
            {
                ErrorTextBlock.Text = errorMessage;
                return;
            }

            _userSession.SetSession(user.Id, user.Username);
            DialogResult = true;
            Close();
        }

        private void OnTitleBarMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        private void OnCloseClick(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
