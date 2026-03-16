using System;

namespace LunaNote.Services
{
    public static class ThemeChangeNotifier
    {
        public static event Action? ThemeChanged;

        public static void NotifyThemeChanged()
        {
            ThemeChanged?.Invoke();
        }
    }
}
