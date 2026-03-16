using LunaNote.Database;
using LunaNote.Models;
using LunaNote.Services;
using Prism.Mvvm;
using System;
using System.Collections.ObjectModel;
using System.Linq;

namespace LunaNote.ViewModels
{
    public class SettingsViewModel : BindableBase
    {
        private readonly ILunaNoteDbContextFactory _dbContextFactory;
        private readonly IFontPreferenceService _fontPreferenceService;
        private readonly IUserSession _userSession;
        private readonly ILocalizationService _localizationService;
        private bool _isInitializing;
        private bool _isRefreshingLanguageOptions;

        private bool _enableNotifications = true;
        private bool _autoSave;
        private int _selectedBaseThemeIndex;
        private int _selectedPrimaryColorIndex;
        private int _selectedAccentColorIndex;
        private bool _isDarkTheme;
        private string _selectedLanguageCode = "zh-CN";
        private double _fontSize = 14;
        private double _notesFileManagerFontSize = 14;
        private double _notesEditorFontSize = 14;
        private double _notesPreviewFontSize = 14;

        public SettingsViewModel(
            ILunaNoteDbContextFactory dbContextFactory,
            IFontPreferenceService fontPreferenceService,
            IUserSession userSession,
            ILocalizationService localizationService)
        {
            _dbContextFactory = dbContextFactory;
            _fontPreferenceService = fontPreferenceService;
            _userSession = userSession;
            _localizationService = localizationService;
            LanguageOptions = new ObservableCollection<LanguageOption>();
            RefreshLanguageOptions();
            _localizationService.LanguageChanged += OnLanguageChanged;
            LoadSettings();
        }

        public ObservableCollection<LanguageOption> LanguageOptions { get; }

        public bool EnableNotifications
        {
            get => _enableNotifications;
            set
            {
                if (SetProperty(ref _enableNotifications, value))
                {
                    PersistSettings();
                }
            }
        }

        public bool AutoSave
        {
            get => _autoSave;
            set
            {
                if (SetProperty(ref _autoSave, value))
                {
                    PersistSettings();
                }
            }
        }

        public int SelectedBaseThemeIndex
        {
            get => _selectedBaseThemeIndex;
            set
            {
                if (SetProperty(ref _selectedBaseThemeIndex, value))
                {
                    var isDark = value == 1;
                    if (_isDarkTheme != isDark)
                    {
                        _isDarkTheme = isDark;
                        RaisePropertyChanged(nameof(IsDarkTheme));
                    }

                    PersistSettings();
                }
            }
        }

        public bool IsDarkTheme
        {
            get => _isDarkTheme;
            set
            {
                if (SetProperty(ref _isDarkTheme, value))
                {
                    var nextThemeIndex = value ? 1 : 0;
                    if (SelectedBaseThemeIndex != nextThemeIndex)
                    {
                        SelectedBaseThemeIndex = nextThemeIndex;
                    }
                }
            }
        }

        public int SelectedPrimaryColorIndex
        {
            get => _selectedPrimaryColorIndex;
            set
            {
                if (SetProperty(ref _selectedPrimaryColorIndex, value))
                {
                    PersistSettings();
                }
            }
        }

        public int SelectedAccentColorIndex
        {
            get => _selectedAccentColorIndex;
            set
            {
                if (SetProperty(ref _selectedAccentColorIndex, value))
                {
                    PersistSettings();
                }
            }
        }

        public string SelectedLanguageCode
        {
            get => _selectedLanguageCode;
            set
            {
                if (_isRefreshingLanguageOptions)
                {
                    return;
                }

                var normalized = LocalizationService.NormalizeLanguageCode(value);
                if (SetProperty(ref _selectedLanguageCode, normalized))
                {
                    _localizationService.ApplyLanguage(normalized);
                    PersistSettings();
                }
            }
        }

        public double FontSize
        {
            get => _fontSize;
            set
            {
                if (SetProperty(ref _fontSize, value))
                {
                    _fontPreferenceService.ApplyAppFontSize(value);
                    RaisePropertyChanged(nameof(FontSizeDisplayText));
                    PersistSettings();
                }
            }
        }

        public double NotesFileManagerFontSize
        {
            get => _notesFileManagerFontSize;
            set
            {
                if (SetProperty(ref _notesFileManagerFontSize, value))
                {
                    _fontPreferenceService.ApplyNotesFileManagerFontSize(value);
                    RaisePropertyChanged(nameof(NotesFileManagerFontSizeDisplayText));
                    PersistSettings();
                }
            }
        }

        public double NotesEditorFontSize
        {
            get => _notesEditorFontSize;
            set
            {
                if (SetProperty(ref _notesEditorFontSize, value))
                {
                    _fontPreferenceService.ApplyNotesEditorFontSize(value);
                    RaisePropertyChanged(nameof(NotesEditorFontSizeDisplayText));
                    PersistSettings();
                }
            }
        }

        public double NotesPreviewFontSize
        {
            get => _notesPreviewFontSize;
            set
            {
                if (SetProperty(ref _notesPreviewFontSize, value))
                {
                    _fontPreferenceService.ApplyNotesPreviewFontSize(value);
                    RaisePropertyChanged(nameof(NotesPreviewFontSizeDisplayText));
                    ThemeChangeNotifier.NotifyThemeChanged();
                    PersistSettings();
                }
            }
        }

        public string FontSizeDisplayText => BuildSizeLabel(FontSize);
        public string NotesFileManagerFontSizeDisplayText => BuildSizeLabel(NotesFileManagerFontSize);
        public string NotesEditorFontSizeDisplayText => BuildSizeLabel(NotesEditorFontSize);
        public string NotesPreviewFontSizeDisplayText => BuildSizeLabel(NotesPreviewFontSize);

        private void LoadSettings()
        {
            if (!_userSession.IsAuthenticated || !_userSession.CurrentUserId.HasValue)
            {
                return;
            }

            var userId = _userSession.CurrentUserId.Value;
            using var dbContext = _dbContextFactory.CreateDbContext();
            var settings = dbContext.AppSettings.SingleOrDefault(x => x.UserId == userId);
            if (settings == null)
            {
                settings = BuildEntityFromCurrentViewModel();
                dbContext.AppSettings.Add(settings);
                dbContext.SaveChanges();
            }

            var shouldRepairInvalidFontSettings =
                IsInvalidFontSize(settings.FontSize) ||
                IsInvalidFontSize(settings.NotesFileManagerFontSize) ||
                IsInvalidFontSize(settings.NotesEditorFontSize) ||
                IsInvalidFontSize(settings.NotesPreviewFontSize);

            _isInitializing = true;
            ApplySettings(settings);
            _isInitializing = false;

            if (shouldRepairInvalidFontSettings)
            {
                PersistSettings();
            }
        }

        private void PersistSettings()
        {
            if (_isInitializing)
            {
                return;
            }

            if (!_userSession.IsAuthenticated || !_userSession.CurrentUserId.HasValue)
            {
                return;
            }

            var userId = _userSession.CurrentUserId.Value;

            using var dbContext = _dbContextFactory.CreateDbContext();
            var settings = dbContext.AppSettings.SingleOrDefault(x => x.UserId == userId);
            if (settings == null)
            {
                settings = BuildEntityFromCurrentViewModel();
                dbContext.AppSettings.Add(settings);
            }
            else
            {
                settings.EnableNotifications = EnableNotifications;
                settings.AutoSave = AutoSave;
                settings.SelectedBaseThemeIndex = SelectedBaseThemeIndex;
                settings.SelectedPrimaryColorIndex = SelectedPrimaryColorIndex;
                settings.SelectedAccentColorIndex = SelectedAccentColorIndex;
                settings.LanguageCode = SelectedLanguageCode;
                settings.FontSize = FontSize;
                settings.NotesFileManagerFontSize = NotesFileManagerFontSize;
                settings.NotesEditorFontSize = NotesEditorFontSize;
                settings.NotesPreviewFontSize = NotesPreviewFontSize;
            }

            dbContext.SaveChanges();
        }

        private AppSettingsEntity BuildEntityFromCurrentViewModel()
        {
            var userId = _userSession.CurrentUserId ?? 0;
            return new AppSettingsEntity
            {
                Id = userId,
                UserId = userId,
                EnableNotifications = EnableNotifications,
                AutoSave = AutoSave,
                SelectedBaseThemeIndex = SelectedBaseThemeIndex,
                SelectedPrimaryColorIndex = SelectedPrimaryColorIndex,
                SelectedAccentColorIndex = SelectedAccentColorIndex,
                LanguageCode = SelectedLanguageCode,
                FontSize = FontSize,
                NotesFileManagerFontSize = NotesFileManagerFontSize,
                NotesEditorFontSize = NotesEditorFontSize,
                NotesPreviewFontSize = NotesPreviewFontSize
            };
        }

        private void ApplySettings(AppSettingsEntity settings)
        {
            EnableNotifications = settings.EnableNotifications;
            AutoSave = settings.AutoSave;
            SelectedBaseThemeIndex = settings.SelectedBaseThemeIndex;
            SelectedPrimaryColorIndex = settings.SelectedPrimaryColorIndex;
            SelectedAccentColorIndex = settings.SelectedAccentColorIndex;
            SelectedLanguageCode = LocalizationService.NormalizeLanguageCode(settings.LanguageCode);
            FontSize = NormalizeFontSize(settings.FontSize, 14d);
            NotesFileManagerFontSize = NormalizeFontSize(settings.NotesFileManagerFontSize, 14d);
            NotesEditorFontSize = NormalizeFontSize(settings.NotesEditorFontSize, 14d);
            NotesPreviewFontSize = NormalizeFontSize(settings.NotesPreviewFontSize, 14d);

            _fontPreferenceService.ApplyAppFontSize(FontSize);
            _fontPreferenceService.ApplyNotesFileManagerFontSize(NotesFileManagerFontSize);
            _fontPreferenceService.ApplyNotesEditorFontSize(NotesEditorFontSize);
            _fontPreferenceService.ApplyNotesPreviewFontSize(NotesPreviewFontSize);

            RaisePropertyChanged(nameof(FontSizeDisplayText));
            RaisePropertyChanged(nameof(NotesFileManagerFontSizeDisplayText));
            RaisePropertyChanged(nameof(NotesEditorFontSizeDisplayText));
            RaisePropertyChanged(nameof(NotesPreviewFontSizeDisplayText));
        }

        private string BuildSizeLabel(double sizeValue)
        {
            var format = _localizationService.GetString("Settings.Display.CurrentSizeFormat");
            return string.Format(format, Math.Round(sizeValue, 0));
        }

        private void OnLanguageChanged()
        {
            RefreshLanguageOptions();
            RaisePropertyChanged(nameof(FontSizeDisplayText));
            RaisePropertyChanged(nameof(NotesFileManagerFontSizeDisplayText));
            RaisePropertyChanged(nameof(NotesEditorFontSizeDisplayText));
            RaisePropertyChanged(nameof(NotesPreviewFontSizeDisplayText));
        }

        private void RefreshLanguageOptions()
        {
            var currentCode = SelectedLanguageCode;
            _isRefreshingLanguageOptions = true;

            try
            {
                LanguageOptions.Clear();
                foreach (var option in _localizationService.LanguageOptions)
                {
                    LanguageOptions.Add(option);
                }
            }
            finally
            {
                _isRefreshingLanguageOptions = false;
            }

            if (LanguageOptions.Any(x => string.Equals(x.Code, currentCode, StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }

            _selectedLanguageCode = LocalizationService.NormalizeLanguageCode(null);
            RaisePropertyChanged(nameof(SelectedLanguageCode));
        }

        private static double NormalizeFontSize(double value, double fallback)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0d)
            {
                return fallback;
            }

            return Math.Clamp(value, 10d, 30d);
        }

        private static bool IsInvalidFontSize(double value)
        {
            return double.IsNaN(value) || double.IsInfinity(value) || value <= 0d;
        }
    }
}
