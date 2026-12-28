using System;
using SubTerra.App.Audio;
using SubTerra.App.Drone;
using SubTerra.App.Drone.Dialogue;
using SubTerra.App.Tutorial;
using SubTerra.Shared;
using SubTerra.Shared.Audio;
using SubTerra.Shared.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SubTerra.App.UI.Drone
{
    /// <summary>드론을 따라가되 어둠보다 앞선 별도 Overlay Canvas에 대사를 표시한다.</summary>
    public sealed class DroneDialogueSocket : MonoBehaviour,
        IDroneDialogueView,
        IDroneOperationalStateView
    {
        public const int OverlaySortingOrder = UiLayerPriority.DroneBubble;

        // B-181 ★ 말풍선 비프. PM이 숫자만 바꿔 끼운다.
        public const SfxId DroneBubbleSfx = SfxId.WorldFacilityTagBeep;
        public const SfxId DroneUrgentBubbleSfx = SfxId.DroneBubbleUrgent;
        public const SfxId DroneSeriousUrgentBubbleSfx = SfxId.DroneBubbleUrgentSerious;
        public const float DroneUrgentBubblePitch = 1f;
        public const float DronePriorityBubbleGap = 0.3f;
        /// <summary>시설 이름표 비프보다 높게.</summary>
        public const float DroneBubblePitch = 1.35f;
        /// <summary>드론 스캔 핑이 이 시간(실제 초) 안에 났으면 이번 비프는 뺀다.</summary>
        public const float DroneBubblePingGap = 0.3f;
        /// <summary>마지막 비프에서 이 시간(실제 초) 안이면 이번 비프는 뺀다.</summary>
        public const float DroneBubbleMinGap = 1.5f;
        /// <summary>씬 시작·바인딩(불러오기·이어하기) 직후 이 시간(실제 초) 동안은 비프를 내지 않는다.</summary>
        public const float DroneBubbleStartupQuiet = 1.0f;

        [SerializeField] private Transform anchor;
        [SerializeField] private RectTransform visualRoot;
        [SerializeField] private Canvas worldCanvas;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMP_Text dialogueText;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private Vector3 worldOffset = new Vector3(0f, 0.35f, 0f);
        [SerializeField] private Vector2 viewportPadding = new Vector2(0.08f, 0.12f);
        [SerializeField, Min(0.1f)] private float regularVisibleSeconds = 4f;
        [SerializeField, Min(0.1f)] private float urgentVisibleSeconds = 6f;

        private bool boundVisible;
        private DroneDialogueResult currentDialogue;
        private float visibleUntil;
        private RectTransform overlayRoot;
        private Canvas overlayCanvas;
        private Vector3 initialWorldScale;
        private bool bubbleThemeApplied;
        private RectTransform terminalPanel;
        private Image terminalSignalLine;
        private TextMeshProUGUI terminalTitle;
        private TextMeshProUGUI terminalStatus;
        private TextMeshProUGUI terminalFooter;
        private DroneOperationalState operationalState = DroneOperationalState.Idle;

        // B-189 말풍선 연출. visualRoot가 아니라 안쪽 패널에만 크기·오프셋을 건다.
        private const int AllCharacters = 99999;
        private const float TextInsetX = 16f;
        private const float TextInsetBottom = 23f;
        private const float TextInsetTop = 36f;
        private bool panelMotionReady;
        private Vector2 panelBaseSize;
        private float panelHeight;
        private float targetPanelHeight;
        private float resizeFrom;
        private float resizeElapsed = float.PositiveInfinity;
        private bool appearing;
        private float appearElapsed;
        private bool typing;
        private float typingElapsed;
        private int[] typingLines;
        // B-189 TV 켜짐: 패널 위 섬광·주사선.
        private Image tvFlash;
        private Image tvScanline;
        private bool tvEffectActive;
        private float tvEffectElapsed;
        private Color currentAccent = AccentCyan;

        // B-181: 비프 생략 판정. 첫 대사(초기화)는 무음, 이후는 간격·정지·핑 겹침을 본다.
        private bool firstDialoguePending = true;
        private bool hasBeeped;
        private float lastBeepAt;
        private float quietUntil = float.NegativeInfinity;
        private Func<float> sfxClock = DefaultSfxClock;
        private Func<SfxId, float> secondsSinceSfx = DefaultSecondsSinceSfx;
        private Func<bool> isSfxPaused = DefaultSfxPaused;

        // B-213 산소 부족 경고: 빨간 테마와 가장자리 글리치. 유지 중에는 분석 대사가 덮어쓰지 않는다.
        private bool oxygenWarningActive;
        private float oxygenWarningUntil;
        private float oxygenWarningElapsed;
        private DroneOxygenWarningFx oxygenWarningFx;
        private Outline terminalOutline;

        private static readonly Color TerminalBackground = new Color(0.012f, 0.035f, 0.055f, 0.975f);
        private static readonly Color TerminalHeader = new Color(0.018f, 0.12f, 0.16f, 0.99f);
        private static readonly Color AccentCyan = new Color(0.18f, 0.84f, 0.92f, 1f);
        private static readonly Color AlertAmber = new Color(1f, 0.66f, 0.16f, 1f);

        public bool IsShowing => canvasGroup != null && canvasGroup.alpha > 0f;
        public bool IsOxygenWarningActive => oxygenWarningActive;

        private void OnEnable()
        {
            LocalizationService.LanguageChanged += RefreshLanguage;
            RefreshLanguage();
        }

        private void OnDisable()
        {
            LocalizationService.LanguageChanged -= RefreshLanguage;
        }

        private void RefreshLanguage()
        {
            if (this == null || dialogueText == null || currentDialogue == null) return;

            ApplyTerminalState(operationalState);
            if (terminalFooter != null)
                terminalFooter.text = LocalizationService.Get("drone.terminal.footer");

            // Change the copy without replaying the alert or extending its lifetime.
            var nextText = "> " + currentDialogue.Text;
            if (dialogueText.text == nextText) return;
            dialogueText.text = nextText;
            targetPanelHeight = MeasurePanelHeight(nextText);
            if (IsShowing) FinishPresentationImmediately();
        }

        private void Awake()
        {
            BeginStartupQuiet();
            EnsureOverlayCanvas();
            ApplyNonBlockingPresentation();
            SetCanvasVisible(false);
        }

        private void LateUpdate()
        {
            // B-220 설정을 끄고 적용하면 이미 떠 있는 말풍선도 바로 숨긴다.
            if (!AccessibilityPreferences.ShowDroneSpeechBubbles)
            {
                HideForSpeechBubblePreference();
                return;
            }

            TickOxygenWarning(Time.unscaledDeltaTime);
            if (IsShowing && Time.unscaledTime >= visibleUntil)
            {
                SetCanvasVisible(false);
                return;
            }

            if (IsShowing)
            {
                AdvancePresentation(Time.unscaledDeltaTime);
            }

            if (boundVisible && currentDialogue != null)
            {
                RefreshPosition();
            }
        }

        public void SetDialogue(DroneDialogueResult dialogue)
        {
            if (!AccessibilityPreferences.ShowDroneSpeechBubbles)
            {
                HideForSpeechBubblePreference();
                return;
            }

            if (oxygenWarningActive && Time.unscaledTime >= oxygenWarningUntil)
            {
                EndOxygenWarning();
            }

            // 경고가 떠 있는 동안 분석 루프 대사는 버린다(경고 문구를 지우지 않게).
            if (oxygenWarningActive)
            {
                return;
            }

            ShowDialogue(dialogue, false);
        }

        /// <summary>
        /// B-213 산소 부족 경고 말풍선. 빨간 테마·가장자리 글리치로 urgentVisibleSeconds 동안 띄운다.
        /// 효과음은 심각한 긴급 말풍선 소리를 한 번 낸다(간격 생략 규칙보다 우선, 정지 중에는 생략).
        /// </summary>
        public void ShowOxygenWarning(DroneDialogueResult dialogue)
        {
            if (dialogue == null || dialogueText == null || string.IsNullOrWhiteSpace(dialogue.Text))
            {
                return;
            }

            // B-220 말풍선을 끄면 빨간 말풍선과 그 소리를 내지 않는다. Tab 창 경고는 컨트롤러가 따로 연다.
            if (!AccessibilityPreferences.ShowDroneSpeechBubbles)
            {
                HideForSpeechBubblePreference();
                return;
            }

            oxygenWarningActive = true;
            oxygenWarningUntil = Time.unscaledTime + urgentVisibleSeconds;
            oxygenWarningElapsed = 0f;
            ShowDialogue(dialogue, true);
            ApplyOxygenWarningTheme(true);
            if (oxygenWarningFx != null && IsShowing)
            {
                oxygenWarningFx.Apply(0f);
            }
        }

        /// <summary>B-220 말풍선 숨김 설정: 화면의 말풍선·산소 경고 연출만 끈다(소리 없음).</summary>
        private void HideForSpeechBubblePreference()
        {
            if (oxygenWarningActive)
            {
                EndOxygenWarning();
            }

            if (IsShowing)
            {
                SetCanvasVisible(false);
            }
        }

        private void ShowDialogue(DroneDialogueResult dialogue, bool forceSfx)
        {
            if (dialogue == null || dialogue.IsSuppressed || dialogueText == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(dialogue.Text))
            {
                return;
            }

            var nextText = "> " + dialogue.Text;
            var sameText = IsShowing && currentDialogue != null && string.Equals(dialogueText.text, nextText, StringComparison.Ordinal);
            var wasBoundVisible = boundVisible;
            var wasShowing = IsShowing;
            dialogueText.text = nextText;
            currentDialogue = dialogue;
            // 바인딩 전이라도 대사가 오면 표시 가능하게 둔다(Bind SetVisible 레이스 방지).
            if (!boundVisible)
            {
                boundVisible = true;
            }

            visibleUntil = Time.unscaledTime
                + (dialogue.IsUrgent ? urgentVisibleSeconds : regularVisibleSeconds);
            ApplyNonBlockingPresentation();
            if (dialogue.IsUrgent)
            {
                operationalState = DroneOperationalState.Priority;
            }

            ApplyTerminalTheme();
            ApplyTerminalState(operationalState);
            TryPlayBubbleSfx(dialogue, sameText, wasBoundVisible, forceSfx);
            if (!sameText)
            {
                targetPanelHeight = MeasurePanelHeight(nextText);
            }

            if (wasShowing && !sameText)
            {
                // 떠 있는 동안 바뀐 대사: 펼침 없이 지우고 다시 찍는다.
                BeginRetype();
            }

            // 숨어 있다가 새로 뜨면 SetCanvasVisible이 등장 연출을 시작한다.
            SetCanvasVisible(true);
            RefreshPosition();
        }

        /// <summary>
        /// B-189 등장 펼침·타이핑·높이 보간을 deltaTime(실제 초)만큼 진행한다. LateUpdate와 테스트가 함께 쓴다.
        /// </summary>
        public void AdvancePresentation(float deltaTime)
        {
            if (!IsShowing)
            {
                return;
            }

            if (AccessibilityPreferences.ReduceMotion)
            {
                if (appearing || typing || IsResizing)
                {
                    FinishPresentationImmediately();
                }

                return;
            }

            var step = Mathf.Clamp(deltaTime, 0f, DroneBubbleMotion.MaxStep);
            if (tvEffectActive)
            {
                // 섬광·깜빡임·주사선은 펼침이 끝난 뒤 타이핑 중에도 잠깐 이어진다.
                tvEffectElapsed += step;
                ApplyTvEffect(tvEffectElapsed);
                if (tvEffectElapsed >= DroneBubbleMotion.TvEffectEnd)
                {
                    tvEffectActive = false;
                    HideTvEffect();
                }
            }

            if (appearing)
            {
                appearElapsed += step;
                if (!DroneBubbleMotion.IsAppearDone(appearElapsed))
                {
                    ApplyAppearFrame(appearElapsed);
                    return;
                }

                // 폭이 다 펼쳐진 뒤에만 글자를 보인다.
                appearing = false;
                ApplyPanelGeometry(1f, 1f, 0f, panelHeight);
                SetChromeTextVisible(true);
                BeginTyping();
                return;
            }

            if (IsResizing)
            {
                resizeElapsed += step;
                panelHeight = DroneBubbleMotion.ResizeHeight(resizeFrom, targetPanelHeight, resizeElapsed);
                ApplyPanelGeometry(1f, 1f, 0f, panelHeight);
            }

            if (typing)
            {
                typingElapsed += step;
                var visible = DroneBubbleMotion.VisibleCharacters(typingElapsed, typingLines);
                if (visible >= DroneBubbleMotion.TotalCharacters(typingLines))
                {
                    typing = false;
                    SetDialogueVisibleCharacters(AllCharacters);
                }
                else
                {
                    SetDialogueVisibleCharacters(visible);
                }
            }
        }

        private bool IsResizing => resizeElapsed < DroneBubbleMotion.ResizeDuration;

        private void BeginAppear()
        {
            appearing = true;
            appearElapsed = 0f;
            typing = false;
            typingLines = null;
            resizeElapsed = float.PositiveInfinity;
            panelHeight = targetPanelHeight;
            if (AccessibilityPreferences.ReduceMotion)
            {
                FinishPresentationImmediately();
                return;
            }

            SetDialogueVisibleCharacters(0);
            if (panelMotionReady)
            {
                SetChromeTextVisible(false);
            }

            ApplyAppearFrame(0f);
            if (panelMotionReady)
            {
                tvEffectActive = true;
                tvEffectElapsed = 0f;
                ApplyTvEffect(0f);
            }

            ExtendVisibleAtLeast(DroneBubbleMotion.AppearDuration);
        }

        /// <summary>TV 켜짐 한 시점의 패널 모양: 가로선 → 위아래로 열림, 살짝 아래에서 올라옴.</summary>
        private void ApplyAppearFrame(float elapsed)
        {
            ApplyPanelGeometry(
                DroneBubbleMotion.WidthScale(elapsed),
                DroneBubbleMotion.HeightScale(elapsed, panelHeight),
                DroneBubbleMotion.RiseOffset(elapsed),
                panelHeight);
        }

        private void ApplyTvEffect(float elapsed)
        {
            if (tvFlash != null)
            {
                var alpha = DroneBubbleMotion.FlashAlpha(elapsed);
                tvFlash.color = new Color(currentAccent.r, currentAccent.g, currentAccent.b, alpha);
                tvFlash.enabled = alpha > 0.001f;
            }

            if (tvScanline != null)
            {
                var alpha = DroneBubbleMotion.ScanlineAlpha(elapsed);
                tvScanline.color = new Color(currentAccent.r, currentAccent.g, currentAccent.b, alpha);
                tvScanline.enabled = alpha > 0.001f;
                var travel = Mathf.Max(0f, panelHeight - DroneBubbleMotion.ScanThickness);
                tvScanline.rectTransform.anchoredPosition =
                    new Vector2(0f, -travel * DroneBubbleMotion.ScanPosition(elapsed));
            }
        }

        private void HideTvEffect()
        {
            if (tvFlash != null)
            {
                tvFlash.enabled = false;
            }

            if (tvScanline != null)
            {
                tvScanline.enabled = false;
            }
        }

        private void BeginRetype()
        {
            if (AccessibilityPreferences.ReduceMotion)
            {
                FinishPresentationImmediately();
                return;
            }

            if (appearing)
            {
                // 펼치는 중이면 펼침은 그대로 잇고, 끝난 뒤 새 대사를 찍는다.
                panelHeight = targetPanelHeight;
                SetDialogueVisibleCharacters(0);
                ApplyAppearFrame(appearElapsed);
                return;
            }

            if (!Mathf.Approximately(panelHeight, targetPanelHeight))
            {
                resizeFrom = panelHeight;
                resizeElapsed = 0f;
            }

            BeginTyping();
        }

        private void BeginTyping()
        {
            typing = true;
            typingElapsed = 0f;
            SetDialogueVisibleCharacters(0);
            typingLines = MeasureTypingLines();
            if (DroneBubbleMotion.TotalCharacters(typingLines) <= 0)
            {
                typing = false;
                SetDialogueVisibleCharacters(AllCharacters);
                return;
            }

            // 타이핑이 끝나기 전에는 꺼지지 않게 한다.
            ExtendVisibleAtLeast(DroneBubbleMotion.TypingDuration(typingLines.Length));
        }

        private void FinishPresentationImmediately()
        {
            appearing = false;
            typing = false;
            typingLines = null;
            resizeElapsed = float.PositiveInfinity;
            panelHeight = targetPanelHeight;
            ApplyPanelGeometry(1f, 1f, 0f, panelHeight);
            SetChromeTextVisible(true);
            SetDialogueVisibleCharacters(AllCharacters);
            tvEffectActive = false;
            HideTvEffect();
        }

        private void StopPresentation()
        {
            appearing = false;
            typing = false;
            typingLines = null;
            resizeElapsed = float.PositiveInfinity;
            tvEffectActive = false;
            HideTvEffect();
        }

        private void ExtendVisibleAtLeast(float seconds)
        {
            visibleUntil = Mathf.Max(visibleUntil, Time.unscaledTime + seconds);
        }

        private int[] MeasureTypingLines()
        {
            if (dialogueText == null)
            {
                return null;
            }

            var length = dialogueText.text != null ? dialogueText.text.Length : 0;
            dialogueText.ForceMeshUpdate();
            var info = dialogueText.textInfo;
            if (info == null || info.lineCount <= 0 || info.lineInfo == null)
            {
                return new[] { length };
            }

            var count = Mathf.Min(info.lineCount, info.lineInfo.Length);
            var lines = new int[count];
            for (var i = 0; i < count; i++)
            {
                lines[i] = info.lineInfo[i].characterCount;
            }

            return lines;
        }

        private float MeasurePanelHeight(string text)
        {
            if (!panelMotionReady || dialogueText == null)
            {
                return panelHeight;
            }

            var textWidth = Mathf.Max(1f, panelBaseSize.x - TextInsetX * 2f);
            var preferred = dialogueText.GetPreferredValues(text, textWidth, 10000f).y;
            return Mathf.Max(panelBaseSize.y, preferred + TextInsetBottom + TextInsetTop);
        }

        private void ConfigurePanelMotion()
        {
            panelMotionReady = false;
            if (terminalPanel == null || visualRoot == null || terminalPanel == visualRoot)
            {
                return;
            }

            var size = visualRoot.rect.size;
            if (size.x <= 0f || size.y <= 0f)
            {
                return;
            }

            // 아래 변을 기준으로 세워 높이가 커져도 꼬리 위치는 그대로 둔다. 가로는 가운데에서 퍼진다.
            panelBaseSize = size;
            terminalPanel.anchorMin = new Vector2(0f, 0f);
            terminalPanel.anchorMax = new Vector2(1f, 0f);
            terminalPanel.pivot = new Vector2(0.5f, 0f);
            panelHeight = size.y;
            targetPanelHeight = size.y;
            panelMotionReady = true;
            ApplyPanelGeometry(1f, 1f, 0f, panelHeight);
        }

        /// <summary>
        /// 폭은 크기로(외곽선·꼬리가 찌그러지지 않게), 세로 열림은 스케일로(화면 전체가 선으로 눌린 TV 모양) 건다.
        /// 세로는 다 열린 높이의 가운데를 기준으로 열리게 위치를 보정한다.
        /// </summary>
        private void ApplyPanelGeometry(float widthScale, float heightScale, float rise, float height)
        {
            if (!panelMotionReady)
            {
                return;
            }

            terminalPanel.sizeDelta = new Vector2((widthScale - 1f) * panelBaseSize.x, height);
            terminalPanel.localScale = new Vector3(1f, heightScale, 1f);
            terminalPanel.anchoredPosition = new Vector2(0f, rise + height * (1f - heightScale) * 0.5f);
        }

        private void SetDialogueVisibleCharacters(int count)
        {
            if (dialogueText != null && dialogueText.maxVisibleCharacters != count)
            {
                dialogueText.maxVisibleCharacters = count;
            }
        }

        private void SetChromeTextVisible(bool visible)
        {
            var count = visible ? AllCharacters : 0;
            if (terminalTitle != null) terminalTitle.maxVisibleCharacters = count;
            if (terminalStatus != null) terminalStatus.maxVisibleCharacters = count;
            if (terminalFooter != null) terminalFooter.maxVisibleCharacters = count;
        }

        public void SetVisible(bool visible)
        {
            if (visible && !boundVisible)
            {
                // 바인딩(씬 시작·불러오기·이어하기) 직후 첫 대사와 잠깐의 시간은 초기화로 보고 무음.
                BeginStartupQuiet();
            }

            boundVisible = visible;
            SetCanvasVisible(visible
                && currentDialogue != null
                && Time.unscaledTime < visibleUntil
                && AccessibilityPreferences.ShowDroneSpeechBubbles);
        }

        public void SetOperationalState(DroneOperationalState state)
        {
            operationalState = state;
            if (bubbleThemeApplied)
            {
                ApplyTerminalState(state);
            }
        }

        public void RefreshPosition()
        {
            if (anchor == null || visualRoot == null)
            {
                return;
            }

            var desired = anchor.position + worldOffset;
            var camera = worldCamera != null ? worldCamera : Camera.main;
            if (camera == null)
            {
                return;
            }

            var viewport = camera.WorldToViewportPoint(desired);
            if (viewport.z > 0f)
            {
                viewport.x = Mathf.Clamp(
                    viewport.x,
                    viewportPadding.x,
                    1f - viewportPadding.x);
                viewport.y = Mathf.Clamp(
                    viewport.y,
                    viewportPadding.y,
                    1f - viewportPadding.y);
                visualRoot.position = new Vector3(
                    viewport.x * Screen.width,
                    viewport.y * Screen.height,
                    0f);
                ApplyScreenScale(camera, desired);
            }
        }

        /// <returns>비프를 냈으면 true. 생략한 회차는 늦춰 내지 않는다.</returns>
        private bool TryPlayBubbleSfx(DroneDialogueResult dialogue, bool sameText, bool wasBoundVisible, bool force = false)
        {
            var first = firstDialoguePending;
            firstDialoguePending = false;
            var now = sfxClock();
            if (force)
            {
                // B-213 경고는 한 번뿐이라 간격·핑 겹침 생략 규칙을 적용하지 않는다. 정지 중이면 내지 않는다.
                return !isSfxPaused() && PlayBubbleSfx(dialogue, now);
            }

            if (first || sameText || !wasBoundVisible)
            {
                return false;
            }

            if (now < quietUntil || isSfxPaused())
            {
                return false;
            }

            if (secondsSinceSfx(SfxId.DroneScanPing) < DroneBubblePingGap)
            {
                return false;
            }

            if (dialogue.IsUrgent && secondsSinceSfx(SfxId.DronePriorityAlert) < DronePriorityBubbleGap)
                return false;

            if (hasBeeped && now - lastBeepAt < DroneBubbleMinGap)
            {
                return false;
            }

            return PlayBubbleSfx(dialogue, now);
        }

        private bool PlayBubbleSfx(DroneDialogueResult dialogue, float now)
        {
            hasBeeped = true;
            lastBeepAt = now;
            var id = !dialogue.IsUrgent ? DroneBubbleSfx
                : DroneUrgentBubbleRule.IsSerious(dialogue) ? DroneSeriousUrgentBubbleSfx : DroneUrgentBubbleSfx;
            SfxPlayer.Play(id, dialogue.IsUrgent ? DroneUrgentBubblePitch : DroneBubblePitch);
            return true;
        }

        private void BeginStartupQuiet()
        {
            firstDialoguePending = true;
            quietUntil = sfxClock() + DroneBubbleStartupQuiet;
        }

        /// <summary>테스트용. 시계·소리 경과·정지 판정을 주입한다. null이면 실제 값을 쓴다.</summary>
        public void ConfigureSfxForTests(Func<float> clock, Func<SfxId, float> secondsSince, Func<bool> paused)
        {
            sfxClock = clock ?? DefaultSfxClock;
            secondsSinceSfx = secondsSince ?? DefaultSecondsSinceSfx;
            isSfxPaused = paused ?? DefaultSfxPaused;
        }

        private static float DefaultSfxClock() => Time.realtimeSinceStartup;

        private static float DefaultSecondsSinceSfx(SfxId id)
        {
            var player = SfxPlayer.Instance;
            return player != null ? player.SecondsSinceLastPlayed(id) : float.PositiveInfinity;
        }

        private static bool DefaultSfxPaused() => UiPauseGate.IsHeld || ControlPreferences.IsSettingsOpen;

        public bool HasRequiredReferences()
        {
            return anchor != null
                && visualRoot != null
                && worldCanvas != null
                && canvasGroup != null
                && dialogueText != null
                && !canvasGroup.interactable
                && !canvasGroup.blocksRaycasts;
        }

        private void ApplyNonBlockingPresentation()
        {
            EnsureOverlayCanvas();
            if (worldCanvas != null)
            {
                // 별도 Overlay Canvas 안에서 어둠보다 앞, 위험 경고·모달보다 뒤에 그린다.
                worldCanvas.overrideSorting = true;
                worldCanvas.sortingOrder = OverlaySortingOrder;
            }

            if (canvasGroup != null)
            {
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }

            if (dialogueText != null)
            {
                dialogueText.raycastTarget = false;
            }
        }

        /// <summary>
        /// 월드 대사를 TAB 상세창과 같은 AI 터미널 패널로 표현한다.
        /// 프리팹의 대사·추적 참조는 유지하고, 표시 요소만 런타임에 보강한다.
        /// </summary>
        private void ApplyTerminalTheme()
        {
            if (bubbleThemeApplied || visualRoot == null || dialogueText == null)
            {
                return;
            }

            terminalPanel = FindTerminalPanel();
            var background = terminalPanel.GetComponent<Image>();
            if (background == null)
            {
                background = terminalPanel.gameObject.AddComponent<Image>();
            }

            background.color = TerminalBackground;
            background.raycastTarget = false;

            var outline = terminalPanel.GetComponent<Outline>();
            if (outline == null)
            {
                outline = terminalPanel.gameObject.AddComponent<Outline>();
            }

            outline.effectColor = new Color(AccentCyan.r, AccentCyan.g, AccentCyan.b, 0.72f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            outline.useGraphicAlpha = true;
            terminalOutline = outline;

            var shadow = terminalPanel.GetComponent<Shadow>();
            if (shadow == null)
            {
                shadow = terminalPanel.gameObject.AddComponent<Shadow>();
            }

            shadow.effectColor = new Color(0f, 0f, 0f, 0.55f);
            shadow.effectDistance = new Vector2(3f, -4f);
            shadow.useGraphicAlpha = true;

            CreateTerminalFrame();
            StyleDialogueText();
            ConfigurePanelMotion();
            oxygenWarningFx = new DroneOxygenWarningFx(terminalPanel, false);
            bubbleThemeApplied = true;
            ApplyTerminalState(operationalState);
        }

        private RectTransform FindTerminalPanel()
        {
            var panel = visualRoot.Find("VisualRoot") as RectTransform;
            return panel != null ? panel : visualRoot;
        }

        private void CreateTerminalFrame()
        {
            terminalSignalLine = FindOrCreateImage("SignalLine", terminalPanel);
            SetAnchors(terminalSignalLine.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(10f, -3f), new Vector2(-10f, 0f));
            terminalSignalLine.color = AccentCyan;

            var terminalHeader = FindOrCreateImage("TerminalHeader", terminalPanel);
            SetAnchors(terminalHeader.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -30f), Vector2.zero);
            terminalHeader.color = TerminalHeader;

            terminalTitle = FindOrCreateText("Title", terminalHeader.rectTransform);
            terminalTitle.text = LocalizationService.Get("drone.terminal.link");
            terminalTitle.fontSize = 13f;
            terminalTitle.fontStyle = FontStyles.Bold;
            terminalTitle.color = AccentCyan;
            terminalTitle.alignment = TextAlignmentOptions.MidlineLeft;
            SetAnchors(terminalTitle.rectTransform, Vector2.zero, new Vector2(0.66f, 1f),
                new Vector2(14f, 0f), Vector2.zero);

            terminalStatus = FindOrCreateText("Status", terminalHeader.rectTransform);
            terminalStatus.fontSize = 11f;
            terminalStatus.fontStyle = FontStyles.Bold;
            terminalStatus.alignment = TextAlignmentOptions.MidlineRight;
            SetAnchors(terminalStatus.rectTransform, new Vector2(0.68f, 0f), Vector2.one,
                Vector2.zero, new Vector2(-14f, 0f));

            terminalFooter = FindOrCreateText("TerminalFooter", terminalPanel);
            terminalFooter.text = LocalizationService.Get("drone.terminal.footer");
            terminalFooter.fontSize = 10f;
            terminalFooter.fontStyle = FontStyles.Bold;
            terminalFooter.color = new Color(0.42f, 0.72f, 0.78f, 0.92f);
            terminalFooter.alignment = TextAlignmentOptions.MidlineLeft;
            SetAnchors(terminalFooter.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(14f, 4f), new Vector2(-14f, 20f));

            var terminalTail = FindOrCreateImage("SignalPointer", terminalPanel);
            terminalTail.rectTransform.anchorMin = new Vector2(0.2f, 0f);
            terminalTail.rectTransform.anchorMax = new Vector2(0.2f, 0f);
            terminalTail.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            terminalTail.rectTransform.anchoredPosition = new Vector2(0f, -6f);
            terminalTail.rectTransform.sizeDelta = new Vector2(12f, 12f);
            terminalTail.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            terminalTail.color = TerminalBackground;
            terminalTail.transform.SetAsFirstSibling();

            // B-189 TV 켜짐용. 평소에는 꺼 두고 등장할 때만 잠깐 켠다.
            tvFlash = FindOrCreateImage("PowerFlash", terminalPanel);
            SetAnchors(tvFlash.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            tvFlash.transform.SetAsLastSibling();

            tvScanline = FindOrCreateImage("PowerScanline", terminalPanel);
            tvScanline.rectTransform.anchorMin = new Vector2(0f, 1f);
            tvScanline.rectTransform.anchorMax = new Vector2(1f, 1f);
            tvScanline.rectTransform.pivot = new Vector2(0.5f, 1f);
            tvScanline.rectTransform.sizeDelta = new Vector2(0f, DroneBubbleMotion.ScanThickness);
            tvScanline.rectTransform.anchoredPosition = Vector2.zero;
            tvScanline.transform.SetAsLastSibling();
            HideTvEffect();
        }

        private void StyleDialogueText()
        {
            dialogueText.fontSize = 20f;
            dialogueText.fontStyle = FontStyles.Normal;
            dialogueText.color = new Color(0.92f, 0.98f, 1f, 1f);
            dialogueText.alignment = TextAlignmentOptions.TopLeft;
            dialogueText.textWrappingMode = TextWrappingModes.Normal;
            dialogueText.raycastTarget = false;
            SetAnchors(dialogueText.rectTransform, Vector2.zero, Vector2.one,
                new Vector2(TextInsetX, TextInsetBottom), new Vector2(-TextInsetX, -TextInsetTop));
        }

        private void ApplyTerminalState(DroneOperationalState state)
        {
            if (oxygenWarningActive)
            {
                ApplyOxygenWarningTheme(true);
                return;
            }

            var accent =state == DroneOperationalState.Priority ? AlertAmber : AccentCyan;
            currentAccent = accent;
            if (terminalSignalLine != null)
            {
                terminalSignalLine.color = accent;
            }

            if (terminalTitle != null)
            {
                terminalTitle.color = accent;
                terminalTitle.text = state == DroneOperationalState.Priority
                    ? LocalizationService.Get("drone.terminal.priority_link")
                    : state == DroneOperationalState.Scanning
                        ? LocalizationService.Get("drone.terminal.scan_link")
                        : LocalizationService.Get("drone.terminal.link");
            }

            if (terminalStatus != null)
            {
                terminalStatus.color = accent;
                terminalStatus.text = state == DroneOperationalState.Priority
                    ? LocalizationService.Get("drone.terminal.priority")
                    : state == DroneOperationalState.Scanning
                        ? LocalizationService.Get("drone.terminal.scanning")
                        : LocalizationService.Get("drone.terminal.idle");
            }
        }

        private void TickOxygenWarning(float deltaTime)
        {
            if (!oxygenWarningActive)
            {
                return;
            }

            if (Time.unscaledTime >= oxygenWarningUntil)
            {
                EndOxygenWarning();
                return;
            }

            // 모션 감소여도 가장자리 글리치는 화면 전체 연출이 아니므로 그대로 둔다.
            oxygenWarningElapsed += Mathf.Max(0f, deltaTime);
            if (oxygenWarningFx == null)
            {
                return;
            }

            if (IsShowing)
            {
                oxygenWarningFx.Apply(oxygenWarningElapsed);
            }
            else
            {
                oxygenWarningFx.Hide();
            }
        }

        private void EndOxygenWarning()
        {
            oxygenWarningActive = false;
            if (oxygenWarningFx != null)
            {
                oxygenWarningFx.Hide();
            }

            ApplyOxygenWarningTheme(false);
            if (bubbleThemeApplied)
            {
                ApplyTerminalState(operationalState);
            }
        }

        /// <summary>경고 중에는 머리 표시·외곽선·본문을 빨간 경고색으로, 끝나면 원래 터미널 색으로 둔다.</summary>
        private void ApplyOxygenWarningTheme(bool warning)
        {
            if (terminalOutline != null)
            {
                var edge = warning ? DroneOxygenWarningFx.AlertRed : AccentCyan;
                terminalOutline.effectColor = new Color(edge.r, edge.g, edge.b, warning ? 0.95f : 0.72f);
            }

            if (dialogueText != null && bubbleThemeApplied)
            {
                dialogueText.color = warning ? DroneOxygenWarningFx.AlertText : new Color(0.92f, 0.98f, 1f, 1f);
            }

            if (!warning)
            {
                return;
            }

            currentAccent = DroneOxygenWarningFx.AlertRed;
            if (terminalSignalLine != null)
            {
                terminalSignalLine.color = DroneOxygenWarningFx.AlertRed;
            }

            if (terminalTitle != null)
            {
                terminalTitle.color = DroneOxygenWarningFx.AlertRed;
                terminalTitle.text = LocalizationService.Get("drone.terminal.oxygen_link");
            }

            if (terminalStatus != null)
            {
                terminalStatus.color = DroneOxygenWarningFx.AlertRed;
                terminalStatus.text = LocalizationService.Get("drone.terminal.low");
            }
        }

        private Image FindOrCreateImage(string name, RectTransform parent)
        {
            var existing = parent.Find(name) as RectTransform;
            if (existing != null && existing.TryGetComponent<Image>(out var existingImage))
            {
                existingImage.raycastTarget = false;
                return existingImage;
            }

            var element = new GameObject(name, typeof(RectTransform), typeof(Image));
            element.transform.SetParent(parent, false);
            var image = element.GetComponent<Image>();
            image.raycastTarget = false;
            return image;
        }

        private TextMeshProUGUI FindOrCreateText(string name, RectTransform parent)
        {
            var existing = parent.Find(name)?.GetComponent<TextMeshProUGUI>();
            if (existing != null)
            {
                CopyTextStyle(existing);
                return existing;
            }

            var element = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            element.transform.SetParent(parent, false);
            var text = element.GetComponent<TextMeshProUGUI>();
            CopyTextStyle(text);
            return text;
        }

        private void CopyTextStyle(TextMeshProUGUI target)
        {
            target.font = dialogueText.font;
            target.fontSharedMaterial = dialogueText.fontSharedMaterial;
            target.raycastTarget = false;
        }

        private static void SetAnchors(
            RectTransform rect,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        private void SetCanvasVisible(bool visible)
        {
            if (canvasGroup == null)
            {
                return;
            }

            var wasShown = canvasGroup.alpha > 0f;
            canvasGroup.alpha = visible ? 1f : 0f;
            if (visible && !wasShown)
            {
                BeginAppear();
            }
            else if (!visible)
            {
                StopPresentation();
                if (oxygenWarningFx != null)
                {
                    oxygenWarningFx.Hide();
                }
            }
        }

        private void EnsureOverlayCanvas()
        {
            if (overlayCanvas != null || visualRoot == null)
            {
                return;
            }

            initialWorldScale = visualRoot.lossyScale;
            var overlayObject = new GameObject(
                "DroneDialogueOverlayCanvas",
                typeof(RectTransform),
                typeof(Canvas));
            overlayObject.layer = gameObject.layer;
            overlayRoot = overlayObject.GetComponent<RectTransform>();
            overlayCanvas = overlayObject.GetComponent<Canvas>();
            overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            overlayCanvas.sortingOrder = OverlaySortingOrder;

            visualRoot.SetParent(overlayRoot, false);
            visualRoot.anchorMin = new Vector2(0.5f, 0.5f);
            visualRoot.anchorMax = new Vector2(0.5f, 0.5f);
            visualRoot.pivot = new Vector2(0.5f, 0.5f);
            visualRoot.localRotation = Quaternion.identity;
        }

        private void ApplyScreenScale(Camera camera, Vector3 worldPosition)
        {
            Vector3 screenOrigin = camera.WorldToScreenPoint(worldPosition);
            Vector3 screenStep = camera.WorldToScreenPoint(
                worldPosition + Vector3.up * Mathf.Max(0.0001f, initialWorldScale.y));
            float pixelScale = Mathf.Max(0.0001f, Mathf.Abs(screenStep.y - screenOrigin.y));
            visualRoot.localScale = Vector3.one * pixelScale;
        }

        private void OnDestroy()
        {
            if (overlayRoot == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(overlayRoot.gameObject);
            }
            else
            {
                DestroyImmediate(overlayRoot.gameObject);
            }
        }
    }
}
