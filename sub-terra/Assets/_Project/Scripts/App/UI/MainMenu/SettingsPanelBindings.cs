using System;
using SubTerra.App.Tutorial;
using SubTerra.Shared.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SubTerra.App.UI.MainMenu
{
    // 직렬화 참조는 기존 뷰에 두고 패널마다 독립된 초안과 입력 연결을 유지한다.
    internal sealed class SettingsPanelBindings
    {
        private readonly SettingsControlDraft settingsDraft = new SettingsControlDraft();
        private ControlSchemePanel controlSchemePanel;
        private readonly GameObject settingsRoot;
        private readonly Slider masterVolumeSlider;
        private readonly Toggle reduceMotionToggle;
        private readonly (Button apply, Button cancel, Button defaults) buttons;
        private readonly (Button prev, Button next, Button language) cycle;
        private readonly (TMP_Dropdown resolution, TMP_Dropdown language, TMP_Dropdown frameRate) dropdowns;
        private readonly (TMP_Text volume, TMP_Text resolution, TMP_Text reduceMotion, TMP_Text language,
            TMP_Text frameRate, TMP_Text bgmHint) labels;
        private readonly bool isTitle;
        private readonly Action<float> previewVolume;

        public SettingsPanelBindings(GameObject root, Slider volume, Toggle reduceMotion,
            (Button apply, Button cancel, Button defaults) buttons,
            (Button prev, Button next, Button language) cycle,
            (TMP_Dropdown resolution, TMP_Dropdown language, TMP_Dropdown frameRate) dropdowns,
            (TMP_Text volume, TMP_Text resolution, TMP_Text reduceMotion, TMP_Text language,
                TMP_Text frameRate, TMP_Text bgmHint) labels,
            Action<float> previewVolume, bool isTitle)
        {
            settingsRoot = root;
            masterVolumeSlider = volume;
            reduceMotionToggle = reduceMotion;
            this.buttons = buttons;
            this.cycle = cycle;
            this.dropdowns = dropdowns;
            this.labels = labels;
            this.previewVolume = previewVolume;
            this.isTitle = isTitle;
        }

        public void Bind(UnityEngine.Events.UnityAction apply, UnityEngine.Events.UnityAction cancel,
            UnityEngine.Events.UnityAction defaults)
        {
            buttons.apply?.onClick.AddListener(apply);
            buttons.cancel?.onClick.RemoveListener(cancel);
            buttons.cancel?.onClick.AddListener(cancel);
            buttons.defaults?.onClick.AddListener(defaults);
            cycle.prev?.onClick.AddListener(OnResolutionPrev);
            cycle.next?.onClick.AddListener(OnResolutionNext);
            cycle.language?.onClick.AddListener(OnLanguageCycle);
            if (dropdowns.resolution != null)
            {
                dropdowns.resolution.onValueChanged.AddListener(OnResolutionDropdownChanged);
                if (cycle.prev != null) cycle.prev.gameObject.SetActive(false);
                if (cycle.next != null) cycle.next.gameObject.SetActive(false);
            }
            if (dropdowns.language != null) dropdowns.language.onValueChanged.AddListener(OnLanguageDropdownChanged);
            if (dropdowns.frameRate != null) dropdowns.frameRate.onValueChanged.AddListener(OnFrameRateDropdownChanged);
            if (masterVolumeSlider != null) masterVolumeSlider.onValueChanged.AddListener(OnMasterVolumeChanged);
        }

        public void Unbind(UnityEngine.Events.UnityAction apply, UnityEngine.Events.UnityAction cancel,
            UnityEngine.Events.UnityAction defaults)
        {
            buttons.apply?.onClick.RemoveListener(apply);
            buttons.cancel?.onClick.RemoveListener(cancel);
            buttons.defaults?.onClick.RemoveListener(defaults);
            cycle.prev?.onClick.RemoveListener(OnResolutionPrev);
            cycle.next?.onClick.RemoveListener(OnResolutionNext);
            cycle.language?.onClick.RemoveListener(OnLanguageCycle);
            if (dropdowns.resolution != null) dropdowns.resolution.onValueChanged.RemoveListener(OnResolutionDropdownChanged);
            if (dropdowns.language != null) dropdowns.language.onValueChanged.RemoveListener(OnLanguageDropdownChanged);
            if (dropdowns.frameRate != null) dropdowns.frameRate.onValueChanged.RemoveListener(OnFrameRateDropdownChanged);
            if (masterVolumeSlider != null) masterVolumeSlider.onValueChanged.RemoveListener(OnMasterVolumeChanged);
        }

        public bool TryCloseControlSchemePanel() => controlSchemePanel != null && controlSchemePanel.Close();

        private void EnsureControlSchemePanel()
        {
            if (controlSchemePanel != null) return;
            controlSchemePanel = ControlSchemePanel.Attach(settingsRoot);
            if (isTitle && controlSchemePanel != null) controlSchemePanel.LockGuideGender(SubTerra.Shared.PlayerGender.Male);
        }

        public void PlaySettingsApplySound()
        {
            var skin = settingsRoot != null ? settingsRoot.GetComponent<SettingsMenuSkin>() : null;
            if (skin != null) skin.PlayApplySound();
        }

        public void SetSettingsVisible(bool visible, Action onClosed = null)
        {
            if (settingsRoot == null)
            {
                if (!visible) onClosed?.Invoke();
                return;
            }

            if (visible) EnsureControlSchemePanel();
            if (!visible)
            {
                var skin = settingsRoot.GetComponent<SettingsMenuSkin>();
                if (skin != null && skin.isActiveAndEnabled && Application.isPlaying)
                {
                    skin.PlayCloseAnimation(() =>
                    {
                        if (settingsRoot != null) settingsRoot.SetActive(false);
                        onClosed?.Invoke();
                    });
                    return;
                }
            }
            settingsRoot.SetActive(visible);
            if (visible)
            {
                BringSettingsToFront();
            }
            else
            {
                onClosed?.Invoke();
            }
        }

        public void RaiseSettingsAbovePopups()
        {
            if (settingsRoot == null) return;
            var canvas = settingsRoot.GetComponent<Canvas>();
            if (canvas != null) canvas.sortingOrder = PopupWindowSorting.SettingsSortOrder;
        }

        private void BringSettingsToFront()
        {
            settingsRoot.transform.SetAsLastSibling();

            var canvas = settingsRoot.GetComponent<Canvas>();
            if (canvas == null)
            {
                canvas = settingsRoot.AddComponent<Canvas>();
            }

            canvas.overrideSorting = true;
            canvas.sortingOrder = UiLayerPriority.SettingsModal;

            if (settingsRoot.GetComponent<GraphicRaycaster>() == null)
            {
                settingsRoot.AddComponent<GraphicRaycaster>();
            }
        }

        public void SetSettingsDraft(SettingsValues values)
        {
            if (values == null)
            {
                return;
            }

            settingsDraft.Load(values);
            EnsureControlSchemePanel();
            if (controlSchemePanel != null) controlSchemePanel.SetDraft(values.Controls);

            if (masterVolumeSlider != null)
            {
                masterVolumeSlider.SetValueWithoutNotify(values.MasterVolume);
            }

            var audioRows = AudioRows();
            if (audioRows != null)
            {
                audioRows.SetValues(values.BgmVolume, values.SfxVolume);
            }
            var skin = settingsRoot != null ? settingsRoot.GetComponent<SettingsMenuSkin>() : null;
            if (skin != null) skin.RefreshVolumeSoundSteps();

            if (reduceMotionToggle != null)
            {
                reduceMotionToggle.SetIsOnWithoutNotify(values.ReduceMotion);
            }

            var displayRows = DisplayRows();
            if (displayRows != null)
            {
                displayRows.Toggle.SetIsOnWithoutNotify(values.ShowDroneSpeechBubbles);
                displayRows.TutorialToggle.SetIsOnWithoutNotify(values.ShowTutorialHints);
                displayRows.TextSpeed.Value = values.DialogueTextSpeed;
            }

            SettingsControlPresentation.SyncDropdowns(settingsDraft, dropdowns.resolution, dropdowns.language, dropdowns.frameRate);
            RefreshSettingsLanguagePreview(values.MasterVolume);
        }

        public SettingsValues ReadSettingsDraft(SettingsValues fallback)
        {
            var audioRows = AudioRows();
            var displayRows = DisplayRows();
            var result = settingsDraft.Read(fallback,
                masterVolumeSlider != null ? masterVolumeSlider.value : (float?)null,
                audioRows?.Bgm.Slider.value,
                audioRows?.Sfx.Slider.value,
                reduceMotionToggle != null ? reduceMotionToggle.isOn : (bool?)null,
                displayRows?.Toggle.isOn,
                displayRows?.TutorialToggle.isOn,
                displayRows?.TextSpeed.Value,
                dropdowns.resolution != null ? dropdowns.resolution.value : (int?)null,
                dropdowns.language != null ? dropdowns.language.value : (int?)null,
                dropdowns.frameRate != null ? dropdowns.frameRate.value : (int?)null);
            result.Controls = ControlSchemePanel.PeekSelected(
                settingsRoot,
                controlSchemePanel != null ? controlSchemePanel.Selected : result.Controls);
            return result;
        }

        public void RefreshSettingsLanguagePreview()
        {
            if (settingsRoot == null || !settingsRoot.activeSelf) return;
            RefreshSettingsLanguagePreview(masterVolumeSlider != null ? masterVolumeSlider.value : 0.5f);
        }

        private void RefreshSettingsLanguagePreview(float volume)
        {
            SettingsControlPresentation.RefreshPreview(settingsDraft, settingsRoot, volume,
                buttons, dropdowns, labels, DisplayRows, controlSchemePanel, keepResolutionOptions: isTitle);
        }

        // 배경음·효과음 줄은 설정창 스킨이 런타임에 만든다. 아직 열린 적이 없어도 여기서 만들어 받는다.
        private SettingsAudioRows AudioRows()
        {
            var skin = settingsRoot != null ? settingsRoot.GetComponent<SettingsMenuSkin>() : null;
            return skin != null ? skin.EnsureAudioRows() : null;
        }

        // B-220 드론 말풍선 줄도 스킨이 런타임에 만든다(연출 감소 줄 복제).
        private SettingsDisplayRows DisplayRows()
        {
            var skin = settingsRoot != null ? settingsRoot.GetComponent<SettingsMenuSkin>() : null;
            var rows = skin != null ? skin.EnsureDisplayRows() : null;
            return rows != null && rows.IsAlive ? rows : null;
        }

        private void OnResolutionDropdownChanged(int index)
        {
            settingsDraft.SetResolutionIndex(index);
            if (!isTitle && labels.resolution != null && dropdowns.resolution == null && !settingsDraft.ResolutionAutomatic)
            {
                labels.resolution.text = LocalizationService.FormatResolution(
                    settingsDraft.ResolutionWidth,
                    settingsDraft.ResolutionHeight);
            }
        }

        private void OnLanguageDropdownChanged(int index)
        {
            settingsDraft.SetLanguageIndex(index);
            RefreshSettingsLanguagePreview(masterVolumeSlider != null ? masterVolumeSlider.value : 0.5f);
        }

        private void OnFrameRateDropdownChanged(int index)
        {
            settingsDraft.SetFrameRateIndex(index);
        }

        private void OnMasterVolumeChanged(float value)
        {
            if (LocalizationService.CurrentCode != settingsDraft.LanguageCode)
            {
                // FormatVolume은 섹션 제목도 다시 쓰므로 미리보기 언어 안에서 그린다.
                RefreshSettingsLanguagePreview(value);
            }
            else if (labels.volume != null)
            {
                labels.volume.text = SettingsMenuSkin.FormatVolume(settingsRoot, value);
            }

            previewVolume(value);
        }

        private void OnResolutionPrev()
        {
            CycleResolution(-1);
        }

        private void OnResolutionNext()
        {
            CycleResolution(1);
        }

        private void CycleResolution(int delta)
        {
            settingsDraft.CycleResolution(delta);

            SettingsControlPresentation.SyncResolutionDropdown(settingsDraft, dropdowns.resolution);
        }

        private void OnLanguageCycle()
        {
            settingsDraft.CycleLanguage();
            SettingsControlPresentation.SyncLanguageDropdown(settingsDraft, dropdowns.language);
            RefreshSettingsLanguagePreview(masterVolumeSlider != null ? masterVolumeSlider.value : 0.5f);
        }
    }
}
