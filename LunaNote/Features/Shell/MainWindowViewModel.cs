using LunaNote.Services;
using Prism.Commands;
using Prism.Mvvm;
using Prism.Regions;

namespace LunaNote.ViewModels
{
    public class MainWindowViewModel : BindableBase
    {
        private readonly IRegionManager _regionManager;
        private readonly IUserSession _userSession;
        private readonly ILocalizationService _localizationService;
        private string _currentViewName = "HomeView";
        private DelegateCommand<string>? _navigateCommand;

        public MainWindowViewModel(
            IRegionManager regionManager,
            IUserSession userSession,
            ILocalizationService localizationService)
        {
            _regionManager = regionManager;
            _userSession = userSession;
            _localizationService = localizationService;
            _localizationService.LanguageChanged += OnLanguageChanged;
        }

        public string UserGreeting
        {
            get
            {
                var username = _userSession.CurrentUsername?.Trim();
                if (string.IsNullOrWhiteSpace(username))
                {
                    username = _localizationService.GetString("Main.Greeting.DefaultUser");
                }

                var format = _localizationService.GetString("Main.Greeting.HelloFormat");
                return string.Format(format, username);
            }
        }

        public string CurrentViewName
        {
            get => _currentViewName;
            private set
            {
                if (SetProperty(ref _currentViewName, value))
                {
                    RaisePropertyChanged(nameof(IsHomeSelected));
                    RaisePropertyChanged(nameof(IsTaskSelected));
                    RaisePropertyChanged(nameof(IsNotesSelected));
                    RaisePropertyChanged(nameof(IsSettingsSelected));
                    RaisePropertyChanged(nameof(IsAboutSelected));
                }
            }
        }

        public bool IsHomeSelected => CurrentViewName == "HomeView";
        public bool IsTaskSelected => CurrentViewName == "TaskView";
        public bool IsNotesSelected => CurrentViewName == "NotesView";
        public bool IsSettingsSelected => CurrentViewName == "SettingsView";
        public bool IsAboutSelected => CurrentViewName == "AboutView";

        public DelegateCommand<string> NavigateCommand =>
            _navigateCommand ??= new DelegateCommand<string>(ExecuteNavigateCommand);

        private void ExecuteNavigateCommand(string viewName)
        {
            if (string.IsNullOrWhiteSpace(viewName))
            {
                return;
            }

            CurrentViewName = viewName;
            _regionManager.RequestNavigate("ContentRegion", viewName);
        }

        private void OnLanguageChanged()
        {
            RaisePropertyChanged(nameof(UserGreeting));
        }
    }
}
