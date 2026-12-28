using System;
using System.Collections.Generic;

namespace SubTerra.Shared.Localization
{
    /// <summary>
    /// 언어 파일에서 화면 문구를 조회한다. 선택 언어에 번역이 없으면 영어를 사용한다.
    /// </summary>
    public static class LocalizationService
    {
        private static string currentCode = GameLanguageCodes.Korean;
        private static string previewCode;
        private static Func<IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>> loadFiles;
        private static IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> languageFiles;

        public static string CurrentCode => previewCode ?? currentCode;

        public static GameLanguage Current => CurrentCode == GameLanguageCodes.Korean
            ? GameLanguage.Korean : GameLanguage.English;

        public static void SetLanguageFileLoader(Func<IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>> loader)
        {
            loadFiles = loader;
            languageFiles = null;
        }

        public static IEnumerable<string> FileLanguageCodes
            => GetLanguageFiles()?.Keys ?? Array.Empty<string>();

        private static IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> GetLanguageFiles()
            => languageFiles ??= loadFiles?.Invoke();

        public static event Action LanguageChanged;

        /// <summary>언어 변경 구독자가 던진 예외를 알린다. Shared는 UnityEngine을 못 쓰므로 App이 로그로 연결한다.</summary>
        public static Action<Exception> SubscriberFailed;

        public static void SetLanguage(GameLanguage language) => SetLanguageCode(GameLanguageCodes.ToCode(language));

        public static void SetLanguageCode(string code)
        {
            var normalized = NormalizeLanguageCode(code);
            if (currentCode == normalized)
            {
                return;
            }

            currentCode = normalized;
            RaiseLanguageChanged();
        }

        /// <summary>
        /// 구독자를 모두 끊는다. 도메인 리로드를 끈 에디터에서는 이전 플레이·테스트의 파괴된 화면이
        /// 정적 이벤트에 남아 언어 적용을 깨므로 플레이 시작 때 부른다.
        /// </summary>
        public static void ClearSubscribers()
        {
            LanguageChanged = null;
        }

        /// <summary>구독자 하나가 실패해도 나머지 화면과 설정 적용이 끊기지 않도록 하나씩 호출한다.</summary>
        private static void RaiseLanguageChanged()
        {
            var handlers = LanguageChanged;
            if (handlers == null)
            {
                return;
            }

            foreach (var handler in handlers.GetInvocationList())
            {
                try
                {
                    ((Action)handler)();
                }
                catch (Exception error)
                {
                    SubscriberFailed?.Invoke(error);
                }
            }
        }

        public static string NormalizeLanguageCode(string code)
        {
            var normalized = code?.Trim().ToLowerInvariant();
            var files = GetLanguageFiles();
            if (!string.IsNullOrEmpty(normalized) && files != null && files.ContainsKey(normalized))
                return normalized;
            return GameLanguageCodes.ToCode(GameLanguageCodes.FromCode(code));
        }

        /// <summary>Render the settings draft without notifying listeners of an applied language change.</summary>
        public static void PreviewLanguage(string code, Action render)
        {
            var previous = previewCode;
            previewCode = NormalizeLanguageCode(code);
            try { render(); }
            finally { previewCode = previous; }
        }

        public static string Get(string key, string fallback = null)
        {
            if (string.IsNullOrEmpty(key))
            {
                return fallback ?? string.Empty;
            }

            var files = GetLanguageFiles();
            if (files != null)
            {
                var translated = GetFileText(files, CurrentCode, key)
                    ?? GetFileText(files, GameLanguageCodes.English, key);
                if (translated != null) return translated;

                // 파일로 옮긴 키에 영어 값도 없으면 원문 대신 키를 표시한다.
                foreach (var table in files.Values)
                    if (table.ContainsKey(key)) return key;
            }

            return fallback ?? key;
        }

        public static string GetLanguageName(string code)
        {
            var files = GetLanguageFiles();
            return files == null ? code : GetFileText(files, code, "language.name") ?? code;
        }

        private static string GetFileText(IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> files,
            string code, string key)
        {
            return files.TryGetValue(code, out var table) && table.TryGetValue(key, out var value)
                && !string.IsNullOrEmpty(value) ? value : null;
        }

        public static string Text(string korean, string english) =>
            Current == GameLanguage.English ? english : korean;

        public static string MasterVolumeLabel => Get("settings.master_volume", "마스터 음량");
        public static string ResolutionLabel => Get("settings.resolution", "해상도");

        public static string FormatMasterVolume(float volume01)
        {
            int percent = (int)Math.Round(Math.Max(0f, Math.Min(1f, volume01)) * 100f);
            return MasterVolumeLabel + ": " + percent + "%";
        }

        public static string FormatResolution(int width, int height)
        {
            return ResolutionLabel + ": " + width + " x " + height;
        }

        /// <summary>해상도 드롭다운 옵션 라벨 (예: 1920 x 1080).</summary>
        public static string FormatResolutionOption(int width, int height)
        {
            return width + " x " + height;
        }

        public static string FormatLanguage(GameLanguage language)
        {
            return language == GameLanguage.English
                ? Get("settings.language.en", "English")
                : Get("settings.language.ko", "한국어");
        }

        public static string FormatFrameRateOption(int optionIndex)
        {
            switch (optionIndex)
            {
                case 1:
                    return Get("settings.frame.30", "30");
                case 2:
                    return Get("settings.frame.60", "60");
                case 3:
                    return Get("settings.frame.120", "120");
                case 4:
                    return Get("settings.frame.144", "144");
                case 5:
                    return Get("settings.frame.165", "165");
                case 6:
                    return Get("settings.frame.180", "180");
                case 7:
                    return Get("settings.frame.240", "240");
                case 8:
                    return Get("settings.frame.unlimited", "제한없음");
                default:
                    return Get("settings.frame.auto", "자동(기본값)");
            }
        }

    }
}
