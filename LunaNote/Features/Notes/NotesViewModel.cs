using LunaNote.Database;
using LunaNote.Models;
using LunaNote.Services;
using LunaNote.Views;
using Markdig;
using Prism.Commands;
using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace LunaNote.ViewModels
{
    public sealed class NoteTreeItem : BindableBase
    {
        private string _name = string.Empty;
        private bool _isExpanded;
        private bool _isHovered;
        private bool _isRenaming;
        private string _renameDraft = string.Empty;

        public int Id { get; set; }
        public int? ParentId { get; set; }
        public NoteTreeItem? Parent { get; set; }
        public bool IsDirectory { get; set; }
        public bool IsVirtualRoot { get; set; }
        public ObservableCollection<NoteTreeItem> Children { get; } = new();

        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value);
        }

        public bool IsExpanded
        {
            get => _isExpanded;
            set => SetProperty(ref _isExpanded, value);
        }

        public bool IsHovered
        {
            get => _isHovered;
            set => SetProperty(ref _isHovered, value);
        }

        public bool IsRenaming
        {
            get => _isRenaming;
            set => SetProperty(ref _isRenaming, value);
        }

        public string RenameDraft
        {
            get => _renameDraft;
            set => SetProperty(ref _renameDraft, value);
        }

        public string IconKind => IsDirectory ? "Folder" : "FileDocumentOutline";
    }

    public class NotesViewModel : BindableBase
    {
        private readonly ILunaNoteDbContextFactory _dbContextFactory;
        private readonly IUserSession _userSession;
        private readonly ILocalizationService _localizationService;
        private readonly MarkdownPipeline _markdownPipeline;
        private readonly DispatcherTimer _saveDebounceTimer;
        private bool _isLoadingFile;
        private int? _pendingSaveNoteId;
        private string _pendingSaveContent = string.Empty;
        private string _markdownContent = string.Empty;
        private string _previewHtml = string.Empty;
        private string _currentDocumentName = string.Empty;
        private NoteTreeItem? _selectedTreeItem;
        private NoteTreeItem? _hoveredTreeItem;
        private NoteTreeItem? _renamingTreeItem;
        private DelegateCommand? _refreshCommand;
        private DelegateCommand? _newFolderCommand;
        private DelegateCommand? _newFileCommand;
        private DelegateCommand? _deleteCommand;
        private DelegateCommand<NoteTreeItem?>? _renameItemCommand;
        private DelegateCommand<NoteTreeItem?>? _deleteItemCommand;

        public NotesViewModel(
            ILunaNoteDbContextFactory dbContextFactory,
            IUserSession userSession,
            ILocalizationService localizationService)
        {
            _dbContextFactory = dbContextFactory;
            _userSession = userSession;
            _localizationService = localizationService;
            _markdownPipeline = new MarkdownPipelineBuilder()
                .UseAdvancedExtensions()
                .Build();

            _saveDebounceTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(450)
            };
            _saveDebounceTimer.Tick += OnSaveDebounceTick;
            ThemeChangeNotifier.ThemeChanged += OnThemeChanged;
            _localizationService.LanguageChanged += OnLanguageChanged;

            _currentDocumentName = _localizationService.GetString("Notes.Default.NoFileSelected");

            EnsureSeedData();
            LoadTree();
        }

        public ObservableCollection<NoteTreeItem> RootItems { get; } = new();

        public NoteTreeItem? SelectedTreeItem
        {
            get => _selectedTreeItem;
            set
            {
                if (SetProperty(ref _selectedTreeItem, value))
                {
                    OpenSelectedFileIfNeeded();
                }
            }
        }

        public string MarkdownContent
        {
            get => _markdownContent;
            set
            {
                if (SetProperty(ref _markdownContent, value))
                {
                    UpdatePreviewHtml(value);
                    QueueSaveCurrentMarkdown(value);
                }
            }
        }

        public string PreviewHtml
        {
            get => _previewHtml;
            private set => SetProperty(ref _previewHtml, value);
        }

        public string CurrentDocumentName
        {
            get => _currentDocumentName;
            private set => SetProperty(ref _currentDocumentName, value);
        }

        public bool HasSelectedMarkdownFile =>
            SelectedTreeItem != null &&
            !SelectedTreeItem.IsVirtualRoot &&
            !SelectedTreeItem.IsDirectory;

        public DelegateCommand RefreshCommand =>
            _refreshCommand ??= new DelegateCommand(ExecuteRefreshCommand);

        public DelegateCommand NewFolderCommand =>
            _newFolderCommand ??= new DelegateCommand(ExecuteNewFolderCommand);

        public DelegateCommand NewFileCommand =>
            _newFileCommand ??= new DelegateCommand(ExecuteNewFileCommand);

        public DelegateCommand DeleteCommand =>
            _deleteCommand ??= new DelegateCommand(ExecuteDeleteCommand);

        public DelegateCommand<NoteTreeItem?> RenameItemCommand =>
            _renameItemCommand ??= new DelegateCommand<NoteTreeItem?>(ExecuteRenameItemCommand, CanExecuteItemMutationCommand);

        public DelegateCommand<NoteTreeItem?> DeleteItemCommand =>
            _deleteItemCommand ??= new DelegateCommand<NoteTreeItem?>(ExecuteDeleteItemCommand, CanExecuteItemMutationCommand);

        private void ExecuteRefreshCommand()
        {
            FlushPendingSave();
            LoadTree();
        }

        private void ExecuteNewFolderCommand()
        {
            if (!TryGetUserId(out var userId))
            {
                return;
            }

            var parentId = GetTargetParentIdForCreate();
            using var dbContext = _dbContextFactory.CreateDbContext();

            var folderName = GetUniqueName(
                dbContext,
                userId,
                parentId,
                _localizationService.GetString("Notes.Default.NewFolderBase"),
                string.Empty);
            var entity = new NoteEntity
            {
                UserId = userId,
                ParentId = parentId,
                Name = folderName,
                IsFolder = true,
                Content = string.Empty,
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow
            };

            dbContext.Notes.Add(entity);
            dbContext.SaveChanges();

            LoadTree();
            SelectById(entity.Id);
        }

        private void ExecuteNewFileCommand()
        {
            if (!TryGetUserId(out var userId))
            {
                return;
            }

            var parentId = GetTargetParentIdForCreate();
            using var dbContext = _dbContextFactory.CreateDbContext();

            var fileName = GetUniqueName(
                dbContext,
                userId,
                parentId,
                _localizationService.GetString("Notes.Default.NewNoteBase"),
                ".md");
            var entity = new NoteEntity
            {
                UserId = userId,
                ParentId = parentId,
                Name = fileName,
                IsFolder = false,
                Content = $"# {_localizationService.GetString("Notes.Default.NewNoteTitle")}" + Environment.NewLine,
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow
            };

            dbContext.Notes.Add(entity);
            dbContext.SaveChanges();

            LoadTree();
            SelectById(entity.Id);
        }

        private void ExecuteDeleteCommand()
        {
            DeleteTreeItem(SelectedTreeItem);
        }

        private void LoadTree()
        {
            if (!TryGetUserId(out var userId))
            {
                RootItems.Clear();
                SelectedTreeItem = null;
                return;
            }

            var previousSelectedId = SelectedTreeItem?.IsVirtualRoot == false
                ? SelectedTreeItem.Id
                : (int?)null;
            SetHoveredTreeItem(null);
            _renamingTreeItem = null;

            using var dbContext = _dbContextFactory.CreateDbContext();
            var notes = dbContext.Notes
                .Where(x => x.UserId == userId)
                .OrderBy(x => x.Name)
                .ToList();

            var root = new NoteTreeItem
            {
                Id = 0,
                ParentId = null,
                Name = _localizationService.GetString("Notes.RootName"),
                IsDirectory = true,
                IsVirtualRoot = true,
                IsExpanded = true
            };

            var map = notes.ToDictionary(
                x => x.Id,
                x => new NoteTreeItem
                {
                    Id = x.Id,
                    ParentId = x.ParentId,
                    Name = x.Name,
                    RenameDraft = x.Name,
                    IsDirectory = x.IsFolder,
                    IsVirtualRoot = false
                });

            foreach (var item in map.Values)
            {
                if (item.ParentId.HasValue && map.TryGetValue(item.ParentId.Value, out var parent))
                {
                    item.Parent = parent;
                    parent.Children.Add(item);
                }
                else
                {
                    item.Parent = root;
                    root.Children.Add(item);
                }
            }

            SortChildrenRecursive(root);

            RootItems.Clear();
            RootItems.Add(root);

            if (previousSelectedId.HasValue && SelectById(previousSelectedId.Value))
            {
                return;
            }

            SelectedTreeItem = null;
        }

        private void OpenSelectedFileIfNeeded()
        {
            FlushPendingSave();
            RaisePropertyChanged(nameof(HasSelectedMarkdownFile));

            if (!HasSelectedMarkdownFile || SelectedTreeItem == null)
            {
                _isLoadingFile = true;
                MarkdownContent = string.Empty;
                _isLoadingFile = false;
                UpdatePreviewHtml(string.Empty);
                CurrentDocumentName = SelectedTreeItem?.Name ?? _localizationService.GetString("Notes.Default.NoFileSelected");
                return;
            }

            if (!TryGetUserId(out var userId))
            {
                return;
            }

            using var dbContext = _dbContextFactory.CreateDbContext();
            var entity = dbContext.Notes.SingleOrDefault(x => x.Id == SelectedTreeItem.Id && x.UserId == userId);
            if (entity == null || entity.IsFolder)
            {
                LoadTree();
                return;
            }

            _isLoadingFile = true;
            MarkdownContent = entity.Content ?? string.Empty;
            _isLoadingFile = false;
            CurrentDocumentName = entity.Name;
        }

        private void QueueSaveCurrentMarkdown(string content)
        {
            if (_isLoadingFile || !HasSelectedMarkdownFile || SelectedTreeItem == null)
            {
                return;
            }

            _pendingSaveNoteId = SelectedTreeItem.Id;
            _pendingSaveContent = content ?? string.Empty;
            _saveDebounceTimer.Stop();
            _saveDebounceTimer.Start();
        }

        private void OnSaveDebounceTick(object? sender, EventArgs e)
        {
            _saveDebounceTimer.Stop();
            FlushPendingSave();
        }

        private void OnThemeChanged()
        {
            UpdatePreviewHtml(MarkdownContent);
        }

        private void FlushPendingSave()
        {
            if (!_pendingSaveNoteId.HasValue)
            {
                return;
            }

            if (!TryGetUserId(out var userId))
            {
                _pendingSaveNoteId = null;
                _pendingSaveContent = string.Empty;
                return;
            }

            using var dbContext = _dbContextFactory.CreateDbContext();
            var entity = dbContext.Notes.SingleOrDefault(x => x.Id == _pendingSaveNoteId.Value && x.UserId == userId);
            if (entity != null && !entity.IsFolder)
            {
                entity.Content = _pendingSaveContent;
                entity.UpdatedAtUtc = DateTime.UtcNow;
                dbContext.SaveChanges();
            }

            _pendingSaveNoteId = null;
            _pendingSaveContent = string.Empty;
        }

        private void UpdatePreviewHtml(string markdown)
        {
            var htmlBody = Markdown.ToHtml(markdown ?? string.Empty, _markdownPipeline);
            var palette = GetHtmlPaletteFromTheme();
            var previewFontSize = ResolveThemeDouble("NotesPreviewFontSize", 14d);
            PreviewHtml = BuildHtml(htmlBody, palette, previewFontSize);
        }

        private string BuildHtml(string htmlBody, HtmlPalette palette, double previewFontSize)
        {
            var body = string.IsNullOrWhiteSpace(htmlBody)
                ? $"<p><em>{_localizationService.GetString("Notes.Html.EmptyPreview")}</em></p>"
                : htmlBody;
            return $@"<!DOCTYPE html>
<html>
<head>
  <meta charset=""utf-8"" />
  <style>
    body {{
      font-family: 'Microsoft YaHei UI', 'Microsoft YaHei', 'PingFang SC', sans-serif;
      margin: 18px;
      line-height: 1.65;
      font-size: {previewFontSize:0.##}px;
      color: {palette.TextColor};
      background: {palette.BackgroundColor};
    }}
    pre {{
      background: {palette.CodeBackgroundColor};
      padding: 10px;
      border-radius: 8px;
      overflow-x: auto;
    }}
    code {{
      font-family: Consolas, monospace;
    }}
    blockquote {{
      border-left: 4px solid {palette.BorderColor};
      margin: 0;
      padding-left: 12px;
      color: {palette.MutedTextColor};
    }}
    table {{
      border-collapse: collapse;
    }}
    th, td {{
      border: 1px solid {palette.BorderColor};
      padding: 6px 10px;
    }}
    a {{
      color: {palette.LinkColor};
    }}
  </style>
</head>
<body>
{body}
</body>
</html>";
        }

        private static HtmlPalette GetHtmlPaletteFromTheme()
        {
            var backgroundColor = ResolveThemeColor("MaterialDesignPaper", Colors.White);
            var textColor = ResolveThemeColor("MaterialDesignBody", Color.FromRgb(34, 34, 34));
            var mutedTextColor = ResolveThemeColor("MaterialDesignBodyLight", Color.FromRgb(85, 85, 85));
            var linkColor = ResolveThemeColor("PrimaryHueMidBrush", Color.FromRgb(33, 150, 243));

            var darkTheme = GetLuminance(backgroundColor) < 0.45;
            var codeBackground = darkTheme
                ? Blend(backgroundColor, Colors.White, 0.10)
                : Blend(backgroundColor, Colors.Black, 0.04);
            var borderColor = darkTheme
                ? Blend(textColor, backgroundColor, 0.65)
                : Blend(textColor, backgroundColor, 0.78);

            return new HtmlPalette(
                ToCssColor(backgroundColor),
                ToCssColor(textColor),
                ToCssColor(mutedTextColor),
                ToCssColor(codeBackground),
                ToCssColor(borderColor),
                ToCssColor(linkColor));
        }

        private static Color ResolveThemeColor(string resourceKey, Color fallback)
        {
            var app = Application.Current;
            if (app?.Resources == null)
            {
                return fallback;
            }

            if (app.Resources[resourceKey] is SolidColorBrush brush)
            {
                return brush.Color;
            }

            if (app.Resources[resourceKey] is Color color)
            {
                return color;
            }

            return fallback;
        }

        private static double ResolveThemeDouble(string resourceKey, double fallback)
        {
            var app = Application.Current;
            if (app?.Resources == null)
            {
                return fallback;
            }

            if (app.Resources[resourceKey] is double numericValue)
            {
                return Math.Clamp(numericValue, 10d, 30d);
            }

            if (app.Resources[resourceKey] is float floatValue)
            {
                return Math.Clamp(floatValue, 10d, 30d);
            }

            return fallback;
        }

        private static string ToCssColor(Color color)
        {
            return $"#{color.R:X2}{color.G:X2}{color.B:X2}";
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

        private readonly record struct HtmlPalette(
            string BackgroundColor,
            string TextColor,
            string MutedTextColor,
            string CodeBackgroundColor,
            string BorderColor,
            string LinkColor);

        private static void SortChildrenRecursive(NoteTreeItem parent)
        {
            var ordered = parent.Children
                .OrderByDescending(x => x.IsDirectory)
                .ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            parent.Children.Clear();
            foreach (var child in ordered)
            {
                parent.Children.Add(child);
                SortChildrenRecursive(child);
            }
        }

        private int? GetTargetParentIdForCreate()
        {
            // Only selected folders can be used as creation target;
            // otherwise create at root level.
            if (SelectedTreeItem != null && SelectedTreeItem.IsDirectory && !SelectedTreeItem.IsVirtualRoot)
            {
                return SelectedTreeItem.Id;
            }

            return null;
        }

        private static string GetUniqueName(LunaNoteDbContext dbContext, int userId, int? parentId, string baseName, string extension)
        {
            var existingNames = dbContext.Notes
                .Where(x => x.UserId == userId && x.ParentId == parentId)
                .Select(x => x.Name)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var seed = baseName + extension;
            if (!existingNames.Contains(seed))
            {
                return seed;
            }

            var index = 1;
            while (true)
            {
                var candidate = $"{baseName} ({index}){extension}";
                if (!existingNames.Contains(candidate))
                {
                    return candidate;
                }

                index++;
            }
        }

        private static HashSet<int> CollectSubtreeIds(IReadOnlyList<NoteEntity> allNotes, int rootId)
        {
            var byParent = allNotes
                .Where(x => x.ParentId.HasValue)
                .GroupBy(x => x.ParentId!.Value)
                .ToDictionary(g => g.Key, g => g.Select(x => x.Id).ToList());

            var result = new HashSet<int> { rootId };
            var stack = new Stack<int>();
            stack.Push(rootId);

            while (stack.Count > 0)
            {
                var current = stack.Pop();
                if (!byParent.TryGetValue(current, out var children))
                {
                    continue;
                }

                foreach (var childId in children)
                {
                    if (result.Add(childId))
                    {
                        stack.Push(childId);
                    }
                }
            }

            return result;
        }

        private void EnsureSeedData()
        {
            if (!TryGetUserId(out var userId))
            {
                return;
            }

            using var dbContext = _dbContextFactory.CreateDbContext();
            if (dbContext.Notes.Any(x => x.UserId == userId))
            {
                return;
            }

            var welcome = new NoteEntity
            {
                UserId = userId,
                Name = _localizationService.GetString("Notes.Default.WelcomeFileName"),
                IsFolder = false,
                Content = _localizationService.GetString("Notes.Default.WelcomeContent"),
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow
            };

            dbContext.Notes.Add(welcome);
            dbContext.SaveChanges();
        }

        private bool SelectById(int id)
        {
            var item = FindItemById(RootItems, id);
            if (item == null)
            {
                return false;
            }

            ExpandAncestors(item);
            SelectedTreeItem = item;
            return true;
        }

        public void SetHoveredTreeItem(NoteTreeItem? item)
        {
            if (ReferenceEquals(_hoveredTreeItem, item))
            {
                return;
            }

            if (_hoveredTreeItem != null)
            {
                _hoveredTreeItem.IsHovered = false;
            }

            _hoveredTreeItem = item;
            if (_hoveredTreeItem != null)
            {
                _hoveredTreeItem.IsHovered = true;
            }
        }

        public void CommitRenameItem(NoteTreeItem? item)
        {
            var target = item ?? _renamingTreeItem;
            if (target == null || !target.IsRenaming || target.IsVirtualRoot)
            {
                return;
            }

            if (!TryGetUserId(out var userId))
            {
                return;
            }

            var newName = (target.RenameDraft ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(newName))
            {
                CancelRenameItem(target);
                return;
            }

            if (newName.Length > 200)
            {
                MessageBox.Show(
                    _localizationService.GetString("Notes.Rename.TooLong"),
                    _localizationService.GetString("Notes.Rename.Title"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                target.RenameDraft = target.Name;
                return;
            }

            using var dbContext = _dbContextFactory.CreateDbContext();
            var entity = dbContext.Notes.SingleOrDefault(x => x.Id == target.Id && x.UserId == userId);
            if (entity == null)
            {
                LoadTree();
                return;
            }

            if (string.Equals(newName, entity.Name, StringComparison.Ordinal))
            {
                CancelRenameItem(target);
                return;
            }

            var duplicateExists = dbContext.Notes.Any(x =>
                x.Id != entity.Id &&
                x.UserId == userId &&
                x.ParentId == entity.ParentId &&
                x.Name == newName);
            if (duplicateExists)
            {
                MessageBox.Show(
                    _localizationService.GetString("Notes.Rename.Duplicate"),
                    _localizationService.GetString("Notes.Rename.Title"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            entity.Name = newName;
            entity.UpdatedAtUtc = DateTime.UtcNow;
            dbContext.SaveChanges();

            target.IsRenaming = false;
            target.RenameDraft = target.Name;
            _renamingTreeItem = null;

            LoadTree();
            SelectById(entity.Id);
        }

        public void CancelRenameItem(NoteTreeItem? item)
        {
            var target = item ?? _renamingTreeItem;
            if (target == null)
            {
                return;
            }

            target.RenameDraft = target.Name;
            target.IsRenaming = false;

            if (ReferenceEquals(_renamingTreeItem, target))
            {
                _renamingTreeItem = null;
            }
        }

        private bool CanExecuteItemMutationCommand(NoteTreeItem? item)
        {
            var target = item ?? SelectedTreeItem;
            return target != null && !target.IsVirtualRoot;
        }

        private void ExecuteRenameItemCommand(NoteTreeItem? item)
        {
            var target = item ?? SelectedTreeItem;
            if (target == null || target.IsVirtualRoot)
            {
                return;
            }

            if (_renamingTreeItem != null && !ReferenceEquals(_renamingTreeItem, target))
            {
                CancelRenameItem(_renamingTreeItem);
            }

            target.RenameDraft = target.Name;
            target.IsRenaming = true;
            _renamingTreeItem = target;
            SelectedTreeItem = target;
        }

        private void ExecuteDeleteItemCommand(NoteTreeItem? item)
        {
            DeleteTreeItem(item ?? SelectedTreeItem);
        }

        private void DeleteTreeItem(NoteTreeItem? target)
        {
            if (target == null || target.IsVirtualRoot)
            {
                return;
            }

            if (!TryGetUserId(out var userId))
            {
                return;
            }

            var dialog = new ConfirmActionWindow(
                _localizationService.GetString("Notes.Delete.ConfirmTitle"),
                string.Format(_localizationService.GetString("Notes.Delete.ConfirmMessageFormat"), target.Name),
                _localizationService.GetString("Notes.Delete.ConfirmButton"),
                _localizationService.GetString("Confirm.Button.Cancel"));
            if (Application.Current?.MainWindow != null)
            {
                dialog.Owner = Application.Current.MainWindow;
            }

            var confirmed = dialog.ShowDialog() == true;
            if (!confirmed)
            {
                return;
            }

            FlushPendingSave();

            using var dbContext = _dbContextFactory.CreateDbContext();
            var allNotes = dbContext.Notes
                .Where(x => x.UserId == userId)
                .ToList();
            var deleteIds = CollectSubtreeIds(allNotes, target.Id);
            var toDelete = allNotes.Where(x => deleteIds.Contains(x.Id)).ToList();

            if (toDelete.Count > 0)
            {
                dbContext.Notes.RemoveRange(toDelete);
                dbContext.SaveChanges();
            }

            SelectedTreeItem = null;
            _isLoadingFile = true;
            MarkdownContent = string.Empty;
            _isLoadingFile = false;
            UpdatePreviewHtml(string.Empty);
            CurrentDocumentName = _localizationService.GetString("Notes.Default.NoFileSelected");
            RaisePropertyChanged(nameof(HasSelectedMarkdownFile));

            LoadTree();
        }

        private bool TryGetUserId(out int userId)
        {
            userId = 0;
            if (!_userSession.IsAuthenticated || !_userSession.CurrentUserId.HasValue)
            {
                return false;
            }

            userId = _userSession.CurrentUserId.Value;
            return true;
        }

        private void OnLanguageChanged()
        {
            LoadTree();
            if (!HasSelectedMarkdownFile)
            {
                CurrentDocumentName = _localizationService.GetString("Notes.Default.NoFileSelected");
            }

            UpdatePreviewHtml(MarkdownContent);
        }

        private static NoteTreeItem? FindItemById(IEnumerable<NoteTreeItem> nodes, int id)
        {
            foreach (var node in nodes)
            {
                if (node.Id == id)
                {
                    return node;
                }

                var found = FindItemById(node.Children, id);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private static void ExpandAncestors(NoteTreeItem item)
        {
            var current = item.Parent;
            while (current != null)
            {
                current.IsExpanded = true;
                current = current.Parent;
            }
        }
    }
}
