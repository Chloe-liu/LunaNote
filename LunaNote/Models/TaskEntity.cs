namespace LunaNote.Models
{
    public class TaskEntity
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool IsCompleted { get; set; }
        public bool IsFavorite { get; set; }
        public DateTime DueDate { get; set; }
        public DateTime CreatedAtUtc { get; set; }

        public UserEntity? User { get; set; }
    }
}
