using LunaNote.Database;
using MaterialDesignThemes.Wpf;
using System.Linq;

namespace LunaNote.Services
{
    public interface IThemePreferenceService
    {
        void ApplySavedTheme();
    }

    public sealed class ThemePreferenceService : IThemePreferenceService
    {
        private readonly ILunaNoteDbContextFactory _dbContextFactory;
        private readonly IUserSession _userSession;

        public ThemePreferenceService(ILunaNoteDbContextFactory dbContextFactory, IUserSession userSession)
        {
            _dbContextFactory = dbContextFactory;
            _userSession = userSession;
        }

        public void ApplySavedTheme()
        {
            if (!_userSession.IsAuthenticated || !_userSession.CurrentUserId.HasValue)
            {
                return;
            }

            using var dbContext = _dbContextFactory.CreateDbContext();
            var settings = dbContext.AppSettings.SingleOrDefault(x => x.UserId == _userSession.CurrentUserId.Value);
            if (settings == null)
            {
                return;
            }

            var paletteHelper = new PaletteHelper();
            var theme = paletteHelper.GetTheme();

            theme.SetBaseTheme(settings.SelectedBaseThemeIndex == 1 ? Theme.Dark : Theme.Light);
            theme.SetPrimaryColor(MacaronThemePalette.GetPrimaryColor(settings.SelectedPrimaryColorIndex));
            theme.SetSecondaryColor(MacaronThemePalette.GetAccentColor(settings.SelectedAccentColorIndex));

            paletteHelper.SetTheme(theme);
            ThemeChangeNotifier.NotifyThemeChanged();
        }
    }
}
