using System;
using System.Collections;
using System.Collections.Generic;
using SubTerra.App.Audio;
using SubTerra.App.Core.Data;
using SubTerra.App.Progression;
using SubTerra.App.State;
using SubTerra.Shared;
using SubTerra.Shared.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SubTerra.App.UI.Progression
{
    public enum UpgradeNodeVisualState
    {
        Locked = 0,
        Ready = 1,
        Insufficient = 2,
        Maximum = 3
    }

    /// <summary>
    /// 업그레이드 트리 노드 하나. 업그레이드 하나당 노드 하나이며 레벨마다 노드를 만들지 않는다.
    /// 상태 표시만 담당하고 비용·레벨은 ProgressionService 결과를 그대로 그린다.
    /// 아이콘·이름·블라인드·자물쇠·발광·파편은 독립 Image/TMP이며 모두 raycastTarget=false다.
    /// </summary>
    public sealed class UpgradeTreeNodeView : MonoBehaviour, IPointerClickHandler
    {
        private const SfxId SelectionSfx = SfxId.UiClick;
        // B-180-1: 잠긴 노드를 누르면 선택 클릭음 대신 자물쇠만 흔들며 쇠 소리를 낸다.
        // 76번(UnlockRattle)은 0.3초에서 끊겨 차오르는 바람 소리만 들리므로 덜그럭까지 내는 95번을 쓴다. 흔들림은 덜그럭이 끝나는 0.45초까지.
        public const SfxId LockedClickSfx = SfxId.LockedNodeRattle;
        public const float LockRattleDuration = 0.45f;
        private const float LockRattleAngle = 12f;
        private const float LockRattleTurns = 4f;
        private const float ShakeDuration = 0.3f;
        private const float ShakeAmplitude = 9f;
        private const float LevelUpDuration = 0.65f;

        // B-169: 심층 썸네일 해금과 같은 1초 시간표. 노드 자물쇠는 썸네일 것의 1/1.3 크기라 떨어지는 거리만 비율로 줄인다.
        public const float UnlockDuration = 1f;
        private const float ThumbnailLockScale = 1.3f;
        private const float UnlockShackleKick = 6f;
        private const float UnlockDrop = 40f / ThumbnailLockScale;
        private const float UnlockDrift = DeepZoneThumbnailStrip.LockDrift / ThumbnailLockScale;
        private const float UnlockDropAngle = 270f;

        [SerializeField] private string upgradeId;
        [SerializeField] private Button button;
        [SerializeField] private RectTransform body;
        [SerializeField] private Image glow;
        [SerializeField] private Image outline;
        [SerializeField] private Image plate;
        [SerializeField] private Image selection;
        [SerializeField] private Image icon;
        // B-216: 여자 광부 그림. 비어 있으면 남자 그림(빌더가 icon에 넣은 것)을 그대로 쓴다.
        [SerializeField] private Sprite femaleIcon;
        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private TMP_Text levelLabel;
        [SerializeField] private Image readyMark;
        [SerializeField] private Image[] edgeBars = Array.Empty<Image>();
        [SerializeField] private CanvasGroup blind;
        [SerializeField] private TMP_Text questionLabel;
        [SerializeField] private RectTransform lockRoot;
        [SerializeField] private Image[] lockParts = Array.Empty<Image>();
        [SerializeField] private Image[] fragments = Array.Empty<Image>();

        private UpgradeSnapshot snapshot;
        private bool hasSnapshot;
        private bool selected;
        // B-169: 해금 연출을 기다리는 동안 풀린 정보 위에 블라인드·자물쇠를 그대로 둔다. 창이 꺼져도 유지한다.
        private bool revealPending;
        private UpgradeNodeVisualState visualState = UpgradeNodeVisualState.Locked;
        private Coroutine shakeRoutine;
        private Coroutine levelUpRoutine;
        private bool unlockPlaying;
        private float unlockElapsed;
        private float unlockU;
        private Action<SfxId> unlockCue;
        private readonly List<SfxId> cueBuffer = new List<SfxId>();
        private bool lockRattlePlaying;
        private float lockRattleElapsed;
        private bool lockBaseCaptured;
        private Vector2 lockBase;
        private Vector2 shackleTopBase;
        private Vector2 shackleRightBase;
        private Sprite maleIcon;
        private bool maleIconCaptured;
        private RectTransform iconRevealRoot;
        private Image iconRevealLight;

        public string UpgradeId => upgradeId;
        public Sprite IconSprite => icon != null ? icon.sprite : null;
        public bool HasFemaleIcon => femaleIcon != null;

        /// <summary>B-216: 지금 성별에 맞는 아이콘을 붙인다. 여자 칸이 비면 남자 그림.</summary>
        public void ApplyGenderIcon()
        {
            if (icon == null)
            {
                return;
            }

            if (!maleIconCaptured)
            {
                maleIcon = icon.sprite;
                maleIconCaptured = true;
            }

            icon.sprite = UpgradeGenderIcons.Pick(maleIcon, femaleIcon, PlayerGenderPresentation.Current);
        }
        public UpgradeNodeVisualState VisualState => visualState;
        public bool IsRevealPending => revealPending;
        public bool IsBlindVisible => blind != null && blind.alpha > 0.01f;
        public float BlindAlpha => blind != null ? blind.alpha : 0f;
        public bool IsLockVisible => lockRoot != null && lockRoot.gameObject.activeSelf;
        public bool IsUnlockPlaying => unlockPlaying;
        private bool reduceUnlockMotion;
        public bool IsAnimating => shakeRoutine != null || levelUpRoutine != null || unlockPlaying || lockRattlePlaying;
        public bool IsLockRattlePlaying => lockRattlePlaying;

        /// <summary>B-180-1: 화면에 잠긴 모습으로 보이고 해금 연출 중이 아닌 노드.</summary>
        public bool IsShownLocked => hasSnapshot && !snapshot.IsUnlocked && !unlockPlaying;

        /// <summary>B-180: 업그레이드 창 열림·닫힘 연출 중이 아니면 true.</summary>
        public bool CanPlayButtonSfx() => !SubTerra.App.UI.SurfaceBase.UpgradeWindowMotion.IsTransitioningFor(transform);

        /// <summary>확인용: true면 Update가 해금 연출을 진행하지 않고 테스트가 StepUnlock으로 직접 진행한다.</summary>
        public bool ManualTick { get; set; }

        public event Action<string> Clicked;

        public void Configure(string permanentId)
        {
            upgradeId = permanentId ?? string.Empty;
        }

        private void Awake()
        {
            if (button != null)
            {
                var nav = button.navigation;
                nav.mode = Navigation.Mode.None;
                button.navigation = nav;
                button.transition = Selectable.Transition.None;
            }
        }

        private void OnEnable()
        {
            if (button == null) button = GetComponent<Button>();
            // B-180: 호버음 추가. 창이 자물쇠를 부수며 열리거나 빨려 들어가며 닫히는 동안 호버음은 무음, 클릭은 그대로.
            AttachButtonSfx();
            StopRoutines();
            ResetVisuals();
            ApplyGenderIcon();
            if (hasSnapshot)
            {
                Apply(snapshot);
            }
        }

        private void OnDisable()
        {
            // 연출 도중 닫아도 확정된 구매 결과는 State에 있으므로 시각 상태만 정리한다.
            // 해금 연출 중이었으면 끝 상태(풀림)로, 아직 시작 안 한 대기는 다음에 열 때 재생한다.
            StopRoutines();
            ResetVisuals();
        }

        private void Update()
        {
            if (unlockPlaying && !ManualTick)
            {
                StepUnlock(Time.unscaledDeltaTime);
            }

            if (lockRattlePlaying && !ManualTick)
            {
                StepLockRattle(Time.unscaledDeltaTime);
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData != null && eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            TryPlayLockRattle();
            Clicked?.Invoke(upgradeId);
        }

        // B-180-1: 잠긴 노드는 버튼 클릭음을 끄고 OnPointerClick에서 쇠 소리를 낸다. 해금되면 다시 UiClick.
        private void AttachButtonSfx()
        {
            if (button == null)
            {
                return;
            }

            var click = IsShownLocked ? SfxId.None : SelectionSfx;
            var current = button.GetComponent<UiSfxButton>();
            if (current != null && current.ClickSfx == click && current.HasHoverGate)
            {
                return;
            }

            UiSfx.Attach(button, click, hover: true, failWhenDisabled: false, hoverGate: CanPlayButtonSfx);
        }

        /// <summary>
        /// B-180-1: 잠긴 노드를 누르면 자물쇠만 짧게 흔들고 쇠 소리를 한 번 낸다. 잠금·해금 조건 안내는 그대로다.
        /// 창 열림·닫힘·해금 연출 중이거나 이미 흔들리는 중이면 무시한다(연타로 쌓이지 않음).
        /// </summary>
        public bool TryPlayLockRattle()
        {
            if (!isActiveAndEnabled || !IsShownLocked || lockRattlePlaying || !CanPlayButtonSfx())
            {
                return false;
            }

            SfxPlayer.Play(LockedClickSfx);
            if (AccessibilityPreferences.ReduceMotion || lockRoot == null || !lockRoot.gameObject.activeInHierarchy)
            {
                return true;
            }

            CaptureLockBase();
            lockRattlePlaying = true;
            lockRattleElapsed = 0f;
            SampleLockRattle(0f);
            return true;
        }

        /// <summary>자물쇠 흔들림을 dt만큼 진행한다. Update와 테스트가 같은 경로를 쓴다.</summary>
        public void StepLockRattle(float deltaTime)
        {
            if (!lockRattlePlaying)
            {
                return;
            }

            if (AccessibilityPreferences.ReduceMotion)
            {
                StopLockRattle();
                return;
            }

            lockRattleElapsed += Mathf.Max(0f, deltaTime);
            SampleLockRattle(Mathf.Clamp01(lockRattleElapsed / LockRattleDuration));
        }

        private void SampleLockRattle(float u)
        {
            if (u >= 1f)
            {
                StopLockRattle();
                return;
            }

            var angle = Mathf.Sin(u * Mathf.PI * 2f * LockRattleTurns) * LockRattleAngle * (1f - u);
            ApplyLockPose(new UnlockLockPose(Vector2.zero, angle, 1f, 0f, 1f, true));
        }

        private void StopLockRattle()
        {
            if (!lockRattlePlaying)
            {
                return;
            }

            lockRattlePlaying = false;
            lockRattleElapsed = 0f;
            if (lockBaseCaptured)
            {
                ApplyLockPose(new UnlockLockPose(Vector2.zero, 0f, 1f, 0f, 1f, true));
            }
        }

        public void SetSelected(bool value)
        {
            selected = value;
            if (selection != null)
            {
                selection.enabled = value;
            }
        }

        public void Apply(UpgradeSnapshot value)
        {
            snapshot = value;
            hasSnapshot = true;

            var unlocked = value.IsUnlocked;
            if (unlocked)
            {
                StopLockRattle();
            }

            AttachButtonSfx();
            if (!unlocked)
            {
                visualState = UpgradeNodeVisualState.Locked;
            }
            else if (value.IsMaximumLevel)
            {
                visualState = UpgradeNodeVisualState.Maximum;
            }
            else
            {
                visualState = value.CanAffordNextLevel
                    ? UpgradeNodeVisualState.Ready
                    : UpgradeNodeVisualState.Insufficient;
            }

            // 정보는 확정된 상태대로 채운다. B-169: 해금 연출 대기 중에는 그 위를 블라인드·자물쇠로 가린 채 둔다.
            var showContent = unlocked;
            if (icon != null)
            {
                icon.enabled = showContent;
            }

            if (nameLabel != null)
            {
                nameLabel.text = showContent
                    ? ItemDisplayNames.LocalizedUpgrade(value.UpgradeId, value.DisplayName)
                    : string.Empty;
            }

            if (levelLabel != null)
            {
                levelLabel.text = !showContent
                    ? string.Empty
                    : value.IsMaximumLevel
                        ? "MAX"
                        : "Lv." + value.CurrentLevel + "/" + value.MaximumLevel;
            }

            if (unlockPlaying)
            {
                // 연출 중 다시 그려도 지금 장면을 유지한다(블라인드·자물쇠는 StepUnlock이 그린다).
                return;
            }

            ApplyStateColors();
            SetBlindVisible(!unlocked || revealPending);
        }

        /// <summary>B-169: UpgradeTreeView가 해금 대기 여부를 알려 준다. 대기면 풀린 뒤에도 잠긴 모습으로 둔다.</summary>
        public void SetRevealPending(bool pending)
        {
            if (revealPending == pending || unlockPlaying)
            {
                return;
            }

            revealPending = pending;
            if (hasSnapshot)
            {
                ApplyStateColors();
                SetBlindVisible(!snapshot.IsUnlocked || revealPending);
            }
        }

        // 대기 중에는 테두리·준비 표시도 잠김 색으로 둬 풀린 상태가 미리 드러나지 않게 한다.
        private UpgradeNodeVisualState DisplayState => revealPending ? UpgradeNodeVisualState.Locked : visualState;

        private void ApplyStateColors()
        {
            var outlineColor = UpgradeTreeTween.CyanDim;
            var outlineAlpha = 0.9f;
            var levelColor = UpgradeTreeTween.TextDim;
            var iconAlpha = 1f;
            var shown = DisplayState;
            switch (shown)
            {
                case UpgradeNodeVisualState.Ready:
                    outlineColor = UpgradeTreeTween.Cyan;
                    outlineAlpha = 0.85f;
                    levelColor = UpgradeTreeTween.Cyan;
                    break;
                case UpgradeNodeVisualState.Insufficient:
                    outlineColor = new Color(0.2f, 0.5f, 0.56f, 1f);
                    outlineAlpha = 0.75f;
                    levelColor = UpgradeTreeTween.TextMain;
                    iconAlpha = 0.78f;
                    break;
                case UpgradeNodeVisualState.Maximum:
                    outlineColor = UpgradeTreeTween.Gold;
                    outlineAlpha = 0.9f;
                    levelColor = UpgradeTreeTween.Gold;
                    break;
                default:
                    outlineAlpha = 0.55f;
                    break;
            }

            UpgradeTreeTween.SetColor(outline, outlineColor, outlineAlpha);
            if (levelLabel != null)
            {
                levelLabel.color = levelColor;
            }

            if (icon != null)
            {
                UpgradeTreeTween.SetAlpha(icon, iconAlpha);
            }

            if (readyMark != null)
            {
                readyMark.enabled = shown == UpgradeNodeVisualState.Ready;
            }

            if (selection != null)
            {
                selection.enabled = selected;
            }
        }

        private void SetBlindVisible(bool visible)
        {
            if (blind != null)
            {
                blind.alpha = visible ? 1f : 0f;
            }

            if (lockRoot != null)
            {
                lockRoot.gameObject.SetActive(visible);
            }

            for (var i = 0; i < fragments.Length; i++)
            {
                if (fragments[i] != null)
                {
                    fragments[i].gameObject.SetActive(false);
                }
            }
        }

        /// <summary>정지·복원: 위치, 크기, 색, 발광, 파편을 기본값으로 되돌린다.</summary>
        public void ResetVisuals()
        {
            if (body != null)
            {
                body.anchoredPosition = Vector2.zero;
                body.localScale = Vector3.one;
                body.localRotation = Quaternion.identity;
            }

            UpgradeTreeTween.SetAlpha(glow, 0f);
            HideIconReveal();
            for (var i = 0; i < edgeBars.Length; i++)
            {
                UpgradeTreeTween.SetAlpha(edgeBars[i], 0f);
            }

            if (lockRoot != null)
            {
                if (lockBaseCaptured)
                {
                    ApplyLockPose(new UnlockLockPose(Vector2.zero, 0f, 1f, 0f, 1f, true));
                }
                else
                {
                    lockRoot.localRotation = Quaternion.identity;
                    lockRoot.anchoredPosition = new Vector2(0f, lockRoot.anchoredPosition.y);
                }
            }

            for (var i = 0; i < lockParts.Length; i++)
            {
                if (lockParts[i] != null)
                {
                    lockParts[i].enabled = true;
                }
            }

            for (var i = 0; i < fragments.Length; i++)
            {
                if (fragments[i] != null)
                {
                    fragments[i].gameObject.SetActive(false);
                }
            }

            if (questionLabel != null)
            {
                UpgradeTreeTween.SetAlpha(questionLabel, 1f);
            }

            if (levelLabel != null)
            {
                levelLabel.rectTransform.localScale = Vector3.one;
            }

            if (hasSnapshot)
            {
                ApplyStateColors();
                SetBlindVisible(!snapshot.IsUnlocked || revealPending);
            }
        }

        private void StopRoutines()
        {
            shakeRoutine = null;
            levelUpRoutine = null;
            // 창이 꺼지면 흔들림을 끝낸다. 자물쇠 자세는 이어지는 ResetVisuals가 되돌린다.
            lockRattlePlaying = false;
            lockRattleElapsed = 0f;
            if (unlockPlaying)
            {
                // 시작한 해금 연출은 끝 상태(풀림)로 맞춘다.
                unlockPlaying = false;
                revealPending = false;
                unlockCue = null;
            }

            StopAllCoroutines();
        }

        // ---- 자금 부족: 좌우 흔들림 + 경고색 ----
        public void PlayShake()
        {
            if (!isActiveAndEnabled || body == null)
            {
                return;
            }

            if (shakeRoutine != null)
            {
                StopCoroutine(shakeRoutine);
            }

            shakeRoutine = StartCoroutine(ShakeRoutine());
        }

        private IEnumerator ShakeRoutine()
        {
            yield return UpgradeTreeTween.Run(ShakeDuration, t =>
            {
                var damping = 1f - t;
                body.anchoredPosition = AccessibilityPreferences.ReduceMotion
                    ? Vector2.zero
                    : new Vector2(Mathf.Sin(t * Mathf.PI * 7f) * ShakeAmplitude * damping, 0f);
                // 경고색은 즉시 최대, 이후 원래 색으로 복귀한다.
                var warn = 1f - t;
                if (outline != null)
                {
                    outline.color = Color.Lerp(
                        ColorForState(),
                        new Color(UpgradeTreeTween.Warning.r, UpgradeTreeTween.Warning.g, UpgradeTreeTween.Warning.b, 1f),
                        warn);
                }
            });
            body.anchoredPosition = Vector2.zero;
            ApplyStateColors();
            shakeRoutine = null;
        }

        private Color ColorForState()
        {
            switch (visualState)
            {
                case UpgradeNodeVisualState.Ready:
                    return UpgradeTreeTween.Cyan;
                case UpgradeNodeVisualState.Maximum:
                    return UpgradeTreeTween.Gold;
                case UpgradeNodeVisualState.Insufficient:
                    return new Color(0.2f, 0.5f, 0.56f, 1f);
                default:
                    return UpgradeTreeTween.CyanDim;
            }
        }

        // ---- 레벨업 성공: 테두리 순환 + 발광 + 확대 후 복귀 ----
        public void PlayLevelUp()
        {
            if (!isActiveAndEnabled || body == null)
            {
                return;
            }

            if (levelUpRoutine != null)
            {
                StopCoroutine(levelUpRoutine);
            }

            levelUpRoutine = StartCoroutine(LevelUpRoutine());
        }

        private IEnumerator LevelUpRoutine()
        {
            yield return UpgradeTreeTween.Run(LevelUpDuration, t =>
            {
                var scale = 1f + 0.08f * UpgradeTreeTween.Pulse(Mathf.Min(1f, t * 1.4f));
                body.localScale = new Vector3(scale, scale, 1f);
                UpgradeTreeTween.SetColor(glow, UpgradeTreeTween.Cyan, 0.85f * UpgradeTreeTween.Pulse(t));

                // 청록빛 헤드가 테두리(상→우→하→좌)를 한 바퀴 돈다.
                var head = Mathf.Clamp01(t / 0.85f) * edgeBars.Length;
                var fade = 1f - Mathf.Clamp01((t - 0.85f) / 0.15f);
                for (var i = 0; i < edgeBars.Length; i++)
                {
                    var distance = Mathf.Abs(Mathf.Repeat(head - (i + 0.5f) + edgeBars.Length * 0.5f, edgeBars.Length) - edgeBars.Length * 0.5f);
                    UpgradeTreeTween.SetColor(
                        edgeBars[i],
                        UpgradeTreeTween.Cyan,
                        Mathf.Clamp01(1.5f - distance) * fade);
                }

                if (levelLabel != null)
                {
                    var pop = 1f + 0.25f * UpgradeTreeTween.Pulse(Mathf.Clamp01((t - 0.1f) / 0.4f));
                    levelLabel.rectTransform.localScale = new Vector3(pop, pop, 1f);
                }
            });
            body.localScale = Vector3.one;
            UpgradeTreeTween.SetAlpha(glow, 0f);
            for (var i = 0; i < edgeBars.Length; i++)
            {
                UpgradeTreeTween.SetAlpha(edgeBars[i], 0f);
            }

            if (levelLabel != null)
            {
                levelLabel.rectTransform.localScale = Vector3.one;
            }

            levelUpRoutine = null;
        }

        // ---- B-169 신규 해금: 흔들림 → 딸깍 → 떨어지며 기울어 사라짐 → 블라인드가 걷히며 청록 발광 ----

        /// <summary>
        /// 해금 연출을 처음부터 시작한다. cue가 있으면 0/0.2/0.65 시점을 넘는 프레임에 소리를 넘긴다(없으면 연출만).
        /// 창이 꺼져 있으면 끝 상태(풀림)로 바로 맞춘다.
        /// </summary>
        public void BeginUnlock(Action<SfxId> cue)
        {
            if (!isActiveAndEnabled || body == null)
            {
                revealPending = false;
                if (hasSnapshot)
                {
                    Apply(snapshot);
                }

                return;
            }

            CaptureLockBase();
            StopLockRattle();
            unlockPlaying = true;
            reduceUnlockMotion = AccessibilityPreferences.ReduceMotion;
            unlockElapsed = 0f;
            unlockU = UnlockRevealTimeline.BeforeStart;
            unlockCue = cue;
            if (lockRoot != null)
            {
                lockRoot.gameObject.SetActive(true);
            }

            for (var i = 0; i < fragments.Length; i++)
            {
                if (fragments[i] != null)
                {
                    fragments[i].gameObject.SetActive(false);
                }
            }

            SampleUnlock(0f);
        }

        /// <summary>해금 연출을 dt만큼 진행한다. Update와 테스트가 같은 경로를 쓴다.</summary>
        public void StepUnlock(float deltaTime)
        {
            if (!unlockPlaying)
            {
                return;
            }

            unlockElapsed += Mathf.Max(0f, deltaTime);
            SampleUnlock(Mathf.Clamp01(unlockElapsed / UnlockDuration));
        }

        private void SampleUnlock(float u)
        {
            cueBuffer.Clear();
            UnlockRevealTimeline.CollectCues(unlockU, u, cueBuffer);
            var crossedGlow = SfxPlayback.Crossed(unlockU, u, UnlockRevealTimeline.GlowAt);
            unlockU = u;

            // Once reduced, keep this reveal still even if the setting changes again.
            reduceUnlockMotion |= AccessibilityPreferences.ReduceMotion;
            var pose = reduceUnlockMotion
                ? new UnlockLockPose(Vector2.zero, 0f, 1f, 0f, 1f, u < UnlockRevealTimeline.GlowAt)
                : UnlockRevealTimeline.SampleLock(u, UnlockShackleKick, UnlockDrop, UnlockDropAngle, UnlockDrift);
            if (!reduceUnlockMotion && u >= UnlockRevealTimeline.ShakeEnd && u < UnlockRevealTimeline.ClickEnd)
            {
                var kick = Mathf.InverseLerp(UnlockRevealTimeline.ShakeEnd, UnlockRevealTimeline.ClickEnd, u);
                pose = new UnlockLockPose(pose.Offset, pose.Angle, pose.Scale,
                    pose.ShackleLift + UnlockShackleKick * 0.2f * Mathf.Sin(kick * Mathf.PI), pose.Alpha, pose.Visible);
            }
            if (lockRoot != null)
            {
                if (pose.Visible)
                {
                    ApplyLockPose(pose);
                }

                lockRoot.gameObject.SetActive(pose.Visible);
            }

            if (crossedGlow)
            {
                // 자물쇠가 사라지는 순간부터 풀린 색으로 그린다.
                revealPending = false;
                ApplyStateColors();
            }

            var reveal = u < UnlockRevealTimeline.FallEnd ? 0f
                : reduceUnlockMotion ? 1f
                : (u - UnlockRevealTimeline.FallEnd) / (1f - UnlockRevealTimeline.FallEnd);
            if (blind != null)
            {
                blind.alpha = 1f - UpgradeTreeTween.EaseOut(reveal);
            }

            UpgradeTreeTween.SetColor(glow, UpgradeTreeTween.Cyan,
                !reduceUnlockMotion && reveal > 0f ? 0.9f * UpgradeTreeTween.Pulse(reveal) : 0f);
            ApplyIconReveal(reduceUnlockMotion ? 0f : reveal);

            for (var i = 0; i < cueBuffer.Count; i++)
            {
                Raise(cueBuffer[i]);
            }

            if (u >= 1f)
            {
                FinishUnlock();
            }
        }

        private void FinishUnlock()
        {
            unlockPlaying = false;
            unlockCue = null;
            revealPending = false;
            UpgradeTreeTween.SetAlpha(glow, 0f);
            HideIconReveal();
            if (lockBaseCaptured)
            {
                ApplyLockPose(new UnlockLockPose(Vector2.zero, 0f, 1f, 0f, 1f, true));
            }

            if (hasSnapshot)
            {
                Apply(snapshot);
            }
        }

        private void ApplyIconReveal(float progress)
        {
            if (progress <= 0f || progress >= 1f || icon == null)
            {
                HideIconReveal();
                return;
            }

            if (iconRevealRoot == null)
            {
                // 아이콘 원본 알파로 자른 빛을 중심에서 키운다. 아이콘 자체의 색/활성 상태는 건드리지 않는다.
                var root = new GameObject("UnlockIconReveal", typeof(RectTransform), typeof(Image), typeof(Mask));
                iconRevealRoot = (RectTransform)root.transform;
                iconRevealRoot.SetParent(icon.transform, false);
                iconRevealRoot.anchorMin = Vector2.zero;
                iconRevealRoot.anchorMax = Vector2.one;
                iconRevealRoot.offsetMin = iconRevealRoot.offsetMax = Vector2.zero;
                var stencil = root.GetComponent<Image>();
                stencil.sprite = icon.sprite;
                stencil.preserveAspect = icon.preserveAspect;
                stencil.raycastTarget = false;
                root.GetComponent<Mask>().showMaskGraphic = false;
                var light = new GameObject("Light", typeof(RectTransform), typeof(Image));
                light.transform.SetParent(root.transform, false);
                iconRevealLight = light.GetComponent<Image>();
                iconRevealLight.sprite = SubTerra.App.UI.Outpost.CoreCctvArt.Soft();
                iconRevealLight.raycastTarget = false;
                iconRevealLight.rectTransform.anchorMin = iconRevealLight.rectTransform.anchorMax = Vector2.one * 0.5f;
                iconRevealLight.rectTransform.anchoredPosition = Vector2.zero;
            }

            iconRevealRoot.gameObject.SetActive(true);
            iconRevealRoot.GetComponent<Image>().sprite = icon.sprite;
            iconRevealLight.rectTransform.sizeDelta = icon.rectTransform.rect.size
                * Mathf.Lerp(0.15f, 2.3f, UpgradeTreeTween.EaseOut(progress));
            UpgradeTreeTween.SetColor(iconRevealLight, Color.Lerp(UpgradeTreeTween.Cyan, Color.white, 0.35f),
                0.9f * UpgradeTreeTween.Pulse(progress));
        }

        private void HideIconReveal()
        {
            if (iconRevealRoot != null) iconRevealRoot.gameObject.SetActive(false);
        }

        private void Raise(SfxId id)
        {
            if (unlockCue == null)
            {
                return;
            }

            try
            {
                unlockCue(id);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        private void CaptureLockBase()
        {
            if (lockBaseCaptured || lockRoot == null)
            {
                return;
            }

            lockBase = new Vector2(0f, lockRoot.anchoredPosition.y);
            var top = FindLockPart("ShackleTop");
            var right = FindLockPart("ShackleRight");
            shackleTopBase = top != null ? top.rectTransform.anchoredPosition : Vector2.zero;
            shackleRightBase = right != null ? right.rectTransform.anchoredPosition : Vector2.zero;
            lockBaseCaptured = true;
        }

        private void ApplyLockPose(UnlockLockPose pose)
        {
            if (lockRoot == null)
            {
                return;
            }

            lockRoot.anchoredPosition = lockBase + pose.Offset;
            lockRoot.localRotation = Quaternion.Euler(0f, 0f, pose.Angle);
            lockRoot.localScale = new Vector3(pose.Scale, pose.Scale, 1f);
            var top = FindLockPart("ShackleTop");
            if (top != null)
            {
                top.rectTransform.anchoredPosition = shackleTopBase + new Vector2(0f, pose.ShackleLift);
            }

            var right = FindLockPart("ShackleRight");
            if (right != null)
            {
                right.rectTransform.anchoredPosition = shackleRightBase + new Vector2(0f, pose.ShackleLift);
            }

            for (var i = 0; i < lockParts.Length; i++)
            {
                UpgradeTreeTween.SetAlpha(lockParts[i], pose.Alpha);
            }
        }

        private Image FindLockPart(string partName)
        {
            for (var i = 0; i < lockParts.Length; i++)
            {
                if (lockParts[i] != null && lockParts[i].name == partName)
                {
                    return lockParts[i];
                }
            }

            return null;
        }
    }
}
