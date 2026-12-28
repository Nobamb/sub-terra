using System.Collections.Generic;
using SubTerra.App.Core.Data;
using SubTerra.App.Progression;
using SubTerra.App.Save;
using SubTerra.App.State;
using SubTerra.App.Tutorial;
using SubTerra.App.UI;
using SubTerra.App.UI.Building;
using SubTerra.App.UI.EmergencyEscape;
using SubTerra.App.UI.HUD;
using SubTerra.App.UI.Outpost;
using SubTerra.App.UI.Progression;
using SubTerra.App.UI.QuitConfirm;
using SubTerra.App.UI.SurfaceBase;
using SubTerra.App.UI.Tutorial;
using SubTerra.Gameplay.Building;
using SubTerra.Gameplay.Hazards;
using SubTerra.Gameplay.Mining;
using SubTerra.Gameplay.Player;
using SubTerra.Shared;
using UnityEngine;

namespace SubTerra.App.Integration
{
    /// <summary>
    /// B-228 광산의 튜토리얼 안내. 진행 중인 퀘스트의 현재 단계와 대상 위치를 읽어 스포트라이트·조작키·건설 버튼 강조에 넘긴다.
    /// 게임 상태는 읽기만 하고 입력·시간·진행을 바꾸지 않는다.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class TutorialHintRuntimeController : MonoBehaviour
    {
        private const float SearchInterval = 0.25f;
        // GameplayEventBridge의 시설 상호작용 거리와 같은 값.
        private const float FacilityInteractionRange = 2f;
        private const int SearchRadius = 90;

        private readonly List<Rect> rects = new List<Rect>();
        private readonly List<RectTransform> entries = new List<RectTransform>();
        private readonly List<UpgradeTreeNodeView> upgradeNodes = new List<UpgradeTreeNodeView>();

        private IntegrationRuntimeBinder binder;
        private TutorialDirectorBinder tutorial;
        private MiningSystem mining;
        private PlayerMovement player;
        private BuildingPlacementSystem placement;
        private GameplayBuildingPlacementBridge placementBridge;
        private OutpostPanelBinder outpostPanel;
        private EmergencyRescueRuntimeController rescue;
        private RunFailureRuntimeController runFailure;
        private PlayerMiningController playerMining;
        private ElevatorController elevator;
        private GasHazardSystem gas;
        private BuildingMenuView buildingMenu;
        private HudPanelChromeController chrome;
        private PanelToggleController panels;
        private UpgradeTreeView upgradeTree;
        private GameplaySideMenuController sideMenu;
        private BasicHudView hud;
        private EmergencyEscapePanelBinder escapePanel;
        private EmergencyEscapePortalRuntimeBridge escapeBridge;
        private GameState gameState;
        private ProgressionService progression;
        private TutorialHintOverlay overlay;

        private string searchedObjectiveId = string.Empty;
        private string shownHighlight = string.Empty;
        private float nextSearchAt;
        private bool hasCell;
        private Vector3Int targetCell;
        private BuildingInstance facility;
        private BuildingInstance core;
        private int sortingOrder;

        public TutorialHintOverlay Overlay => overlay;
        public TutorialHintStep CurrentStep { get; private set; }
        public string HighlightedBuildingId => shownHighlight;

        public void Bind(
            IntegrationRuntimeBinder owner,
            TutorialDirectorBinder tutorialBinder,
            MiningSystem miningSystem,
            PlayerMovement playerMovement,
            BuildingPlacementSystem placementSystem,
            GameplayBuildingPlacementBridge bridge,
            OutpostPanelBinder outpostBinder,
            EmergencyRescueRuntimeController rescueController,
            RunFailureRuntimeController failureController,
            GameState state,
            ProgressionService progressionService)
        {
            binder = owner;
            tutorial = tutorialBinder;
            mining = miningSystem;
            player = playerMovement;
            placement = placementSystem;
            placementBridge = bridge;
            outpostPanel = outpostBinder;
            rescue = rescueController;
            runFailure = failureController;
            gameState = state;
            progression = progressionService;
            playerMining = Find<PlayerMiningController>();
            elevator = Find<ElevatorController>();
            gas = Find<GasHazardSystem>();
            buildingMenu = Find<BuildingMenuView>();
            chrome = Find<HudPanelChromeController>();
            panels = Find<PanelToggleController>();
            upgradeTree = Find<UpgradeTreeView>();
            sideMenu = Find<GameplaySideMenuController>();
            hud = Find<BasicHudView>();
            escapePanel = Find<EmergencyEscapePanelBinder>();
            escapeBridge = Find<EmergencyEscapePortalRuntimeBridge>();
            if (overlay == null)
            {
                overlay = TutorialHintOverlay.Create(null, FacilityProximityLabelController.ResolveKoreanFont());
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(overlay.gameObject, gameObject.scene);
            }
        }

        private static T Find<T>() where T : Object => FindFirstObjectByType<T>(FindObjectsInactive.Include);

        private void LateUpdate()
        {
            CurrentStep = null;
            if (overlay == null) return;
            var director = tutorial != null && tutorial.IsBound ? tutorial.Director : null;
            var hint = director != null && binder != null && binder.IsUiActivated
                ? TutorialHintCatalog.ResolveActive(
                    director.CurrentObjectiveId, director.IsDemoComplete, AccessibilityPreferences.ShowTutorialHints)
                : null;
            if (hint == null)
            {
                SetHighlight(string.Empty);
                overlay.Hide();
                return;
            }

            Search(hint, director);
            var state = ReadState(hint, director);
            // B-230: 대화 중에는 건설 버튼 강조도 숨긴다.
            SetHighlight(TutorialDialogueController.IsBlocking
                ? string.Empty : TutorialHintCatalog.ResolveHighlight(hint, state));

            var step = TutorialHintCatalog.ResolveStep(hint, state);
            rects.Clear();
            sortingOrder = UiLayerPriority.TutorialSpotlight;
            if (step == null || IsBlocked() || !CollectTargets(step, hint, director) || rects.Count == 0)
            {
                overlay.Hide();
                return;
            }

            CurrentStep = step;
            overlay.Show(rects, step.Actions, sortingOrder);
        }

        private void OnDisable()
        {
            SetHighlight(string.Empty);
            if (overlay != null) overlay.Hide();
        }

        private void OnDestroy()
        {
            if (overlay != null) Destroy(overlay.gameObject);
        }

        private void SetHighlight(string buildingId)
        {
            if (shownHighlight == buildingId || buildingMenu == null) return;
            shownHighlight = buildingId;
            buildingMenu.SetTutorialHighlight(buildingId);
        }

        // ---------- 숨김 조건 ----------

        private bool IsBlocked()
        {
            if (TutorialDialogueController.IsBlocking) return true;
            var quest = tutorial.Presenter;
            if (quest == null || quest.IsGuidanceOpen || quest.IsDetailsOpen || quest.IsCapacityOpen
                || quest.IsDumpOpen || quest.IsClaimOpen) return true;
            if (ControlPreferences.IsSettingsOpen || QuitConfirmFlow.IsBlockingInput || UiPauseGate.IsDebugTerminalOpen
                || UiPauseGate.IsHeldBy(UiPauseGate.MineGuide) || UiPauseGate.IsHeldBy(UiPauseGate.MineSettings)) return true;
            if (rescue != null && (rescue.IsPanelOpen || rescue.IsWarping)) return true;
            if (escapeBridge != null && escapeBridge.IsWarping) return true;
            if (runFailure != null && runFailure.IsHandling) return true;
            return elevator != null && elevator.IsRiding;
        }

        // ---------- 상태 ----------

        private TutorialHintState ReadState(TutorialHint hint, DemoObjectiveDirector director)
        {
            var state = TutorialHintState.None;
            if (hasCell && IsInReach(targetCell)) state |= TutorialHintState.OreInReach;
            if (panels != null && panels.IsVisible(RuntimePanelId.Upgrade)) state |= TutorialHintState.UpgradeWindowOpen;
            if (elevator != null && elevator.HasRider) state |= TutorialHintState.InsideElevator;
            if (chrome != null && chrome.IsBuildingMenuOpen) state |= TutorialHintState.BuildMenuOpen;
            if (placement != null && !placement.IsMoving && placement.Selection != null
                && placement.Selection.BuildingId == hint.BuildingId) state |= TutorialHintState.FacilitySelected;
            if (gameState != null && gameState.Run != null
                && gameState.Run.Depth >= DemoObjectiveDirector.MinimumLightDepth) state |= TutorialHintState.DepthReached;
            if (director.IsQuestGasReleased) state |= TutorialHintState.GasReleased;
            if (IsFacilityReady(director)) state |= TutorialHintState.FacilityReady;
            if (IsFacilityInRange()) state |= TutorialHintState.FacilityInRange;
            if (IsFacilityWindowOpen(director.CurrentObjectiveId)) state |= TutorialHintState.FacilityWindowOpen;
            return state;
        }

        // 17·18번은 예전에 지은 시설도 완료로 인정되므로 월드에서 찾고, 나머지는 완료 판정과 같은 값을 쓴다.
        private bool IsFacilityReady(DemoObjectiveDirector director)
        {
            switch (director.CurrentObjectiveId)
            {
                case DemoObjectiveIds.SellAtSettlement:
                case DemoObjectiveIds.EmergencyEscapeReturn:
                    return facility != null;
                default:
                    return director.IsQuestFacilityPlaced;
            }
        }

        private bool IsFacilityInRange()
        {
            if (facility == null || player == null) return false;
            if (facility.GetComponent<EmergencyEscapePortal>() != null)
                return EmergencyEscapePortal.IsPortalTarget(facility, player);
            return ((Vector2)facility.transform.position - player.Position).sqrMagnitude
                <= FacilityInteractionRange * FacilityInteractionRange;
        }

        private bool IsFacilityWindowOpen(string objectiveId)
        {
            var view = outpostPanel != null ? outpostPanel.View : null;
            switch (objectiveId)
            {
                case DemoObjectiveIds.StoreMineral:
                    return view != null && view.StoragePopup != null && view.StoragePopup.IsOpen;
                case DemoObjectiveIds.SellAtSettlement:
                    return view != null && view.SellPopup != null && view.SellPopup.IsOpen;
                case DemoObjectiveIds.EmergencyEscapeReturn:
                    return escapePanel != null && escapePanel.IsOpen;
                default:
                    return false;
            }
        }

        // Enter가 실제로 그 칸을 캘 때만 '앞'으로 본다. 발밑처럼 닿기만 하는 칸에서 Enter를 누르면 옆 칸이 캐진다.
        // 방향키·WASD 채굴 방식은 방향을 골라 캐므로 상하좌우로 닿으면 된다.
        private bool IsInReach(Vector3Int cell)
        {
            if (playerMining == null) return false;
            if (playerMining.TryResolveReticleCell(out var aimed) && aimed == cell) return true;
            var offset = cell - mining.ForegroundTilemap.WorldToCell(player.Position);
            return ControlPreferences.Scheme != ControlScheme.Classic && Mathf.Abs(offset.x) + Mathf.Abs(offset.y) == 1
                && mining.TryGetPointerTarget(CellBounds(cell).center, player.Position, false, playerMining.Reach, out var resolved)
                && resolved == cell;
        }

        // ---------- 월드 찾기 ----------

        private void Search(TutorialHint hint, DemoObjectiveDirector director)
        {
            if (searchedObjectiveId != hint.ObjectiveId)
            {
                searchedObjectiveId = hint.ObjectiveId;
                nextSearchAt = 0f;
                hasCell = false;
                facility = core = null;
            }

            if (Time.unscaledTime < nextSearchAt || mining == null || mining.ForegroundTilemap == null || player == null) return;
            nextSearchAt = Time.unscaledTime + SearchInterval;
            switch (hint.ObjectiveId)
            {
                case DemoObjectiveIds.MineBlock:
                    hasCell = playerMining != null && playerMining.TryResolveKeyboardReticleCell(out targetCell)
                        || FindNearestCell(null, null, out targetCell);
                    break;
                case DemoObjectiveIds.MineCopper:
                    hasCell = FindNearestCell(DataIds.Minerals.Copper, null, out targetCell);
                    break;
                case DemoObjectiveIds.MineIron:
                    hasCell = FindNearestCell(DataIds.Minerals.Iron, null, out targetCell);
                    break;
                case DemoObjectiveIds.MineLithium:
                    hasCell = FindNearestCell(DataIds.Minerals.Lithium, null, out targetCell);
                    break;
                case DemoObjectiveIds.PurifyGasWithOutpost:
                    // 전진기지를 놓은 뒤에는 완료 판정이 인정하는 거리 안의 블록만 비춘다.
                    Vector2Int? near = director.TryGetTrackedOutpostCore(out var x, out var y) ? new Vector2Int(x, y) : null;
                    hasCell = FindNearestCell(DataIds.Minerals.Lithium, near, out targetCell, includeGas: true);
                    core = near.HasValue ? FindNearestFacility(DataIds.Buildings.OutpostCoreBasic, false) : null;
                    break;
            }

            if (!string.IsNullOrEmpty(hint.BuildingId))
                facility = FindNearestFacility(hint.BuildingId, hint.ObjectiveId == DemoObjectiveIds.SellAtSettlement);
        }

        // 플레이어에서 바깥으로 한 겹씩 넓혀 가장 가까운 칸을 찾는다. mineralId가 없으면 캘 수 있는 아무 블록.
        private bool FindNearestCell(string mineralId, Vector2Int? near, out Vector3Int best, bool includeGas = false)
        {
            var origin = mining.ForegroundTilemap.WorldToCell(player.Position);
            best = default;
            if (mineralId != null && playerMining != null && playerMining.TryResolveReticleCell(out var aimed)
                && Matches(aimed, mineralId, near, includeGas))
            {
                best = aimed;
                return true;
            }

            var bestDistance = int.MaxValue;
            for (var r = 0; r <= SearchRadius && r * r <= bestDistance; r++)
            {
                for (var dx = -r; dx <= r; dx++)
                {
                    var stepY = dx == -r || dx == r ? 1 : Mathf.Max(1, r * 2);
                    for (var dy = -r; dy <= r; dy += stepY)
                    {
                        var distance = dx * dx + dy * dy;
                        var cell = new Vector3Int(origin.x + dx, origin.y + dy, origin.z);
                        if (distance >= bestDistance || !Matches(cell, mineralId, near, includeGas)) continue;
                        best = cell;
                        bestDistance = distance;
                    }
                }
            }

            return bestDistance != int.MaxValue;
        }

        private bool Matches(Vector3Int cell, string mineralId, Vector2Int? near, bool includeGas)
        {
            var tile = mining.ForegroundTilemap.GetTile(cell);
            if (tile == null) return false;
            if (near.HasValue)
            {
                var offset = new Vector2Int(cell.x, cell.y) - near.Value;
                if (offset.sqrMagnitude > DemoObjectiveDirector.GasCoreRange * DemoObjectiveDirector.GasCoreRange) return false;
            }

            if (mineralId != null)
            {
                if (!mining.TryResolveTile(tile, out var definition)) return false;
                var isGas = includeGas && (definition.tileId == "tile.gas-pocket" || definition.tileId == "tile.gas-pocket.gold");
                if (definition.mineralId != mineralId && !isGas) return false;
            }

            return mining.IsTargetTerrainMineable(cell) && (mineralId != null || IsWalkUpBlock(cell));
        }

        // 1번은 걸어가서 바로 캘 수 있는 겉면 블록만 고른다. 엘리베이터 밑이나 땅속 블록은 닿지 않는다.
        private bool IsWalkUpBlock(Vector3Int cell)
        {
            var map = mining.ForegroundTilemap;
            return !map.HasTile(cell + Vector3Int.up) || !map.HasTile(cell + Vector3Int.left) || !map.HasTile(cell + Vector3Int.right);
        }

        private BuildingInstance FindNearestFacility(string buildingId, bool nearCore)
        {
            BuildingInstance best = null;
            var bestDistance = float.MaxValue;
            foreach (var instance in FindObjectsByType<BuildingInstance>(FindObjectsSortMode.None))
            {
                // 설치 미리보기는 아직 인스턴스 ID가 없다.
                if (instance.BuildingId != buildingId || string.IsNullOrEmpty(instance.InstanceId)) continue;
                if (nearCore && !placement.IsWithinRangeOfBuilding(
                    instance, DataIds.Buildings.OutpostCoreBasic, DemoObjectiveDirector.FacilityCoreRange)) continue;
                var distance = ((Vector2)instance.transform.position - player.Position).sqrMagnitude;
                if (distance >= bestDistance) continue;
                best = instance;
                bestDistance = distance;
            }

            return best;
        }

        // ---------- 대상 → 화면 사각형 ----------

        private bool CollectTargets(TutorialHintStep step, TutorialHint hint, DemoObjectiveDirector director)
        {
            switch (step.Target)
            {
                case TutorialHintTarget.UpgradeNodes:
                    return CollectUpgradeNodes(hint.ObjectiveId);
                case TutorialHintTarget.StorageDepositButton:
                {
                    var popup = outpostPanel.View.StoragePopup;
                    if (!InsideTopWindow(popup.DepositButton.transform)) return false;
                    // 보관할 자원을 고르기 전에는 버튼이 눌리지 않으므로 자원 줄을 먼저 비춘다.
                    if (popup.DepositButton.Button.interactable)
                        return TutorialHintRects.TryAdd((RectTransform)popup.DepositButton.transform, rects);
                    return popup.PlayerRows.Count > 0
                        && TutorialHintRects.TryAdd((RectTransform)popup.PlayerRows[0].transform, rects);
                }
                case TutorialHintTarget.SellButton:
                {
                    var popup = outpostPanel.View.SellPopup;
                    if (!InsideTopWindow(popup.SellButton.transform)) return false;
                    if (popup.SellButton.Button.interactable)
                        return TutorialHintRects.TryAdd((RectTransform)popup.SellButton.transform, rects);
                    return popup.SelectAllButton.Button.interactable
                        && TutorialHintRects.TryAdd((RectTransform)popup.SelectAllButton.transform, rects);
                }
                case TutorialHintTarget.EscapeDestinations:
                {
                    var view = escapePanel.View;
                    if (view.IsOpening || !InsideTopWindow(view.DestinationListRect)) return false;
                    return TutorialHintRects.TryAdd(view.DestinationListRect, rects);
                }
            }

            // 나머지 대상은 월드·HUD·건설창이라 다른 팝업이 떠 있으면 숨긴다.
            if (TutorialHintRects.TopPopup() != null) return false;
            switch (step.Target)
            {
                case TutorialHintTarget.UpgradeMenuButton:
                    return sideMenu != null && TutorialHintRects.TryAdd(
                        sideMenu.FindHintTarget(GameplaySideMenuController.UpgradeButtonName), rects);
                case TutorialHintTarget.BuildMenuButton:
                    return sideMenu != null && TutorialHintRects.TryAdd(
                        sideMenu.FindHintTarget(GameplaySideMenuController.BuildButtonName), rects);
                case TutorialHintTarget.BuildingEntry:
                    if (buildingMenu == null) return false;
                    sortingOrder = UiLayerPriority.TutorialSpotlightInBuildingMenu;
                    buildingMenu.CollectTutorialTargets(hint.BuildingId, entries);
                    foreach (var entry in entries) TutorialHintRects.TryAdd(entry, rects);
                    return true;
                case TutorialHintTarget.DepthReadout:
                    return hud != null && hud.DepthText != null
                        && TutorialHintRects.TryAdd(hud.DepthText.rectTransform, rects);
                case TutorialHintTarget.Elevator:
                    return elevator != null && AddWorld(elevator.GetComponent<Collider2D>().bounds);
                case TutorialHintTarget.PlacementSpot:
                    if (placementBridge == null || !placementBridge.TryGetPlacementFocus(out var spot)) return false;
                    AddWorld(spot);
                    // 16번은 이 블록 5칸 안에 놓아야 하므로 함께 비춘다.
                    if (hint.ObjectiveId == DemoObjectiveIds.PurifyGasWithOutpost && hasCell) AddWorld(CellBounds(targetCell));
                    return true;
                case TutorialHintTarget.PlacedFacility:
                    return facility != null && AddWorld(FacilityBounds(facility));
                case TutorialHintTarget.PurifyRange:
                    AddGasZone();
                    if (core != null) AddWorld(FacilityBounds(core));
                    return rects.Count > 0;
                default:
                    return hasCell && AddWorld(CellBounds(targetCell));
            }
        }

        private bool CollectUpgradeNodes(string objectiveId)
        {
            if (upgradeTree == null || !upgradeTree.isActiveAndEnabled
                || UpgradeWindowMotion.IsTransitioningFor(upgradeTree.transform)
                || !InsideTopWindow(upgradeTree.transform)) return false;
            upgradeNodes.Clear();
            if (objectiveId == DemoObjectiveIds.UpgradeDrillSpeed)
            {
                AddUpgradeNode(DataIds.Upgrades.DrillSpeed);
            }
            else
            {
                foreach (var requirement in DeepZoneUnlockRule.Mvp.UpgradeRequirements)
                    if (progression == null || progression.State.GetLevel(requirement.UpgradeId) < requirement.RequiredLevel)
                        AddUpgradeNode(requirement.UpgradeId);
            }

            // 필요한 항목을 골라 둔 상태면 다음에 누를 구매 버튼이 주 대상이다.
            foreach (var node in upgradeNodes)
                if (node.UpgradeId == upgradeTree.SelectedId) TutorialHintRects.TryAdd(upgradeTree.PurchaseButtonRect, rects);
            foreach (var node in upgradeNodes) TutorialHintRects.TryAdd((RectTransform)node.transform, rects);
            return true;
        }

        private void AddUpgradeNode(string upgradeId)
        {
            var node = upgradeTree.FindNode(upgradeId);
            if (node != null) upgradeNodes.Add(node);
        }

        // 창 안의 대상은 그 창이 맨 위일 때만, 창 바로 위 순서로 비춘다.
        private bool InsideTopWindow(Transform target)
        {
            var canvas = TutorialHintRects.SortingCanvas(target);
            var top = TutorialHintRects.TopPopup();
            if (canvas == null || top != null && !PopupWindowSorting.Contains(top, target.gameObject)) return false;
            sortingOrder = Mathf.Max(canvas.sortingOrder, top != null ? top.sortingOrder : 0) + 1;
            return true;
        }

        private void AddGasZone()
        {
            if (gas == null) return;
            GasZone nearest = null;
            var bestDistance = float.MaxValue;
            foreach (var zone in gas.ActiveZones)
            {
                if (zone == null || !zone.IsActive) continue;
                var distance = ((Vector2)zone.transform.position - player.Position).sqrMagnitude;
                if (distance >= bestDistance) continue;
                nearest = zone;
                bestDistance = distance;
            }

            if (nearest != null) AddWorld(new Bounds(nearest.transform.position, Vector3.one * (nearest.Radius * 2f)));
        }

        private Bounds CellBounds(Vector3Int cell) =>
            new Bounds(mining.ForegroundTilemap.GetCellCenterWorld(cell), mining.ForegroundTilemap.cellSize);

        private static Bounds FacilityBounds(BuildingInstance instance)
        {
            var visual = instance.transform.Find("VisualRoot");
            foreach (var renderer in (visual != null ? visual : instance.transform).GetComponentsInChildren<SpriteRenderer>(false))
                if (renderer.enabled && renderer.sprite != null) return renderer.bounds;
            return new Bounds(instance.transform.position, Vector3.one);
        }

        private bool AddWorld(Bounds bounds)
        {
            var camera = Camera.main;
            if (camera == null) return false;
            var min = camera.WorldToScreenPoint(bounds.min);
            var max = camera.WorldToScreenPoint(bounds.max);
            rects.Add(Rect.MinMaxRect(
                Mathf.Min(min.x, max.x), Mathf.Min(min.y, max.y), Mathf.Max(min.x, max.x), Mathf.Max(min.y, max.y)));
            return true;
        }
    }
}
