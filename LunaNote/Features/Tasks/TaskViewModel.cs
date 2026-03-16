using LunaNote.Database;
using LunaNote.Models;
using LunaNote.Services;
using LunaNote.Views;
using MaterialDesignThemes.Wpf;
using Prism.Commands;
using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;

namespace LunaNote.ViewModels
{
    public enum TaskListFilterType
    {
        Pending,
        Completed,
        Favorites
    }

    public enum TaskSortType
    {
        DueDateNearest,
        DueDateFarthest,
        TitleAscending,
        TitleDescending,
        CreatedNewest,
        CreatedOldest
    }

    public class TaskListFilterOption
    {
        public TaskListFilterOption(TaskListFilterType filterType, string displayName)
        {
            FilterType = filterType;
            DisplayName = displayName;
        }

        public TaskListFilterType FilterType { get; }
        public string DisplayName { get; }
    }

    public class TaskSortOption
    {
        public TaskSortOption(TaskSortType sortType, string displayName)
        {
            SortType = sortType;
            DisplayName = displayName;
        }

        public TaskSortType SortType { get; }
        public string DisplayName { get; }
    }

    public class TaskItem : BindableBase
    {
        private static readonly Color OverdueRed = Color.FromRgb(229, 57, 53);
        private bool _isCompleted;
        private bool _isFavorite;
        private bool _isCompleting;
        private string _title = string.Empty;
        private string _description = string.Empty;
        private DateTime _dueDate = DateTime.Today;

        public int Id { get; set; }

        public bool IsCompleted
        {
            get => _isCompleted;
            set => SetProperty(ref _isCompleted, value);
        }

        public bool IsFavorite
        {
            get => _isFavorite;
            set => SetProperty(ref _isFavorite, value);
        }

        public bool IsCompleting
        {
            get => _isCompleting;
            set => SetProperty(ref _isCompleting, value);
        }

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

        public DateTime DueDate
        {
            get => _dueDate;
            set
            {
                if (SetProperty(ref _dueDate, value.Date))
                {
                    RaisePropertyChanged(nameof(DueDateText));
                    RaisePropertyChanged(nameof(DueDateBrush));
                }
            }
        }

        public string DueDateText => DueDate.ToString("yyyy-MM-dd");

        public Brush DueDateBrush
        {
            get
            {
                var primaryColor = GetThemePrimaryColor();
                var today = DateTime.Today;

                if (DueDate.Date < today)
                {
                    return new SolidColorBrush(OverdueRed);
                }

                if (DueDate.Date == today)
                {
                    return new SolidColorBrush(primaryColor);
                }

                return new SolidColorBrush(Lighten(primaryColor, 0.72));
            }
        }

        private static Color GetThemePrimaryColor()
        {
            var theme = new PaletteHelper().GetTheme();
            return theme.PrimaryMid.Color;
        }

        private static Color Lighten(Color color, double amount)
        {
            var ratio = Clamp(amount);
            return Color.FromRgb(
                (byte)(color.R + (255 - color.R) * ratio),
                (byte)(color.G + (255 - color.G) * ratio),
                (byte)(color.B + (255 - color.B) * ratio));
        }

        private static double Clamp(double value)
        {
            if (value < 0) return 0;
            if (value > 1) return 1;
            return value;
        }

        public void RefreshDueDateBrush()
        {
            RaisePropertyChanged(nameof(DueDateBrush));
        }
    }

    public class TaskViewModel : BindableBase
    {
        private const int CompleteAnimationMilliseconds = 250;

        private readonly ILunaNoteDbContextFactory _dbContextFactory;
        private readonly IUserSession _userSession;
        private readonly ILocalizationService _localizationService;
        private string _newTaskTitle = string.Empty;
        private DateTime? _newTaskDueDate = DateTime.Today;
        private ObservableCollection<TaskListFilterOption> _taskListFilterOptions = new();
        private TaskListFilterOption? _selectedTaskListFilter;
        private ObservableCollection<TaskSortOption> _taskSortOptions = new();
        private TaskSortOption? _selectedTaskSortOption;
        private TaskSortType _activeSortType = TaskSortType.DueDateNearest;
        private string _taskSearchText = string.Empty;
        private ObservableCollection<TaskItem> _pendingTasks = new();
        private ObservableCollection<TaskItem> _completedTasks = new();
        private ObservableCollection<TaskItem> _favoriteTasks = new();
        private ObservableCollection<TaskItem> _visibleTasks = new();
        private DelegateCommand? _addTaskCommand;
        private DelegateCommand<TaskItem>? _toggleTaskCommand;
        private DelegateCommand<TaskItem>? _deleteTaskCommand;
        private DelegateCommand<TaskItem>? _toggleFavoriteCommand;
        private DelegateCommand<TaskItem>? _openTaskDetailCommand;

        public TaskViewModel(
            ILunaNoteDbContextFactory dbContextFactory,
            IUserSession userSession,
            ILocalizationService localizationService)
        {
            _dbContextFactory = dbContextFactory;
            _userSession = userSession;
            _localizationService = localizationService;
            ThemeChangeNotifier.ThemeChanged += OnThemeChanged;
            _localizationService.LanguageChanged += OnLanguageChanged;
            RebuildLocalizedOptions();
            LoadTasks();
        }

        public string NewTaskTitle
        {
            get => _newTaskTitle;
            set => SetProperty(ref _newTaskTitle, value);
        }

        public DateTime? NewTaskDueDate
        {
            get => _newTaskDueDate;
            set => SetProperty(ref _newTaskDueDate, value?.Date);
        }

        public ObservableCollection<TaskListFilterOption> TaskListFilterOptions
        {
            get => _taskListFilterOptions;
            set => SetProperty(ref _taskListFilterOptions, value);
        }

        public TaskListFilterOption? SelectedTaskListFilter
        {
            get => _selectedTaskListFilter;
            set
            {
                if (SetProperty(ref _selectedTaskListFilter, value))
                {
                    RefreshVisibleTasks();
                }
            }
        }

        public ObservableCollection<TaskSortOption> TaskSortOptions
        {
            get => _taskSortOptions;
            set => SetProperty(ref _taskSortOptions, value);
        }

        public TaskSortOption? SelectedTaskSortOption
        {
            get => _selectedTaskSortOption;
            set
            {
                if (SetProperty(ref _selectedTaskSortOption, value))
                {
                    _activeSortType = value?.SortType ?? TaskSortType.DueDateNearest;
                    RefreshVisibleTasks();
                }
            }
        }

        public string TaskSearchText
        {
            get => _taskSearchText;
            set
            {
                if (SetProperty(ref _taskSearchText, value))
                {
                    RefreshVisibleTasks();
                }
            }
        }

        public ObservableCollection<TaskItem> PendingTasks
        {
            get => _pendingTasks;
            set => SetProperty(ref _pendingTasks, value);
        }

        public ObservableCollection<TaskItem> CompletedTasks
        {
            get => _completedTasks;
            set => SetProperty(ref _completedTasks, value);
        }

        public ObservableCollection<TaskItem> FavoriteTasks
        {
            get => _favoriteTasks;
            set => SetProperty(ref _favoriteTasks, value);
        }

        public ObservableCollection<TaskItem> VisibleTasks
        {
            get => _visibleTasks;
            set => SetProperty(ref _visibleTasks, value);
        }

        public ObservableCollection<TaskItem> CurrentTasks
        {
            get
            {
                return SelectedTaskListFilter?.FilterType switch
                {
                    TaskListFilterType.Completed => CompletedTasks,
                    TaskListFilterType.Favorites => FavoriteTasks,
                    _ => PendingTasks
                };
            }
        }

        public bool HasNoCurrentTasks => !VisibleTasks.Any();

        public string CurrentEmptyMessage
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(TaskSearchText))
                {
                    return _localizationService.GetString("Task.Empty.SearchNoMatch");
                }

                return SelectedTaskListFilter?.FilterType switch
                {
                    TaskListFilterType.Completed => _localizationService.GetString("Task.Empty.Completed"),
                    TaskListFilterType.Favorites => _localizationService.GetString("Task.Empty.Favorites"),
                    _ => _localizationService.GetString("Task.Empty.Pending")
                };
            }
        }

        public DelegateCommand AddTaskCommand =>
            _addTaskCommand ??= new DelegateCommand(ExecuteAddTaskCommand, CanExecuteAddTaskCommand)
                .ObservesProperty(() => NewTaskTitle)
                .ObservesProperty(() => NewTaskDueDate);

        public DelegateCommand<TaskItem> ToggleTaskCommand =>
            _toggleTaskCommand ??= new DelegateCommand<TaskItem>(ExecuteToggleTaskCommand);

        public DelegateCommand<TaskItem> DeleteTaskCommand =>
            _deleteTaskCommand ??= new DelegateCommand<TaskItem>(ExecuteDeleteTaskCommand);

        public DelegateCommand<TaskItem> ToggleFavoriteCommand =>
            _toggleFavoriteCommand ??= new DelegateCommand<TaskItem>(ExecuteToggleFavoriteCommand);

        public DelegateCommand<TaskItem> OpenTaskDetailCommand =>
            _openTaskDetailCommand ??= new DelegateCommand<TaskItem>(ExecuteOpenTaskDetailCommand);

        private void LoadTasks()
        {
            if (!_userSession.IsAuthenticated || !_userSession.CurrentUserId.HasValue)
            {
                PendingTasks = new ObservableCollection<TaskItem>();
                CompletedTasks = new ObservableCollection<TaskItem>();
                FavoriteTasks = new ObservableCollection<TaskItem>();
                RefreshVisibleTasks();
                return;
            }

            var userId = _userSession.CurrentUserId.Value;
            using var dbContext = _dbContextFactory.CreateDbContext();
            var taskItems = dbContext.Tasks
                .Where(x => x.UserId == userId)
                .OrderBy(x => x.DueDate)
                .ThenByDescending(x => x.Id)
                .Select(x => new TaskItem
                {
                    Id = x.Id,
                    Title = x.Title,
                    Description = x.Description,
                    IsCompleted = x.IsCompleted,
                    IsFavorite = x.IsFavorite,
                    DueDate = x.DueDate
                })
                .ToList();

            PendingTasks = new ObservableCollection<TaskItem>(taskItems.Where(x => !x.IsCompleted));
            CompletedTasks = new ObservableCollection<TaskItem>(taskItems.Where(x => x.IsCompleted));
            FavoriteTasks = new ObservableCollection<TaskItem>(taskItems.Where(x => x.IsFavorite));
            RefreshVisibleTasks();
        }

        private bool CanExecuteAddTaskCommand()
        {
            return !string.IsNullOrWhiteSpace(NewTaskTitle) && NewTaskDueDate.HasValue;
        }

        private void ExecuteAddTaskCommand()
        {
            var taskTitle = NewTaskTitle.Trim();
            if (string.IsNullOrWhiteSpace(taskTitle) || !NewTaskDueDate.HasValue || !_userSession.CurrentUserId.HasValue)
            {
                return;
            }

            using var dbContext = _dbContextFactory.CreateDbContext();
            var entity = new TaskEntity
            {
                UserId = _userSession.CurrentUserId.Value,
                Title = taskTitle,
                Description = string.Empty,
                IsCompleted = false,
                IsFavorite = false,
                DueDate = NewTaskDueDate.Value.Date
            };

            dbContext.Tasks.Add(entity);
            dbContext.SaveChanges();

            InsertTaskSorted(PendingTasks, new TaskItem
            {
                Id = entity.Id,
                Title = entity.Title,
                Description = entity.Description,
                IsCompleted = entity.IsCompleted,
                IsFavorite = entity.IsFavorite,
                DueDate = entity.DueDate
            });

            NewTaskTitle = string.Empty;
            NewTaskDueDate = DateTime.Today;
            RefreshVisibleTasks();
        }

        private async void ExecuteToggleTaskCommand(TaskItem? task)
        {
            if (task == null || task.IsCompleting || !_userSession.CurrentUserId.HasValue)
            {
                return;
            }

            var inPendingList = PendingTasks.Contains(task);
            var inCompletedList = CompletedTasks.Contains(task);
            if (!inPendingList && !inCompletedList)
            {
                return;
            }

            using var dbContext = _dbContextFactory.CreateDbContext();
            var entity = dbContext.Tasks.SingleOrDefault(x => x.Id == task.Id && x.UserId == _userSession.CurrentUserId.Value);
            if (entity == null)
            {
                return;
            }

            if (inPendingList)
            {
                task.IsCompleted = true;
                entity.IsCompleted = true;
                dbContext.SaveChanges();

                task.IsCompleting = true;
                await Task.Delay(CompleteAnimationMilliseconds);
                task.IsCompleting = false;

                PendingTasks.Remove(task);
                InsertTaskSorted(CompletedTasks, task);
                RefreshVisibleTasks();
                return;
            }

            task.IsCompleted = false;
            entity.IsCompleted = false;
            dbContext.SaveChanges();

            CompletedTasks.Remove(task);
            InsertTaskSorted(PendingTasks, task);
            RefreshVisibleTasks();
        }

        private void ExecuteToggleFavoriteCommand(TaskItem? task)
        {
            if (task == null || !_userSession.CurrentUserId.HasValue)
            {
                return;
            }

            using var dbContext = _dbContextFactory.CreateDbContext();
            var entity = dbContext.Tasks.SingleOrDefault(x => x.Id == task.Id && x.UserId == _userSession.CurrentUserId.Value);
            if (entity == null)
            {
                return;
            }

            task.IsFavorite = !task.IsFavorite;
            entity.IsFavorite = task.IsFavorite;
            dbContext.SaveChanges();

            if (task.IsFavorite)
            {
                if (!FavoriteTasks.Contains(task))
                {
                    InsertTaskSorted(FavoriteTasks, task);
                }
            }
            else
            {
                FavoriteTasks.Remove(task);
            }

            RefreshVisibleTasks();
        }

        private void ExecuteDeleteTaskCommand(TaskItem? task)
        {
            if (task == null || !_userSession.CurrentUserId.HasValue)
            {
                return;
            }

            using var dbContext = _dbContextFactory.CreateDbContext();
            var entity = dbContext.Tasks.SingleOrDefault(x => x.Id == task.Id && x.UserId == _userSession.CurrentUserId.Value);
            if (entity != null)
            {
                dbContext.Tasks.Remove(entity);
                dbContext.SaveChanges();
            }

            PendingTasks.Remove(task);
            CompletedTasks.Remove(task);
            FavoriteTasks.Remove(task);
            RefreshVisibleTasks();
        }

        private void ExecuteOpenTaskDetailCommand(TaskItem? task)
        {
            if (task == null || !_userSession.CurrentUserId.HasValue)
            {
                return;
            }

            var detailWindow = new TaskDetailWindow(task)
            {
                Owner = Application.Current?.MainWindow
            };

            var dialogResult = detailWindow.ShowDialog();
            if (dialogResult != true || detailWindow.Result == null)
            {
                return;
            }

            using var dbContext = _dbContextFactory.CreateDbContext();
            var entity = dbContext.Tasks.SingleOrDefault(x => x.Id == task.Id && x.UserId == _userSession.CurrentUserId.Value);
            if (entity == null)
            {
                return;
            }

            entity.Title = detailWindow.Result.Title;
            entity.Description = detailWindow.Result.Description;
            entity.DueDate = detailWindow.Result.DueDate.Date;
            entity.IsFavorite = detailWindow.Result.IsFavorite;
            entity.IsCompleted = detailWindow.Result.IsCompleted;
            dbContext.SaveChanges();

            task.Title = entity.Title;
            task.Description = entity.Description;
            task.DueDate = entity.DueDate;
            task.IsFavorite = entity.IsFavorite;
            task.IsCompleted = entity.IsCompleted;

            RefreshTaskMembership(task);
        }

        private void RefreshVisibleTasks()
        {
            IEnumerable<TaskItem> query = CurrentTasks;

            if (!string.IsNullOrWhiteSpace(TaskSearchText))
            {
                var keyword = TaskSearchText.Trim();
                query = query.Where(task =>
                    task.Title.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    (task.Description ?? string.Empty).Contains(keyword, StringComparison.OrdinalIgnoreCase));
            }

            query = ApplySort(query);
            VisibleTasks = new ObservableCollection<TaskItem>(query);
            RaisePropertyChanged(nameof(HasNoCurrentTasks));
            RaisePropertyChanged(nameof(CurrentEmptyMessage));
        }

        private IEnumerable<TaskItem> ApplySort(IEnumerable<TaskItem> tasks)
        {
            return _activeSortType switch
            {
                TaskSortType.DueDateFarthest => tasks
                    .OrderByDescending(task => task.DueDate.Date)
                    .ThenByDescending(task => task.Id),
                TaskSortType.TitleAscending => tasks
                    .OrderBy(task => task.Title)
                    .ThenBy(task => task.DueDate.Date)
                    .ThenBy(task => task.Id),
                TaskSortType.TitleDescending => tasks
                    .OrderByDescending(task => task.Title)
                    .ThenBy(task => task.DueDate.Date)
                    .ThenBy(task => task.Id),
                TaskSortType.CreatedNewest => tasks.OrderByDescending(task => task.Id),
                TaskSortType.CreatedOldest => tasks.OrderBy(task => task.Id),
                _ => tasks
                    .OrderBy(task => task.DueDate.Date)
                    .ThenByDescending(task => task.Id)
            };
        }

        private void RefreshTaskMembership(TaskItem task)
        {
            PendingTasks.Remove(task);
            CompletedTasks.Remove(task);
            FavoriteTasks.Remove(task);

            if (task.IsCompleted)
            {
                InsertTaskSorted(CompletedTasks, task);
            }
            else
            {
                InsertTaskSorted(PendingTasks, task);
            }

            if (task.IsFavorite)
            {
                InsertTaskSorted(FavoriteTasks, task);
            }

            RefreshVisibleTasks();
        }

        private static void InsertTaskSorted(ObservableCollection<TaskItem> target, TaskItem task)
        {
            var insertIndex = 0;
            while (insertIndex < target.Count)
            {
                var current = target[insertIndex];
                var dueDateCompare = DateTime.Compare(current.DueDate.Date, task.DueDate.Date);
                if (dueDateCompare > 0)
                {
                    break;
                }

                if (dueDateCompare == 0 && current.Id < task.Id)
                {
                    break;
                }

                insertIndex++;
            }

            target.Insert(insertIndex, task);
        }

        private void OnThemeChanged()
        {
            var seenTaskIds = new HashSet<int>();

            foreach (var task in PendingTasks)
            {
                if (seenTaskIds.Add(task.Id))
                {
                    task.RefreshDueDateBrush();
                }
            }

            foreach (var task in CompletedTasks)
            {
                if (seenTaskIds.Add(task.Id))
                {
                    task.RefreshDueDateBrush();
                }
            }

            foreach (var task in FavoriteTasks)
            {
                if (seenTaskIds.Add(task.Id))
                {
                    task.RefreshDueDateBrush();
                }
            }
        }

        private void OnLanguageChanged()
        {
            try
            {
                RebuildLocalizedOptions();
                RaisePropertyChanged(nameof(CurrentEmptyMessage));
            }
            catch
            {
                // Keep Task view usable even if localization resources are temporarily invalid.
                RebuildLocalizedOptionsWithFallback();
            }
        }

        private void RebuildLocalizedOptions()
        {
            var currentFilterType = SelectedTaskListFilter?.FilterType ?? TaskListFilterType.Pending;
            var currentSortType = SelectedTaskSortOption?.SortType ?? TaskSortType.DueDateNearest;

            TaskListFilterOptions = BuildFilterOptions();
            TaskSortOptions = BuildSortOptions();

            SelectedTaskListFilter = TaskListFilterOptions.FirstOrDefault(x => x.FilterType == currentFilterType)
                ?? TaskListFilterOptions.First();

            SelectedTaskSortOption = TaskSortOptions.FirstOrDefault(x => x.SortType == currentSortType)
                ?? TaskSortOptions.First();
        }

        private ObservableCollection<TaskListFilterOption> BuildFilterOptions()
        {
            return new ObservableCollection<TaskListFilterOption>
            {
                new TaskListFilterOption(TaskListFilterType.Pending, _localizationService.GetString("Task.Filter.Pending")),
                new TaskListFilterOption(TaskListFilterType.Completed, _localizationService.GetString("Task.Filter.Completed")),
                new TaskListFilterOption(TaskListFilterType.Favorites, _localizationService.GetString("Task.Filter.Favorites"))
            };
        }

        private ObservableCollection<TaskSortOption> BuildSortOptions()
        {
            return new ObservableCollection<TaskSortOption>
            {
                new TaskSortOption(TaskSortType.DueDateNearest, _localizationService.GetString("Task.Sort.DueNearest")),
                new TaskSortOption(TaskSortType.DueDateFarthest, _localizationService.GetString("Task.Sort.DueFarthest")),
                new TaskSortOption(TaskSortType.TitleAscending, _localizationService.GetString("Task.Sort.TitleAsc")),
                new TaskSortOption(TaskSortType.TitleDescending, _localizationService.GetString("Task.Sort.TitleDesc")),
                new TaskSortOption(TaskSortType.CreatedNewest, _localizationService.GetString("Task.Sort.CreatedNewest")),
                new TaskSortOption(TaskSortType.CreatedOldest, _localizationService.GetString("Task.Sort.CreatedOldest"))
            };
        }

        private void RebuildLocalizedOptionsWithFallback()
        {
            TaskListFilterOptions = new ObservableCollection<TaskListFilterOption>
            {
                new TaskListFilterOption(TaskListFilterType.Pending, "Pending"),
                new TaskListFilterOption(TaskListFilterType.Completed, "Completed"),
                new TaskListFilterOption(TaskListFilterType.Favorites, "Favorites")
            };

            TaskSortOptions = new ObservableCollection<TaskSortOption>
            {
                new TaskSortOption(TaskSortType.DueDateNearest, "Due Date (Nearest First)"),
                new TaskSortOption(TaskSortType.DueDateFarthest, "Due Date (Farthest First)"),
                new TaskSortOption(TaskSortType.TitleAscending, "Title (A-Z)"),
                new TaskSortOption(TaskSortType.TitleDescending, "Title (Z-A)"),
                new TaskSortOption(TaskSortType.CreatedNewest, "Created (Newest First)"),
                new TaskSortOption(TaskSortType.CreatedOldest, "Created (Oldest First)")
            };

            SelectedTaskListFilter = TaskListFilterOptions.First();
            SelectedTaskSortOption = TaskSortOptions.First();
            RaisePropertyChanged(nameof(CurrentEmptyMessage));
        }
    }
}
