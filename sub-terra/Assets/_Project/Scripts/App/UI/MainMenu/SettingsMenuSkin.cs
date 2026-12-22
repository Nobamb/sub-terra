using System;
using System.Collections;
using System.Collections.Generic;
using SubTerra.App.Audio;
using SubTerra.Shared.Audio;
using SubTerra.Shared.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SubTerra.App.UI.MainMenu
{
    /// <summary>
    /// 104-4번: 하단 기본값/취소/적용 좌우 키 포커스, 슬라이더 필 영역만 그라데이션 글로우,
    /// 토글/슬라이더 원형 파티클, 끊김 없는 닫기 상승.
    /// </summary>
    public sealed class SettingsMenuSkin : MonoBehaviour
    {
        private const SfxId VolumeDragSfx = SfxId.SettingsSliderDrag;
        public const string LanguageDropdownName = "LanguageDropdown";
        public const string ChangeControlsName = "ChangeControls";
        public const float DropdownListOffset = 2f;
        public const float DefaultDropdownItemHeight = 28f;
        /// <summary>B-219: 아래로 펼친 언어 목록과 '키 조작 변경' 버튼 사이에 남길 여백.</summary>
        public const float LanguageListClearance = 6f;
        private const float VolumeKeySfxGap = 0.70f;
        private SliderDragLoopAudio volumeLoop;
        private Slider soundingSlider;
        private readonly SfxThrottle volumeKeyThrottle = new SfxThrottle(VolumeKeySfxGap);
        private readonly Dictionary<Slider, int> volumeSteps = new Dictionary<Slider, int>();
        private readonly Dictionary<Slider, VolumeDragState> volumeDrags = new Dictionary<Slider, VolumeDragState>();

        private sealed class VolumeDragState
        {
            public bool Dragging;
            public bool Played;
            public bool Pending;
        }
        private bool suppressNextCloseSound;
        [SerializeField] private RectTransform card;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button cancelButton;
        [SerializeField] private Button[] footerButtons;
        [SerializeField] private Toggle reduceMotion;
        [SerializeField] private RectTransform switchHandle;
        [SerializeField] private Image switchTrack;
        [SerializeField] private Image switchOnImage;
        [SerializeField] private Image switchGlow;
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private Image volumeFillGlow;
        [SerializeField] private TMP_Text volumeCaption;
        [SerializeField] private TMP_Text[] sectionTitles;
        [SerializeField] private Sprite particleSprite;
        [SerializeField] private float switchOnX = 16f;
        [SerializeField] private float switchOffX = -16f;

        private int footerIndex = -1;
        private SettingsMuteButton muteButton;
        public int CurrentFooterButtonIndex => footerIndex;

        private float currentScale = 1f;
        private Coroutine openRoutine;
        private Coroutine closeRoutine;

        // B-220: 연출 감소 스위치와 복제한 드론 말풍선 스위치를 같은 방식으로 움직인다.
        private sealed class SwitchVisual
        {
            public Toggle Toggle;
            public RectTransform Handle;
            public Image Track;
            public Image On;
            public Image Glow;
            public bool LastState;
            public Coroutine Routine;
        }

        private readonly List<SwitchVisual> switches = new List<SwitchVisual>();
        private SettingsDisplayRows displayRows;
        private bool isClosing;
        private Action closeComplete;

        private struct UIParticle
        {
            public RectTransform Rect;
            public Image Img;
            public Vector2 Pos;
            public Vector2 Vel;
            public float Life;
            public float MaxLife;
            public float BaseAlpha;
            public bool Active;
        }

        private UIParticle[] particlePool;
        private RectTransform particleRoot;
        private Sprite fallbackParticleSprite;
        private float particleCooldown;
        private bool dropdownTriggersWired;
        private SettingsAudioRows audioRows;
        private readonly List<KeyValuePair<Slider, UnityEngine.Events.UnityAction<float>>> volumeHooks =
            new List<KeyValuePair<Slider, UnityEngine.Events.UnityAction<float>>>();
        private TMP_Dropdown[] dropdowns;

        private void OnEnable()
        {
            volumeLoop = GetComponent<SliderDragLoopAudio>();
            if (volumeLoop == null && Application.isPlaying) volumeLoop = gameObject.AddComponent<SliderDragLoopAudio>();
            suppressNextCloseSound = false;
            volumeKeyThrottle.Reset();
            isClosing = false;
            closeComplete = null;
            footerIndex = -1;
            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Cancel);
                closeButton.onClick.AddListener(Cancel);
            }
            // 배경음·효과음 줄은 복제본이라 다른 연결보다 먼저 만든다.
            EnsureAudioRows();
            EnsureDisplayRows();
            BuildSwitches();
            HookVolumeSliders();

            RefreshScale();
            if (volumeSlider != null) muteButton = SettingsMuteButton.Ensure(volumeSlider);
            EnsureRowMuteButtons();
            RefreshSwitch(instant: true);
            RefreshVolumeGlow();
            RefreshFooterHighlight();
            WireParticleTriggers();
            WireDropdownTriggers();
            EnsureLanguageListClearance();
            foreach (var s in switches)
            {
                s.Toggle.onValueChanged.RemoveListener(OnSwitchChanged);
                s.Toggle.onValueChanged.AddListener(OnSwitchChanged);
            }
            UiSfx.Attach(closeButton, SfxId.None, hover: true);
            UiSfx.Attach(cancelButton, SfxId.None, hover: true);
            if (footerButtons != null && footerButtons.Length > 0)
                UiSfx.Attach(footerButtons[0], SfxId.UiClick, hover: true);

            if (Application.isPlaying)
            {
                if (openRoutine != null) StopCoroutine(openRoutine);
                SfxPlayer.Play(SfxId.UiPopupOpen);
                openRoutine = StartCoroutine(AnimateOpen());
            }
            else if (card != null)
            {
                card.anchoredPosition = new Vector2(0, -50f * currentScale);
            }
        }

        private void OnDisable()
        {
            CancelVolumeSound();
            suppressNextCloseSound = false;
            foreach (var s in switches)
                if (s.Toggle != null) s.Toggle.onValueChanged.RemoveListener(OnSwitchChanged);
            HideDropdowns();
            if (closeButton != null) closeButton.onClick.RemoveListener(Cancel);
            UnhookVolumeSliders();
            if (openRoutine != null) { StopCoroutine(openRoutine); openRoutine = null; }
            if (closeRoutine != null) { StopCoroutine(closeRoutine); closeRoutine = null; }
            foreach (var s in switches)
                if (s.Routine != null) { StopCoroutine(s.Routine); s.Routine = null; }
            isClosing = false;
            closeComplete = null;
            footerIndex = -1;
            RefreshFooterHighlight();
        }

        private void Update()
        {
            HandleFooterKeyboard();
        }

        private void Cancel()
        {
            if (!Application.isPlaying)
            {
                if (cancelButton != null) cancelButton.onClick.Invoke();
                return;
            }

            PlayCloseAnimation(() =>
            {
                if (cancelButton != null) cancelButton.onClick.Invoke();
            });
        }

        public void PlayCloseAnimation(Action onComplete)
        {
            HideDropdowns();
            if (!gameObject.activeInHierarchy || !Application.isPlaying)
            {
                onComplete?.Invoke();
                return;
            }

            // 이미 닫히는 중이면 콜백만 이어 붙여 중간에서 애니메이션이 재시작되지 않게 한다.
            if (isClosing)
            {
                closeComplete += onComplete;
                return;
            }

            isClosing = true;
            CancelVolumeSound();
            var controls = GetComponent<ControlSchemePanel>();
            if (controls != null) controls.Close(playSound: false);
            if (!suppressNextCloseSound) SfxPlayer.Play(SfxId.UiPopupClose);
            suppressNextCloseSound = false;
            closeComplete = onComplete;
            if (openRoutine != null) { StopCoroutine(openRoutine); openRoutine = null; }
            if (closeRoutine != null) StopCoroutine(closeRoutine);
            closeRoutine = StartCoroutine(AnimateClose());
        }

        public void PlayApplySound()
        {
            if (!Application.isPlaying || !isActiveAndEnabled || isClosing) return;
            suppressNextCloseSound = true;
            SfxPlayer.Play(SfxId.UiConfirm);
        }

        private void OnSwitchChanged(bool value)
        {
            if (Application.isPlaying) SfxPlayer.Play(SfxId.UiClick);
        }

        private IEnumerator AnimateOpen()
        {
            if (card == null) yield break;
            float startY = 850f;
            float targetY = -50f * currentScale;
            float duration = 0.35f;
            float elapsed = 0f;
            card.anchoredPosition = new Vector2(0, startY);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float p = 1f - Mathf.Pow(1f - t, 2.5f);
                float bounce = Mathf.Sin(t * Mathf.PI * 2.5f) * (1f - t) * (18f * currentScale);
                float y = Mathf.Lerp(startY, targetY, p) - bounce;
                card.anchoredPosition = new Vector2(0, y);
                yield return null;
            }

            card.anchoredPosition = new Vector2(0, targetY);
            openRoutine = null;
        }

        private IEnumerator AnimateClose()
        {
            if (card == null)
            {
                while (ControlPanelIsClosing()) yield return null;
                FinishClose();
                yield break;
            }

            float startY = card.anchoredPosition.y;
            float startX = card.anchoredPosition.x;
            float endY = ResolveCloseEndY();
            float duration = 0.38f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                // 화면을 벗어나기 전에 감속해 멈추지 않도록 끝까지 상승 속도를 유지한다.
                float y = Mathf.Lerp(startY, endY, CloseProgress(t));
                card.anchoredPosition = new Vector2(startX, y);
                yield return null;
            }

            card.anchoredPosition = new Vector2(startX, endY);
            // 단말 Tick은 긴 프레임을 제한하므로 0.36초 퇴장이 실제로 끝났는지 기다린다.
            while (ControlPanelIsClosing()) yield return null;
            closeRoutine = null;
            FinishClose();
        }

        public static float CloseProgress(float normalizedTime)
        {
            float t = Mathf.Clamp01(normalizedTime);
            return 0.65f * t + 0.35f * t * t;
        }

        private bool ControlPanelIsClosing()
        {
            var controls = GetComponent<ControlSchemePanel>();
            return controls != null && controls.IsClosing;
        }

        private float ResolveCloseEndY()
        {
            var parent = card.parent as RectTransform;
            if (parent == null) return card.anchoredPosition.y + 850f;
            var corners = new Vector3[4];
            card.GetWorldCorners(corners);
            float bottom = float.PositiveInfinity;
            for (int i = 0; i < corners.Length; i++)
                bottom = Mathf.Min(bottom, parent.InverseTransformPoint(corners[i]).y);
            return card.anchoredPosition.y + Mathf.Max(0f, parent.rect.yMax - bottom)
                + 8f * currentScale;
        }

        private void FinishClose()
        {
            var cb = closeComplete;
            closeComplete = null;
            cb?.Invoke();
            var extra = closeComplete;
            closeComplete = null;
            extra?.Invoke();
            isClosing = false;
        }

        private void LateUpdate()
        {
            if (volumeLoop != null && (!volumeLoop.CanPlay || isClosing
                || (volumeLoop.IsPlaying && (soundingSlider == null || !soundingSlider.isActiveAndEnabled)))) CancelVolumeSound();
            foreach (var pair in volumeDrags)
            {
                if (pair.Key == null || !pair.Key.isActiveAndEnabled)
                {
                    pair.Value.Dragging = pair.Value.Played = pair.Value.Pending = false;
                    continue;
                }
                FlushVolumeSound(pair.Key, pair.Value);
            }
            RaiseDropdownLists();
            FitDropdownTemplates();
            if (particleCooldown > 0f)
                particleCooldown = Mathf.Max(0f, particleCooldown - Time.unscaledDeltaTime);
            foreach (var s in switches)
            {
                if (s.Toggle != null && s.Toggle.isOn != s.LastState)
                    RefreshSwitch(s, instant: !Application.isPlaying);
            }
            UpdateParticles();
        }

        private void OnRectTransformDimensionsChange() => RefreshScale();

        private void RefreshScale()
        {
            if (card == null) return;
            var bounds = ((RectTransform)transform).rect;
            currentScale = Mathf.Min(1f, bounds.width / 1120f,
                bounds.height / (1000f + SettingsAudioRows.CardHeightGrowth + SettingsDisplayRows.CardHeightGrowth));
            currentScale = Mathf.Max(0.01f, currentScale);
            card.localScale = Vector3.one * currentScale;

            if (!isClosing && (!Application.isPlaying || (openRoutine == null && closeRoutine == null)))
            {
                card.anchoredPosition = new Vector2(0, -50f * currentScale);
            }
        }

        private void BuildSwitches()
        {
            switches.Clear();
            AddSwitch(reduceMotion, switchHandle, switchTrack, switchOnImage, switchGlow);
            if (displayRows == null || !displayRows.IsAlive) return;
            AddClonedSwitch(displayRows.Toggle);
            AddClonedSwitch(displayRows.TutorialToggle);
        }

        // 복제한 줄은 연출 감소와 같은 자식 이름을 쓴다(PromptB104SettingsMenuBuilder).
        private void AddClonedSwitch(Toggle toggle)
        {
            var track = toggle.targetGraphic as Image;
            var glow = toggle.transform.Find("SwitchGlow");
            var on = track != null ? track.transform.Find("SwitchOn") : null;
            var handle = track != null ? track.transform.Find("SwitchHandle") as RectTransform : null;
            AddSwitch(toggle, handle, track,
                on != null ? on.GetComponent<Image>() : null,
                glow != null ? glow.GetComponent<Image>() : null);
        }

        private void AddSwitch(Toggle toggle, RectTransform handle, Image track, Image on, Image glow)
        {
            if (toggle == null) return;
            switches.Add(new SwitchVisual
            {
                Toggle = toggle,
                Handle = handle,
                Track = track,
                On = on,
                Glow = glow,
                LastState = toggle.isOn
            });
        }

        private void RefreshSwitch(bool instant = false)
        {
            foreach (var s in switches) RefreshSwitch(s, instant);
        }

        private void RefreshSwitch(SwitchVisual s, bool instant)
        {
            if (s.Toggle == null || s.Handle == null || s.Track == null) return;
            s.LastState = s.Toggle.isOn;
            float targetX = s.LastState ? switchOnX : switchOffX;

            if (instant || !Application.isPlaying)
            {
                if (s.Routine != null) { StopCoroutine(s.Routine); s.Routine = null; }
                s.Handle.anchoredPosition = new Vector2(targetX, 0);
                ApplySwitchVisuals(s, s.LastState ? 1f : 0f);
                return;
            }

            if (s.Routine != null) StopCoroutine(s.Routine);
            s.Routine = StartCoroutine(AnimateToggle(s, targetX));
        }

        private IEnumerator AnimateToggle(SwitchVisual sw, float targetX)
        {
            var handle = sw.Handle;
            var glow = sw.Glow;
            float startX = handle.anchoredPosition.x;
            float duration = 0.5f;
            float elapsed = 0f;
            float particleTimer = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float s = t * t * (3f - 2f * t);
                float currentX = Mathf.Lerp(startX, targetX, s);
                handle.anchoredPosition = new Vector2(currentX, 0);

                float stateRatio = Mathf.InverseLerp(switchOffX, switchOnX, currentX);
                ApplySwitchVisuals(sw, stateRatio);

                if (glow != null)
                {
                    float motionGlow = Mathf.Sin(t * Mathf.PI) * 0.55f;
                    float baseGlow = Mathf.Lerp(0.08f, 0.40f, stateRatio);
                    glow.color = new Color(0.29f, 0.88f, 0.95f, Mathf.Max(baseGlow, motionGlow));
                }

                particleTimer += Time.unscaledDeltaTime;
                if (particleTimer >= 0.04f)
                {
                    particleTimer = 0f;
                    BurstAt(handle, 3);
                }

                yield return null;
            }

            handle.anchoredPosition = new Vector2(targetX, 0);
            sw.Routine = null;
            ApplySwitchVisuals(sw, sw.LastState ? 1f : 0f);
        }

        private static void ApplySwitchVisuals(SwitchVisual s, float onRatio)
        {
            if (s.Track != null)
                s.Track.color = Color.white;
            if (s.On != null)
            {
                var c = Color.white;
                c.a = onRatio;
                s.On.color = c;
            }

            if (s.Glow != null && s.Routine == null)
            {
                s.Glow.color = new Color(0.29f, 0.88f, 0.95f, Mathf.Lerp(0.08f, 0.40f, onRatio));
            }

            var handleImage = s.Handle != null ? s.Handle.GetComponent<Image>() : null;
            if (handleImage != null)
                handleImage.color = Color.white;
        }

        /// <summary>배경음·효과음 줄을 한 번만 만든다. 이미 있으면 그대로 돌려준다.</summary>
        public SettingsAudioRows EnsureAudioRows()
        {
            if (audioRows != null && audioRows.IsAlive) return audioRows;
            audioRows = null;
            try
            {
                audioRows = SettingsAudioRows.Ensure(card, volumeSlider, volumeCaption);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[SettingsMenuSkin] 오디오 줄 생성 실패: " + exception.Message);
            }

            return audioRows;
        }

        /// <summary>B-220·B-228 디스플레이 칸의 드론 말풍선·튜토리얼 안내 줄을 한 번만 만든다. 오디오 줄을 먼저 만든다.</summary>
        public SettingsDisplayRows EnsureDisplayRows()
        {
            if (displayRows != null && displayRows.IsAlive) return displayRows;
            displayRows = null;
            EnsureAudioRows();
            try
            {
                displayRows = SettingsDisplayRows.Ensure(card);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[SettingsMenuSkin] 디스플레이 추가 줄 생성 실패: " + exception.Message);
            }

            return displayRows;
        }

        private void EnsureRowMuteButtons()
        {
            if (audioRows == null) return;
            foreach (var row in audioRows.Rows)
                if (row != null && row.Slider != null) SettingsMuteButton.Ensure(row.Slider, row.Channel);
        }

        private IEnumerable<Slider> VolumeSliders()
        {
            if (volumeSlider != null) yield return volumeSlider;
            if (audioRows == null) yield break;
            foreach (var row in audioRows.Rows)
                if (row != null && row.Slider != null) yield return row.Slider;
        }

        private void HookVolumeSliders()
        {
            UnhookVolumeSliders();
            foreach (var slider in VolumeSliders())
            {
                var target = slider;
                volumeSteps[target] = Mathf.FloorToInt(target.normalizedValue * 20f);
                volumeDrags[target] = new VolumeDragState();
                UnityEngine.Events.UnityAction<float> action = _ => OnVolumeChanged(target);
                target.onValueChanged.AddListener(action);
                volumeHooks.Add(new KeyValuePair<Slider, UnityEngine.Events.UnityAction<float>>(target, action));
            }
        }

        private void UnhookVolumeSliders()
        {
            for (int i = 0; i < volumeHooks.Count; i++)
            {
                var hook = volumeHooks[i];
                if (hook.Key != null) hook.Key.onValueChanged.RemoveListener(hook.Value);
            }
            volumeHooks.Clear();
            volumeSteps.Clear();
            volumeDrags.Clear();
        }

        private void OnVolumeChanged(Slider slider)
        {
            var step = Mathf.FloorToInt(slider.normalizedValue * 20f);
            var changed = volumeSteps.TryGetValue(slider, out var previous) && previous != step;
            volumeSteps[slider] = step;
            if (Application.isPlaying && changed && slider.isActiveAndEnabled
                && volumeDrags.TryGetValue(slider, out var drag))
            {
                drag.Pending = true;
                if (drag.Dragging) FlushVolumeSound(slider, drag);
                // 트랙 클릭은 Slider.OnPointerDown이 EventTrigger보다 먼저 값을 바꾼다.
                // 아직 누름을 받지 못했으면 PointerDown 또는 LateUpdate에서 재생한다.
            }
            if (audioRows != null) audioRows.RefreshLabels();
            RefreshVolumeGlow();
            EmitSliderParticles(slider, 4, respectCooldown: true);
        }

        public void RefreshVolumeSoundSteps()
        {
            foreach (var slider in VolumeSliders())
            {
                volumeSteps[slider] = Mathf.FloorToInt(slider.normalizedValue * 20f);
                if (volumeDrags.TryGetValue(slider, out var drag)) drag.Pending = false;
            }
        }

        private void BeginVolumeDrag(Slider slider, BaseEventData data)
        {
            if (data is not PointerEventData pointer || pointer.button != PointerEventData.InputButton.Left
                || !slider.IsActive() || !slider.IsInteractable()
                || !volumeDrags.TryGetValue(slider, out var drag)) return;
            drag.Dragging = true;
            drag.Played = false;
            FlushVolumeSound(slider, drag);
        }

        private void EndVolumeDrag(Slider slider)
        {
            if (!volumeDrags.TryGetValue(slider, out var drag)) return;
            if (!drag.Dragging) return;
            FlushVolumeSound(slider, drag);
            drag.Dragging = false;
            if (soundingSlider == slider && volumeLoop != null) volumeLoop.Release();
        }

        private void FlushVolumeSound(Slider slider, VolumeDragState drag)
        {
            if (!drag.Pending) return;
            drag.Pending = false;
            if (isClosing || (volumeLoop != null && !volumeLoop.CanPlay)) return;
            if (drag.Dragging)
            {
                if (drag.Played) return;
                drag.Played = true;
                volumeKeyThrottle.Reset();
                soundingSlider = slider;
                if (volumeLoop != null) volumeLoop.Begin();
                return;
            }
            if (volumeKeyThrottle.TryPass()) SfxPlayer.Play(VolumeDragSfx, 1f);
        }

        private void CancelVolumeSound()
        {
            if (volumeLoop != null) volumeLoop.Cancel();
            soundingSlider = null;
            foreach (var drag in volumeDrags.Values) drag.Dragging = drag.Played = drag.Pending = false;
        }

        private void OnApplicationFocus(bool focused) { if (!focused) CancelVolumeSound(); }
        private void OnApplicationPause(bool paused) { if (paused) CancelVolumeSound(); }

        private void RefreshVolumeGlow()
        {
            RefreshGlow(volumeSlider, volumeFillGlow);
            if (audioRows == null) return;
            foreach (var row in audioRows.Rows)
            {
                if (row == null || row.Slider == null) continue;
                var glow = row.Slider.fillRect != null ? row.Slider.fillRect.Find("FillGlow") : null;
                RefreshGlow(row.Slider, glow != null ? glow.GetComponent<Image>() : null);
            }
        }

        private static void RefreshGlow(Slider slider, Image glow)
        {
            if (glow == null) return;
            glow.color = Color.white;
            glow.raycastTarget = false;
            glow.transform.SetAsLastSibling();
            glow.enabled = slider == null || slider.normalizedValue > 0.001f;
        }

        /// <summary>
        /// 하단 기본값/취소/적용만 좌우로 순환한다.
        /// direction &lt; 0: 왼쪽, direction &gt; 0: 오른쪽.
        /// </summary>
        public void NavigateFooterButton(int direction)
        {
            int count = FooterCount();
            if (direction == 0 || count <= 0) return;
            if (footerIndex < 0)
                footerIndex = direction > 0 ? 0 : count - 1;
            else
                footerIndex = (footerIndex + (direction > 0 ? 1 : -1) + count) % count;
            RefreshFooterHighlight();
        }

        public void ActivateFocusedFooterButton()
        {
            var button = GetFooterButton(footerIndex);
            if (button == null || !button.interactable) return;
            button.onClick.Invoke();
        }

        private void HandleFooterKeyboard()
        {
            if (!Application.isPlaying || UiPauseGate.IsDebugTerminalOpen) return;
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            bool left = keyboard.leftArrowKey.wasPressedThisFrame;
            bool right = keyboard.rightArrowKey.wasPressedThisFrame;
            bool activate = footerIndex >= 0
                && (keyboard.spaceKey.wasPressedThisFrame
                    || keyboard.enterKey.wasPressedThisFrame
                    || keyboard.numpadEnterKey.wasPressedThisFrame);
            if (!left && !right && !activate) return;
            if (BlocksFooterNav()) return;

            if (left) NavigateFooterButton(-1);
            else if (right) NavigateFooterButton(1);
            else ActivateFocusedFooterButton();
        }

        private bool BlocksFooterNav()
        {
            var scheme = GetComponent<ControlSchemePanel>();
            if (scheme != null && scheme.IsOpen) return true;
            var dropdowns = GetComponentsInChildren<TMP_Dropdown>(false);
            for (int i = 0; i < dropdowns.Length; i++)
            {
                if (dropdowns[i] != null && dropdowns[i].IsExpanded) return true;
            }
            return false;
        }

        private void WireDropdownTriggers()
        {
            if (dropdownTriggersWired) return;
            dropdownTriggersWired = true;
            dropdowns = GetComponentsInChildren<TMP_Dropdown>(true);
            foreach (var dropdown in dropdowns)
            {
                if (dropdown == null) continue;
                // B-219: 언어도 해상도·프레임처럼 아래로 연다.
                SetDropdownDownward(dropdown);
                if (dropdown.GetComponent<SettingsDropdownToggleClose>() == null)
                    dropdown.gameObject.AddComponent<SettingsDropdownToggleClose>();

                var trigger = dropdown.GetComponent<EventTrigger>();
                if (trigger == null) trigger = dropdown.gameObject.AddComponent<EventTrigger>();
                var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
                var selected = dropdown;
                entry.callback.AddListener(data =>
                {
                    var pointer = data as PointerEventData;
                    if (Application.isPlaying && selected.IsInteractable() && !selected.IsExpanded
                        && pointer != null && pointer.button == PointerEventData.InputButton.Left)
                        SfxPlayer.Play(SfxId.UiClick);
                    HideDropdownsExcept(selected);
                });
                trigger.triggers.Add(entry);
                dropdown.onValueChanged.AddListener(_ =>
                {
                    if (Application.isPlaying) SfxPlayer.Play(SfxId.UiClick);
                });
            }
        }

        private static void SetDropdownDownward(TMP_Dropdown dropdown)
        {
            var template = dropdown.template;
            if (template == null) return;
            template.anchorMin = new Vector2(0f, 0f);
            template.anchorMax = new Vector2(1f, 0f);
            template.pivot = new Vector2(0.5f, 1f);
            template.anchoredPosition = new Vector2(0f, -DropdownListOffset);
        }

        private static bool FitsTemplateToOptions(TMP_Dropdown dropdown)
        {
            return dropdown.name == "ResolutionDropdown" || dropdown.name == "FrameRateDropdown"
                || dropdown.name == LanguageDropdownName;
        }

        /// <summary>펼친 목록 높이 = 옵션 수 × 아이템 높이. 템플릿 높이를 아직 맞추기 전에도 쓸 수 있다.</summary>
        public static float ListHeight(TMP_Dropdown dropdown)
        {
            if (dropdown == null) return 0f;
            float itemHeight = DefaultDropdownItemHeight;
            var template = dropdown.template;
            var toggle = template != null ? template.GetComponentInChildren<Toggle>(true) : null;
            if (toggle != null)
            {
                float measured = ((RectTransform)toggle.transform).sizeDelta.y;
                if (measured > 1f) itemHeight = measured;
            }

            int count = dropdown.options != null ? dropdown.options.Count : 0;
            return Mathf.Max(count, 1) * itemHeight;
        }

        private void FitDropdownTemplates()
        {
            if (dropdowns == null) return;
            for (int i = 0; i < dropdowns.Length; i++)
            {
                var dropdown = dropdowns[i];
                if (dropdown == null || dropdown.IsExpanded || !FitsTemplateToOptions(dropdown)) continue;
                var template = dropdown.template;
                if (template == null || dropdown.options == null || dropdown.options.Count <= 0)
                    continue;
                float height = ListHeight(dropdown);
                if (Mathf.Abs(template.sizeDelta.y - height) > 0.5f)
                    template.sizeDelta = new Vector2(template.sizeDelta.x, height);
            }
        }

        /// <summary>
        /// B-219: 언어 목록을 아래로 펼쳐도 '키 조작 변경' 버튼을 덮지 않도록 버튼만 필요한 만큼 내린다.
        /// 이미 간격이 충분하면 아무것도 바꾸지 않으므로 다시 열어도 더 내려가지 않는다.
        /// </summary>
        public void EnsureLanguageListClearance()
        {
            if (card == null) return;
            var language = card.Find(LanguageDropdownName) as RectTransform;
            var change = card.Find(ChangeControlsName) as RectTransform;
            if (language == null || change == null) return;
            var dropdown = language.GetComponent<TMP_Dropdown>();
            if (dropdown == null) return;

            float listBottom = CardRect(language).yMin - DropdownListOffset - ListHeight(dropdown);
            float limitTop = listBottom - LanguageListClearance;
            float changeTop = CardRect(change).yMax;
            if (changeTop <= limitTop + 0.01f) return;
            var position = change.anchoredPosition;
            position.y -= changeTop - limitTop;
            change.anchoredPosition = position;
        }

        /// <summary>카드 기준 사각형. 카드 자체의 배율과 무관하다.</summary>
        public Rect CardRect(RectTransform target)
        {
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector2 min = card.InverseTransformPoint(corners[0]);
            Vector2 max = card.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private void HideDropdownsExcept(TMP_Dropdown selected)
        {
            if (dropdowns == null) return;
            foreach (var dropdown in dropdowns)
                if (dropdown != null && dropdown != selected && dropdown.IsExpanded) dropdown.Hide();
        }

        private void HideDropdowns() => HideDropdownsExcept(null);

        private void RaiseDropdownLists()
        {
            if (dropdowns == null) return;
            var settingsCanvas = GetComponent<Canvas>();
            if (settingsCanvas == null) return;
            // TMP의 기본 차단막(29999)은 설정창 아래에 두고, 목록(기본 30000)만 설정창 위로 올린다.
            if (settingsCanvas.sortingOrder < PopupWindowSorting.SettingsSortOrder)
                settingsCanvas.sortingOrder = PopupWindowSorting.SettingsSortOrder;
            foreach (var dropdown in dropdowns)
            {
                if (dropdown == null || !dropdown.IsExpanded) continue;
                var list = dropdown.transform.Find("Dropdown List");
                if (list == null) continue;
                var canvas = list.GetComponent<Canvas>();
                int order = settingsCanvas.sortingOrder + 2;
                if (canvas != null && canvas.sortingOrder != order) canvas.sortingOrder = order;
            }
        }

        private int FooterCount()
        {
            return footerButtons == null ? 0 : footerButtons.Length;
        }

        private Button GetFooterButton(int index)
        {
            if (footerButtons == null || index < 0 || index >= footerButtons.Length)
                return null;
            return footerButtons[index];
        }

        private void RefreshFooterHighlight()
        {
            if (footerButtons == null) return;
            for (int i = 0; i < footerButtons.Length; i++)
            {
                if (footerButtons[i] == null) continue;
                var skin = footerButtons[i].GetComponent<MenuSpriteButtonSkin>();
                if (skin != null) skin.SetKeyboardActive(i == footerIndex);
            }
        }

        private void WireParticleTriggers()
        {
            // AddTrigger가 같은 종류를 중복으로 달지 않으므로 다시 열어도 안전하다.
            foreach (var slider in VolumeSliders())
            {
                var target = slider;
                var trigger = target.GetComponent<EventTrigger>();
                if (trigger == null) trigger = target.gameObject.AddComponent<EventTrigger>();
                AddTrigger(trigger, EventTriggerType.PointerDown, data =>
                {
                    BeginVolumeDrag(target, data);
                    OnSliderParticleEvent(data, target);
                });
                AddTrigger(trigger, EventTriggerType.Drag, data => OnSliderParticleEvent(data, target));
                AddTrigger(trigger, EventTriggerType.PointerUp, _ => EndVolumeDrag(target));
                AddTrigger(trigger, EventTriggerType.EndDrag, _ => EndVolumeDrag(target));
            }
            foreach (var s in switches)
            {
                var target = s;
                WireBurst(target.Toggle.gameObject, _ => OnToggleParticleEvent(target));
            }
        }

        private void WireBurst(GameObject target, UnityEngine.Events.UnityAction<BaseEventData> handler)
        {
            if (target == null) return;
            var trigger = target.GetComponent<EventTrigger>();
            if (trigger == null) trigger = target.AddComponent<EventTrigger>();
            AddTrigger(trigger, EventTriggerType.PointerDown, handler);
            AddTrigger(trigger, EventTriggerType.Drag, handler);
        }

        private static void AddTrigger(EventTrigger trigger, EventTriggerType type,
            UnityEngine.Events.UnityAction<BaseEventData> handler)
        {
            for (int i = 0; i < trigger.triggers.Count; i++)
            {
                if (trigger.triggers[i] != null && trigger.triggers[i].eventID == type)
                    return;
            }

            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(handler);
            trigger.triggers.Add(entry);
        }

        private void OnSliderParticleEvent(BaseEventData data, Slider slider)
        {
            var pointer = data as PointerEventData;
            bool down = pointer != null && !pointer.dragging;
            EmitSliderParticles(slider, down ? 12 : 5, respectCooldown: !down);
        }

        private void OnToggleParticleEvent(SwitchVisual s)
        {
            if (!Application.isPlaying) return;
            var origin = s.Handle != null
                ? s.Handle
                : s.Toggle != null ? s.Toggle.transform as RectTransform : null;
            BurstAt(origin, 12);
            particleCooldown = 0.04f;
        }

        private void EmitSliderParticles(Slider slider, int count, bool respectCooldown)
        {
            if (!Application.isPlaying) return;
            if (respectCooldown && particleCooldown > 0f) return;
            particleCooldown = 0.04f;
            BurstAt(slider != null ? slider.handleRect : null, count);
        }

        private void BurstAt(RectTransform origin, int count)
        {
            if (origin == null) return;
            Vector3 world = origin.TransformPoint(Vector3.zero);
            for (int i = 0; i < count; i++)
            {
                var spread = origin.TransformVector(new Vector3(
                    UnityEngine.Random.Range(-16f, 16f),
                    UnityEngine.Random.Range(-4f, 4f),
                    0f));
                SpawnParticle(
                    world + spread,
                    new Vector2(UnityEngine.Random.Range(-14f, 14f), UnityEngine.Random.Range(22f, 48f)));
            }
        }

        private Sprite ParticleSpriteOrFallback()
        {
            if (particleSprite != null) return particleSprite;
            if (fallbackParticleSprite != null) return fallbackParticleSprite;
            var tex = Texture2D.whiteTexture;
            fallbackParticleSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            return fallbackParticleSprite;
        }

        private void EnsureParticlePool()
        {
            if (particlePool != null && particlePool.Length > 0) return;
            var parent = card != null ? card : (RectTransform)transform;
            var container = new GameObject("SettingsParticles", typeof(RectTransform));
            container.transform.SetParent(parent, false);
            particleRoot = container.GetComponent<RectTransform>();
            particleRoot.anchorMin = Vector2.zero;
            particleRoot.anchorMax = Vector2.one;
            particleRoot.offsetMin = Vector2.zero;
            particleRoot.offsetMax = Vector2.zero;
            particleRoot.SetAsLastSibling();

            int count = 72;
            particlePool = new UIParticle[count];
            var sprite = ParticleSpriteOrFallback();
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("P_" + i, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(particleRoot, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                var img = go.GetComponent<Image>();
                img.raycastTarget = false;
                img.preserveAspect = true;
                img.sprite = sprite;
                go.SetActive(false);
                particlePool[i] = new UIParticle
                {
                    Rect = rt,
                    Img = img,
                    Active = false
                };
            }
        }

        private void SpawnParticle(Vector3 worldPos, Vector2 vel)
        {
            EnsureParticlePool();
            if (particleRoot == null || particlePool == null) return;
            particleRoot.SetAsLastSibling();
            var sprite = ParticleSpriteOrFallback();
            Vector2 localPos = particleRoot.InverseTransformPoint(worldPos);
            for (int i = 0; i < particlePool.Length; i++)
            {
                if (!particlePool[i].Active)
                {
                    particlePool[i].Active = true;
                    particlePool[i].Img.gameObject.SetActive(true);
                    particlePool[i].Img.sprite = sprite;
                    particlePool[i].Img.preserveAspect = true;

                    float size = UnityEngine.Random.Range(2.2f, 4.4f);
                    particlePool[i].Rect.sizeDelta = new Vector2(size, size);
                    particlePool[i].Pos = localPos;
                    particlePool[i].Rect.anchoredPosition = localPos;
                    particlePool[i].Vel = vel;
                    particlePool[i].Life = 0f;
                    particlePool[i].MaxLife = UnityEngine.Random.Range(0.45f, 0.85f);
                    particlePool[i].BaseAlpha = UnityEngine.Random.Range(0.25f, 1.0f);

                    Color c = Color.Lerp(new Color(0.29f, 0.88f, 0.95f), Color.white, UnityEngine.Random.value * 0.35f);
                    particlePool[i].Img.color = new Color(c.r, c.g, c.b, particlePool[i].BaseAlpha);
                    return;
                }
            }
        }

        private void UpdateParticles()
        {
            if (particlePool == null) return;
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;

            for (int i = 0; i < particlePool.Length; i++)
            {
                if (!particlePool[i].Active) continue;
                particlePool[i].Life += dt;
                if (particlePool[i].Life >= particlePool[i].MaxLife)
                {
                    particlePool[i].Active = false;
                    particlePool[i].Img.gameObject.SetActive(false);
                    continue;
                }
                particlePool[i].Pos += particlePool[i].Vel * dt;
                particlePool[i].Vel.y += 12f * dt;
                particlePool[i].Rect.anchoredPosition = particlePool[i].Pos;

                float alpha = Mathf.Lerp(particlePool[i].BaseAlpha, 0f, particlePool[i].Life / particlePool[i].MaxLife);
                var c = particlePool[i].Img.color;
                particlePool[i].Img.color = new Color(c.r, c.g, c.b, alpha);
            }
        }

        private static readonly string[] SectionTitleKeys =
        {
            "settings.section.audio", "settings.section.display", "settings.section.system", "settings.section.controls"
        };

        public static string FormatVolume(GameObject root, float volume)
        {
            var skin = root != null ? root.GetComponent<SettingsMenuSkin>() : null;
            if (skin == null) return LocalizationService.FormatMasterVolume(volume);
            if (skin.muteButton != null) skin.muteButton.SetVerticesDirty();
            if (skin.volumeCaption != null)
                skin.volumeCaption.text = LocalizationService.Get("settings.master_volume", "마스터 음량");
            if (skin.audioRows != null) skin.audioRows.RefreshCaptions();
            if (skin.displayRows != null) skin.displayRows.RefreshLabel();
            for (int i = 0; i < skin.sectionTitles.Length && i < SectionTitleKeys.Length; i++)
                if (skin.sectionTitles[i] != null) skin.sectionTitles[i].text = LocalizationService.Get(SectionTitleKeys[i]);
            return Mathf.RoundToInt(Mathf.Clamp01(volume) * 100f) + "%";
        }
    }
}
