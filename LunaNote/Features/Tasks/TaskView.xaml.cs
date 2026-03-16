using LunaNote.ViewModels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace LunaNote.Views
{
    public partial class TaskView : UserControl
    {
        public TaskView()
        {
            InitializeComponent();
        }

        private void OnTaskCardMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (sender is not FrameworkElement card || card.DataContext is not TaskItem task)
            {
                return;
            }

            if (e.OriginalSource is DependencyObject source &&
                (FindAncestor<ButtonBase>(source) != null || FindAncestor<CheckBox>(source) != null))
            {
                return;
            }

            if (DataContext is TaskViewModel viewModel &&
                viewModel.OpenTaskDetailCommand.CanExecute(task))
            {
                viewModel.OpenTaskDetailCommand.Execute(task);
            }
        }

        private static T? FindAncestor<T>(DependencyObject? child) where T : DependencyObject
        {
            var current = child;
            while (current != null)
            {
                if (current is T target)
                {
                    return target;
                }

                current = VisualTreeHelper.GetParent(current);
            }

            return null;
        }
    }
}
