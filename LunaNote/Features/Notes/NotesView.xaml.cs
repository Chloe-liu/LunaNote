using LunaNote.ViewModels;
using LunaNote.Services;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Input;
using System.Windows.Media;

namespace LunaNote.Views
{
    public partial class NotesView : UserControl
    {
        private NotesViewModel? _viewModel;
        private bool _webViewReady;

        public NotesView()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
            DataContextChanged += OnDataContextChanged;
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            SubscribeViewModel(DataContext as NotesViewModel);

            if (_webViewReady)
            {
                NavigatePreviewHtml();
                return;
            }

            try
            {
                await PreviewWebView.EnsureCoreWebView2Async();
                _webViewReady = true;
                NavigatePreviewHtml();
            }
            catch
            {
                _webViewReady = false;
            }
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            SubscribeViewModel(null);
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            SubscribeViewModel(e.NewValue as NotesViewModel);
            NavigatePreviewHtml();
        }

        private void SubscribeViewModel(NotesViewModel? vm)
        {
            if (_viewModel != null)
            {
                _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            }

            _viewModel = vm;
            if (_viewModel != null)
            {
                _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            }
        }

        private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(NotesViewModel.PreviewHtml))
            {
                NavigatePreviewHtml();
            }
        }

        private void NavigatePreviewHtml()
        {
            if (!_webViewReady || _viewModel == null)
            {
                return;
            }

            var html = string.IsNullOrWhiteSpace(_viewModel.PreviewHtml)
                ? $"<html><body><p><em>{LocalizationService.ResolveString("Notes.Html.EmptyPreview")}</em></p></body></html>"
                : _viewModel.PreviewHtml;
            PreviewWebView.NavigateToString(html);
        }

        private void OnTreeSelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (DataContext is NotesViewModel vm && e.NewValue is NoteTreeItem selectedItem)
            {
                vm.SelectedTreeItem = selectedItem;
            }
        }

        private void OnTreePreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (DataContext is not NotesViewModel vm)
            {
                return;
            }

            var hitTreeViewItem = FindAncestor<TreeViewItem>(e.OriginalSource as DependencyObject);
            vm.SetHoveredTreeItem(hitTreeViewItem?.DataContext as NoteTreeItem);
        }

        private void OnTreeMouseLeave(object sender, MouseEventArgs e)
        {
            if (DataContext is NotesViewModel vm)
            {
                vm.SetHoveredTreeItem(null);
            }
        }

        private void OnTreePreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (DataContext is not NotesViewModel vm)
            {
                return;
            }

            var item = FindAncestor<TreeViewItem>(e.OriginalSource as DependencyObject);
            if (item?.DataContext is NoteTreeItem treeItem)
            {
                item.IsSelected = true;
                vm.SelectedTreeItem = treeItem;
            }
        }

        private void OnTreePreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is not TreeView treeView || DataContext is not NotesViewModel vm)
            {
                return;
            }

            var hitTreeViewItem = FindAncestor<TreeViewItem>(e.OriginalSource as DependencyObject);
            if (hitTreeViewItem != null)
            {
                return;
            }

            if (vm.SelectedTreeItem != null &&
                FindTreeViewItemByData(treeView, vm.SelectedTreeItem) is TreeViewItem selectedContainer)
            {
                selectedContainer.IsSelected = false;
            }

            vm.SelectedTreeItem = null;
            vm.SetHoveredTreeItem(null);
        }

        private void OnRenameTextBoxLoaded(object sender, RoutedEventArgs e)
        {
            if (sender is not TextBox textBox || textBox.DataContext is not NoteTreeItem item || !item.IsRenaming)
            {
                return;
            }

            Dispatcher.BeginInvoke(new Action(() =>
            {
                textBox.Focus();
                textBox.SelectAll();
            }), DispatcherPriority.Background);
        }

        private void OnRenameTextBoxKeyDown(object sender, KeyEventArgs e)
        {
            if (DataContext is not NotesViewModel vm || sender is not TextBox textBox || textBox.DataContext is not NoteTreeItem item)
            {
                return;
            }

            if (e.Key == Key.Enter)
            {
                vm.CommitRenameItem(item);
                e.Handled = true;
                return;
            }

            if (e.Key == Key.Escape)
            {
                vm.CancelRenameItem(item);
                e.Handled = true;
            }
        }

        private void OnRenameTextBoxLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            if (DataContext is NotesViewModel vm && sender is TextBox textBox && textBox.DataContext is NoteTreeItem item)
            {
                vm.CommitRenameItem(item);
            }
        }

        private static T? FindAncestor<T>(DependencyObject? current) where T : DependencyObject
        {
            while (current != null)
            {
                if (current is T matched)
                {
                    return matched;
                }

                current = VisualTreeHelper.GetParent(current);
            }

            return null;
        }

        private static TreeViewItem? FindTreeViewItemByData(ItemsControl container, object dataItem)
        {
            if (container.ItemContainerGenerator.ContainerFromItem(dataItem) is TreeViewItem directMatch)
            {
                return directMatch;
            }

            foreach (var item in container.Items)
            {
                if (container.ItemContainerGenerator.ContainerFromItem(item) is not TreeViewItem childContainer)
                {
                    continue;
                }

                var nestedMatch = FindTreeViewItemByData(childContainer, dataItem);
                if (nestedMatch != null)
                {
                    return nestedMatch;
                }
            }

            return null;
        }
    }
}
