namespace LunaNote.Models
{
    public class UserEntity
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? LastLoginAtUtc { get; set; }
        public DateTime? LastUsedAtUtc { get; set; }

        public AppSettingsEntity? Settings { get; set; }
        public ICollection<TaskEntity> Tasks { get; set; } = new List<TaskEntity>();
        public ICollection<NoteEntity> Notes { get; set; } = new List<NoteEntity>();
    }
}
