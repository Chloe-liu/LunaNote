using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;

namespace LunaNote.Services
{
    public sealed class LanguageOption
    {
        public LanguageOption(string code, string displayName)
        {
            Code = code;
            DisplayName = displayName;
        }

        public string Code { get; }
        public string DisplayName { get; }
    }

    public interface ILocalizationService
    {
        string CurrentLanguageCode { get; }
        IReadOnlyList<LanguageOption> LanguageOptions { get; }
        event Action? LanguageChanged;
        void ApplyLanguage(string? languageCode);
        string GetString(string key);
    }

    public sealed class LocalizationService : ILocalizationService
    {
        private const string DefaultLanguageCode = "zh-CN";
        private const string ResourcePrefix = "Resources/Languages/Strings.";

        private static readonly HashSet<string> SupportedLanguageCodes = new(StringComparer.OrdinalIgnoreCase)
        {
            "zh-CN",
            "en-US",
            "ja-JP"
        };

        public string CurrentLanguageCode { get; private set; } = DefaultLanguageCode;

        public IReadOnlyList<LanguageOption> LanguageOptions => BuildLanguageOptions();

        public event Action? LanguageChanged;

        public void ApplyLanguage(string? languageCode)
        {
            var nextLanguage = NormalizeLanguageCode(languageCode);
            var app = Application.Current;
            if (app == null)
            {
                CurrentLanguageCode = nextLanguage;
                return;
            }

            var nextDictionary = new ResourceDictionary
            {
                Source = BuildResourceUri(nextLanguage)
            };

            var merged = app.Resources.MergedDictionaries;
            var existingLanguageDictionary = merged
                .FirstOrDefault(x => x.Source != null && x.Source.OriginalString.Contains(ResourcePrefix, StringComparison.OrdinalIgnoreCase));

            if (existingLanguageDictionary != null)
            {
                var oldSource = existingLanguageDictionary.Source?.OriginalString;
                var newSource = nextDictionary.Source?.OriginalString;
                if (string.Equals(oldSource, newSource, StringComparison.OrdinalIgnoreCase))
                {
                    CurrentLanguageCode = nextLanguage;
                    ApplyCulture(nextLanguage);
                    return;
                }

                merged.Remove(existingLanguageDictionary);
            }

            merged.Add(nextDictionary);
            CurrentLanguageCode = nextLanguage;
            ApplyCulture(nextLanguage);
            LanguageChanged?.Invoke();
        }

        public string GetString(string key)
        {
            return ResolveString(key);
        }

        private static IReadOnlyList<LanguageOption> BuildLanguageOptions()
        {
            return new[]
            {
                new LanguageOption("zh-CN", ResolveLanguageOptionDisplayName("Language.Option.Zh", "Simplified Chinese")),
                new LanguageOption("en-US", ResolveLanguageOptionDisplayName("Language.Option.En", "English")),
                new LanguageOption("ja-JP", ResolveLanguageOptionDisplayName("Language.Option.Ja", "Japanese"))
            };
        }

        private static string ResolveLanguageOptionDisplayName(string resourceKey, string fallback)
        {
            var resolved = ResolveString(resourceKey);
            return string.Equals(resolved, resourceKey, StringComparison.Ordinal) ? fallback : resolved;
        }

        public static string ResolveString(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return string.Empty;
            }

            var app = Application.Current;
            if (app?.TryFindResource(key) is string value && !string.IsNullOrWhiteSpace(value))
            {
                return value;
            }

            return key;
        }

        public static string NormalizeLanguageCode(string? languageCode)
        {
            if (!string.IsNullOrWhiteSpace(languageCode))
            {
                var trimmed = languageCode.Trim();
                if (SupportedLanguageCodes.Contains(trimmed))
                {
                    return trimmed;
                }
            }

            return DefaultLanguageCode;
        }

        private static Uri BuildResourceUri(string languageCode)
        {
            return new Uri($"{ResourcePrefix}{languageCode}.xaml", UriKind.Relative);
        }

        private static void ApplyCulture(string languageCode)
        {
            var culture = new CultureInfo(languageCode);
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;
            CultureInfo.DefaultThreadCurrentCulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;
        }
    }
}
