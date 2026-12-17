using System;
using SubTerra.Shared.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SubTerra.App.UI.MainMenu
{
    internal static class SettingsControlPresentation
    {
        public static void RefreshPreview(
            SettingsControlDraft draft, GameObject root, float volume,
            (Button apply, Button cancel, Button defaults) buttons,
            (TMP_Dropdown resolution, TMP_Dropdown language, TMP_Dropdown frameRate) dropdowns,
            (TMP_Text volume, TMP_Text resolution, TMP_Text reduceMotion, TMP_Text language,
                TMP_Text frameRate, TMP_Text bgmHint) labels,
            Func<SettingsDisplayRows> displayRows, ControlSchemePanel controls, bool keepResolutionOptions)
        {
            LocalizationService.PreviewLanguage(draft.LanguageCode, () =>
            {
                SetTitle(root);
                SetLabel(FindButtonLabel(buttons.apply), LocalizationService.Get("settings.apply"));
                SetLabel(FindButtonLabel(buttons.cancel), LocalizationService.Get("settings.cancel"));
                SetLabel(FindButtonLabel(buttons.defaults), LocalizationService.Get("settings.defaults"));

                RefreshResolutionLabels(dropdowns.resolution, keepResolutionOptions);
                LanguageOptionLabels.Apply(dropdowns.language);
                FrameRatePresets.ApplyOptionLabels(dropdowns.frameRate);

                SetLabel(labels.volume, SettingsMenuSkin.FormatVolume(root, volume));
                SetLabel(labels.resolution, dropdowns.resolution != null
                    ? LocalizationService.Get("settings.resolution", "해상도")
                    : LocalizationService.FormatResolution(draft.ResolutionWidth, draft.ResolutionHeight));
                SetLabel(labels.reduceMotion,
                    LocalizationService.Get("settings.reduce_animation_effects", "애니메이션 연출 감소"));
                displayRows()?.RefreshLabel();
                var language = LocalizationService.Get("settings.language", "언어");
                SetLabel(labels.language, dropdowns.language != null
                    ? language
                    : language + ": " + LanguageOptionLabels.DisplayName(draft.LanguageCode));
                SetLabel(labels.frameRate, LocalizationService.Get("settings.frame_rate", "프레임"));
                SetLabel(labels.bgmHint,
                    LocalizationService.Get("settings.bgm_hint", "배경음은 배경음 슬라이더로 조절됩니다."));
            });

            if (controls != null)
                controls.SetLanguagePreview(draft.LanguageCode);
        }

        public static void SyncDropdowns(SettingsControlDraft draft, TMP_Dropdown resolution,
            TMP_Dropdown language, TMP_Dropdown frameRate)
        {
            SyncResolutionDropdown(draft, resolution);
            SyncLanguageDropdown(draft, language);
            if (frameRate == null) return;

            FrameRatePresets.ApplyOptionLabels(frameRate);
            frameRate.SetValueWithoutNotify(FrameRatePresets.ToIndex(draft.FrameRate));
        }

        public static void SyncResolutionDropdown(SettingsControlDraft draft, TMP_Dropdown dropdown)
        {
            if (dropdown == null) return;

            ResolutionPresets.ApplyOptionLabels(dropdown);
            dropdown.SetValueWithoutNotify(ResolutionPresets.IndexFor(
                draft.ResolutionAutomatic, draft.ResolutionWidth, draft.ResolutionHeight));
        }

        public static void SyncLanguageDropdown(SettingsControlDraft draft, TMP_Dropdown dropdown)
        {
            if (dropdown == null) return;

            LanguageOptionLabels.Apply(dropdown);
            dropdown.SetValueWithoutNotify(LanguageOptionLabels.ToIndex(draft.LanguageCode));
        }

        private static void RefreshResolutionLabels(TMP_Dropdown dropdown, bool keepResolutionOptions)
        {
            if (!keepResolutionOptions)
            {
                ResolutionPresets.ApplyOptionLabels(dropdown);
                return;
            }

            // The title view refreshes the translated automatic entry in place.
            if (dropdown == null || dropdown.options.Count == 0) return;
            dropdown.options[0].text = LocalizationService.Get("settings.resolution.auto");
            dropdown.RefreshShownValue();
        }

        private static void SetTitle(GameObject root)
        {
            if (root == null) return;
            foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (label.name != "SettingsTitle") continue;
                label.text = LocalizationService.Get("settings.title", "설정");
                return;
            }
        }

        private static TMP_Text FindButtonLabel(Button button) =>
            button != null ? button.GetComponentInChildren<TMP_Text>(true) : null;

        private static void SetLabel(TMP_Text label, string value)
        {
            if (label != null) label.text = value;
        }
    }
}