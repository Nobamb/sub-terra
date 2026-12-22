using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using SubTerra.App.Audio;
using SubTerra.App.Core.Data;
using SubTerra.App.Progression;
using SubTerra.App.State;
using SubTerra.App.UI.SurfaceBase;
using SubTerra.Shared;
using SubTerra.Shared.Audio;
using static SubTerra.Shared.Localization.LocalizationService;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SubTerra.App.UI.Progression
{
    /// <summary>
    /// 업그레이드 트리(왼쪽 주 영역)와 선택 항목 상세 패널(오른쪽)을 그린다.
    /// ProgressionPanelView가 서비스 결과를 넘겨 주면 표시만 갱신하고,
    /// 비용 차감·레벨·해금 판정은 ProgressionService에 둔다.
    /// 미해금 노드는 조건 문구만 노출하며 이름·아이콘·효과는 상세 패널에도 내보내지 않는다.
    /// </summary>
    public sealed class UpgradeTreeView : MonoBehaviour
    {
        private const float UnlockFlowDuration = 0.22f;
        // B-169: 여러 노드가 한꺼번에 풀리면 이 간격으로 이어서 연다.
        public const float UnlockStagger = 0.12f;
        private const float ShortageFlashDuration = 0.35f;

        [SerializeField] private RectTransform viewport;
        [SerializeField] private RectTransform content;
        [SerializeField] private Vector2 contentSize = new Vector2(1100f, 560f);
        [SerializeField] private UpgradeTreeNodeView[] nodes = Array.Empty<UpgradeTreeNodeView>();
        [SerializeField] private UpgradeTreeConnector[] connectors = Array.Empty<UpgradeTreeConnector>();

        [Header("Detail")]
        [SerializeField] private Image detailIcon;
        [SerializeField] private TMP_Text detailQuestion;
        [SerializeField] private TMP_Text detailName;
        [SerializeField] private TMP_Text detailLevel;
        [SerializeField] private TMP_Text detailDescription;
        [SerializeField] private GameObject effectGroup;
        [SerializeField] private TMP_Text effectName;
        [SerializeField] private TMP_Text effectCurrent;
        [SerializeField] private TMP_Text effectNext;
        [SerializeField] private GameObject effectArrow;
        [SerializeField] private GameObject effectNextCaption;
        [SerializeField] private GameObject costGroup;
        [SerializeField] private TMP_Text costText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text hintText;
        [SerializeField] private Button purchaseButton;
        [SerializeField] private TMP_Text purchaseLabel;
        [SerializeField] private CanvasGroup purchaseGroup;
        [SerializeField] private GameObject maxBadge;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private TMP_Text deepZoneText;

        private readonly List<UpgradeSnapshot> snapshots = new List<UpgradeSnapshot>();
        private string selectedId = string.Empty;
        private int genderVersionSeen = -1;
        private bool busy;
        private Vector2 lastViewportSize;
        private Coroutine flashRoutine;
        private float shortageFlash;
        private float fitScale = 1f;
        private float zoom = 1f;
        private float zoomTarget = 1f;
        private Vector2 pan;
        private Vector2 panTarget;
        private DeepZoneThumbnailStrip deepZoneStrip;
        private Func<bool> deepZoneRevealBlocked;

        private struct ScheduledUnlock
        {
            public string UpgradeId;
            public float StartAt;
            public bool Audible;
        }

        private readonly UpgradeUnlockRevealTracker unlockTracker = new UpgradeUnlockRevealTracker();
        private readonly List<ScheduledUnlock> unlockSchedule = new List<ScheduledUnlock>();
        private readonly List<string> pendingBuffer = new List<string>();
        private readonly SfxRepeatGate unlockCueGate = new SfxRepeatGate(UnlockRevealTimeline.SameCueSeconds);

        private const float ZoomSharpness = 14f;

        public string SelectedId => selectedId;
        public float ZoomTarget => zoomTarget;
        public Vector2 PanTarget => panTarget;
        public RectTransform Viewport => viewport;
        public RectTransform Content => content;
        public IReadOnlyList<UpgradeTreeNodeView> Nodes => nodes;
        public IReadOnlyList<UpgradeTreeConnector> Connectors => connectors;
        public bool PurchaseButtonVisible => purchaseButton != null && purchaseButton.gameObject.activeSelf;
        /// <summary>B-228 지금 살 수 있을 때만 구매 버튼 자리를 준다.</summary>
        public RectTransform PurchaseButtonRect => PurchaseButtonVisible && purchaseButton.interactable ? purchaseButton.transform as RectTransform : null;
        public UpgradeUnlockRevealTracker UnlockTracker => unlockTracker;
        public int ScheduledUnlockCount => unlockSchedule.Count;

        /// <summary>확인용: true면 LateUpdate가 해금 순서를 진행하지 않고 테스트가 TickUnlockReveal로 직접 진행한다.</summary>
        public bool ManualTick { get; set; }

        private void OnEnable()
        {
            for (var i = 0; i < nodes.Length; i++)
            {
                if (nodes[i] != null)
                {
                    nodes[i].Clicked -= OnNodeClicked;
                    nodes[i].Clicked += OnNodeClicked;
                }
            }

            lastViewportSize = Vector2.zero;
            // 다시 열 때는 기본 배율·가운데 정렬로 시작한다.
            zoom = zoomTarget = 1f;
            pan = panTarget = Vector2.zero;
            StopFlash();
            FitContent();
            ApplyZoom();
        }

        private void OnDisable()
        {
            for (var i = 0; i < nodes.Length; i++)
            {
                if (nodes[i] != null)
                {
                    nodes[i].Clicked -= OnNodeClicked;
                }
            }

            StopFlash();
            // 아직 시작 안 한 해금은 대기로 남겨 다음에 열 때 재생한다.
            unlockSchedule.Clear();
        }

        private void LateUpdate()
        {
            if (!ManualTick)
            {
                try
                {
                    TickUnlockReveal(Time.unscaledTime);
                }
                catch (Exception exception)
                {
                    unlockSchedule.Clear();
                    Debug.LogException(exception);
                }
            }

            SyncGenderIcons();
            FitContent();
            if (!Mathf.Approximately(zoom, zoomTarget) || pan != panTarget)
            {
                var k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * ZoomSharpness);
                zoom = Mathf.Abs(zoomTarget - zoom) < 0.001f ? zoomTarget : Mathf.Lerp(zoom, zoomTarget, k);
                pan = (panTarget - pan).sqrMagnitude < 0.01f ? panTarget : Vector2.Lerp(pan, panTarget, k);
                ApplyZoom();
            }
        }

        // 패널 크기가 달라도 트리가 잘리지 않고 읽히도록 균일 비율로 맞춘다.
        private void FitContent()
        {
            if (viewport == null || content == null || contentSize.x <= 0f || contentSize.y <= 0f)
            {
                return;
            }

            var size = viewport.rect.size;
            if (size == lastViewportSize || size.x <= 1f || size.y <= 1f)
            {
                return;
            }

            lastViewportSize = size;
            fitScale = Mathf.Clamp(Mathf.Min(size.x / contentSize.x, size.y / contentSize.y), 0.4f, 1.3f);
            panTarget = UpgradeTreeZoom.ClampPan(panTarget, contentSize, fitScale * zoomTarget, size);
            pan = UpgradeTreeZoom.ClampPan(pan, contentSize, fitScale * zoom, size);
            ApplyZoom();
        }

        /// <summary>
        /// prompt-B 118-1: 업그레이드 창 위에서 위로 스크롤하면 확대, 아래로 스크롤하면 축소한다.
        /// 포인터가 트리 영역 안이면 그 지점을 기준으로, 밖이면 현재 화면 가운데를 기준으로 배율을 바꾼다.
        /// </summary>
        public void HandleScroll(Vector2 screenPosition, float scrollY, Camera eventCamera)
        {
            if (viewport == null || content == null || Mathf.Approximately(scrollY, 0f))
            {
                return;
            }

            FitContent();
            var next = UpgradeTreeZoom.NextZoom(zoomTarget, scrollY);
            if (Mathf.Approximately(next, zoomTarget))
            {
                return;
            }

            var pivot = Vector2.zero;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, screenPosition, eventCamera, out var local)
                && viewport.rect.Contains(local))
            {
                pivot = local - viewport.rect.center;
            }

            var moved = UpgradeTreeZoom.PanAround(panTarget, fitScale * zoomTarget, fitScale * next, pivot);
            zoomTarget = next;
            panTarget = UpgradeTreeZoom.ClampPan(moved, contentSize, fitScale * zoomTarget, viewport.rect.size);
        }

        /// <summary>보간 없이 현재 목표 배율·위치로 즉시 맞춘다(창 크기 변경 직후, 테스트용).</summary>
        public void SnapLayout()
        {
            lastViewportSize = Vector2.zero;
            FitContent();
            zoom = zoomTarget;
            pan = panTarget;
            ApplyZoom();
        }

        private void ApplyZoom()
        {
            if (content == null)
            {
                return;
            }

            var scale = fitScale * zoom;
            content.localScale = new Vector3(scale, scale, 1f);
            content.anchoredPosition = pan;
        }

        public UpgradeTreeNodeView FindNode(string upgradeId)
        {
            if (string.IsNullOrEmpty(upgradeId))
            {
                return null;
            }

            for (var i = 0; i < nodes.Length; i++)
            {
                if (nodes[i] != null && nodes[i].UpgradeId == upgradeId)
                {
                    return nodes[i];
                }
            }

            return null;
        }

        public UpgradeTreeConnector FindConnectorToChild(string childId)
        {
            for (var i = 0; i < connectors.Length; i++)
            {
                if (connectors[i] != null && connectors[i].ChildId == childId)
                {
                    return connectors[i];
                }
            }

            return null;
        }

        public void Render(IReadOnlyList<UpgradeSnapshot> upgrades)
        {
            SetText(effectGroup?.transform.Find("CurrentCaption")?.GetComponent<TMP_Text>(), Get("upgrade.ui.current"));
            SetText(effectNextCaption?.GetComponent<TMP_Text>(), Get("upgrade.ui.next"));
            SetText(costGroup?.transform.Find("CostTitle")?.GetComponent<TMP_Text>(), Get("upgrade.ui.required_materials"));
            SetText(maxBadge?.transform.Find("Label")?.GetComponent<TMP_Text>(), Get("upgrade.ui.max_level_reached"));
            snapshots.Clear();
            if (upgrades != null)
            {
                for (var i = 0; i < upgrades.Count; i++)
                {
                    snapshots.Add(upgrades[i]);
                }
            }

            for (var i = 0; i < nodes.Length; i++)
            {
                var node = nodes[i];
                if (node == null)
                {
                    continue;
                }

                var found = false;
                for (var s = 0; s < snapshots.Count; s++)
                {
                    if (snapshots[s].UpgradeId == node.UpgradeId)
                    {
                        // B-169: 그린 뒤 잠김 → 풀림이 된 노드는 해금 연출까지 블라인드·자물쇠를 유지한다.
                        node.SetRevealPending(unlockTracker.Observe(node.UpgradeId, snapshots[s].IsUnlocked));
                        node.Apply(snapshots[s]);
                        found = true;
                        break;
                    }
                }

                node.gameObject.SetActive(found);
            }

            for (var i = 0; i < connectors.Length; i++)
            {
                var connector = connectors[i];
                if (connector == null)
                {
                    continue;
                }

                var child = FindSnapshot(connector.ChildId);
                connector.SetChildUnlocked(child.HasValue && child.Value.IsUnlocked);
            }
        }

        private UpgradeSnapshot? FindSnapshot(string upgradeId)
        {
            for (var i = 0; i < snapshots.Count; i++)
            {
                if (snapshots[i].UpgradeId == upgradeId)
                {
                    return snapshots[i];
                }
            }

            return null;
        }

        public void SetBusy(bool value)
        {
            busy = value;
        }

        public void SetMessage(string message)
        {
            if (messageText != null)
            {
                messageText.text = message ?? string.Empty;
            }
        }

        public void SetDeepZoneStatus(ZoneAccessResult access)
        {
            SetDeepZoneStatus(access, Resources.Load<DeepZoneDisplaySettings>(DeepZoneDisplaySettings.ResourcePath));
        }

        /// <summary>
        /// B-155: 심층 구역 칸을 레벨별 썸네일로 그린다. 설정이 없으면 기존 글자 안내로 대체한다.
        /// 해금 연출은 해금 창이 닫힌 뒤 한 번만 재생된다(DeepZoneRevealBlocked).
        /// </summary>
        public void SetDeepZoneStatus(ZoneAccessResult access, DeepZoneDisplaySettings settings)
        {
            try
            {
                EnsureDeepZoneText();
                if (deepZoneText == null)
                {
                    return;
                }

                deepZoneText.gameObject.SetActive(true);
                var useThumbnails = settings != null && settings.Levels.Count > 0 && deepZoneStrip != null;
                LayoutDeepZoneLabel(useThumbnails);
                if (!useThumbnails)
                {
                    if (deepZoneStrip != null)
                    {
                        deepZoneStrip.gameObject.SetActive(false);
                    }

                    deepZoneText.text = DeepZoneDisplaySettings.Describe(access, compact: true);
                    return;
                }

                deepZoneStrip.gameObject.SetActive(true);
                deepZoneStrip.RevealBlocked = deepZoneRevealBlocked;
                deepZoneText.text = settings.BuildSummary(access);
                deepZoneStrip.Apply(settings, access);
            }
            catch (Exception exception)
            {
                Debug.LogError("[SubTerra] 심층 구역 썸네일 표시 실패: " + exception);
            }
        }

        /// <summary>해금 창이 보이는 동안 true를 돌려주는 조회. ProgressionPanelView가 넘긴다.</summary>
        public Func<bool> DeepZoneRevealBlocked
        {
            get => deepZoneRevealBlocked;
            set
            {
                deepZoneRevealBlocked = value;
                if (deepZoneStrip != null)
                {
                    deepZoneStrip.RevealBlocked = value;
                }
            }
        }

        public DeepZoneThumbnailStrip DeepZoneThumbnails => deepZoneStrip;
        public TMP_Text DeepZoneSummary => deepZoneText;

        private void EnsureDeepZoneText()
        {
            if (deepZoneText != null || viewport == null || viewport.parent == null || detailName == null)
            {
                return;
            }

            // 기존 프리팹도 빌더 재실행 없이 같은 안내를 갖도록 하며 트리와 공간을 나눈다.
            // 윗줄 요약 약 22 + 썸네일 약 110.
            const float height = 140f;
            var panel = new GameObject("DeepZoneStatus", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(viewport.parent, false);
            var rect = (RectTransform)panel.transform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.offsetMin = viewport.offsetMin;
            rect.offsetMax = new Vector2(viewport.offsetMax.x, viewport.offsetMin.y + height);
            var background = panel.GetComponent<Image>();
            background.color = new Color(0.015f, 0.04f, 0.055f, 0.9f);
            background.raycastTarget = false;
            viewport.offsetMin += new Vector2(0f, height + 8f);
            lastViewportSize = Vector2.zero;

            var label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            label.transform.SetParent(rect, false);
            deepZoneText = label.GetComponent<TextMeshProUGUI>();
            deepZoneText.font = detailName.font;
            deepZoneText.fontSize = 18f;
            deepZoneText.enableAutoSizing = true;
            deepZoneText.fontSizeMin = 11f;
            deepZoneText.fontSizeMax = 18f;
            deepZoneText.color = detailName.color;
            deepZoneText.alignment = TextAlignmentOptions.MidlineLeft;
            deepZoneText.raycastTarget = false;

            deepZoneStrip = DeepZoneThumbnailStrip.Create(rect, detailName.font);
            var stripRect = (RectTransform)deepZoneStrip.transform;
            stripRect.anchorMin = Vector2.zero;
            stripRect.anchorMax = Vector2.one;
            stripRect.offsetMin = new Vector2(8f, 6f);
            stripRect.offsetMax = new Vector2(-8f, -28f);
            deepZoneStrip.RevealBlocked = deepZoneRevealBlocked;
        }

        // 썸네일이 있으면 윗줄 한 줄 요약, 없으면 칸 전체에 기존 글자 안내.
        private void LayoutDeepZoneLabel(bool summaryOnly)
        {
            var labelRect = deepZoneText.rectTransform;
            if (summaryOnly)
            {
                labelRect.anchorMin = new Vector2(0f, 1f);
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = new Vector2(12f, -26f);
                labelRect.offsetMax = new Vector2(-12f, -4f);
                return;
            }

            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(12f, 4f);
            labelRect.offsetMax = new Vector2(-12f, -4f);
        }

        // B-216: 창이 열린 채 성별이 바뀌면(디버그 gender 포함) 노드와 상세 아이콘을 바로 다시 붙인다.
        public void SyncGenderIcons()
        {
            var version = PlayerGenderPresentation.Version;
            if (version == genderVersionSeen)
            {
                return;
            }

            genderVersionSeen = version;
            for (var i = 0; i < nodes.Length; i++)
            {
                if (nodes[i] != null)
                {
                    nodes[i].ApplyGenderIcon();
                }
            }

            if (detailIcon != null && detailIcon.gameObject.activeSelf && !string.IsNullOrEmpty(selectedId))
            {
                var node = FindNode(selectedId);
                var sprite = node != null ? node.IconSprite : null;
                if (sprite != null)
                {
                    detailIcon.sprite = sprite;
                }
            }
        }

        // ---------- 상세 패널 ----------

        public void ShowDetail(UpgradeSnapshot upgrade)
        {
            if (selectedId != upgrade.UpgradeId)
            {
                SetMessage(string.Empty);
            }

            selectedId = upgrade.UpgradeId;
            for (var i = 0; i < nodes.Length; i++)
            {
                if (nodes[i] != null)
                {
                    nodes[i].SetSelected(nodes[i].UpgradeId == selectedId);
                }
            }

            StopFlash();
            if (!upgrade.IsUnlocked)
            {
                ShowLockedDetail(upgrade);
            }
            else
            {
                ShowUnlockedDetail(upgrade);
            }
        }

        // 미해금: 이름·아이콘·효과·설명을 모두 숨기고 해금 조건만 안내한다.
        private void ShowLockedDetail(UpgradeSnapshot upgrade)
        {
            SetActive(detailIcon, false);
            SetActive(detailQuestion, true);
            SetText(detailName, "???");
            SetText(detailLevel, string.Empty);
            SetText(detailDescription, Get("upgrade.ui.this_upgrade_locked"));
            SetActive(effectGroup, false);
            SetActive(costGroup, false);
            SetActive(maxBadge, false);
            SetText(statusText, Get("upgrade.ui.locked"));
            SetColor(statusText, UpgradeTreeTween.TextDim);
            SetText(hintText, upgrade.LockedReason);
            SetPurchaseVisible(false);
        }

        private void ShowUnlockedDetail(UpgradeSnapshot upgrade)
        {
            var node = FindNode(upgrade.UpgradeId);
            var sprite = node != null ? node.IconSprite : null;
            if (detailIcon != null)
            {
                // 잠금 상세가 오브젝트를 꺼 둔 채 남지 않도록 다시 켠다.
                detailIcon.gameObject.SetActive(true);
                detailIcon.sprite = sprite;
                detailIcon.enabled = sprite != null;
            }

            SetActive(detailQuestion, false);
            SetText(detailName, ItemDisplayNames.LocalizedUpgrade(upgrade.UpgradeId, upgrade.DisplayName));
            SetText(detailLevel, "Lv." + upgrade.CurrentLevel + " / " + upgrade.MaximumLevel);

            var description = ItemDisplayNames.UpgradeDescription(upgrade.UpgradeId);
            var unlockNote = ItemDisplayNames.UpgradeUnlockDescription(upgrade.UpgradeId, upgrade.CurrentLevel);
            SetText(detailDescription, string.IsNullOrEmpty(unlockNote) ? description : description + "\n" + unlockNote);

            BuildEffect(upgrade);
            BuildCost(upgrade);

            var maxed = upgrade.IsMaximumLevel;
            SetActive(maxBadge, maxed);
            SetActive(costGroup, !maxed);
            if (maxed)
            {
                SetText(statusText, string.Empty);
                SetText(hintText, string.Empty);
                SetPurchaseVisible(false);
                return;
            }

            if (upgrade.CanAffordNextLevel)
            {
                SetText(statusText, Get("upgrade.ui.available"));
                SetColor(statusText, UpgradeTreeTween.Cyan);
            }
            else
            {
                SetText(statusText, Get("upgrade.ui.need_materials"));
                SetColor(statusText, UpgradeTreeTween.Warning);
            }

            SetText(hintText, BuildHint(upgrade));
            SetPurchaseVisible(true);
            if (purchaseLabel != null)
            {
                purchaseLabel.text = upgrade.CanAffordNextLevel ? Get("upgrade.ui.upgrade") : Get("upgrade.ui.need_materials");
            }

            if (purchaseGroup != null)
            {
                // 부족 상태도 눌러서 실패 피드백을 받을 수 있게 interactable은 유지하고 시각만 낮춘다.
                purchaseGroup.alpha = upgrade.CanAffordNextLevel ? 1f : 0.55f;
            }

            if (purchaseButton != null)
            {
                purchaseButton.interactable = !busy;
            }
        }

        private string BuildHint(UpgradeSnapshot upgrade)
        {
            var builder = new StringBuilder();
            if (upgrade.NextCostShortages.Count > 0)
            {
                for (var i = 0; i < upgrade.NextCostShortages.Count; i++)
                {
                    var shortage = upgrade.NextCostShortages[i];
                    if (builder.Length > 0)
                    {
                        builder.Append(" · ");
                    }

                    builder.AppendFormat(Get("upgrade.ui.short"), ItemName(shortage.ItemId), shortage.Quantity);
                }
            }

            // 드릴 속도: 다음 레벨에서 몇 개가 열리는지만 알려 준다(이름은 공개하지 않는다).
            var opens = CountOpensAtNextLevel(upgrade);
            if (opens > 0)
            {
                if (builder.Length > 0)
                {
                    builder.Append('\n');
                }

                builder.AppendFormat(Get("upgrade.ui.lv_unlocks_adjacent_upgrades"),
                    upgrade.CurrentLevel + 1, opens);
            }

            return builder.ToString();
        }

        private int CountOpensAtNextLevel(UpgradeSnapshot upgrade)
        {
            var count = 0;
            for (var i = 0; i < snapshots.Count; i++)
            {
                var other = snapshots[i];
                if (!other.IsUnlocked
                    && other.UnlockRequirementUpgradeId == upgrade.UpgradeId
                    && other.UnlockRequiredLevel == upgrade.CurrentLevel + 1)
                {
                    count++;
                }
            }

            return count;
        }

        private void BuildEffect(UpgradeSnapshot upgrade)
        {
            SetActive(effectGroup, true);
            var maxed = upgrade.IsMaximumLevel;
            if (upgrade.UpgradeId == DataIds.Upgrades.CargoYield)
            {
                SetText(effectName, Get("upgrade.ui.bonus_mining_yield"));
                SetText(effectCurrent, FormatYield(upgrade.CurrentMiningYieldBonuses));
                SetText(effectNext, maxed ? string.Empty : FormatYield(upgrade.NextMiningYieldBonuses));
            }
            else
            {
                SetText(effectName, UpgradeEffectFormatter.EffectName(upgrade.UpgradeId));
                SetText(
                    effectCurrent,
                    UpgradeEffectFormatter.FormatValue(upgrade.UpgradeId, upgrade.CurrentEffectValue));
                SetText(
                    effectNext,
                    maxed ? string.Empty : UpgradeEffectFormatter.FormatValue(upgrade.UpgradeId, upgrade.NextEffectValue));
            }

            SetActive(effectArrow, !maxed);
            SetActive(effectNextCaption, !maxed);
            SetActive(effectNext, !maxed);
        }

        private static string FormatYield(IReadOnlyList<MineralBonusEntry> bonuses)
        {
            var builder = new StringBuilder();
            if (bonuses != null)
            {
                for (var i = 0; i < bonuses.Count; i++)
                {
                    var entry = bonuses[i];
                    if (entry == null || entry.Quantity <= 0)
                    {
                        continue;
                    }

                    if (builder.Length > 0)
                    {
                        builder.Append('\n');
                    }

                    builder.Append(ItemDisplayNames.LocalizedMineral(entry.MineralId)).Append(" +").Append(entry.Quantity);
                }
            }

            return builder.Length > 0 ? builder.ToString() : Get("upgrade.ui.none");
        }

        private void BuildCost(UpgradeSnapshot upgrade)
        {
            if (costText == null)
            {
                return;
            }

            var builder = new StringBuilder();
            for (var i = 0; i < upgrade.NextCosts.Count; i++)
            {
                var cost = upgrade.NextCosts[i];
                if (builder.Length > 0)
                {
                    builder.Append('\n');
                }

                var missing = MissingOf(upgrade, cost.ItemId);
                if (missing > 0)
                {
                    builder.Append("<color=#FF6B52>")
                        .Append(ItemName(cost.ItemId)).Append(" ×").Append(cost.Quantity)
                        .AppendFormat(Get("upgrade.ui.short_suffix"), missing).Append("</color>");
                }
                else
                {
                    builder.Append(ItemName(cost.ItemId)).Append(" ×").Append(cost.Quantity);
                }
            }

            costText.text = builder.Length > 0 ? builder.ToString() : Get("upgrade.ui.none");
            costText.color = UpgradeTreeTween.TextMain;
        }

        private static int MissingOf(UpgradeSnapshot upgrade, string itemId)
        {
            for (var i = 0; i < upgrade.NextCostShortages.Count; i++)
            {
                if (upgrade.NextCostShortages[i].ItemId == itemId)
                {
                    return upgrade.NextCostShortages[i].Quantity;
                }
            }

            return 0;
        }

        private static string ItemName(string itemId)
        {
            return itemId == DataIds.Currency.Gold ? Get("upgrade.ui.gold") : ItemDisplayNames.LocalizedMineral(itemId);
        }

        private void SetPurchaseVisible(bool visible)
        {
            if (purchaseButton != null)
            {
                purchaseButton.gameObject.SetActive(visible);
            }
        }

        // ---------- 구매 결과 연출 ----------

        /// <summary>서비스가 확정한 결과만 연출한다. 실패는 흔들림, 성공은 레벨업/해금.</summary>
        public void PlayPurchaseFeedback(ProgressionPurchaseResult result)
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            var node = FindNode(result.UpgradeId);
            if (result.IsSuccess)
            {
                // B-168: 레벨업 한 번. 새로 풀린 노드 소리는 B-169.
                SfxPlayer.Play(SfxId.UpgradeLevelUp);
                if (node != null)
                {
                    node.PlayLevelUp();
                }

                // 새로 풀린 노드는 Render가 해금 대기로 잡아 두고 TickUnlockReveal이 이어서 재생한다.
                // 두 번 재생하지 않도록 여기서는 부르지 않는다.
                return;
            }

            if (result.Status == ProgressionPurchaseStatus.InsufficientResources
                || result.Status == ProgressionPurchaseStatus.Locked)
            {
                if (node != null)
                {
                    node.PlayShake();
                }

                // B-168: 노드 흔들림과 같은 프레임. 자원 부족은 시설 설치와 같은 "띵-딩", 잠김은 "부-".
                FailureFeedback.Play(ResolvePurchaseFailureSfx(result.Status), UpgradePurchaseFailureKey);

                if (result.Status == ProgressionPurchaseStatus.InsufficientResources)
                {
                    FlashShortage();
                }
            }
        }

        public const string UpgradePurchaseFailureKey = "upgrade.purchase";

        // ---------- B-169 노드 해금 순서 ----------

        /// <summary>창이 보이고 업그레이드 창 열기·닫기 연출 중이 아닐 때만 해금 연출을 시작한다.</summary>
        public bool CanStartUnlockReveal => isActiveAndEnabled && !UpgradeWindowMotion.IsTransitioningFor(transform);

        /// <summary>
        /// 해금 대기 노드를 커넥터 흐름 뒤 0.12초 간격으로 이어서 연다. 소리는 처음 3개 노드만, 같은 소리는 0.1초 안에 한 번.
        /// 창이 닫히거나 열기·닫기 연출이 시작되면 아직 시작 안 한 노드는 대기로 남는다.
        /// </summary>
        public void TickUnlockReveal(float now)
        {
            if (!CanStartUnlockReveal)
            {
                unlockSchedule.Clear();
                return;
            }

            if (unlockSchedule.Count == 0)
            {
                if (!unlockTracker.HasPending)
                {
                    return;
                }

                ScheduleUnlocks(now);
            }

            for (var i = 0; i < unlockSchedule.Count; i++)
            {
                var entry = unlockSchedule[i];
                if (now < entry.StartAt)
                {
                    continue;
                }

                unlockSchedule.RemoveAt(i);
                i--;
                unlockTracker.MarkStarted(entry.UpgradeId);
                var node = FindNode(entry.UpgradeId);
                if (node != null)
                {
                    node.BeginUnlock(entry.Audible ? CueSink(entry.StartAt) : null);
                }
            }
        }

        private void ScheduleUnlocks(float now)
        {
            pendingBuffer.Clear();
            pendingBuffer.AddRange(unlockTracker.Pending);
            var order = 0;
            for (var i = 0; i < pendingBuffer.Count; i++)
            {
                var id = pendingBuffer[i];
                var node = FindNode(id);
                if (node == null || !node.isActiveAndEnabled)
                {
                    // 그릴 노드가 없으면 대기를 지운다.
                    unlockTracker.MarkStarted(id);
                    continue;
                }

                var connector = FindConnectorToChild(id);
                if (connector != null)
                {
                    connector.PlayFlow(UnlockFlowDuration);
                }

                unlockSchedule.Add(new ScheduledUnlock
                {
                    UpgradeId = id,
                    StartAt = now + UnlockFlowDuration + UnlockStagger * order,
                    Audible = order < UnlockRevealTimeline.MaxAudibleNodes
                });
                order++;
            }
        }

        // 같은 소리 0.1초 제한은 프레임 시각이 아니라 예정된 시간표 시각으로 판정한다.
        // 프레임 경계 때문에 0.12초 간격 노드가 0.1초 안으로 붙어 소리가 빠지지 않게 한다.
        private Action<SfxId> CueSink(float startAt)
        {
            return id => unlockCueGate.TryPlay(id, startAt + UnlockRevealTimeline.CueTime(id) * UpgradeTreeNodeView.UnlockDuration);
        }

        /// <summary>불러오기·다시 묶은 직후. 다음 그리기를 첫 그리기로 보고 연출 없이 그린다.</summary>
        public void ResetUnlockReveal()
        {
            unlockTracker.Reset();
            unlockSchedule.Clear();
            for (var i = 0; i < nodes.Length; i++)
            {
                if (nodes[i] != null)
                {
                    nodes[i].SetRevealPending(false);
                }
            }
        }

        public static SfxId ResolvePurchaseFailureSfx(ProgressionPurchaseStatus status)
        {
            switch (status)
            {
                case ProgressionPurchaseStatus.InsufficientResources:
                    return SfxId.BuildFailResource;
                case ProgressionPurchaseStatus.Locked:
                    return SfxId.BuildFailBlocked;
                default:
                    return SfxId.None;
            }
        }

        private void FlashShortage()
        {
            if (costText == null && statusText == null)
            {
                return;
            }

            StopFlash();
            flashRoutine = StartCoroutine(FlashRoutine());
        }

        private IEnumerator FlashRoutine()
        {
            yield return UpgradeTreeTween.Run(ShortageFlashDuration, t =>
            {
                shortageFlash = 1f - t;
                if (costText != null)
                {
                    costText.color = Color.Lerp(UpgradeTreeTween.TextMain, UpgradeTreeTween.Warning, shortageFlash);
                }

                if (statusText != null)
                {
                    var pop = 1f + 0.12f * shortageFlash;
                    statusText.rectTransform.localScale = new Vector3(pop, pop, 1f);
                }
            });
            ResetFlash();
            flashRoutine = null;
        }

        private void StopFlash()
        {
            if (flashRoutine != null)
            {
                StopCoroutine(flashRoutine);
                flashRoutine = null;
            }

            ResetFlash();
        }

        private void ResetFlash()
        {
            shortageFlash = 0f;
            if (costText != null)
            {
                costText.color = UpgradeTreeTween.TextMain;
            }

            if (statusText != null)
            {
                statusText.rectTransform.localScale = Vector3.one;
            }
        }

        // ---------- 보조 ----------

        private void OnNodeClicked(string upgradeId)
        {
            var owner = GetComponentInParent<ProgressionPanelView>(true);
            if (owner != null)
            {
                owner.SelectUpgradeEntry(upgradeId);
            }
        }

        private static void SetText(TMP_Text label, string text)
        {
            if (label != null)
            {
                label.text = text ?? string.Empty;
            }
        }

        private static void SetColor(TMP_Text label, Color color)
        {
            if (label != null)
            {
                label.color = color;
            }
        }

        private static void SetActive(Component component, bool active)
        {
            if (component != null)
            {
                component.gameObject.SetActive(active);
            }
        }

        private static void SetActive(GameObject target, bool active)
        {
            if (target != null)
            {
                target.SetActive(active);
            }
        }
    }
}
