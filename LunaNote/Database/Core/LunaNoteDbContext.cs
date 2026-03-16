using LunaNote.Models;
using Microsoft.EntityFrameworkCore;

namespace LunaNote.Database
{
    public class LunaNoteDbContext : DbContext
    {
        public LunaNoteDbContext(DbContextOptions<LunaNoteDbContext> options) : base(options)
        {
        }

        public DbSet<TaskEntity> Tasks => Set<TaskEntity>();
        public DbSet<AppSettingsEntity> AppSettings => Set<AppSettingsEntity>();
        public DbSet<NoteEntity> Notes => Set<NoteEntity>();
        public DbSet<UserEntity> Users => Set<UserEntity>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<UserEntity>(entity =>
            {
                entity.ToTable("Users");
                entity.HasKey(x => x.Id);
                entity.Property(x => x.Username)
                    .IsRequired()
                    .HasMaxLength(100);
                entity.Property(x => x.PasswordHash)
                    .IsRequired()
                    .HasMaxLength(128);
                entity.Property(x => x.CreatedAtUtc)
                    .HasDefaultValueSql("GETUTCDATE()");
                entity.Property(x => x.LastLoginAtUtc)
                    .IsRequired(false);
                entity.Property(x => x.LastUsedAtUtc)
                    .IsRequired(false);

                entity.HasIndex(x => x.Username)
                    .IsUnique();
            });

            modelBuilder.Entity<TaskEntity>(entity =>
            {
                entity.ToTable("Tasks");
                entity.HasKey(x => x.Id);
                entity.Property(x => x.Title)
                    .IsRequired()
                    .HasMaxLength(200);
                entity.Property(x => x.Description)
                    .HasMaxLength(1000)
                    .HasDefaultValue(string.Empty);
                entity.Property(x => x.DueDate)
                    .HasColumnType("date")
                    .HasDefaultValueSql("CAST(GETDATE() AS date)");
                entity.Property(x => x.IsFavorite)
                    .HasDefaultValue(false);
                entity.Property(x => x.CreatedAtUtc)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.HasIndex(x => x.UserId);
                entity.HasOne(x => x.User)
                    .WithMany(x => x.Tasks)
                    .HasForeignKey(x => x.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<AppSettingsEntity>(entity =>
            {
                entity.ToTable("AppSettings");
                entity.HasKey(x => x.Id);
                entity.Property(x => x.Id).ValueGeneratedNever();
                entity.Property(x => x.LanguageCode)
                    .IsRequired()
                    .HasMaxLength(12)
                    .HasDefaultValue("zh-CN");
                entity.HasIndex(x => x.UserId).IsUnique();
                entity.HasOne(x => x.User)
                    .WithOne(x => x.Settings)
                    .HasForeignKey<AppSettingsEntity>(x => x.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<NoteEntity>(entity =>
            {
                entity.ToTable("Notes");
                entity.HasKey(x => x.Id);
                entity.Property(x => x.Name)
                    .IsRequired()
                    .HasMaxLength(200);
                entity.Property(x => x.Content)
                    .IsRequired()
                    .HasDefaultValue(string.Empty);
                entity.Property(x => x.CreatedAtUtc)
                    .HasDefaultValueSql("GETUTCDATE()");
                entity.Property(x => x.UpdatedAtUtc)
                    .HasDefaultValueSql("GETUTCDATE()");
                entity.HasIndex(x => x.ParentId);
                entity.HasIndex(x => x.UserId);

                entity.HasOne(x => x.Parent)
                    .WithMany(x => x.Children)
                    .HasForeignKey(x => x.ParentId)
                    .OnDelete(DeleteBehavior.NoAction);

                entity.HasOne(x => x.User)
                    .WithMany(x => x.Notes)
                    .HasForeignKey(x => x.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
