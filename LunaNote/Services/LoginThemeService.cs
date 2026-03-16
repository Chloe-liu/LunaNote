using MaterialDesignThemes.Wpf;
using System.Windows.Media;

namespace LunaNote.Services
{
    public interface ILoginThemeService
    {
        void ApplyLoginTheme();
    }

    public sealed class LoginThemeService : ILoginThemeService
    {
        public void ApplyLoginTheme()
        {
            var paletteHelper = new PaletteHelper();
            var theme = paletteHelper.GetTheme();

            theme.SetBaseTheme(Theme.Dark);
            theme.SetPrimaryColor(Color.FromRgb(0xD7, 0xC6, 0xF5));
            theme.SetSecondaryColor(Color.FromRgb(0xD7, 0xC6, 0xF5));

            paletteHelper.SetTheme(theme);
            ThemeChangeNotifier.NotifyThemeChanged();
        }
    }
}
