using LunaNote.Services;
using MaterialDesignThemes.Wpf;
using Prism.Ioc;
using Prism.Mvvm;
using Prism.Regions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace LunaNote.Views
{
    public partial class SettingsView : UserControl
    {
        public SettingsView()
        {
            InitializeComponent();
        }

        private void OnThemeToggleChanged(object sender, RoutedEventArgs e)
        {
            var paletteHelper = new PaletteHelper();
            var theme = paletteHelper.GetTheme();

            if (sender is ToggleButton toggleButton && toggleButton.IsChecked == true)
            {
                theme.SetBaseTheme(Theme.Dark);
            }
            else
            {
                theme.SetBaseTheme(Theme.Light);
            }

            paletteHelper.SetTheme(theme);
            ThemeChangeNotifier.NotifyThemeChanged();
        }

        private void OnPrimaryColorChanged(object sender, SelectionChangedEventArgs e)
        {
            var paletteHelper = new PaletteHelper();
            var theme = paletteHelper.GetTheme();

            if (sender is Selector selector && selector.SelectedIndex >= 0)
            {
                theme.SetPrimaryColor(MacaronThemePalette.GetPrimaryColor(selector.SelectedIndex));
                paletteHelper.SetTheme(theme);
                ThemeChangeNotifier.NotifyThemeChanged();
            }
        }

        private void OnAccentColorChanged(object sender, SelectionChangedEventArgs e)
        {
            var paletteHelper = new PaletteHelper();
            var theme = paletteHelper.GetTheme();

            if (sender is Selector selector && selector.SelectedIndex >= 0)
            {
                theme.SetSecondaryColor(MacaronThemePalette.GetAccentColor(selector.SelectedIndex));
                paletteHelper.SetTheme(theme);
                ThemeChangeNotifier.NotifyThemeChanged();
            }
        }

        private void OnLogoutClick(object sender, RoutedEventArgs e)
        {
            var container = ContainerLocator.Container;
            if (container == null)
            {
                return;
            }

            var app = Application.Current;
            if (app == null)
            {
                return;
            }

            var oldMainWindow = app.MainWindow;
            var confirmDialog = new ConfirmActionWindow(
                LocalizationService.ResolveString("Settings.Logout.ConfirmTitle"),
                LocalizationService.ResolveString("Settings.Logout.ConfirmMessage"),
                LocalizationService.ResolveString("Settings.Logout.ConfirmButton"),
                LocalizationService.ResolveString("Confirm.Button.Cancel"));
            if (oldMainWindow != null)
            {
                confirmDialog.Owner = oldMainWindow;
            }

            var confirmed = confirmDialog.ShowDialog() == true;
            if (!confirmed)
            {
                return;
            }

            var userSession = container.Resolve<IUserSession>();
            var lastUsername = userSession.CurrentUsername;
            userSession.Clear();

            var regionManager = container.Resolve<IRegionManager>();
            if (regionManager.Regions.ContainsRegionWithName("ContentRegion"))
            {
                regionManager.Regions.Remove("ContentRegion");
            }

            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            oldMainWindow?.Close();

            container.Resolve<ILoginThemeService>().ApplyLoginTheme();
            var loginWindow = container.Resolve<LoginWindow>();
            loginWindow.InitialUsername = lastUsername;
            var loginResult = loginWindow.ShowDialog();
            if (loginResult == true && userSession.IsAuthenticated)
            {
                container.Resolve<ILocalizationPreferenceService>().ApplySavedLanguage();
                container.Resolve<IThemePreferenceService>().ApplySavedTheme();
                container.Resolve<IFontPreferenceService>().ApplySavedFontSettings();

                var newMainWindow = container.Resolve<MainWindow>();
                ViewModelLocator.SetAutoWireViewModel(newMainWindow, true);
                RegionManager.SetRegionManager(newMainWindow, regionManager);
                RegionManager.UpdateRegions();

                app.MainWindow = newMainWindow;
                app.ShutdownMode = ShutdownMode.OnMainWindowClose;

                newMainWindow.Show();
                return;
            }

            app.Shutdown();
        }
    }
}
