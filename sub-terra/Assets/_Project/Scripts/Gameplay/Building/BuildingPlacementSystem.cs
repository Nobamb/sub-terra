using System;
using System.Collections.Generic;
using SubTerra.Gameplay.Structural;
using SubTerra.Gameplay.Power;
using SubTerra.Shared;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace SubTerra.Gameplay.Building
{
    /// <summary>Owns grid validation and runtime creation; inventory spending stays behind an adapter.</summary>
    public sealed class BuildingPlacementSystem : MonoBehaviour
    {
        private const string ElevatorProtectedGroundTileName = "ElevatorProtectedBlock";
        private const string LadderBuildingId = "building.ladder.basic";

        [SerializeField] private Tilemap terrainTilemap;
        [SerializeField] private Transform buildingRoot;
        [SerializeField] private MonoBehaviour resourceWalletBehaviour;
        [SerializeField] private StructuralIntegritySystem structuralIntegritySystem;
        [SerializeField] private PowerNetworkSystem powerNetworkSystem;
        [SerializeField] private Transform placementOrigin;
        [SerializeField, Min(0f)] private float maximumPlacementDistance = 6f;
        [SerializeField] private Collider2D allowedPlacementArea;
        [SerializeField] private BuildingPlacementDefinition[] restoreDefinitions = Array.Empty<BuildingPlacementDefinition>();

        private readonly Dictionary<Vector3Int, string> occupiedBuildings = new();
        private readonly HashSet<Vector3Int> supportingGroundCells = new();
        private IBuildingResourceWallet resourceWallet;
        private IResourceWallet sharedResourceWallet;
        private BuildingPlacementDefinition selection;
        private int nextInstanceSequence = 1;
        private readonly HashSet<string> restoredInstanceIds = new();
        private readonly Dictionary<Vector3Int, string> savedBuildingCells = new();
        private SubTerra.Gameplay.Player.ElevatorController[] placementElevators;
        private readonly Dictionary<BuildingInstance, SpriteRenderer[]> authoredBuildingRenderers = new();
        private readonly Dictionary<BuildingInstance, BuildingPlacementResult> runtimeBuildings = new();
        private BuildingInstance movingBuildingValue;

        // B-214: 옮기기를 고른 시설은 주기 연출을 하지 않는다. 설치 시스템이 값을 바꿀 때마다 정적 값도 맞춘다.
        private BuildingInstance movingBuilding
        {
            get => movingBuildingValue;
            set
            {
                movingBuildingValue = value;
                MovingInstance = value;
            }
        }

        /// <summary>지금 옮기기를 고른 시설(없으면 null). 시각 연출이 이동 중인 시설을 건너뛰는 데 쓴다.</summary>
        public static BuildingInstance MovingInstance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetMovingInstance() => MovingInstance = null;

        public BuildingPlacementDefinition Selection => selection;
        public bool IsMoving => movingBuilding != null;
        public event Action<BuildingPlacementResult> BuildingMoved;
        public StructuralIntegritySystem StructuralSystem => structuralIntegritySystem;
        public event Action<BuildingPlacementResult> BuildingPlaced;
        /// <summary>저장 데이터로 복원된 시설의 시각 후처리 전용 알림이다. 게임 이벤트·비용 처리에는 사용하지 않는다.</summary>
        public event Action<BuildingPlacementResult> BuildingRestored;
        /// <summary>월드 복원 전에 시설에 종속된 시각 레이어를 비울 수 있도록 알린다.</summary>
        public event Action WorldRestorePreparing;
        public event Action<BuildingPlacementResult> PlacementRejected;

        private void Awake()
        {
            resourceWallet = resourceWalletBehaviour as IBuildingResourceWallet;
            if (buildingRoot == null) buildingRoot = transform;
            if (powerNetworkSystem == null) powerNetworkSystem = GetComponent<PowerNetworkSystem>();
            BindSupportingGroundProtection();
            placementElevators = FindObjectsByType<SubTerra.Gameplay.Player.ElevatorController>(FindObjectsSortMode.None);
            foreach (var authored in FindObjectsByType<BuildingInstance>(FindObjectsSortMode.None))
            {
                Transform visualRoot = authored.transform.Find("VisualRoot");
                if (visualRoot != null && !authored.transform.IsChildOf(buildingRoot))
                    authoredBuildingRenderers[authored] = visualRoot.GetComponentsInChildren<SpriteRenderer>(true);
            }
        }

        private void OnDisable()
        {
            movingBuilding = null;
            // 비활성 시 잔여 Preview 활성 상태를 정리한다.
            if (selection != null)
            {
                selection = null;
                BuildingPlacementActivity.End();
            }
        }

        public void Select(BuildingPlacementDefinition definition)
        {
            movingBuilding = null;
            if (selection != null)
            {
                BuildingPlacementActivity.End();
            }

            selection = definition;
            if (selection != null)
            {
                BuildingPlacementActivity.Begin();
            }
        }

        public void ClearSelection()
        {
            movingBuilding = null;
            if (selection != null)
            {
                BuildingPlacementActivity.End();
            }

            selection = null;
        }

        /// <summary>Called by App bootstrap to connect the Shared economy contract without a Unity object reference.</summary>
        public void SetResourceWallet(IResourceWallet wallet) => sharedResourceWallet = wallet;

        /// <summary>설치된 시설의 footprint 하단을 실제로 받치고 있는 지반인지 확인한다.</summary>
        public bool IsGroundSupportingBuilding(Vector3Int cell) => supportingGroundCells.Contains(cell);

        public Vector3Int WorldToCell(Vector3 worldPosition)
        {
            return terrainTilemap != null ? terrainTilemap.WorldToCell(worldPosition) : Vector3Int.RoundToInt(worldPosition);
        }

        /// <summary>
        /// 커서 칸을 하단 앵커로 보고, 플레이어 대비 좌/우로 footprint 가로를 펼친 뒤 위로 높이를 펼친다.
        /// 반환 origin은 항상 발자국 좌하단(EnumerateFootprint 기준).
        /// 오른쪽 설치: 커서가 왼쪽 열 → 오른쪽으로 확장. 왼쪽 설치: 커서가 오른쪽 열 → 왼쪽으로 확장.
        /// </summary>
        public static Vector3Int ResolveFootprintOrigin(
            Vector3Int cursorCell,
            Vector2Int footprint,
            float playerWorldX,
            float cursorWorldX)
        {
            int width = Mathf.Max(1, footprint.x);
            int originX = cursorWorldX >= playerWorldX
                ? cursorCell.x
                : cursorCell.x - (width - 1);
            return new Vector3Int(originX, cursorCell.y, cursorCell.z);
        }

        /// <summary>현재 선택의 footprint 칸 목록. Preview 점 표시용.</summary>
        public void GetFootprintCells(Vector3Int origin, List<Vector3Int> results)
        {
            results.Clear();
            if (selection == null)
            {
                return;
            }

            foreach (Vector3Int cell in EnumerateFootprint(origin, selection.Footprint))
            {
                results.Add(cell);
            }
        }

        public bool CanPlaceAt(Vector3Int origin, out BuildingPlacementFailure failure)
        {
            if (!HasValidSelection(out failure)) return false;
            // 실제 설치·C키 실패 사유는 기존처럼 자원 부족을 우선한다.
            if (!CanAffordSelection(out failure)) return false;
            return CanPlaceLocationAt(origin, out failure);
        }

        /// <summary>비용과 별개로 위치만 판정한다. 미리보기가 자원 부족을 위치 정상으로 오인하지 않게 한다.</summary>
        public bool CanPlaceLocationAt(Vector3Int origin, out BuildingPlacementFailure failure)
        {
            if (!HasValidSelection(out failure)) return false;
            Vector2Int footprint = selection.Footprint;
            // 거리·허용 구역은 footprint 중심 기준으로 검사해 2x2 좌하단 origin 편향을 줄인다.
            Vector3 worldPosition = FootprintWorldCenter(origin, footprint);
            if (allowedPlacementArea != null && !allowedPlacementArea.OverlapPoint(worldPosition))
            {
                failure = BuildingPlacementFailure.OutsideAllowedArea;
                return false;
            }

            if (placementOrigin != null
                && maximumPlacementDistance > 0f
                && Vector2.Distance(placementOrigin.position, worldPosition) > maximumPlacementDistance)
            {
                failure = BuildingPlacementFailure.OutOfRange;
                return false;
            }

            foreach (Vector3Int cell in EnumerateFootprint(origin, footprint))
            {
                Vector3 cellCenter = terrainTilemap != null ? terrainTilemap.GetCellCenterWorld(cell) : (Vector3)cell;
                Vector3 cellSize = terrainTilemap != null ? terrainTilemap.layoutGrid.cellSize : Vector3.one;
                var cellBounds = new Bounds(cellCenter, new Vector3(cellSize.x * 0.98f, cellSize.y * 0.98f, 1f));
                foreach (var entry in authoredBuildingRenderers)
                {
                    var authored = entry.Key;
                    if (authored == null || !authored.gameObject.activeInHierarchy
                        || string.IsNullOrEmpty(authored.InstanceId)) continue;
                    // Scene-authored demo facilities are not in the runtime placement dictionary.
                    foreach (var renderer in entry.Value)
                    {
                        if (renderer == null || !renderer.enabled || renderer.sprite == null) continue;
                        Bounds bounds = renderer.bounds;
                        bounds.size = new Vector3(bounds.size.x, bounds.size.y, 1f);
                        if (!bounds.Intersects(cellBounds)) continue;
                        failure = BuildingPlacementFailure.Occupied;
                        return false;
                    }
                }
                if (placementElevators != null)
                {
                    foreach (var elevator in placementElevators)
                    {
                        if (elevator != null && elevator.isActiveAndEnabled
                            && elevator.GetPlacementExclusionBounds().Intersects(cellBounds))
                        {
                            failure = BuildingPlacementFailure.ElevatorSpace;
                            return false;
                        }
                    }
                }
                if ((occupiedBuildings.ContainsKey(cell) && !IsMovingBuildingCell(cell))
                    || (terrainTilemap != null && terrainTilemap.HasTile(cell)))
                {
                    failure = BuildingPlacementFailure.Occupied;
                    return false;
                }

                // 지면은 footprint 하단 행만 검사한다.
                // 높이 2 이상에서 윗칸에 cell+down 타일을 요구하면 빈 공간이 필요한 윗칸이 영원히 MissingGround가 된다.
                bool isBottomRow = cell.y == origin.y;
                Vector3Int groundCell = cell + Vector3Int.down;
                TileBase groundTile = terrainTilemap != null ? terrainTilemap.GetTile(groundCell) : null;
                if (isBottomRow
                    && ((occupiedBuildings.ContainsKey(groundCell) && !IsMovingBuildingCell(groundCell)
                         && !CanStackOnBuilding(selection.BuildingId, groundCell))
                        || (groundTile != null
                            && string.Equals(
                                groundTile.name,
                                ElevatorProtectedGroundTileName,
                                StringComparison.Ordinal))))
                {
                    failure = BuildingPlacementFailure.Occupied;
                    return false;
                }

                bool isLadder = selection.BuildingId == LadderBuildingId;
                if (isBottomRow && groundTile == null
                    && (isLadder ? !HasGroundedLadderBelow(groundCell) : selection.RequiresGround))
                {
                    failure = BuildingPlacementFailure.MissingGround;
                    return false;
                }
            }

            failure = BuildingPlacementFailure.None;
            return true;
        }

        private bool HasValidSelection(out BuildingPlacementFailure failure)
        {
            if (selection == null) { failure = BuildingPlacementFailure.NoSelection; return false; }
            if (string.IsNullOrWhiteSpace(selection.BuildingId) || selection.RuntimePrefab == null)
            {
                failure = BuildingPlacementFailure.InvalidDefinition;
                return false;
            }

            failure = BuildingPlacementFailure.None;
            return true;
        }

        private bool CanAffordSelection(out BuildingPlacementFailure failure)
        {
            // 시설 이동은 무료다. 지갑이 없거나 자원이 부족해도 위치 검사는 계속한다.
            if (IsMoving)
            {
                failure = BuildingPlacementFailure.None;
                return true;
            }

            if (sharedResourceWallet != null)
            {
                if (!sharedResourceWallet.CanAfford(selection.Costs))
                {
                    failure = BuildingPlacementFailure.CannotAfford;
                    return false;
                }
            }
            else if (resourceWallet == null)
            {
                failure = BuildingPlacementFailure.ResourceWalletUnavailable;
                return false;
            }
            else if (!resourceWallet.CanAfford(selection.BuildingId))
            {
                failure = BuildingPlacementFailure.CannotAfford;
                return false;
            }

            failure = BuildingPlacementFailure.None;
            return true;
        }

        public BuildingPlacementResult TryPlaceAt(Vector3Int origin)
        {
            if (IsMoving) return TryMoveAt(origin);
            if (!CanPlaceAt(origin, out BuildingPlacementFailure failure)) return Reject(failure, origin);
            BuildingPlacementDefinition definition = selection;
            Vector2Int footprint = definition.Footprint;
            // 2x2 등 다중 칸 시설은 footprint 중심에 생성해 점 표시 공간과 시각 위치를 맞춘다.
            GameObject instanceObject = Instantiate(
                definition.RuntimePrefab,
                FootprintWorldCenter(origin, footprint),
                Quaternion.identity,
                buildingRoot);
            if (instanceObject == null) return Reject(BuildingPlacementFailure.InstantiateFailed, origin);

            // 비용은 생성에 성공한 뒤에만 차감한다. 실패하면 생성물을 되돌린다.
            bool spent = sharedResourceWallet != null
                ? sharedResourceWallet.TrySpend(definition.Costs)
                : resourceWallet.TrySpend(definition.BuildingId);
            if (!spent)
            {
                Destroy(instanceObject);
                return Reject(BuildingPlacementFailure.SpendFailed, origin);
            }

            string instanceId = $"{definition.BuildingId}-{nextInstanceSequence++:D4}";
            BuildingInstance instance = instanceObject.GetComponent<BuildingInstance>() ?? instanceObject.AddComponent<BuildingInstance>();
            instance.Initialize(instanceId, definition.BuildingId, footprint);
            // B-206: 새 설치는 0.5초 건설 연출(시각 전용). 점유·전력·충돌은 아래에서 바로 확정되고,
            // 전력 바인딩보다 먼저 시작해야 켜짐 연출이 건설 뒤로 미뤄진다. 복원은 이 경로를 타지 않는다.
            FacilityConstructionEffect.Begin(instanceObject, definition.BuildingId);
            BindPowerNode(instanceObject, instanceId);
            foreach (Vector3Int cell in EnumerateFootprint(origin, footprint))
            {
                occupiedBuildings[cell] = definition.BuildingId;
            }
            RegisterSupportingGround(origin, footprint);
            StructuralSupport support = instanceObject.GetComponent<StructuralSupport>();
            bool reducedStructuralRisk = support != null
                && structuralIntegritySystem != null
                && structuralIntegritySystem.RegisterSupport(support);

            // 한 번의 선택은 한 시설만 확정한다. 이벤트 재진입과 같은 프레임 중복 확정을 함께 막는다.
            ClearSelection();
            var result = new BuildingPlacementResult(
                true,
                BuildingPlacementFailure.None,
                instanceId,
                definition.BuildingId,
                origin,
                reducedStructuralRisk,
                footprint);
            runtimeBuildings[instance] = result;
            BuildingPlaced?.Invoke(result);
            return result;
        }

        public bool TryBeginMoveAt(Vector3 worldPosition)
            => TryGetMovableAt(worldPosition, out var instance, out _) && TryBeginMove(instance);

        /// <summary>선택/점유를 변경하지 않고 실제 이동 가능한 대상과 바닥 중앙을 조회한다.</summary>
        public bool TryGetMovableAt(Vector3 worldPosition, out BuildingInstance instance, out Vector3 groundAnchor)
        {
            instance = null;
            groundAnchor = default;
            Vector3Int cell = WorldToCell(worldPosition);
            if (!occupiedBuildings.ContainsKey(cell)) return false;
            foreach (var entry in runtimeBuildings)
            {
                var placement = entry.Value;
                if (ContainsCell(placement.Cell, placement.Footprint, cell) && CanMoveInstance(entry.Key))
                {
                    instance = entry.Key;
                    groundAnchor = FootprintWorldCenter(placement.Cell, placement.Footprint);
                    var bottom = CellToWorld(placement.Cell);
                    var above = CellToWorld(placement.Cell + Vector3Int.up);
                    groundAnchor.y = bottom.y - (above.y - bottom.y) * 0.5f;
                    return true;
                }
            }
            return false;
        }

        private bool CanMoveInstance(BuildingInstance instance)
        {
            if (instance == null || !instance.gameObject.activeInHierarchy || !runtimeBuildings.ContainsKey(instance)
                || (instance.BuildingId != "building.light.basic"
                    && instance.BuildingId != "building.settlement.basic"
                    && instance.BuildingId != "building.charger.basic"
                    && instance.BuildingId != "building.clinic.basic"
                    && instance.BuildingId != "building.oxygen_refiller.basic"
                    && instance.BuildingId != "building.storage.basic")) return false;
            BuildingPlacementDefinition definition = FindDefinition(instance.BuildingId);
            return definition != null && definition.RuntimePrefab != null;
        }

        public bool TryBeginMove(BuildingInstance instance)
        {
            if (!CanMoveInstance(instance)) return false;
            Select(FindDefinition(instance.BuildingId));
            movingBuilding = instance;
            return true;
        }

        private bool IsMovingBuildingCell(Vector3Int cell)
        {
            return movingBuilding != null && runtimeBuildings.TryGetValue(movingBuilding, out var placement)
                && ContainsCell(placement.Cell, placement.Footprint, cell);
        }

        private static bool ContainsCell(Vector3Int origin, Vector2Int size, Vector3Int cell)
            => cell.z == origin.z && cell.x >= origin.x && cell.y >= origin.y
                && cell.x < origin.x + Mathf.Max(1, size.x)
                && cell.y < origin.y + Mathf.Max(1, size.y);

        public BuildingPlacementResult TryMoveAt(Vector3Int origin)
        {
            if (!IsMoving || !runtimeBuildings.TryGetValue(movingBuilding, out var old))
                return Reject(BuildingPlacementFailure.NoSelection, origin);
            if (!CanPlaceAt(origin, out var failure)) return Reject(failure, origin);
            BuildingInstance instance = movingBuilding;
            Vector2Int footprint = selection.Footprint;
            // Validation precedes every mutation; the original object and facility state survive.
            foreach (var cell in EnumerateFootprint(old.Cell, old.Footprint)) occupiedBuildings.Remove(cell);
            instance.transform.position = FootprintWorldCenter(origin, footprint);
            instance.Initialize(instance.InstanceId, instance.BuildingId, footprint);
            // 옮긴 시설도 새로 지을 때와 같은 시설별 건설 연출을 보여 준다(시각 전용, 이동 가능 시설만 이 경로를 탄다).
            FacilityConstructionEffect.Begin(instance.gameObject, instance.BuildingId);
            foreach (var cell in EnumerateFootprint(origin, footprint)) occupiedBuildings[cell] = instance.BuildingId;
            var result = new BuildingPlacementResult(true, BuildingPlacementFailure.None,
                instance.InstanceId, instance.BuildingId, origin, footprint: footprint);
            runtimeBuildings[instance] = result;
            supportingGroundCells.Clear();
            foreach (var entry in runtimeBuildings)
                if (entry.Key != null) RegisterSupportingGround(entry.Value.Cell, entry.Value.Footprint);
            powerNetworkSystem?.RequestRebuild();
            ClearSelection();
            // Moving is not construction: no wallet call and no BuildingPlaced quest/reward event.
            BuildingMoved?.Invoke(result);
            return result;
        }

        /// <summary>
        /// 단축키 확정용: 플레이어 기준 배치 반경 안에서 CanPlaceAt을 통과하는 칸 중
        /// 가장 가까운 칸을 고른다. 거리 동률이면 발밑 → 전방 → 아래/옆 순.
        /// 후보가 없으면 false와 대표 실패 사유를 반환한다.
        /// </summary>
        /// <param name="facingDirection">플레이어 전방 부호(+1 오른쪽, -1 왼쪽).</param>
        public bool TryFindBestPlacementCell(
            float facingDirection,
            out Vector3Int bestCell,
            out BuildingPlacementFailure failure)
        {
            bestCell = default;
            if (selection == null)
            {
                failure = BuildingPlacementFailure.NoSelection;
                return false;
            }

            if (!CanAffordSelection(out failure)) return false;

            Vector3 originWorld = placementOrigin != null
                ? placementOrigin.position
                : transform.position;
            Vector3Int playerCell = WorldToCell(originWorld);
            int facingSign = facingDirection > 0.01f ? 1 : facingDirection < -0.01f ? -1 : 1;
            int radius = Mathf.Max(1, Mathf.CeilToInt(maximumPlacementDistance > 0f
                ? maximumPlacementDistance
                : 6f));

            bool hasCandidate = false;
            Vector3Int candidate = default;
            float bestDistance = float.PositiveInfinity;
            int bestPreference = int.MaxValue;
            int bestManhattan = int.MaxValue;

            BuildingPlacementFailure nearestFailure = BuildingPlacementFailure.OutOfRange;
            float nearestFailureDistance = float.PositiveInfinity;
            int nearestFailurePreference = int.MaxValue;

            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    var cell = new Vector3Int(playerCell.x + dx, playerCell.y + dy, playerCell.z);
                    float distance = Vector2.Distance(originWorld, CellToWorld(cell));
                    if (maximumPlacementDistance > 0f && distance > maximumPlacementDistance + 0.001f)
                    {
                        continue;
                    }

                    int preference = RankPlacementPreference(cell, playerCell, facingSign);
                    int manhattan = Mathf.Abs(dx) + Mathf.Abs(dy);

                    if (CanPlaceAt(cell, out BuildingPlacementFailure cellFailure))
                    {
                        if (!hasCandidate
                            || distance < bestDistance - 0.0001f
                            || (Mathf.Abs(distance - bestDistance) <= 0.0001f
                                && (preference < bestPreference
                                    || (preference == bestPreference && manhattan < bestManhattan))))
                        {
                            hasCandidate = true;
                            candidate = cell;
                            bestDistance = distance;
                            bestPreference = preference;
                            bestManhattan = manhattan;
                        }
                    }
                    else if (cellFailure != BuildingPlacementFailure.None
                             && (distance < nearestFailureDistance - 0.0001f
                                 || (Mathf.Abs(distance - nearestFailureDistance) <= 0.0001f
                                     && (preference < nearestFailurePreference
                                         || (preference == nearestFailurePreference
                                             && PreferFailure(cellFailure, nearestFailure))))))
                    {
                        nearestFailure = cellFailure;
                        nearestFailureDistance = distance;
                        nearestFailurePreference = preference;
                    }
                }
            }

            if (hasCandidate)
            {
                bestCell = candidate;
                failure = BuildingPlacementFailure.None;
                return true;
            }

            failure = nearestFailure;
            bestCell = playerCell;
            return false;
        }

        /// <summary>
        /// 단축키 확정: 최적 칸에 1회 설치한다. 성공 시 비용 1회 차감·선택 해제(좌클릭과 동일).
        /// 후보가 없을 때는 PlacementRejected를 올리지 않고 실패 결과만 반환한다(선택 유지·사유 표시용).
        /// </summary>
        public BuildingPlacementResult TryPlaceNearest(float facingDirection)
        {
            if (!TryFindBestPlacementCell(facingDirection, out Vector3Int cell, out BuildingPlacementFailure failure))
            {
                return new BuildingPlacementResult(
                    false,
                    failure,
                    string.Empty,
                    selection != null ? selection.BuildingId : string.Empty,
                    cell);
            }

            return TryPlaceAt(cell);
        }

        /// <summary>
        /// 거리 동률 시 우선순위. 값이 작을수록 우선.
        /// 0 발밑(동일 칸) → 1 발밑 축(동일 X) → 2 전방 수평 → 3 전방 기타 → 4 아래 → 5 옆 → 6 기타.
        /// </summary>
        public static int RankPlacementPreference(
            Vector3Int cell,
            Vector3Int playerCell,
            int facingSign)
        {
            int dx = cell.x - playerCell.x;
            int dy = cell.y - playerCell.y;
            if (dx == 0 && dy == 0)
            {
                return 0;
            }

            if (dx == 0)
            {
                return 1;
            }

            bool facing = facingSign != 0 && Mathf.Sign(dx) == facingSign;
            if (facing && dy == 0)
            {
                return 2;
            }

            if (facing)
            {
                return 3;
            }

            if (dy < 0)
            {
                return 4;
            }

            if (dx != 0)
            {
                return 5;
            }

            return 6;
        }

        /// <summary>
        /// 후보 부재 시 플레이어에게 더 유용한 실패 사유를 고른다.
        /// 자원 부족 &gt; 지면 없음 &gt; 점유 &gt; 허용 구역 밖 &gt; 거리 초과 순.
        /// </summary>
        private static bool PreferFailure(
            BuildingPlacementFailure candidate,
            BuildingPlacementFailure current)
        {
            return FailurePriority(candidate) < FailurePriority(current);
        }

        private static int FailurePriority(BuildingPlacementFailure failure)
        {
            switch (failure)
            {
                case BuildingPlacementFailure.CannotAfford:
                    return 0;
                case BuildingPlacementFailure.MissingGround:
                    return 1;
                case BuildingPlacementFailure.Occupied:
                case BuildingPlacementFailure.ElevatorSpace:
                    return 2;
                case BuildingPlacementFailure.OutsideAllowedArea:
                    return 3;
                case BuildingPlacementFailure.OutOfRange:
                    return 4;
                case BuildingPlacementFailure.ResourceWalletUnavailable:
                    return 5;
                case BuildingPlacementFailure.InvalidDefinition:
                    return 6;
                default:
                    return 10;
            }
        }

        /// <summary>
        /// 월드 스냅샷 복원 직전 호출. 기존 Runtime 시설을 제거하고 점유/멱등 상태를 초기화한다.
        /// 지갑·선택 상태는 건드리지 않는다.
        /// </summary>
        public void PrepareForWorldRestore()
        {
            ClearSelection();
            runtimeBuildings.Clear();
            WorldRestorePreparing?.Invoke();
            Transform root = buildingRoot != null ? buildingRoot : transform;
            for (int index = root.childCount - 1; index >= 0; index--)
            {
                Transform child = root.GetChild(index);
                if (child == null) continue;
                BuildingInstance building = child.GetComponent<BuildingInstance>();
                if (building == null) continue;
                StructuralSupport support = child.GetComponent<StructuralSupport>();
                if (support != null) structuralIntegritySystem?.UnregisterSupport(support);
                DestroyRuntime(child.gameObject);
            }

            occupiedBuildings.Clear();
            supportingGroundCells.Clear();
            restoredInstanceIds.Clear();
            savedBuildingCells.Clear();
            nextInstanceSequence = 1;
        }

        /// <summary>시설의 현재 배치 원점으로 같은 타일맵 평면의 설치 시설까지 거리를 비교한다.</summary>
        public bool IsWithinRangeOfBuilding(BuildingInstance instance, string buildingId, int range)
        {
            if (instance == null || !runtimeBuildings.TryGetValue(instance, out var placement))
            {
                return false;
            }

            foreach (var entry in runtimeBuildings)
            {
                if (entry.Key == null || !entry.Key.isActiveAndEnabled || entry.Value.BuildingId != buildingId)
                {
                    continue;
                }

                var delta = entry.Value.Cell - placement.Cell;
                if (delta.z == 0 && delta.sqrMagnitude <= range * range)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>설치된 완충판의 현재 윗면 높이. 완충판이 아니거나 없으면 false(저장 캡처용).</summary>
        public bool TryGetCushionHeight(string instanceId, out float height)
        {
            height = 0f;
            if (string.IsNullOrEmpty(instanceId)) return false;
            foreach (var entry in runtimeBuildings)
            {
                if (entry.Key == null || entry.Key.InstanceId != instanceId) continue;
                if (!entry.Key.TryGetComponent<CushionPad>(out var pad)) return false;
                height = pad.CurrentHeight;
                return true;
            }

            return false;
        }

        /// <summary>Restores a previously placed building without querying or spending the App-owned wallet.</summary>
        public bool TryRestoreBuilding(BuildingSnapshotDto snapshot)
            => TryRestoreBuilding(snapshot, out _);

        /// <summary>Reserve original save areas before enlarging any facility, independently of restore order.</summary>
        public void ReserveSavedBuildingAreas(IEnumerable<BuildingSnapshotDto> snapshots)
        {
            savedBuildingCells.Clear();
            foreach (var snapshot in snapshots)
            {
                var definition = FindDefinition(snapshot.buildingTypeId);
                if (definition == null) continue;
                var origin = new Vector3Int(snapshot.x, snapshot.y, 0);
                foreach (var cell in EnumerateFootprint(origin, SavedFootprint(snapshot, definition)))
                    savedBuildingCells[cell] = snapshot.instanceId;
            }
        }

        public bool TryRestoreBuilding(BuildingSnapshotDto snapshot, out BuildingSnapshotDto restoredSnapshot)
        {
            restoredSnapshot = snapshot;
            if (string.IsNullOrWhiteSpace(snapshot.instanceId) || restoredInstanceIds.Contains(snapshot.instanceId)) return false;
            BuildingPlacementDefinition definition = FindDefinition(snapshot.buildingTypeId);
            if (definition == null || definition.RuntimePrefab == null) return false;

            var cell = new Vector3Int(snapshot.x, snapshot.y, 0);
            // Missing charger dimensions are legacy 1x1. Outposts originally used 2x2;
            // retain explicitly saved 1x2 outposts instead of expanding into adjacent facilities.
            // Only known footprints are accepted, never arbitrary save dimensions.
            Vector2Int footprint = SavedFootprint(snapshot, definition);
            bool tallUtility = snapshot.buildingTypeId == "building.light.basic"
                || snapshot.buildingTypeId == "building.settlement.basic";
            if (tallUtility && footprint != definition.Footprint)
            {
                if (CanExpandSavedBuilding(snapshot, cell, footprint, definition.Footprint))
                    footprint = definition.Footprint;
                else
                    Debug.LogWarning($"[SubTerra] Saved facility {snapshot.instanceId} could not expand because its new area is blocked; its original position and size were preserved.");
            }
            restoredSnapshot.footprintWidth = footprint.x;
            restoredSnapshot.footprintHeight = footprint.y;
            GameObject instanceObject = Instantiate(
                definition.RuntimePrefab,
                FootprintWorldCenter(cell, footprint),
                Quaternion.identity,
                buildingRoot != null ? buildingRoot : transform);
            BuildingInstance instance = instanceObject.GetComponent<BuildingInstance>() ?? instanceObject.AddComponent<BuildingInstance>();
            instance.Initialize(snapshot.instanceId, snapshot.buildingTypeId, footprint);
            // 완충판 높이 복원. 옛 세이브(필드 없음=0)나 깨진 값은 기본(최소) 높이로 둔다.
            if (instanceObject.TryGetComponent<CushionPad>(out var cushionPad))
            {
                cushionPad.SetHeight(snapshot.cushionHeight);
                restoredSnapshot.cushionHeight = cushionPad.CurrentHeight;
            }
            runtimeBuildings[instance] = new BuildingPlacementResult(true, BuildingPlacementFailure.None,
                snapshot.instanceId, snapshot.buildingTypeId, cell, footprint: footprint);
            BindPowerNode(instanceObject, snapshot.instanceId);
            foreach (Vector3Int occupied in EnumerateFootprint(cell, footprint))
            {
                occupiedBuildings[occupied] = definition.BuildingId;
            }
            RegisterSupportingGround(cell, footprint);
            StructuralSupport support = instanceObject.GetComponent<StructuralSupport>();
            if (support != null) structuralIntegritySystem?.RegisterSupport(support);
            restoredInstanceIds.Add(snapshot.instanceId);

            // 멱등 복원 시 이후 배치 시퀀스가 저장 인스턴스 ID와 겹치지 않게 시퀀스를 전진시킨다.
            int separator = snapshot.instanceId.LastIndexOf('-');
            if (separator >= 0
                && int.TryParse(snapshot.instanceId.Substring(separator + 1), out int sequence)
                && sequence >= nextInstanceSequence)
            {
                nextInstanceSequence = sequence + 1;
            }

            BuildingRestored?.Invoke(new BuildingPlacementResult(
                true,
                BuildingPlacementFailure.None,
                snapshot.instanceId,
                snapshot.buildingTypeId,
                cell,
                footprint: footprint));

            return true;
        }

        private static Vector2Int SavedFootprint(BuildingSnapshotDto snapshot, BuildingPlacementDefinition definition)
        {
            if (snapshot.buildingTypeId == "building.charger.basic")
                return snapshot.footprintWidth == 2 && snapshot.footprintHeight == 2 ? new Vector2Int(2, 2) : Vector2Int.one;
            if (snapshot.buildingTypeId == "building.outpost_core.basic")
                return snapshot.footprintWidth == 1 && snapshot.footprintHeight == 2 ? new Vector2Int(1, 2) : new Vector2Int(2, 2);
            if (snapshot.buildingTypeId == "building.light.basic" || snapshot.buildingTypeId == "building.settlement.basic")
                return snapshot.footprintWidth == 1 && snapshot.footprintHeight == 2 ? new Vector2Int(1, 2) : Vector2Int.one;
            return definition.Footprint;
        }

        private bool CanExpandSavedBuilding(BuildingSnapshotDto snapshot, Vector3Int origin, Vector2Int original, Vector2Int enlarged)
        {
            if (allowedPlacementArea != null && !allowedPlacementArea.OverlapPoint(FootprintWorldCenter(origin, enlarged)))
                return false;
            foreach (var cell in EnumerateFootprint(origin, enlarged))
            {
                if (cell.x < origin.x + original.x && cell.y < origin.y + original.y) continue;
                if (occupiedBuildings.ContainsKey(cell) || (terrainTilemap != null && terrainTilemap.HasTile(cell)))
                    return false;
                if (savedBuildingCells.TryGetValue(cell, out var owner) && owner != snapshot.instanceId)
                    return false;
                var center = terrainTilemap != null ? terrainTilemap.GetCellCenterWorld(cell) : (Vector3)cell;
                var size = terrainTilemap != null ? terrainTilemap.layoutGrid.cellSize : Vector3.one;
                var bounds = new Bounds(center, new Vector3(size.x * 0.98f, size.y * 0.98f, 1f));
                if (placementElevators != null)
                    foreach (var elevator in placementElevators)
                        if (elevator != null && elevator.isActiveAndEnabled && elevator.GetPlacementExclusionBounds().Intersects(bounds))
                            return false;
                foreach (var entry in authoredBuildingRenderers)
                {
                    if (entry.Key == null || !entry.Key.gameObject.activeInHierarchy || string.IsNullOrEmpty(entry.Key.InstanceId)) continue;
                    foreach (var renderer in entry.Value)
                        if (renderer != null && renderer.enabled && renderer.sprite != null && renderer.bounds.Intersects(bounds))
                            return false;
                }
            }
            return true;
        }

        private void BindPowerNode(GameObject instanceObject, string instanceId)
        {
            PowerNode powerNode = instanceObject.GetComponent<PowerNode>();
            if (powerNode == null)
            {
                return;
            }

            powerNode.SetEntityId(instanceId);
            powerNode.SetNetwork(powerNetworkSystem);
        }

        /// <summary>사다리는 동일한 사다리의 최상단에 이어서 설치할 수 있다.</summary>
        private bool CanStackOnBuilding(string buildingId, Vector3Int groundCell)
        {
            return string.Equals(buildingId, LadderBuildingId, StringComparison.Ordinal)
                && occupiedBuildings.TryGetValue(groundCell, out string supportingBuildingId)
                && string.Equals(supportingBuildingId, LadderBuildingId, StringComparison.Ordinal);
        }

        private bool HasGroundedLadderBelow(Vector3Int cell)
        {
            if (terrainTilemap == null) return false;
            while (occupiedBuildings.TryGetValue(cell, out string buildingId) && buildingId == LadderBuildingId)
            {
                cell += Vector3Int.down;
                if (terrainTilemap.HasTile(cell)) return true;
            }

            return false;
        }

        private BuildingPlacementResult Reject(BuildingPlacementFailure failure, Vector3Int cell)
        {
            var result = new BuildingPlacementResult(false, failure, string.Empty, selection != null ? selection.BuildingId : string.Empty, cell);
            PlacementRejected?.Invoke(result);
            return result;
        }

        private BuildingPlacementDefinition FindDefinition(string buildingId)
        {
            if (selection != null && selection.BuildingId == buildingId) return selection;
            foreach (BuildingPlacementDefinition definition in restoreDefinitions)
            {
                if (definition != null && definition.BuildingId == buildingId) return definition;
            }
            return null;
        }

        public Vector3 GetSelectedPlacementCenter(Vector3Int origin)
        {
            return FootprintWorldCenter(origin, selection.Footprint);
        }

        private Vector3 CellToWorld(Vector3Int cell)
        {
            return terrainTilemap != null ? terrainTilemap.GetCellCenterWorld(cell) : cell;
        }

        /// <summary>발자국 좌하단~우상단 셀 중심의 중간점. 1x1이면 단일 셀 중심과 동일.</summary>
        private Vector3 FootprintWorldCenter(Vector3Int origin, Vector2Int size)
        {
            int width = Mathf.Max(1, size.x);
            int height = Mathf.Max(1, size.y);
            if (width == 1 && height == 1)
            {
                return CellToWorld(origin);
            }

            Vector3 min = CellToWorld(origin);
            Vector3 max = CellToWorld(origin + new Vector3Int(width - 1, height - 1, 0));
            return (min + max) * 0.5f;
        }

        private static IEnumerable<Vector3Int> EnumerateFootprint(Vector3Int origin, Vector2Int size)
        {
            int width = Mathf.Max(1, size.x);
            int height = Mathf.Max(1, size.y);
            for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                yield return origin + new Vector3Int(x, y, 0);
        }

        private void RegisterSupportingGround(Vector3Int origin, Vector2Int footprint)
        {
            int width = Mathf.Max(1, footprint.x);
            for (int x = 0; x < width; x++)
            {
                Vector3Int groundCell = origin + new Vector3Int(x, -1, 0);
                // 실제 지반 위에 설치됐다면 시설 종류와 관계없이 보호한다.
                if (terrainTilemap != null && terrainTilemap.HasTile(groundCell))
                {
                    supportingGroundCells.Add(groundCell);
                }
            }

            BindSupportingGroundProtection();
        }

        private void BindSupportingGroundProtection()
        {
            if (structuralIntegritySystem != null)
            {
                structuralIntegritySystem.SetCellProtectionPredicate(IsGroundSupportingBuilding);
            }
        }

        private static void DestroyRuntime(UnityEngine.Object target)
        {
            if (target == null) return;
            if (Application.isPlaying) Destroy(target);
            else DestroyImmediate(target);
        }
    }
}
