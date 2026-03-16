using LunaNote.Database;
using LunaNote.Models;
using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace LunaNote.Services
{
    public interface IUserAuthService
    {
        bool TryLogin(string username, string password, out UserEntity? user, out string errorMessage);
        bool TryRegister(string username, string password, out UserEntity? user, out string errorMessage);
    }

    public sealed class UserAuthService : IUserAuthService
    {
        private readonly ILunaNoteDbContextFactory _dbContextFactory;

        public UserAuthService(ILunaNoteDbContextFactory dbContextFactory)
        {
            _dbContextFactory = dbContextFactory;
        }

        public bool TryLogin(string username, string password, out UserEntity? user, out string errorMessage)
        {
            user = null;
            errorMessage = string.Empty;

            var normalizedUsername = NormalizeUsername(username);
            if (string.IsNullOrWhiteSpace(normalizedUsername))
            {
                errorMessage = LocalizationService.ResolveString("Auth.Error.UsernameRequired");
                return false;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                errorMessage = LocalizationService.ResolveString("Auth.Error.PasswordRequired");
                return false;
            }

            using var dbContext = _dbContextFactory.CreateDbContext();
            var entity = dbContext.Users.SingleOrDefault(x => x.Username == normalizedUsername);
            if (entity == null)
            {
                errorMessage = LocalizationService.ResolveString("Auth.Error.UserNotFound");
                return false;
            }

            var passwordHash = ComputeSha256(password);
            if (!string.Equals(entity.PasswordHash, passwordHash, StringComparison.Ordinal))
            {
                errorMessage = LocalizationService.ResolveString("Auth.Error.PasswordWrong");
                return false;
            }

            var nowUtc = DateTime.UtcNow;
            entity.LastLoginAtUtc = nowUtc;
            entity.LastUsedAtUtc = nowUtc;

            EnsureSettingsRow(dbContext, entity.Id);
            dbContext.SaveChanges();

            user = entity;
            return true;
        }

        public bool TryRegister(string username, string password, out UserEntity? user, out string errorMessage)
        {
            user = null;
            errorMessage = string.Empty;

            var normalizedUsername = NormalizeUsername(username);
            if (string.IsNullOrWhiteSpace(normalizedUsername))
            {
                errorMessage = LocalizationService.ResolveString("Auth.Error.UsernameRequired");
                return false;
            }

            if (normalizedUsername.Length < 3)
            {
                errorMessage = LocalizationService.ResolveString("Auth.Error.UsernameTooShort");
                return false;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                errorMessage = LocalizationService.ResolveString("Auth.Error.PasswordRequired");
                return false;
            }

            if (password.Length < 6)
            {
                errorMessage = LocalizationService.ResolveString("Auth.Error.PasswordTooShort");
                return false;
            }

            using var dbContext = _dbContextFactory.CreateDbContext();
            var exists = dbContext.Users.Any(x => x.Username == normalizedUsername);
            if (exists)
            {
                errorMessage = LocalizationService.ResolveString("Auth.Error.UsernameExists");
                return false;
            }

            var nowUtc = DateTime.UtcNow;
            var entity = new UserEntity
            {
                Username = normalizedUsername,
                PasswordHash = ComputeSha256(password),
                LastLoginAtUtc = nowUtc,
                LastUsedAtUtc = nowUtc
            };

            dbContext.Users.Add(entity);
            dbContext.SaveChanges();

            EnsureSettingsRow(dbContext, entity.Id);
            user = entity;
            return true;
        }

        private static string NormalizeUsername(string username)
        {
            return (username ?? string.Empty).Trim();
        }

        private static string ComputeSha256(string input)
        {
            var bytes = Encoding.UTF8.GetBytes(input);
            var hash = SHA256.HashData(bytes);
            return Convert.ToHexString(hash);
        }

        private static void EnsureSettingsRow(LunaNoteDbContext dbContext, int userId)
        {
            var hasSettings = dbContext.AppSettings.Any(x => x.UserId == userId);
            if (hasSettings)
            {
                return;
            }

            dbContext.AppSettings.Add(new AppSettingsEntity
            {
                Id = userId,
                UserId = userId,
                EnableNotifications = true,
                AutoSave = false,
                SelectedBaseThemeIndex = 0,
                SelectedPrimaryColorIndex = 0,
                SelectedAccentColorIndex = 0,
                LanguageCode = "zh-CN",
                FontSize = 14d,
                NotesFileManagerFontSize = 14d,
                NotesEditorFontSize = 14d,
                NotesPreviewFontSize = 14d
            });
            dbContext.SaveChanges();
        }
    }
}
