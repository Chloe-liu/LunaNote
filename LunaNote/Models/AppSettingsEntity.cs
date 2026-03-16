namespace LunaNote.Models
{
    public class AppSettingsEntity
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public bool EnableNotifications { get; set; }
        public bool AutoSave { get; set; }
        public int SelectedBaseThemeIndex { get; set; }
        public int SelectedPrimaryColorIndex { get; set; }
        public int SelectedAccentColorIndex { get; set; }
        public string LanguageCode { get; set; } = "zh-CN";
        public double FontSize { get; set; }
        public double NotesFileManagerFontSize { get; set; }
        public double NotesEditorFontSize { get; set; }
        public double NotesPreviewFontSize { get; set; }

        public UserEntity? User { get; set; }
    }
}
