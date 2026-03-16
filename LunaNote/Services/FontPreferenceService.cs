using LunaNote.Database;
using System;
using System.Linq;
using System.Windows;

namespace LunaNote.Services
{
    public interface IFontPreferenceService
    {
        void ApplySavedFontSettings();
        void ApplyAppFontSize(double fontSize);
        void ApplyNotesFileManagerFontSize(double fontSize);
        void ApplyNotesEditorFontSize(double fontSize);
        void ApplyNotesPreviewFontSize(double fontSize);
    }

    public sealed class FontPreferenceService : IFontPreferenceService
    {
        private const double DefaultAppFontSize = 14d;
        private const double DefaultNotesFileManagerFontSize = 14d;
        private const double DefaultNotesEditorFontSize = 14d;
        private const double DefaultNotesPreviewFontSize = 14d;

        private readonly ILunaNoteDbContextFactory _dbContextFactory;
        private readonly IUserSession _userSession;

        public FontPreferenceService(ILunaNoteDbContextFactory dbContextFactory, IUserSession userSession)
        {
            _dbContextFactory = dbContextFactory;
            _userSession = userSession;
        }

        public void ApplySavedFontSettings()
        {
            if (!_userSession.IsAuthenticated || !_userSession.CurrentUserId.HasValue)
            {
                ApplyAppFontSize(DefaultAppFontSize);
                ApplyNotesFileManagerFontSize(DefaultNotesFileManagerFontSize);
                ApplyNotesEditorFontSize(DefaultNotesEditorFontSize);
                ApplyNotesPreviewFontSize(DefaultNotesPreviewFontSize);
                return;
            }

            using var dbContext = _dbContextFactory.CreateDbContext();
            var settings = dbContext.AppSettings.SingleOrDefault(x => x.UserId == _userSession.CurrentUserId.Value);
            if (settings == null)
            {
                ApplyAppFontSize(DefaultAppFontSize);
                ApplyNotesFileManagerFontSize(DefaultNotesFileManagerFontSize);
                ApplyNotesEditorFontSize(DefaultNotesEditorFontSize);
                ApplyNotesPreviewFontSize(DefaultNotesPreviewFontSize);
                return;
            }

            ApplyAppFontSize(NormalizeFontSize(settings.FontSize, DefaultAppFontSize));
            ApplyNotesFileManagerFontSize(NormalizeFontSize(settings.NotesFileManagerFontSize, DefaultNotesFileManagerFontSize));
            ApplyNotesEditorFontSize(NormalizeFontSize(settings.NotesEditorFontSize, DefaultNotesEditorFontSize));
            ApplyNotesPreviewFontSize(NormalizeFontSize(settings.NotesPreviewFontSize, DefaultNotesPreviewFontSize));
        }

        public void ApplyAppFontSize(double fontSize)
        {
            SetResourceDouble("AppBaseFontSize", fontSize);
        }

        public void ApplyNotesFileManagerFontSize(double fontSize)
        {
            SetResourceDouble("NotesFileManagerFontSize", fontSize);
        }

        public void ApplyNotesEditorFontSize(double fontSize)
        {
            SetResourceDouble("NotesEditorFontSize", fontSize);
        }

        public void ApplyNotesPreviewFontSize(double fontSize)
        {
            SetResourceDouble("NotesPreviewFontSize", fontSize);
        }

        private static void SetResourceDouble(string key, double value)
        {
            var app = Application.Current;
            if (app == null)
            {
                return;
            }

            var normalized = NormalizeFontSize(value, 14d);
            app.Resources[key] = normalized;
        }

        private static double NormalizeFontSize(double value, double fallback)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0d)
            {
                return fallback;
            }

            return Math.Clamp(value, 10d, 30d);
        }
    }
}
