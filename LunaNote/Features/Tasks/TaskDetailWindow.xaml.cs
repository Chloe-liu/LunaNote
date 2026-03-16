using LunaNote.ViewModels;
using LunaNote.Services;
using Prism.Mvvm;
using System;
using System.Windows;
using System.Windows.Input;

namespace LunaNote.Views
{
    public class TaskDetailEditModel : BindableBase
    {
        private string _title = string.Empty;
        private string _description = string.Empty;
        private DateTime? _dueDate = DateTime.Today;
        private bool _isFavorite;
        private bool _isCompleted;

        public string Title
        {
            get => _title;
            set => SetProperty(ref _title, value);
        }

        public string Description
        {
            get => _description;
            set => SetProperty(ref _description, value);
        }

        public DateTime? DueDate
        {
            get => _dueDate;
            set => SetProperty(ref _dueDate, value?.Date);
        }

        public bool IsFavorite
        {
            get => _isFavorite;
            set => SetProperty(ref _isFavorite, value);
        }

        public bool IsCompleted
        {
            get => _isCompleted;
            set => SetProperty(ref _isCompleted, value);
        }
    }

    public sealed class TaskDetailResult
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime DueDate { get; set; }
        public bool IsFavorite { get; set; }
        public bool IsCompleted { get; set; }
    }

    public partial class TaskDetailWindow : Window
    {
        private readonly TaskDetailEditModel _editModel;

        public TaskDetailWindow(TaskItem task)
        {
            InitializeComponent();
            _editModel = new TaskDetailEditModel
            {
                Title = task.Title,
                Description = task.Description,
                DueDate = task.DueDate,
                IsFavorite = task.IsFavorite,
                IsCompleted = task.IsCompleted
            };
            DataContext = _editModel;
        }

        public TaskDetailResult? Result { get; private set; }

        private void OnTitleBarMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        private void OnCloseClick(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void OnSaveClick(object sender, RoutedEventArgs e)
        {
            var title = _editModel.Title.Trim();
            if (string.IsNullOrWhiteSpace(title))
            {
                MessageBox.Show(
                    LocalizationService.ResolveString("TaskDetail.Validation.TitleRequired"),
                    LocalizationService.ResolveString("Common.Dialog.PromptTitle"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            if (!_editModel.DueDate.HasValue)
            {
                MessageBox.Show(
                    LocalizationService.ResolveString("TaskDetail.Validation.DueRequired"),
                    LocalizationService.ResolveString("Common.Dialog.PromptTitle"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            Result = new TaskDetailResult
            {
                Title = title,
                Description = _editModel.Description?.Trim() ?? string.Empty,
                DueDate = _editModel.DueDate.Value.Date,
                IsFavorite = _editModel.IsFavorite,
                IsCompleted = _editModel.IsCompleted
            };

            DialogResult = true;
            Close();
        }
    }
}
