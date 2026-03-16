namespace LunaNote.Models
{
    public class NoteEntity
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int? ParentId { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsFolder { get; set; }
        public string Content { get; set; } = string.Empty;
        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }

        public NoteEntity? Parent { get; set; }
        public ICollection<NoteEntity> Children { get; set; } = new List<NoteEntity>();
        public UserEntity? User { get; set; }
    }
}
