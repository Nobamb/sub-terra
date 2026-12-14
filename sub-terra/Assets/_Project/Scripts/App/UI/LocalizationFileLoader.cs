using System;
using System.Collections.Generic;
using SubTerra.Shared.Localization;
using UnityEngine;

namespace SubTerra.App.UI
{
    internal static class LocalizationFileLoader
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
#endif
        private static void Register()
        {
            LocalizationService.SetLanguageFileLoader(Load);
        }

        private static IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Load()
        {
            var languages = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal);
            foreach (var asset in Resources.LoadAll<TextAsset>("Localization"))
            {
                var code = asset.name.Trim().ToLowerInvariant();
                LanguageFile file;
                try
                {
                    file = JsonUtility.FromJson<LanguageFile>(asset.text);
                }
                catch (ArgumentException error)
                {
                    Debug.LogError($"Invalid language file {asset.name}: {error.Message}");
                    continue;
                }

                var entries = new Dictionary<string, string>(StringComparer.Ordinal);
                if (file?.entries != null)
                {
                    foreach (var entry in file.entries)
                    {
                        if (entry != null && !string.IsNullOrWhiteSpace(entry.key))
                            entries[entry.key] = entry.value;
                    }
                }

                if (entries.TryGetValue("language.name", out var name) && !string.IsNullOrWhiteSpace(name))
                    languages[code] = entries;
                else
                    Debug.LogError($"Missing language.name in {asset.name}.");
            }
            return languages;
        }

        [Serializable]
        private sealed class LanguageFile
        {
            public Entry[] entries;
        }

        [Serializable]
        private sealed class Entry
        {
            public string key;
            public string value;
        }
    }
}
