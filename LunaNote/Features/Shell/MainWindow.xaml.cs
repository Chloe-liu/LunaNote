using Prism.Regions;
using System.Windows;
using System.Windows.Input;

namespace LunaNote.Views
{
    public partial class MainWindow : Window
    {
        private readonly IRegionManager _regionManager;
        private bool _hasInitializedNavigation;

        public MainWindow(IRegionManager regionManager)
        {
            InitializeComponent();
            _regionManager = regionManager;
            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (_hasInitializedNavigation)
            {
                return;
            }

            _hasInitializedNavigation = true;
            _regionManager.RequestNavigate("ContentRegion", "HomeView");
        }

        private void OnTitleBarMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                ToggleMaxRestore();
                return;
            }

            DragMove();
        }

        private void OnMinimizeClick(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void OnMaxRestoreClick(object sender, RoutedEventArgs e)
        {
            ToggleMaxRestore();
        }

        private void OnCloseClick(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void ToggleMaxRestore()
        {
            WindowState = WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;
        }
    }
}
