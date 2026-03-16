using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.Drawing;
using LiveChartsCore.Painting;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LunaNote.Database;
using LunaNote.Services;
using Microsoft.EntityFrameworkCore;
using Prism.Mvvm;
using Prism.Regions;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace LunaNote.ViewModels
{
    public sealed class HomeUpcomingTaskItem
    {
        public string Title { get; set; } = string.Empty;
        public string DueDateText { get; set; } = string.Empty;
        public string DueHint { get; set; } = string.Empty;
    }

    public sealed class HomeRecentNoteItem
    {
        public string Name { get; set; } = string.Empty;
        public string Overview { get; set; } = string.Empty;
        public string UpdatedAtText { get; set; } = string.Empty;
    }

    public class HomeViewModel : BindableBase, INavigationAware
    {
        private const int TrendDays = 10;

        private readonly ILunaNoteDbContextFactory _dbContextFactory;
        private readonly IUserSession _userSession;
        private readonly ILocalizationService _localizationService;

        private string _currentMonthText = string.Empty;
        private string _monthActivitySummary = string.Empty;
        private int _monthActivityTotal;
        private int _recentTrendMaxValue;

        private ObservableCollection<HomeUpcomingTaskItem> _upcomingTasks = new();
        private ObservableCollection<HomeRecentNoteItem> _recentNotes = new();

        private IEnumerable<ISeries> _heatmapSeries = Array.Empty<ISeries>();
        private Axis[] _heatmapXAxes = Array.Empty<Axis>();
        private Axis[] _heatmapYAxes = Array.Empty<Axis>();

        private IEnumerable<ISeries> _recentTrendSeries = Array.Empty<ISeries>();
        private Axis[] _recentTrendXAxes = Array.Empty<Axis>();
        private Axis[] _recentTrendYAxes = Array.Empty<Axis>();

        private Paint? _chartTooltipBackgroundPaint;
        private Paint? _chartTooltipTextPaint;
        private Paint? _chartLegendBackgroundPaint;
        private Paint? _chartLegendTextPaint;

        public HomeViewModel(
            ILunaNoteDbContextFactory dbContextFactory,
            IUserSession userSession,
            ILocalizationService localizationService)
        {
            _dbContextFactory = dbContextFactory;
            _userSession = userSession;
            _localizationService = localizationService;
            ThemeChangeNotifier.ThemeChanged += OnThemeChanged;
            _localizationService.LanguageChanged += OnThemeChanged;
            LoadDashboard();
        }

        public string CurrentMonthText
        {
            get => _currentMonthText;
            private set => SetProperty(ref _currentMonthText, value);
        }

        public string MonthActivitySummary
        {
            get => _monthActivitySummary;
            private set => SetProperty(ref _monthActivitySummary, value);
        }

        public ObservableCollection<HomeUpcomingTaskItem> UpcomingTasks
        {
            get => _upcomingTasks;
            private set
            {
                if (SetProperty(ref _upcomingTasks, value))
                {
                    RaisePropertyChanged(nameof(HasUpcomingTasks));
                }
            }
        }

        public ObservableCollection<HomeRecentNoteItem> RecentNotes
        {
            get => _recentNotes;
            private set
            {
                if (SetProperty(ref _recentNotes, value))
                {
                    RaisePropertyChanged(nameof(HasRecentNotes));
                }
            }
        }

        public IEnumerable<ISeries> HeatmapSeries
        {
            get => _heatmapSeries;
            private set => SetProperty(ref _heatmapSeries, value);
        }

        public Axis[] HeatmapXAxes
        {
            get => _heatmapXAxes;
            private set => SetProperty(ref _heatmapXAxes, value);
        }

        public Axis[] HeatmapYAxes
        {
            get => _heatmapYAxes;
            private set => SetProperty(ref _heatmapYAxes, value);
        }

        public IEnumerable<ISeries> RecentTrendSeries
        {
            get => _recentTrendSeries;
            private set => SetProperty(ref _recentTrendSeries, value);
        }

        public Axis[] RecentTrendXAxes
        {
            get => _recentTrendXAxes;
            private set => SetProperty(ref _recentTrendXAxes, value);
        }

        public Axis[] RecentTrendYAxes
        {
            get => _recentTrendYAxes;
            private set => SetProperty(ref _recentTrendYAxes, value);
        }

        public Paint? ChartTooltipBackgroundPaint
        {
            get => _chartTooltipBackgroundPaint;
            private set => SetProperty(ref _chartTooltipBackgroundPaint, value);
        }

        public Paint? ChartTooltipTextPaint
        {
            get => _chartTooltipTextPaint;
            private set => SetProperty(ref _chartTooltipTextPaint, value);
        }

        public Paint? ChartLegendBackgroundPaint
        {
            get => _chartLegendBackgroundPaint;
            private set => SetProperty(ref _chartLegendBackgroundPaint, value);
        }

        public Paint? ChartLegendTextPaint
        {
            get => _chartLegendTextPaint;
            private set => SetProperty(ref _chartLegendTextPaint, value);
        }

        public bool HasUpcomingTasks => UpcomingTasks.Count > 0;
        public bool HasRecentNotes => RecentNotes.Count > 0;
        public bool HasMonthHeatmapActivity => _monthActivityTotal > 0;
        public bool HasTrendData => _recentTrendMaxValue > 0;

        public void OnNavigatedTo(NavigationContext navigationContext)
        {
            LoadDashboard();
        }

        public bool IsNavigationTarget(NavigationContext navigationContext)
        {
            return true;
        }

        public void OnNavigatedFrom(NavigationContext navigationContext)
        {
        }

        private void LoadDashboard()
        {
            var now = DateTime.Now;
            CurrentMonthText = now.ToString("Y");

            var palette = BuildChartPalette();
            ApplyChartPaints(palette);

            if (!_userSession.IsAuthenticated || !_userSession.CurrentUserId.HasValue)
            {
                ClearDashboard();
                return;
            }

            var userId = _userSession.CurrentUserId.Value;
            using var dbContext = _dbContextFactory.CreateDbContext();

            var tasks = dbContext.Tasks
                .AsNoTracking()
                .Where(x => x.UserId == userId)
                .Select(x => new TaskSnapshot
                {
                    Title = x.Title,
                    IsCompleted = x.IsCompleted,
                    DueDate = x.DueDate,
                    CreatedAtUtc = x.CreatedAtUtc
                })
                .ToList();

            var noteTimeline = dbContext.Notes
                .AsNoTracking()
                .Where(x => x.UserId == userId && !x.IsFolder)
                .Select(x => new NoteTimelineSnapshot
                {
                    CreatedAtUtc = x.CreatedAtUtc,
                    UpdatedAtUtc = x.UpdatedAtUtc
                })
                .ToList();

            var recentNotes = dbContext.Notes
                .AsNoTracking()
                .Where(x => x.UserId == userId && !x.IsFolder)
                .OrderByDescending(x => x.UpdatedAtUtc)
                .Take(4)
                .Select(x => new RecentNoteSnapshot
                {
                    Name = x.Name,
                    Content = x.Content,
                    UpdatedAtUtc = x.UpdatedAtUtc
                })
                .ToList();

            BuildUpcomingTasks(tasks, now.Date);
            BuildRecentNotes(recentNotes);
            BuildMonthHeatmap(now.Date, noteTimeline, tasks, palette);
            BuildRecentTrend(now.Date, noteTimeline, tasks, palette);
        }

        private void ClearDashboard()
        {
            UpcomingTasks = new ObservableCollection<HomeUpcomingTaskItem>();
            RecentNotes = new ObservableCollection<HomeRecentNoteItem>();

            HeatmapSeries = Array.Empty<ISeries>();
            HeatmapXAxes = Array.Empty<Axis>();
            HeatmapYAxes = Array.Empty<Axis>();

            RecentTrendSeries = Array.Empty<ISeries>();
            RecentTrendXAxes = Array.Empty<Axis>();
            RecentTrendYAxes = Array.Empty<Axis>();

            _monthActivityTotal = 0;
            _recentTrendMaxValue = 0;
            RaisePropertyChanged(nameof(HasMonthHeatmapActivity));
            RaisePropertyChanged(nameof(HasTrendData));

            MonthActivitySummary = _localizationService.GetString("Home.MonthSummary.Empty");
        }

        private void BuildUpcomingTasks(IEnumerable<TaskSnapshot> tasks, DateTime today)
        {
            var upcoming = tasks
                .Where(x => !x.IsCompleted && x.DueDate.Date >= today)
                .OrderBy(x => x.DueDate.Date)
                .ThenBy(x => x.Title)
                .Take(6)
                .Select(x =>
                {
                    var remainDays = (x.DueDate.Date - today).Days;
                    return new HomeUpcomingTaskItem
                    {
                        Title = x.Title,
                        DueDateText = x.DueDate.ToString("MM-dd"),
                        DueHint = remainDays switch
                        {
                            0 => _localizationService.GetString("Home.Due.Today"),
                            1 => _localizationService.GetString("Home.Due.Tomorrow"),
                            _ => string.Format(_localizationService.GetString("Home.Due.InDays"), remainDays)
                        }
                    };
                })
                .ToList();

            UpcomingTasks = new ObservableCollection<HomeUpcomingTaskItem>(upcoming);
        }

        private void BuildRecentNotes(IEnumerable<RecentNoteSnapshot> notes)
        {
            var items = notes
                .Select(x => new HomeRecentNoteItem
                {
                    Name = x.Name,
                    Overview = BuildNoteOverview(x.Content),
                    UpdatedAtText = ToLocalFromUtc(x.UpdatedAtUtc).ToString("MM-dd HH:mm")
                })
                .ToList();

            RecentNotes = new ObservableCollection<HomeRecentNoteItem>(items);
        }

        private void BuildMonthHeatmap(DateTime today, IEnumerable<NoteTimelineSnapshot> notes, IEnumerable<TaskSnapshot> tasks, ChartPalette palette)
        {
            var monthStart = new DateTime(today.Year, today.Month, 1);
            var monthEndExclusive = monthStart.AddMonths(1);
            var daysInMonth = DateTime.DaysInMonth(today.Year, today.Month);

            var activityByDate = Enumerable.Range(1, daysInMonth)
                .Select(day => monthStart.AddDays(day - 1))
                .ToDictionary(day => day, _ => 0);

            foreach (var note in notes)
            {
                var localDate = ToLocalFromUtc(note.UpdatedAtUtc).Date;
                if (localDate >= monthStart && localDate < monthEndExclusive)
                {
                    activityByDate[localDate]++;
                }
            }

            foreach (var task in tasks)
            {
                var localDate = ToLocalFromUtc(task.CreatedAtUtc).Date;
                if (localDate >= monthStart && localDate < monthEndExclusive)
                {
                    activityByDate[localDate]++;
                }
            }

            _monthActivityTotal = activityByDate.Values.Sum();
            RaisePropertyChanged(nameof(HasMonthHeatmapActivity));

            MonthActivitySummary = _monthActivityTotal > 0
                ? string.Format(_localizationService.GetString("Home.MonthSummary.Format"), _monthActivityTotal)
                : _localizationService.GetString("Home.MonthSummary.Empty");

            var maxActivity = activityByDate.Values.DefaultIfEmpty(0).Max();
            var leadingPlaceholders = (7 + (int)monthStart.DayOfWeek - 1) % 7;
            var weekCount = (leadingPlaceholders + daysInMonth + 6) / 7;
            var points = new List<WeightedPoint>(daysInMonth);

            for (var day = 1; day <= daysInMonth; day++)
            {
                var date = monthStart.AddDays(day - 1);
                var count = activityByDate[date];
                var dayOfWeek = (7 + (int)date.DayOfWeek - 1) % 7;
                var weekIndex = (leadingPlaceholders + day - 1) / 7;
                points.Add(new WeightedPoint(weekIndex, dayOfWeek, count));
            }

            var heatBase = palette.IsDarkTheme
                ? Blend(palette.PaperColor, Colors.White, 0.13)
                : Blend(palette.PaperColor, Colors.Black, 0.06);
            var heatLow = Blend(heatBase, palette.PrimaryColor, palette.IsDarkTheme ? 0.30 : 0.20);
            var heatMid = Blend(heatBase, palette.PrimaryColor, palette.IsDarkTheme ? 0.58 : 0.45);
            var heatHigh = Blend(heatBase, palette.AccentColor, palette.IsDarkTheme ? 0.82 : 0.70);

            HeatmapSeries = new ISeries[]
            {
                new HeatSeries<WeightedPoint>
                {
                    Values = points,
                    Name = _localizationService.GetString("Home.Heatmap.Title"),
                    MinValue = 0,
                    MaxValue = Math.Max(1, maxActivity),
                    HeatMap = new[]
                    {
                        ToLvcColor(heatBase),
                        ToLvcColor(heatLow),
                        ToLvcColor(heatMid),
                        ToLvcColor(heatHigh)
                    },
                    ColorStops = new[] { 0d, 0.33d, 0.66d, 1d },
                    PointPadding = new Padding(1)
                }
            };

            HeatmapXAxes = new[]
            {
                new Axis
                {
                    Labels = Enumerable.Range(1, weekCount)
                        .Select(x => string.Format(_localizationService.GetString("Home.WeekLabel.Format"), x))
                        .ToArray(),
                    MinStep = 1,
                    ForceStepToMin = true,
                    MinLimit = -0.5,
                    MaxLimit = weekCount - 0.5,
                    TextSize = 10,
                    LabelsPaint = new SolidColorPaint(ToSkColor(palette.MutedTextColor)),
                    SeparatorsPaint = new SolidColorPaint(ToSkColor(palette.GridColor), 1)
                }
            };

            HeatmapYAxes = new[]
            {
                new Axis
                {
                    Labels = new[]
                    {
                        _localizationService.GetString("Home.Day.Mon"),
                        _localizationService.GetString("Home.Day.Tue"),
                        _localizationService.GetString("Home.Day.Wed"),
                        _localizationService.GetString("Home.Day.Thu"),
                        _localizationService.GetString("Home.Day.Fri"),
                        _localizationService.GetString("Home.Day.Sat"),
                        _localizationService.GetString("Home.Day.Sun")
                    },
                    MinStep = 1,
                    ForceStepToMin = true,
                    MinLimit = -0.5,
                    MaxLimit = 6.5,
                    IsInverted = true,
                    TextSize = 10,
                    LabelsPaint = new SolidColorPaint(ToSkColor(palette.MutedTextColor)),
                    SeparatorsPaint = new SolidColorPaint(ToSkColor(palette.GridColor), 1)
                }
            };
        }

        private void BuildRecentTrend(DateTime today, IEnumerable<NoteTimelineSnapshot> notes, IEnumerable<TaskSnapshot> tasks, ChartPalette palette)
        {
            var trendStartDate = today.AddDays(-(TrendDays - 1));
            var noteCreatedByDate = notes
                .GroupBy(x => ToLocalFromUtc(x.CreatedAtUtc).Date)
                .ToDictionary(g => g.Key, g => g.Count());

            var taskCreatedByDate = tasks
                .GroupBy(x => ToLocalFromUtc(x.CreatedAtUtc).Date)
                .ToDictionary(g => g.Key, g => g.Count());

            var labels = new List<string>(TrendDays);
            var noteCounts = new List<int>(TrendDays);
            var taskCounts = new List<int>(TrendDays);

            for (var index = 0; index < TrendDays; index++)
            {
                var date = trendStartDate.AddDays(index);
                noteCounts.Add(noteCreatedByDate.TryGetValue(date, out var n) ? n : 0);
                taskCounts.Add(taskCreatedByDate.TryGetValue(date, out var t) ? t : 0);
                labels.Add(date.ToString("MM-dd"));
            }

            _recentTrendMaxValue = Math.Max(noteCounts.DefaultIfEmpty(0).Max(), taskCounts.DefaultIfEmpty(0).Max());
            RaisePropertyChanged(nameof(HasTrendData));

            var notesColor = palette.PrimaryColor;
            var tasksColor = palette.AccentColor;

            RecentTrendSeries = new ISeries[]
            {
                new LineSeries<int>
                {
                    Name = _localizationService.GetString("Main.Nav.Notes"),
                    Values = noteCounts,
                    Fill = null,
                    Stroke = new SolidColorPaint(ToSkColor(notesColor), 3),
                    GeometryFill = new SolidColorPaint(ToSkColor(notesColor)),
                    GeometryStroke = new SolidColorPaint(ToSkColor(notesColor), 2),
                    GeometrySize = 6,
                    LineSmoothness = 0.55
                },
                new LineSeries<int>
                {
                    Name = _localizationService.GetString("Main.Nav.Tasks"),
                    Values = taskCounts,
                    Fill = null,
                    Stroke = new SolidColorPaint(ToSkColor(tasksColor), 3),
                    GeometryFill = new SolidColorPaint(ToSkColor(tasksColor)),
                    GeometryStroke = new SolidColorPaint(ToSkColor(tasksColor), 2),
                    GeometrySize = 6,
                    LineSmoothness = 0.55
                }
            };

            RecentTrendXAxes = new[]
            {
                new Axis
                {
                    Labels = labels.ToArray(),
                    LabelsRotation = 0,
                    MinStep = 1,
                    ForceStepToMin = true,
                    TextSize = 11,
                    LabelsPaint = new SolidColorPaint(ToSkColor(palette.MutedTextColor)),
                    SeparatorsPaint = new SolidColorPaint(ToSkColor(palette.GridColor), 1)
                }
            };

            RecentTrendYAxes = new[]
            {
                new Axis
                {
                    MinLimit = 0,
                    MinStep = 1,
                    ForceStepToMin = true,
                    Labeler = value => value.ToString("0"),
                    TextSize = 11,
                    LabelsPaint = new SolidColorPaint(ToSkColor(palette.MutedTextColor)),
                    SeparatorsPaint = new SolidColorPaint(ToSkColor(palette.GridColor), 1)
                }
            };
        }

        private void ApplyChartPaints(ChartPalette palette)
        {
            ChartTooltipBackgroundPaint = new SolidColorPaint(ToSkColor(palette.TooltipBackgroundColor));
            ChartTooltipTextPaint = new SolidColorPaint(ToSkColor(palette.TooltipTextColor));
            ChartLegendBackgroundPaint = new SolidColorPaint(ToSkColor(Blend(palette.PaperColor, palette.GridColor, 0.20)));
            ChartLegendTextPaint = new SolidColorPaint(ToSkColor(palette.TextColor));
        }

        private static ChartPalette BuildChartPalette()
        {
            var paperColor = ResolveThemeColor(new[] { "MaterialDesignPaper" }, Colors.White);
            var textColor = ResolveThemeColor(new[] { "MaterialDesignBody" }, Color.FromRgb(33, 33, 33));
            var mutedTextColor = ResolveThemeColor(new[] { "MaterialDesignBodyLight" }, Blend(textColor, paperColor, 0.35));
            var primaryColor = ResolveThemeColor(new[] { "PrimaryHueMidBrush" }, Color.FromRgb(33, 150, 243));
            var accentColor = ResolveThemeColor(new[] { "SecondaryAccentBrush", "SecondaryHueMidBrush" }, Blend(primaryColor, Colors.Orange, 0.35));

            var isDarkTheme = GetLuminance(paperColor) < 0.45;
            var gridColor = ResolveThemeColor(
                new[] { "MaterialDesignDivider" },
                isDarkTheme
                    ? Blend(paperColor, Colors.White, 0.22)
                    : Blend(paperColor, Colors.Black, 0.12));

            var tooltipBackgroundColor = isDarkTheme
                ? Blend(paperColor, Colors.White, 0.20)
                : Blend(textColor, Colors.White, 0.12);
            var tooltipTextColor = isDarkTheme ? textColor : Colors.White;

            return new ChartPalette(
                paperColor,
                textColor,
                mutedTextColor,
                primaryColor,
                accentColor,
                gridColor,
                tooltipBackgroundColor,
                tooltipTextColor,
                isDarkTheme);
        }

        private void OnThemeChanged()
        {
            if (Application.Current?.Dispatcher.CheckAccess() == true)
            {
                LoadDashboard();
                return;
            }

            Application.Current?.Dispatcher.Invoke(LoadDashboard);
        }

        private static DateTime ToLocalFromUtc(DateTime value)
        {
            if (value.Kind == DateTimeKind.Utc)
            {
                return value.ToLocalTime();
            }

            if (value.Kind == DateTimeKind.Local)
            {
                return value;
            }

            return DateTime.SpecifyKind(value, DateTimeKind.Utc).ToLocalTime();
        }

        private string BuildNoteOverview(string content)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                return _localizationService.GetString("Home.NoteOverview.Empty");
            }

            var normalized = content
                .Replace("\r\n", "\n")
                .Replace('\r', '\n');
            var firstMeaningfulLine = normalized
                .Split('\n')
                .Select(x => x.Trim())
                .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));

            if (string.IsNullOrWhiteSpace(firstMeaningfulLine))
            {
                return _localizationService.GetString("Home.NoteOverview.Empty");
            }

            var cleaned = firstMeaningfulLine
                .TrimStart('#', '-', '*', '>', ' ')
                .Trim();

            if (cleaned.Length <= 60)
            {
                return cleaned;
            }

            return cleaned.Substring(0, 60) + "...";
        }

        private static Color ResolveThemeColor(IEnumerable<string> resourceKeys, Color fallback)
        {
            var app = Application.Current;
            if (app?.Resources == null)
            {
                return fallback;
            }

            foreach (var key in resourceKeys)
            {
                if (app.Resources[key] is SolidColorBrush brush)
                {
                    return brush.Color;
                }

                if (app.Resources[key] is Color color)
                {
                    return color;
                }
            }

            return fallback;
        }

        private static double GetLuminance(Color color)
        {
            return (0.2126 * color.R + 0.7152 * color.G + 0.0722 * color.B) / 255.0;
        }

        private static Color Blend(Color baseColor, Color overlayColor, double overlayRatio)
        {
            var ratio = Math.Clamp(overlayRatio, 0, 1);
            var inverse = 1.0 - ratio;
            return Color.FromRgb(
                (byte)(baseColor.R * inverse + overlayColor.R * ratio),
                (byte)(baseColor.G * inverse + overlayColor.G * ratio),
                (byte)(baseColor.B * inverse + overlayColor.B * ratio));
        }

        private static SKColor ToSkColor(Color color)
        {
            return new SKColor(color.R, color.G, color.B, color.A);
        }

        private static LvcColor ToLvcColor(Color color)
        {
            return new LvcColor(color.R, color.G, color.B, color.A);
        }

        private sealed class TaskSnapshot
        {
            public string Title { get; set; } = string.Empty;
            public bool IsCompleted { get; set; }
            public DateTime DueDate { get; set; }
            public DateTime CreatedAtUtc { get; set; }
        }

        private sealed class NoteTimelineSnapshot
        {
            public DateTime CreatedAtUtc { get; set; }
            public DateTime UpdatedAtUtc { get; set; }
        }

        private sealed class RecentNoteSnapshot
        {
            public string Name { get; set; } = string.Empty;
            public string Content { get; set; } = string.Empty;
            public DateTime UpdatedAtUtc { get; set; }
        }

        private sealed record ChartPalette(
            Color PaperColor,
            Color TextColor,
            Color MutedTextColor,
            Color PrimaryColor,
            Color AccentColor,
            Color GridColor,
            Color TooltipBackgroundColor,
            Color TooltipTextColor,
            bool IsDarkTheme);
    }
}
