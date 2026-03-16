namespace LunaNote.Services
{
    public interface IUserSession
    {
        int? CurrentUserId { get; }
        string? CurrentUsername { get; }
        bool IsAuthenticated { get; }
        void SetSession(int userId, string username);
        void Clear();
    }

    public sealed class UserSession : IUserSession
    {
        public int? CurrentUserId { get; private set; }
        public string? CurrentUsername { get; private set; }
        public bool IsAuthenticated => CurrentUserId.HasValue;

        public void SetSession(int userId, string username)
        {
            CurrentUserId = userId;
            CurrentUsername = username;
        }

        public void Clear()
        {
            CurrentUserId = null;
            CurrentUsername = null;
        }
    }
}
