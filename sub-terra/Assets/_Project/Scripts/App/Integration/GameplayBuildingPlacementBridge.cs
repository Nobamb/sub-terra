using System;
using System.Collections.Generic;
using SubTerra.App.Audio;
using SubTerra.App.Core.Data;
using SubTerra.App.Economy;
using SubTerra.App.UI;
using SubTerra.App.UI.Building;
using SubTerra.App.UI.FacilityNameTag;
using SubTerra.App.UI.GameplayCursor;
using SubTerra.App.UI.HUD;
using SubTerra.App.UI.PlayerStatus;
using SubTerra.Gameplay.Building;
using SubTerra.Gameplay.Player;
using SubTerra.Shared;
using SubTerra.Shared.Audio;
using static SubTerra.Shared.Localization.LocalizationService;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

namespace SubTerra.App.Integration
{
    [Serializable]
    public sealed class BuildingPlacementBinding
    {
        [SerializeField] private string buildingId;
        [SerializeField] private BuildingPlacementDefinition definition;

        public string BuildingId => buildingId;
        public BuildingPlacementDefinition Definition => definition;
    }

    /// <summary>
    /// B의 메뉴/지갑과 A의 배치 시스템을 연결한다.
    /// A의 위치 조회·설치 API를 호출하며 지형·구조 계산을 복제하지 않는다.
    /// </summary>
    public sealed class GameplayBuildingPlacementBridge :
        MonoBehaviour,
        IBuildingPlacementPort,
        IBuildingFacilityMovePort,
        IBuildingResourceWallet,
        IGameplayCursorStateSource
    {
        [SerializeField] private BuildingPlacementSystem placementSystem;
        [SerializeField] private BuildingPlacementPreview preview;
        [SerializeField] private BuildingPlacementSceneReferences sceneReferences;
        [SerializeField] private Camera targetCamera;
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private BuildingPlacementBinding[] bindings =
            Array.Empty<BuildingPlacementBinding>();

        // B-181 ★ 시설 집기·이동 취소 소리. PM이 숫자만 바꿔 끼운다.
        public const SfxId MovePickupSfx = SfxId.WorldHoloOpen;
        public const SfxId MoveCancelSfx = SfxId.WorldHoloClose;
        public const float MoveHoloVolume = 0.6f;

        private IResourceWallet wallet;
        private GameDataCatalog catalog;
        private string selectedBuildingId = string.Empty;
        private BuildingPlacementState lastState = BuildingPlacementState.None;
        private string lastReason = string.Empty;
        private int lastX = int.MinValue;
        private int lastY = int.MinValue;
        private readonly List<Vector3Int> footprintPreviewCells = new();
        private readonly List<Vector3Int> focusCells = new();
        private bool pickingMoveTarget;
        private FacilityNameTagVisual moveHoverHint;
        private BuildingInstance hoveredMoveTarget;
        private float moveHoverStarted;
        private int lastPointerPlacementFrame = -1;
        private bool cursorPickHover;
        public bool IsMoveMode => pickingMoveTarget || (placementSystem != null && placementSystem.IsMoving);
        public bool HasActivePreview => IsMoveMode || !string.IsNullOrEmpty(selectedBuildingId)
            || (placementSystem != null && placementSystem.Selection != null);
        // B-226: 시설 배치가 활성화된 동안에는 지형 위 좌클릭도 배치 입력으로 처리한다.
        public bool OwnsPointerInput => IsMoveMode
            || (placementSystem != null && placementSystem.Selection != null)
            || lastPointerPlacementFrame == Time.frameCount;
        public event Action<string> MoveStatusChanged;

        // B-151 커서 연출용 읽기 전용 상태. 이동 안내(우클릭 · 이동)가 뜨는 조건과 같은 시설 호버를 쓴다.
        public bool CursorMoveMode => IsMoveMode;
        public bool CursorCarrying => placementSystem != null && placementSystem.IsMoving;
        public bool CursorHoverGrabbable => pickingMoveTarget ? cursorPickHover : hoveredMoveTarget != null;

        public void BeginMoveSelection()
        {
            CancelPreview(false);
            pickingMoveTarget = true;
            BuildingPlacementActivity.Begin();
            MoveStatusChanged?.Invoke(string.Format(Get("building.move.choose_facility"),
                ItemDisplayNames.LocalizedBuilding(DataIds.Buildings.SettlementBasic)));
        }

        public event Action<BuildingPlacementResultDto> PlacementChanged;

        /// <summary>월드 우클릭: 시설 이동 시작, 이동 중이면 원래 위치를 보존하고 취소.</summary>
        public bool HandleWorldRightClick(Vector3 worldPosition)
        {
            if (UiPauseGate.IsInputBlocked) return false;
            if (IsMoveMode)
            {
                CancelPreview(true);
                return true;
            }
            return TryBeginMoveFromWorld(worldPosition);
        }

        public bool TryBeginMoveFromWorld(Vector3 worldPosition)
        {
            if (UiPauseGate.IsInputBlocked || placementSystem == null || placementSystem.IsMoving) return false;
            var previousId = selectedBuildingId;
            if (!placementSystem.TryBeginMoveAt(worldPosition)) return false;
            if (pickingMoveTarget) BuildingPlacementActivity.End();
            pickingMoveTarget = false;
            if (!string.IsNullOrEmpty(previousId))
                Publish(new BuildingPlacementResultDto { state = BuildingPlacementState.Cancelled, buildingId = previousId });
            selectedBuildingId = placementSystem.Selection.BuildingId;
            // B-181: 우클릭 집기와 "이동" 버튼 뒤 클릭 집기가 모두 이 한 곳을 지난다.
            SfxPlayer.Play(MovePickupSfx, 1f, MoveHoloVolume);
            HideMoveHoverHint();
            ResetPublishedState();
            var size = placementSystem.Selection.Footprint;
            MoveStatusChanged?.Invoke(string.Format(Get("building.move.place_in_empty_space"), size.x, size.y));
            return true;
        }

        private void OnEnable()
        {
            GameplayCursorState.Register(this);
            if (placementSystem != null)
            {
                placementSystem.BuildingPlaced += OnBuildingPlaced;
                placementSystem.BuildingMoved += OnBuildingMoved;
                placementSystem.PlacementRejected += OnPlacementRejected;
            }
        }

        private void OnDisable()
        {
            if (placementSystem != null)
            {
                placementSystem.BuildingPlaced -= OnBuildingPlaced;
                placementSystem.BuildingMoved -= OnBuildingMoved;
                placementSystem.PlacementRejected -= OnPlacementRejected;
            }

            ClearRuntimeSelection();
            HideMoveHoverHint();
            cursorPickHover = false;
            GameplayCursorState.Unregister(this);
        }

        private void OnDestroy()
        {
            if (moveHoverHint != null) moveHoverHint.Destroy();
        }

        private void HideMoveHoverHint()
        {
            hoveredMoveTarget = null;
            if (moveHoverHint != null) moveHoverHint.ResetImmediate();
        }

        private void UpdateMoveHoverHint()
        {
            if (UiPauseGate.IsInputBlocked || IsMoveMode || placementSystem == null
                || placementSystem.Selection != null || Mouse.current == null
                || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
            {
                HideMoveHoverHint();
                return;
            }
            var camera = targetCamera != null ? targetCamera : Camera.main;
            if (camera == null) { HideMoveHoverHint(); return; }
            var cursor = Mouse.current.position.ReadValue();
            var point = camera.ScreenToWorldPoint(new Vector3(cursor.x, cursor.y, -camera.transform.position.z));
            if (!placementSystem.TryGetMovableAt(point, out var instance, out var anchor))
            {
                HideMoveHoverHint();
                return;
            }
            if (hoveredMoveTarget != instance)
            {
                HideMoveHoverHint();
                hoveredMoveTarget = instance;
                moveHoverStarted = Time.realtimeSinceStartup;
            }
            if (Time.realtimeSinceStartup - moveHoverStarted < 0.15f) return;
            if (moveHoverHint == null)
            {
                var hud = FindAnyObjectByType<BasicHudView>(FindObjectsInactive.Include);
                if (hud == null || hud.HealthText == null || hud.HealthText.font == null) return;
                moveHoverHint = FacilityNameTagVisual.CreateWorld(transform, hud.HealthText.font,
                    FacilityNameTagLayers.MainScreen, "FacilityMoveHoverHint");
                moveHoverHint.Rect.localScale = Vector3.one * 0.008f;
            }
            // 언어가 바뀐 뒤에도 갱신되도록 매번 지정한다(같은 문자열이면 SetLabel이 바로 반환).
            moveHoverHint.SetLabel(Get("building.move.right_click_move"));
            anchor.y -= 0.08f + FacilityNameTagVisual.Height * 0.008f;
            anchor.z = 0f;
            moveHoverHint.Rect.position = anchor;
            moveHoverHint.SetWanted(true);
            moveHoverHint.Tick(Time.unscaledDeltaTime);
        }

        /// <summary>메뉴로 옮길 시설을 고르는 중에도 커서 집게가 잡을 수 있는 시설 위에서 열리게 한다.</summary>
        private void UpdateCursorPickHover()
        {
            cursorPickHover = false;
            if (!pickingMoveTarget || UiPauseGate.IsInputBlocked || placementSystem == null || Mouse.current == null
                || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
                return;
            var camera = targetCamera != null ? targetCamera : Camera.main;
            if (camera == null) return;
            var cursor = Mouse.current.position.ReadValue();
            var point = camera.ScreenToWorldPoint(new Vector3(cursor.x, cursor.y, -camera.transform.position.z));
            cursorPickHover = placementSystem.TryGetMovableAt(point, out _, out _);
        }

        private void Update()
        {
            UpdateMoveHoverHint();
            UpdateCursorPickHover();
            if (UiPauseGate.IsInputBlocked)
            {
                return;
            }

            if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame
                && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
            {
                var camera = targetCamera != null ? targetCamera : Camera.main;
                if (camera != null)
                {
                    var cursor = Mouse.current.position.ReadValue();
                    var point = camera.ScreenToWorldPoint(new Vector3(cursor.x, cursor.y, -camera.transform.position.z));
                    if (HandleWorldRightClick(point)) return;
                }
                else if (IsMoveMode) { CancelPreview(true); return; }
            }

            if (pickingMoveTarget)
            {
                var camera = targetCamera != null ? targetCamera : Camera.main;
                if (placementSystem != null && camera != null && Mouse.current != null
                    && Mouse.current.leftButton.wasPressedThisFrame
                    && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
                {
                    lastPointerPlacementFrame = Time.frameCount;
                    var cursor = Mouse.current.position.ReadValue();
                    var point = camera.ScreenToWorldPoint(new Vector3(cursor.x, cursor.y, -camera.transform.position.z));
                    if (!TryBeginMoveFromWorld(point))
                        MoveStatusChanged?.Invoke(string.Format(Get("building.move.supported_facilities"),
                            ItemDisplayNames.LocalizedBuilding(DataIds.Buildings.SettlementBasic)));
                }
                return;
            }
            if (placementSystem == null || placementSystem.Selection == null)
            {
                HidePreview();
                return;
            }

            // C: 초록 미리보기가 보이면 그 칸에, 아니면 플레이어 근접 최적 칸에 1회 설치(prompt-B 71, B-217).
            if (!placementSystem.IsMoving && Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame)
            {
                // 이 프레임에 막 선택한 시설은 아직 미리보기가 안 그려졌을 수 있어 커서 칸을 여기서 다시 구한다.
                var pointerOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                UiKeyboardSubmitGuard.ClearSelection();
                if (!pointerOverUi
                    && TryGetPointerOrigin(out var previewOrigin)
                    && placementSystem.CanPlaceAt(previewOrigin, out _))
                {
                    placementSystem.TryPlaceAt(previewOrigin);
                }
                else
                {
                    TryPlaceNearestByShortcut();
                }

                return;
            }

            if (Mouse.current == null)
            {
                HidePreview();
                return;
            }

            if (!TryGetPointerOrigin(out var origin))
            {
                return;
            }

            var locationValid = placementSystem.CanPlaceLocationAt(origin, out var failure);
            var canAfford = CanAfford(selectedBuildingId);
            if (locationValid && !canAfford) failure = BuildingPlacementFailure.CannotAfford;
            var state = locationValid
                ? BuildingPlacementState.Valid
                : BuildingPlacementState.Invalid;
            var reason = ToReasonId(failure);
            if (placementSystem.IsMoving)
            {
                if (lastReason != reason || lastState != state)
                    MoveStatusChanged?.Invoke(locationValid
                        ? Get("building.move.can_move_click_confirm_right_click_cancel")
                        : MoveFailureMessage(failure));
                lastReason = reason;
                lastState = state;
            }
            else PublishIfChanged(state, reason, origin);

            if (preview != null)
            {
                preview.ConfigureFromPrefab(placementSystem.Selection.RuntimePrefab,
                    placementSystem.Selection.BuildingId, placementSystem.Selection.Footprint);
            }
            placementSystem.GetFootprintCells(origin, footprintPreviewCells);
            var previewValid = locationValid && canAfford;
            if (footprintPreviewCells.Count > 1)
            {
                // 다중 칸: 칸마다 점 4개(2x2) 등 표시.
                if (preview != null)
                {
                    preview.SetCells(GetTerrainTilemap(), footprintPreviewCells, previewValid);
                }
            }
            else
            {
                if (preview != null)
                {
                    preview.SetCell(GetTerrainTilemap(), origin, previewValid);
                }
            }
            UpdateSupportRange(origin, previewValid);

            // B-226: UI 밖의 좌클릭은 설치 판정에 넘겨 겹침 등 실패 사유를 표시한다.
            if (Mouse.current.leftButton.wasPressedThisFrame
                && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
            {
                lastPointerPlacementFrame = Time.frameCount;
                placementSystem.TryPlaceAt(origin);
            }
        }

        /// <summary>
        /// B-228 안내가 비출 설치 자리. 마우스 칸에 놓을 수 있으면 그 칸, 아니면 C가 고를 가장 가까운 칸, 둘 다 없으면 마우스 칸.
        /// 상태를 바꾸지 않는다.
        /// </summary>
        public bool TryGetPlacementFocus(out Bounds bounds)
        {
            bounds = default;
            if (placementSystem == null || placementSystem.Selection == null || placementSystem.IsMoving) return false;
            var overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            var hasPointer = TryGetPointerOrigin(out var origin);
            if ((!hasPointer || overUi || !placementSystem.CanPlaceLocationAt(origin, out _))
                && placementSystem.TryFindBestPlacementCell(ResolveFacingDirection(), out var best, out _))
            {
                origin = best;
            }
            else if (!hasPointer || overUi)
            {
                return false;
            }

            var tilemap = GetTerrainTilemap();
            if (tilemap == null) return false;
            placementSystem.GetFootprintCells(origin, focusCells);
            if (focusCells.Count == 0) focusCells.Add(origin);
            bounds = new Bounds(tilemap.GetCellCenterWorld(focusCells[0]), tilemap.cellSize);
            for (var i = 1; i < focusCells.Count; i++)
                bounds.Encapsulate(new Bounds(tilemap.GetCellCenterWorld(focusCells[i]), tilemap.cellSize));
            return true;
        }

        /// <summary>마우스가 가리키는 설치 칸(미리보기·좌클릭·C가 같이 쓴다).</summary>
        private bool TryGetPointerOrigin(out Vector3Int origin)
        {
            origin = default;
            var camera = targetCamera != null ? targetCamera : Camera.main;
            if (Mouse.current == null || camera == null || placementSystem == null)
            {
                return false;
            }

            var screen = Mouse.current.position.ReadValue();
            var world = camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -camera.transform.position.z));
            // 2x2 긴급 탈출 포탈 등: 플레이어 좌/우에 따라 footprint를 펼친 좌하단 origin을 사용한다.
            origin = ResolveDirectionalOrigin(placementSystem.WorldToCell(world), world.x);
            return true;
        }

        /// <summary>
        /// 커서 하단 앵커 + 플레이어 대비 좌/우 확장으로 footprint 좌하단 origin을 구한다.
        /// </summary>
        private Vector3Int ResolveDirectionalOrigin(Vector3Int cursorCell, float cursorWorldX)
        {
            var footprint = placementSystem.Selection != null
                ? placementSystem.Selection.Footprint
                : Vector2Int.one;
            float playerWorldX = ResolvePlayerWorldX();
            return BuildingPlacementSystem.ResolveFootprintOrigin(
                cursorCell,
                footprint,
                playerWorldX,
                cursorWorldX);
        }

        private float ResolvePlayerWorldX()
        {
            if (playerMovement == null)
            {
                playerMovement = FindFirstObjectByType<PlayerMovement>();
            }

            if (playerMovement != null)
            {
                return playerMovement.transform.position.x;
            }

            return placementSystem != null && placementSystem.transform != null
                ? placementSystem.transform.position.x
                : 0f;
        }

        /// <summary>
        /// C 설치: 6칸 이내·CanPlaceAt 통과·최근접(동률 시 발밑→전방→아래/옆).
        /// 후보 없음 → 설치 없이 실패 사유를 알림(선택 유지).
        /// 성공 → TryPlaceAt과 동일하게 비용 1회·선택 해제.
        /// </summary>
        private void TryPlaceNearestByShortcut()
        {
            float facing = ResolveFacingDirection();
            if (!placementSystem.TryFindBestPlacementCell(
                    facing,
                    out var cell,
                    out var failure))
            {
                Publish(new BuildingPlacementResultDto
                {
                    state = BuildingPlacementState.Failed,
                    buildingId = selectedBuildingId,
                    reasonId = ToReasonId(failure),
                    x = cell.x,
                    y = cell.y
                });
                return;
            }

            // 마우스 좌클릭과 동일한 확정 경로(성공 시 비용 1회·선택 해제 이벤트).
            placementSystem.TryPlaceAt(cell);
        }

        private float ResolveFacingDirection()
        {
            if (playerMovement == null)
            {
                playerMovement = FindFirstObjectByType<PlayerMovement>();
            }

            return playerMovement != null ? playerMovement.FacingDirection : 1f;
        }

        public void BindWallet(IResourceWallet resourceWallet, GameDataCatalog dataCatalog)
        {
            wallet = resourceWallet;
            catalog = dataCatalog;
        }

        public bool BeginPreview(string buildingId)
        {
            if (IsMoveMode) ClearRuntimeSelection();
            if (placementSystem == null
                || string.IsNullOrEmpty(buildingId)
                || !TryGetDefinition(buildingId, out var definition)
                || definition == null
                || definition.RuntimePrefab == null)
            {
                return false;
            }

            selectedBuildingId = buildingId;
            placementSystem.Select(definition);
            ResetPublishedState();
            Publish(new BuildingPlacementResultDto
            {
                state = BuildingPlacementState.Previewing,
                buildingId = buildingId
            });
            return true;
        }

        /// <summary>기존 계약 경로(바인딩 해제·선택 교체). 소리를 내지 않는다.</summary>
        public void CancelPreview()
        {
            CancelPreview(false);
        }

        /// <summary>
        /// B-181: playSfx가 true인 플레이어 입력 경로(우클릭·ESC·건설창 닫기)에서만,
        /// 시설을 실제로 들고 있었을 때(IsMoving) 이동 취소음을 한 번 낸다. 대상 고르기 모드만 켜진 취소는 무음이다.
        /// </summary>
        public void CancelPreview(bool playSfx)
        {
            bool wasCarrying = placementSystem != null && placementSystem.IsMoving;
            bool hadMove = IsMoveMode;
            var cancelledId = selectedBuildingId;
            var hadSelection = !string.IsNullOrEmpty(cancelledId)
                || (placementSystem != null && placementSystem.Selection != null);
            ClearRuntimeSelection();
            if (hadSelection)
            {
                Publish(new BuildingPlacementResultDto
                {
                    state = BuildingPlacementState.Cancelled,
                    buildingId = cancelledId
                });
            }
            if (hadMove) MoveStatusChanged?.Invoke(Get("building.move.cancelled"));
            if (playSfx && wasCarrying)
            {
                SfxPlayer.Play(MoveCancelSfx, 1f, MoveHoloVolume);
            }
        }

        public void CancelMove(bool playSfx)
        {
            CancelPreview(playSfx);
        }

        public bool CanAfford(string buildingId)
        {
            if (placementSystem != null && placementSystem.IsMoving) return true;
            return TryGetCosts(buildingId, out var costs)
                && wallet != null
                && wallet.CanAfford(costs);
        }

        public bool TrySpend(string buildingId)
        {
            return TryGetCosts(buildingId, out var costs)
                && wallet != null
                && wallet.TrySpend(costs);
        }

        private void OnBuildingPlaced(BuildingPlacementResult result)
        {
            // B-168: 작은 시설은 "철컥", 큰 시설은 "쿵-철컹".
            SfxPlayer.Play(BuildingPlacementSfx.ResolvePlaced(result.BuildingId));
            Publish(new BuildingPlacementResultDto
            {
                state = BuildingPlacementState.Placed,
                buildingId = result.BuildingId,
                instanceId = result.InstanceId,
                x = result.Cell.x,
                y = result.Cell.y
            });
            ClearRuntimeSelection();
        }

        private void OnBuildingMoved(BuildingPlacementResult result)
        {
            // B-168: 옮겨 놓아도 설치와 같은 규칙으로 낸다.
            SfxPlayer.Play(BuildingPlacementSfx.ResolvePlaced(result.BuildingId));
            ClearRuntimeSelection();
            MoveStatusChanged?.Invoke(Get("building.move.completed"));
        }

        private string MoveFailureMessage(BuildingPlacementFailure failure)
        {
            var size = placementSystem != null && placementSystem.Selection != null
                ? placementSystem.Selection.Footprint : Vector2Int.one;
            switch (failure)
            {
                case BuildingPlacementFailure.Occupied: return string.Format(Get("building.move.occupied"), size.x, size.y);
                case BuildingPlacementFailure.ElevatorSpace: return Get("building.move.this_elevator_s_travel_space_move_it_outside");
                case BuildingPlacementFailure.MissingGround: return Get("building.move.facility_needs_ground_beneath_it_choose_spot_on");
                case BuildingPlacementFailure.OutOfRange: return Get("building.move.too_far_away_move_closer_then_place_it");
                case BuildingPlacementFailure.OutsideAllowedArea: return Get("building.move.outside_map_choose_spot_inside_map");
                default: return Get("building.move.this_facility_can_t_be_moved_here");
            }
        }

        private void OnPlacementRejected(BuildingPlacementResult result)
        {
            if (placementSystem != null && placementSystem.IsMoving)
            {
                var moveMessage = MoveFailureMessage(result.Failure);
                MoveStatusChanged?.Invoke(moveMessage);
                // B-168: 클릭으로 확정하려다 실패한 경우만 경고와 "부-". 마우스를 올려 둘 때의 문구는 무음이다.
                var warnings = PlayerStatusWarnings.Current;
                if (warnings != null)
                {
                    warnings.ShowWarning("building.move-failed", moveMessage);
                }

                FailureFeedback.Play(SfxId.BuildFailBlocked, BuildingPlacementSfx.MoveFailureKey);
                return;
            }
            Publish(new BuildingPlacementResultDto
            {
                state = BuildingPlacementState.Failed,
                buildingId = result.BuildingId,
                reasonId = ToReasonId(result.Failure),
                x = result.Cell.x,
                y = result.Cell.y
            });
        }

        private void PublishIfChanged(
            BuildingPlacementState state,
            string reason,
            Vector3Int cell)
        {
            if (lastState == state
                && lastReason == reason
                && lastX == cell.x
                && lastY == cell.y)
            {
                return;
            }

            lastState = state;
            lastReason = reason;
            lastX = cell.x;
            lastY = cell.y;
            Publish(new BuildingPlacementResultDto
            {
                state = state,
                buildingId = selectedBuildingId,
                reasonId = reason,
                x = cell.x,
                y = cell.y
            });
        }

        private void Publish(BuildingPlacementResultDto result)
        {
            PlacementChanged?.Invoke(result);
        }

        private bool TryGetDefinition(
            string buildingId,
            out BuildingPlacementDefinition definition)
        {
            definition = null;
            if (bindings == null)
            {
                return false;
            }

            for (var i = 0; i < bindings.Length; i++)
            {
                var binding = bindings[i];
                if (binding != null && binding.BuildingId == buildingId)
                {
                    definition = binding.Definition;
                    return definition != null;
                }
            }

            return false;
        }

        private bool TryGetCosts(string buildingId, out System.Collections.Generic.List<ItemCostDto> costs)
        {
            costs = null;
            if (catalog == null
                || !catalog.TryGetBuilding(buildingId, out var data)
                || data == null)
            {
                return false;
            }

            costs = ItemCostMapping.ToDtoList(data.BuildCosts);
            return true;
        }

        private Tilemap GetTerrainTilemap()
        {
            return sceneReferences != null ? sceneReferences.TerrainTilemap : null;
        }

        private void UpdateSupportRange(Vector3Int origin, bool isValid)
        {
            if (preview == null || placementSystem == null || placementSystem.Selection == null)
                return;
            SubTerra.Gameplay.Structural.StructuralSupport support = placementSystem.Selection.RuntimePrefab != null
                ? placementSystem.Selection.RuntimePrefab.GetComponent<SubTerra.Gameplay.Structural.StructuralSupport>()
                : null;
            if (!isValid || support == null || support.Strength <= 0)
            {
                preview.HideSupportRange();
                return;
            }

            preview.SetSupportRange(
                GetTerrainTilemap(),
                placementSystem.GetSelectedPlacementCenter(origin),
                support.Radius,
                placementSystem.StructuralSystem);
        }

        private void ClearRuntimeSelection()
        {
            if (pickingMoveTarget)
            {
                pickingMoveTarget = false;
                BuildingPlacementActivity.End();
            }
            placementSystem?.ClearSelection();
            HidePreview();
            selectedBuildingId = string.Empty;
            ResetPublishedState();
        }

        private void HidePreview()
        {
            // UnityEngine.Object의 파괴 후 래퍼는 C# null이 아닐 수 있으므로
            // null-conditional(?.) 대신 Unity의 null 연산자로 확인한다.
            if (preview != null)
            {
                preview.Hide();
            }
        }

        private void ResetPublishedState()
        {
            lastState = BuildingPlacementState.None;
            lastReason = string.Empty;
            lastX = int.MinValue;
            lastY = int.MinValue;
        }

        private static string ToReasonId(BuildingPlacementFailure failure)
        {
            switch (failure)
            {
                case BuildingPlacementFailure.Occupied:
                    return "occupied";
                case BuildingPlacementFailure.ElevatorSpace:
                    return "elevator_space";
                case BuildingPlacementFailure.MissingGround:
                    return "missing_ground";
                case BuildingPlacementFailure.InvalidDefinition:
                    return "invalid_definition";
                case BuildingPlacementFailure.InstantiateFailed:
                    return "instantiate_failed";
                case BuildingPlacementFailure.SpendFailed:
                    return "spend_failed";
                case BuildingPlacementFailure.CannotAfford:
                    return "cannot_afford";
                case BuildingPlacementFailure.ResourceWalletUnavailable:
                    return "wallet_unavailable";
                case BuildingPlacementFailure.NoSelection:
                    return "no_selection";
                case BuildingPlacementFailure.OutOfRange:
                    return "out_of_range";
                case BuildingPlacementFailure.OutsideAllowedArea:
                    return "outside_allowed_area";
                default:
                    return string.Empty;
            }
        }
    }
}
