using SubTerra.App.Tutorial;
using SubTerra.Shared;
using SubTerra.Shared.Localization;
using UnityEngine;

namespace SubTerra.App.UI.MainMenu
{
    public enum AudioChannel
    {
        Master = 0,
        Bgm = 1,
        Sfx = 2
    }

    /// <summary>
    /// 설정 값을 AudioListener / 접근성 / 해상도 / 언어에 적용하고 PlayerPrefs에 저장한다.
    /// Main Menu·Surface Base가 동일 경로를 쓰도록 한곳에 모은다.
    /// </summary>
    public static class SettingsRuntimeApplier
    {
        private const string PrefMasterVolume = "subterra.settings.masterVolume";
        public const string PrefMasterMuted = "subterra.settings.masterMuted";
        public const string PrefBgmVolume = "subterra.settings.bgmVolume";
        public const string PrefSfxVolume = "subterra.settings.sfxVolume";
        public const string PrefBgmMuted = "subterra.settings.bgmMuted";
        public const string PrefSfxMuted = "subterra.settings.sfxMuted";
        public static bool IsMasterMuted => PlayerPrefs.GetInt(PrefMasterMuted, 0) != 0;
        public static event System.Action MasterMuteChanged;
        /// <summary>채널 음량·음소거가 바뀔 때마다 알린다. 마스터는 AudioListener가 곱하므로 실제 소리 반영은 Bgm·Sfx만 따라간다.</summary>
        public static event System.Action<AudioChannel> ChannelChanged;

        // 미리듣기를 포함한 현재 채널 음량. 저장값은 적용 때만 갱신한다.
        private static float bgmVolume = 1f;
        private static float sfxVolume = 1f;
        private const string PrefReduceMotion = "subterra.settings.reduceMotion";
        public const string PrefShowDroneSpeechBubbles = "subterra.settings.showDroneSpeechBubbles";
        public const string PrefShowTutorialHints = "subterra.settings.showTutorialHints";
        public const string PrefDialogueTextSpeed = "subterra.settings.dialogueTextSpeed";
        public const string PrefDialogueAutoAdvance = "subterra.settings.dialogueAutoAdvance";
        private const string PrefResAuto = "subterra.settings.resAuto";
        private const string PrefResWidth = "subterra.settings.resWidth";
        private const string PrefResHeight = "subterra.settings.resHeight";
        private const string PrefLanguage = "subterra.settings.language";
        private const string PrefFrameRate = "subterra.settings.frameRate";
        public const string PrefControls = "subterra.settings.controls";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyPersistedControlsOnLoad()
        {
            ApplyPersistedControlScheme();
            var values = LoadOrDefaults();
            LocalizationService.SetLanguageCode(values.LanguageCode);
            RestoreAppliedVolume(values);
            AccessibilityPreferences.ShowDroneSpeechBubbles = values.ShowDroneSpeechBubbles;
            AccessibilityPreferences.ShowTutorialHints = values.ShowTutorialHints;
            TutorialDialoguePreferences.TextSpeed = values.DialogueTextSpeed;
            TutorialDialoguePreferences.AutoAdvance = PlayerPrefs.GetInt(PrefDialogueAutoAdvance, 1) != 0;
        }

        /// <summary>대화창의 AUTO 버튼은 설정 창 적용 없이 바로 저장한다.</summary>
        public static void SaveDialogueAutoAdvance(bool enabled)
        {
            TutorialDialoguePreferences.AutoAdvance = enabled;
            PlayerPrefs.SetInt(PrefDialogueAutoAdvance, enabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// <summary>저장된 조작 방식을 Gameplay가 읽기 전에 복원한다.</summary>
        public static void ApplyPersistedControlScheme()
        {
            ControlPreferences.Scheme = LoadControlScheme();
            ControlPreferences.IsSettingsOpen = false;
        }

        public static ControlScheme LoadControlScheme()
        {
            return ControlPreferences.FromIndex(PlayerPrefs.GetInt(PrefControls, 0));
        }

        /// <summary>키 조작 방식만 즉시 저장한다. 설정 창 적용을 기다리지 않는다.</summary>
        public static void SaveControlScheme(ControlScheme scheme)
        {
            scheme = ControlPreferences.FromIndex((int)scheme);
            ControlPreferences.Scheme = scheme;
            PlayerPrefs.SetInt(PrefControls, (int)scheme);
            PlayerPrefs.Save();
        }

        public static SettingsValues LoadOrDefaults()
        {
            var values = SettingsValues.CreateDefaults();
            if (PlayerPrefs.HasKey(PrefMasterVolume))
            {
                values.MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMasterVolume, 0.5f));
            }

            // 새 채널 키가 없으면 100%라 업데이트 직후 소리 크기가 그대로다.
            if (PlayerPrefs.HasKey(PrefBgmVolume))
            {
                values.BgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefBgmVolume, 1f));
            }

            if (PlayerPrefs.HasKey(PrefSfxVolume))
            {
                values.SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefSfxVolume, 1f));
            }

            if (PlayerPrefs.HasKey(PrefReduceMotion))
            {
                values.ReduceMotion = PlayerPrefs.GetInt(PrefReduceMotion, 0) != 0;
            }

            // 키가 없으면(이전 저장) 켜짐을 유지한다.
            if (PlayerPrefs.HasKey(PrefShowDroneSpeechBubbles))
            {
                values.ShowDroneSpeechBubbles = PlayerPrefs.GetInt(PrefShowDroneSpeechBubbles, 1) != 0;
            }

            if (PlayerPrefs.HasKey(PrefShowTutorialHints))
            {
                values.ShowTutorialHints = PlayerPrefs.GetInt(PrefShowTutorialHints, 1) != 0;
            }

            values.DialogueTextSpeed = TutorialDialoguePreferences.FromSavedValue(
                PlayerPrefs.GetInt(PrefDialogueTextSpeed, (int)TutorialDialoguePreferences.DefaultTextSpeed));

            ResolutionPresets.ApplyStored(
                values,
                PlayerPrefs.HasKey(PrefResAuto),
                PlayerPrefs.GetInt(PrefResAuto, 1) != 0,
                PlayerPrefs.HasKey(PrefResWidth) && PlayerPrefs.HasKey(PrefResHeight),
                PlayerPrefs.GetInt(PrefResWidth, 1920),
                PlayerPrefs.GetInt(PrefResHeight, 1080));

            if (PlayerPrefs.HasKey(PrefLanguage))
            {
                values.LanguageCode = LocalizationService.NormalizeLanguageCode(
                    PlayerPrefs.GetString(PrefLanguage, GameLanguageCodes.Korean));
            }

            if (PlayerPrefs.HasKey(PrefFrameRate))
            {
                values.FrameRate = FrameRatePresets.FromSavedValue(
                    PlayerPrefs.GetInt(PrefFrameRate, 0));
            }

            values.Controls = LoadControlScheme();
            return values;
        }

        public static void Save(SettingsValues values)
        {
            if (values == null)
            {
                return;
            }

            PlayerPrefs.SetFloat(PrefMasterVolume, Mathf.Clamp01(values.MasterVolume));
            PlayerPrefs.SetFloat(PrefBgmVolume, Mathf.Clamp01(values.BgmVolume));
            PlayerPrefs.SetFloat(PrefSfxVolume, Mathf.Clamp01(values.SfxVolume));
            PlayerPrefs.SetInt(PrefReduceMotion, values.ReduceMotion ? 1 : 0);
            PlayerPrefs.SetInt(PrefShowDroneSpeechBubbles, values.ShowDroneSpeechBubbles ? 1 : 0);
            PlayerPrefs.SetInt(PrefShowTutorialHints, values.ShowTutorialHints ? 1 : 0);
            PlayerPrefs.SetInt(PrefDialogueTextSpeed, (int)values.DialogueTextSpeed);
            PlayerPrefs.SetInt(PrefResAuto, values.ResolutionAutomatic ? 1 : 0);
            PlayerPrefs.SetInt(PrefResWidth, values.ResolutionWidth);
            PlayerPrefs.SetInt(PrefResHeight, values.ResolutionHeight);
            PlayerPrefs.SetString(PrefLanguage, LocalizationService.NormalizeLanguageCode(values.LanguageCode));
            PlayerPrefs.SetInt(PrefFrameRate, FrameRatePresets.ToSavedValue(values.FrameRate));
            SaveControlScheme(values.Controls);
        }

        /// <summary>슬라이더 드래그 중 즉시 음량만 미리듣기.</summary>
        public static void PreviewMasterVolume(float volume01)
        {
            // 슬라이더 조작은 음소거를 해제한다. 저장 음량 자체는 기존 적용/취소 정책을 따른다.
            if (IsMasterMuted) SetMasterMuted(false, volume01);
            AudioListener.volume = Mathf.Clamp01(volume01);
        }

        /// <summary>음소거는 조작 방식처럼 즉시 저장하며 원래 음량과 분리한다.</summary>
        public static void SetMasterMuted(bool muted, float volume01)
        {
            PlayerPrefs.SetInt(PrefMasterMuted, muted ? 1 : 0);
            PlayerPrefs.Save();
            AudioListener.volume = muted ? 0f : Mathf.Clamp01(volume01);
            MasterMuteChanged?.Invoke();
            ChannelChanged?.Invoke(AudioChannel.Master);
        }

        public static bool IsMuted(AudioChannel channel)
        {
            switch (channel)
            {
                case AudioChannel.Bgm:
                    return PlayerPrefs.GetInt(PrefBgmMuted, 0) != 0;
                case AudioChannel.Sfx:
                    return PlayerPrefs.GetInt(PrefSfxMuted, 0) != 0;
                default:
                    return IsMasterMuted;
            }
        }

        /// <summary>채널을 즉시 저장하며 켜고 끈다. volume01은 슬라이더 값이라 음소거 중에도 그대로 남는다.</summary>
        public static void SetMuted(AudioChannel channel, bool muted, float volume01)
        {
            if (channel == AudioChannel.Master)
            {
                SetMasterMuted(muted, volume01);
                return;
            }

            PlayerPrefs.SetInt(channel == AudioChannel.Bgm ? PrefBgmMuted : PrefSfxMuted, muted ? 1 : 0);
            PlayerPrefs.Save();
            SetLiveVolume(channel, volume01);
            ChannelChanged?.Invoke(channel);
        }

        /// <summary>슬라이더 드래그 중 미리듣기. 음소거 중이면 해제한다.</summary>
        public static void PreviewVolume(AudioChannel channel, float volume01)
        {
            if (channel == AudioChannel.Master)
            {
                PreviewMasterVolume(volume01);
                return;
            }

            if (IsMuted(channel))
            {
                SetMuted(channel, false, volume01);
                return;
            }

            SetLiveVolume(channel, volume01);
            ChannelChanged?.Invoke(channel);
        }

        /// <summary>Bgm·Sfx는 음소거면 0, 아니면 현재 값. 마스터는 AudioListener가 이미 곱하므로 여기서 곱하지 않는다.</summary>
        public static float EffectiveVolume(AudioChannel channel)
        {
            switch (channel)
            {
                case AudioChannel.Bgm:
                    return IsMuted(channel) ? 0f : bgmVolume;
                case AudioChannel.Sfx:
                    return IsMuted(channel) ? 0f : sfxVolume;
                default:
                    return IsMasterMuted ? 0f : AudioListener.volume;
            }
        }

        private static void SetLiveVolume(AudioChannel channel, float volume01)
        {
            volume01 = Mathf.Clamp01(volume01);
            if (channel == AudioChannel.Bgm) bgmVolume = volume01;
            else if (channel == AudioChannel.Sfx) sfxVolume = volume01;
        }

        private static void ApplyChannelVolumes(SettingsValues values)
        {
            SetLiveVolume(AudioChannel.Bgm, values.BgmVolume);
            SetLiveVolume(AudioChannel.Sfx, values.SfxVolume);
            ChannelChanged?.Invoke(AudioChannel.Bgm);
            ChannelChanged?.Invoke(AudioChannel.Sfx);
        }

        /// <summary>적용 확정. 음량·접근성·언어·해상도·프레임을 반영한다.</summary>
        public static void Apply(SettingsValues values, bool applyResolution)
        {
            if (values == null)
            {
                return;
            }

            AudioListener.volume = IsMasterMuted ? 0f : Mathf.Clamp01(values.MasterVolume);
            ApplyChannelVolumes(values);
            AccessibilityPreferences.ReduceMotion = values.ReduceMotion;
            AccessibilityPreferences.ShowDroneSpeechBubbles = values.ShowDroneSpeechBubbles;
            AccessibilityPreferences.ShowTutorialHints = values.ShowTutorialHints;
            TutorialDialoguePreferences.TextSpeed = values.DialogueTextSpeed;
            SaveControlScheme(values.Controls);
            LocalizationService.SetLanguageCode(values.LanguageCode);

            ApplyFrameRate(values.FrameRate);

            // 에디터 Game 뷰 해상도는 바꾸지 않는다. 플레이어 빌드에서만 적용한다.
            if (applyResolution && !Application.isEditor)
            {
                int nativeWidth;
                int nativeHeight;
                ReadNativeResolution(out nativeWidth, out nativeHeight);
                int width;
                int height;
                ResolveAppliedResolution(values, nativeWidth, nativeHeight, out width, out height);
                if (width > 0 && height > 0)
                {
                    Screen.SetResolution(width, height, Screen.fullScreenMode);
                }
            }

            Save(values);
        }

        /// <summary>자동이면 모니터 크기, 아니면 저장한 고정 크기를 고른다.</summary>
        public static void ResolveAppliedResolution(
            SettingsValues values,
            int nativeWidth,
            int nativeHeight,
            out int width,
            out int height)
        {
            if (values != null && values.ResolutionAutomatic && nativeWidth > 0 && nativeHeight > 0)
            {
                width = nativeWidth;
                height = nativeHeight;
                return;
            }

            if (values != null
                && !values.ResolutionAutomatic
                && values.ResolutionWidth > 0
                && values.ResolutionHeight > 0)
            {
                width = values.ResolutionWidth;
                height = values.ResolutionHeight;
                return;
            }

            width = 1920;
            height = 1080;
        }

        private static void ReadNativeResolution(out int width, out int height)
        {
            width = 0;
            height = 0;
            var display = Display.main;
            if (display != null)
            {
                width = display.systemWidth;
                height = display.systemHeight;
            }

            if (width > 0 && height > 0)
            {
                return;
            }

            var current = Screen.currentResolution;
            width = current.width;
            height = current.height;
        }

        /// <summary>
        /// prompt-B 33-2: Auto=VSync(모니터 주사율), 고정 FPS, Unlimited=제한 없음.
        /// </summary>
        public static void ApplyFrameRate(FrameRateMode mode)
        {
            if (FrameRatePresets.UsesVSync(mode))
            {
                QualitySettings.vSyncCount = 1;
                Application.targetFrameRate = -1;
                return;
            }

            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = FrameRatePresets.ToTargetFrameRate(mode);
        }

        public static void RestoreAppliedVolume(SettingsValues applied)
        {
            if (applied == null)
            {
                return;
            }

            AudioListener.volume = IsMasterMuted ? 0f : Mathf.Clamp01(applied.MasterVolume);
            ApplyChannelVolumes(applied);
        }
    }
}
