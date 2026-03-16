using LunaNote.Database;
using System.Linq;

namespace LunaNote.Services
{
    public interface ILocalizationPreferenceService
    {
        void ApplySavedLanguage();
    }

    public sealed class LocalizationPreferenceService : ILocalizationPreferenceService
    {
        private readonly ILunaNoteDbContextFactory _dbContextFactory;
        private readonly IUserSession _userSession;
        private readonly ILocalizationService _localizationService;

        public LocalizationPreferenceService(
            ILunaNoteDbContextFactory dbContextFactory,
            IUserSession userSession,
            ILocalizationService localizationService)
        {
            _dbContextFactory = dbContextFactory;
            _userSession = userSession;
            _localizationService = localizationService;
        }

        public void ApplySavedLanguage()
        {
            if (!_userSession.IsAuthenticated || !_userSession.CurrentUserId.HasValue)
            {
                _localizationService.ApplyLanguage("zh-CN");
                return;
            }

            using var dbContext = _dbContextFactory.CreateDbContext();
            var settings = dbContext.AppSettings.SingleOrDefault(x => x.UserId == _userSession.CurrentUserId.Value);
            _localizationService.ApplyLanguage(settings?.LanguageCode);
        }
    }
}
