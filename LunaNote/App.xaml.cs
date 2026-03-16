using LunaNote.Database;
using LunaNote.Services;
using LunaNote.Views;
using Microsoft.EntityFrameworkCore;
using Prism.DryIoc;
using Prism.Ioc;
using Prism.Modularity;
using System;
using System.Linq;
using System.Windows;

namespace LunaNote
{
    public partial class App : PrismApplication
    {
        protected override Window CreateShell()
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            var userSession = Container.Resolve<IUserSession>();
            userSession.Clear();

            var dbContextFactory = Container.Resolve<ILunaNoteDbContextFactory>();
            var loginThemeService = Container.Resolve<ILoginThemeService>();
            var lastUsedUser = GetLastUsedUser(dbContextFactory);

            if (ShouldAutoLogin(lastUsedUser))
            {
                userSession.SetSession(lastUsedUser!.Id, lastUsedUser.Username);
                UpdateLastUsedAtUtc(dbContextFactory, lastUsedUser.Id);
            }
            else
            {
                loginThemeService.ApplyLoginTheme();

                var loginWindow = Container.Resolve<LoginWindow>();
                loginWindow.InitialUsername = lastUsedUser?.Username;

                var loginResult = loginWindow.ShowDialog();
                if (loginResult != true || !userSession.IsAuthenticated)
                {
                    Shutdown();
                    return CreateHiddenWindow();
                }
            }

            if (!userSession.IsAuthenticated)
            {
                Shutdown();
                return CreateHiddenWindow();
            }

            Container.Resolve<ILocalizationPreferenceService>().ApplySavedLanguage();
            Container.Resolve<IThemePreferenceService>().ApplySavedTheme();
            Container.Resolve<IFontPreferenceService>().ApplySavedFontSettings();

            var shell = Container.Resolve<MainWindow>();
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            return shell;
        }

        protected override void RegisterTypes(IContainerRegistry containerRegistry)
        {
            containerRegistry.RegisterForNavigation<HomeView>();
            containerRegistry.RegisterForNavigation<SettingsView>();
            containerRegistry.RegisterForNavigation<AboutView>();
            containerRegistry.RegisterForNavigation<TaskView>();
            containerRegistry.RegisterForNavigation<NotesView>();
            containerRegistry.Register<LoginWindow>();

            var dbContextFactory = new LunaNoteDbContextFactory(DatabaseOptions.ConnectionString);
            containerRegistry.RegisterInstance<ILunaNoteDbContextFactory>(dbContextFactory);

            using var dbContext = dbContextFactory.CreateDbContext();
            DatabaseMigrationBootstrapper.ApplyMigrations(dbContext);

            var userSession = new UserSession();
            containerRegistry.RegisterInstance<IUserSession>(userSession);

            var userAuthService = new UserAuthService(dbContextFactory);
            containerRegistry.RegisterInstance<IUserAuthService>(userAuthService);

            var loginThemeService = new LoginThemeService();
            containerRegistry.RegisterInstance<ILoginThemeService>(loginThemeService);

            var localizationService = new LocalizationService();
            containerRegistry.RegisterInstance<ILocalizationService>(localizationService);

            var localizationPreferenceService = new LocalizationPreferenceService(dbContextFactory, userSession, localizationService);
            containerRegistry.RegisterInstance<ILocalizationPreferenceService>(localizationPreferenceService);

            var themePreferenceService = new ThemePreferenceService(dbContextFactory, userSession);
            containerRegistry.RegisterInstance<IThemePreferenceService>(themePreferenceService);

            var fontPreferenceService = new FontPreferenceService(dbContextFactory, userSession);
            containerRegistry.RegisterInstance<IFontPreferenceService>(fontPreferenceService);
        }

        protected override void ConfigureModuleCatalog(IModuleCatalog moduleCatalog)
        {
        }

        protected override void OnExit(ExitEventArgs e)
        {
            try
            {
                var userSession = Container.Resolve<IUserSession>();
                if (userSession.IsAuthenticated && userSession.CurrentUserId.HasValue)
                {
                    var dbContextFactory = Container.Resolve<ILunaNoteDbContextFactory>();
                    UpdateLastUsedAtUtc(dbContextFactory, userSession.CurrentUserId.Value);
                }
            }
            catch
            {
                // Ignore exit-time persistence errors.
            }

            base.OnExit(e);
        }

        private static LastUsedUserInfo? GetLastUsedUser(ILunaNoteDbContextFactory dbContextFactory)
        {
            using var dbContext = dbContextFactory.CreateDbContext();
            return dbContext.Users
                .AsNoTracking()
                .OrderByDescending(x => x.LastUsedAtUtc ?? x.LastLoginAtUtc ?? x.CreatedAtUtc)
                .Select(x => new LastUsedUserInfo
                {
                    Id = x.Id,
                    Username = x.Username,
                    LastUsedAtUtc = x.LastUsedAtUtc ?? x.LastLoginAtUtc
                })
                .FirstOrDefault();
        }

        private static bool ShouldAutoLogin(LastUsedUserInfo? lastUsedUser)
        {
            if (lastUsedUser == null || !lastUsedUser.LastUsedAtUtc.HasValue)
            {
                return false;
            }

            return DateTime.UtcNow - lastUsedUser.LastUsedAtUtc.Value <= TimeSpan.FromDays(7);
        }

        private static void UpdateLastUsedAtUtc(ILunaNoteDbContextFactory dbContextFactory, int userId)
        {
            using var dbContext = dbContextFactory.CreateDbContext();
            var user = dbContext.Users.SingleOrDefault(x => x.Id == userId);
            if (user == null)
            {
                return;
            }

            user.LastUsedAtUtc = DateTime.UtcNow;
            dbContext.SaveChanges();
        }

        private static Window CreateHiddenWindow()
        {
            return new Window
            {
                Visibility = Visibility.Hidden,
                ShowInTaskbar = false,
                Width = 0,
                Height = 0
            };
        }

        private sealed class LastUsedUserInfo
        {
            public int Id { get; set; }
            public string Username { get; set; } = string.Empty;
            public DateTime? LastUsedAtUtc { get; set; }
        }
    }
}
