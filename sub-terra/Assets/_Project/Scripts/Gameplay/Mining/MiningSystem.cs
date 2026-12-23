using System;
using SubTerra.Shared;
using UnityEngine;
using UnityEngine.Tilemaps;
using Unity.Profiling;

namespace SubTerra.Gameplay.Mining
{
    public enum MiningPhase
    {
        Idle = 0,
        Mining = 1,
        Completed = 2,
        Cancelled = 3,
        Failed = 4
    }

    public enum MiningFailureReason
    {
        None = 0,
        InvalidTarget = 1,
        NotMineable = 2,
        DrillLevelTooLow = 3,
        InsufficientEnergy = 4,
        InventoryFull = 5,
        TargetChanged = 6,
        DependencyMissing = 7,
        InvalidReward = 8,
        OutOfRange = 9,
        DeepZoneLocked = 10
    }

    public readonly struct MiningProgressState
    {
        public MiningPhase Phase { get; }
        public MiningFailureReason FailureReason { get; }
        public float Progress { get; }
        public float Duration { get; }
        public int EnergyCost { get; }

        public MiningProgressState(
            MiningPhase phase,
            MiningFailureReason failureReason,
            float progress,
            float duration,
            int energyCost)
        {
            Phase = phase;
            FailureReason = failureReason;
            Progress = progress;
            Duration = duration;
            EnergyCost = energyCost;
        }
    }

    public static class MiningEnergyCostCalculator
    {
        public static int Calculate(
            int baseCost,
            float efficiencyMultiplier,
            float currentRemainder,
            out float nextRemainder)
        {
            if (baseCost <= 0)
            {
                nextRemainder = currentRemainder;
                return 0;
            }

            var efficiency = efficiencyMultiplier;
            if (efficiency <= 0f || float.IsNaN(efficiency) || float.IsInfinity(efficiency))
            {
                efficiency = 1f;
            }

            var accumulatedCost = currentRemainder + baseCost / efficiency;
            var chargedCost = Mathf.Max(0, Mathf.CeilToInt(accumulatedCost - 0.0001f));
            nextRemainder = accumulatedCost - chargedCost;
            return chargedCost;
        }
    }

    public sealed class MiningSystem : MonoBehaviour
    {
        private const string LockedSignalTileId = "tile.locked.signal";
        private static readonly ProfilerMarker TickMarker = new("SubTerra.Mining.Tick");
        private static readonly ProfilerMarker CompleteMarker = new("SubTerra.Mining.Complete");
        private static readonly ProfilerMarker TransactionMarker = new("SubTerra.Mining.Transaction");
        private static readonly ProfilerMarker RemoveTileMarker = new("SubTerra.Mining.RemoveTile");
        private static readonly ProfilerMarker SubscribersMarker = new("SubTerra.Mining.Subscribers");

        [SerializeField] private Tilemap foregroundTilemap;
        [SerializeField] private MiningTileResolver tileResolver;
        [SerializeField] private MonoBehaviour rewardReceiverBehaviour;
        [SerializeField] private MonoBehaviour miningTransactionBehaviour;
        [SerializeField] private MonoBehaviour upgradeEffectProviderBehaviour;
        [SerializeField] private Sprite resourceDropSprite;
        [SerializeField] private Vector3Int[] protectedCells = Array.Empty<Vector3Int>();
        [SerializeField, Min(0.1f)] private float defaultMiningDuration = 1f;
        [SerializeField, Min(0.1f)] private float resourceDropSize = 0.35f;

        private IMiningRewardReceiver rewardReceiver;
        private IMiningTransaction miningTransaction;
        private IUpgradeEffectProvider upgradeEffects;
        private IDeepZoneAccessProvider deepZoneAccess;
        private Func<Vector3Int, bool> cellProtectionPredicate;
        private int deepZoneTopY;
        private int deepZoneMinDepth;
        private int deepZoneMaxDepth;
        private bool hasDeepZoneBoundary;
        private TileBase depthScaledGoldTile;
        private int depthScaledGoldTopY;
        private Vector3Int activeCell;
        private TileBase activeTileAsset;
        private MiningTileDto activeTile;
        private float elapsed;
        private float energyRoundingRemainder;
        private float pendingEnergyRoundingRemainder;
        private float lastEnergyEfficiency = 1f;

        public bool IsMining { get; private set; }
        public Vector3Int ActiveCell => activeCell;
        public Tilemap ForegroundTilemap => foregroundTilemap;
        public bool HasMiningPower { get; private set; } = true;
        public float Progress { get; private set; }
        public float EffectiveDuration { get; private set; }
        public int RequiredEnergy { get; private set; }
        public int SpawnedResourceDropCount { get; private set; }
        public MiningFailureReason LastFailure { get; private set; }
        public event Action<Vector3Int, MiningTileDto> TileMined;
        public event Action<Vector3Int> DeepZoneSignalAccessed;
        public event Action<MiningProgressState> ProgressChanged;

        private void Awake() => ResolveServices();

        public void SetRuntimeServices(
            IMiningTransaction transaction,
            IUpgradeEffectProvider effectProvider,
            IDeepZoneAccessProvider deepZoneAccessProvider = null)
        {
            miningTransaction = transaction;
            upgradeEffects = effectProvider;
            deepZoneAccess = deepZoneAccessProvider;
        }

        public void SetMiningPowerAvailable(bool available)
        {
            HasMiningPower = available;
            if (!available && IsMining)
            {
                Fail(MiningFailureReason.InsufficientEnergy);
            }
        }

        /// <summary>시설 배치처럼 런타임에 변하는 채굴 금지 셀 판정을 연결한다.</summary>
        public void SetCellProtectionPredicate(Func<Vector3Int, bool> predicate)
        {
            cellProtectionPredicate = predicate;
        }

        public bool TryResolveTile(TileBase tile, out MiningTileDto definition)
        {
            definition = default;
            return tileResolver != null && tileResolver.TryResolve(tile, out definition);
        }

        public void ConfigureDeepZoneBoundary(int topY, int minDepth, int maxDepth)
        {
            deepZoneTopY = topY;
            deepZoneMinDepth = Mathf.Max(1, minDepth);
            deepZoneMaxDepth = Mathf.Max(deepZoneMinDepth, maxDepth);
            hasDeepZoneBoundary = true;
        }

        public void ConfigureDepthScaledGoldTile(TileBase tile, int topY)
        {
            depthScaledGoldTile = tile;
            depthScaledGoldTopY = topY;
        }

        public bool TryStartMining(Vector3Int cell)
        {
            if (IsMining && activeCell == cell)
            {
                return true;
            }

            if (IsMining)
            {
                CancelMining();
            }

            ResolveServices();
            if (!HasMiningPower)
            {
                return Fail(MiningFailureReason.InsufficientEnergy);
            }

            var failure = GetTerrainFailure(cell, out var tile, out var definition);
            if (failure != MiningFailureReason.None)
            {
                return Fail(failure);
            }

            RequiredEnergy = CalculateEnergyCost(definition.energyCost, recordRemainder: true);
            failure = GetEnergyFailure(RequiredEnergy);
            if (failure != MiningFailureReason.None)
            {
                return Fail(failure);
            }

            activeCell = cell;
            activeTileAsset = tile;
            activeTile = definition;
            elapsed = 0f;
            Progress = 0f;
            LastFailure = MiningFailureReason.None;
            EffectiveDuration = CalculateDuration(definition.miningTime);
            IsMining = true;
            Publish(MiningPhase.Mining);
            return true;
        }

        public bool TryStartMiningFrom(Vector2 origin, float facingDirection, float range)
        {
            return TryGetDirectionalCell(origin, facingDirection, range, out var cell)
                && TryStartMining(cell);
        }

        /// <summary>캐릭터가 있는 셀의 상하좌우 인접 블록을 기존 거리·채굴 검증으로 처리한다.</summary>
        public bool TryStartMiningInDirection(Vector2 origin, Vector2 direction, float range)
        {
            if (foregroundTilemap == null) return Fail(MiningFailureReason.DependencyMissing);
            if (direction == Vector2.zero) return Fail(MiningFailureReason.InvalidTarget);
            return TryGetAdjacentCell(origin, direction, range, out var cell) && TryStartMining(cell);
        }

        /// <summary>
        /// 채굴을 시작하지 않고 키보드(엔터·채굴 방향키)가 고를 칸만 돌려준다(B-202 과녁용).
        /// 방향키는 인접 한 칸, 엔터는 바라보는 옆칸 → 위 → 아래 순, 사다리에서는 좌우 한 칸만 쓴다.
        /// 시작 경로(TryStartMiningInDirection·TryStartMiningFrom)와 같은 계산을 공유한다.
        /// </summary>
        public bool TryGetKeyboardTarget(
            Vector2 origin,
            float facingDirection,
            Vector2 miningDirection,
            bool onLadder,
            float range,
            out Vector3Int cell)
        {
            cell = default;
            if (foregroundTilemap == null) return false;
            if (onLadder)
            {
                if (miningDirection.y != 0f) return false;
                Vector2 direction = miningDirection != Vector2.zero
                    ? miningDirection
                    : new Vector2(facingDirection, 0f);
                return direction != Vector2.zero && TryGetAdjacentCell(origin, direction, range, out cell);
            }

            return miningDirection != Vector2.zero
                ? TryGetAdjacentCell(origin, miningDirection, range, out cell)
                : TryGetDirectionalCell(origin, facingDirection, range, out cell);
        }

        /// <summary>마우스가 가리키는 칸만 돌려준다. 클릭 채굴(TryStartMiningAtWorldPoint)과 같은 칸 계산이다.</summary>
        public bool TryGetPointerTarget(
            Vector2 worldPoint,
            Vector2 origin,
            bool onLadder,
            float range,
            out Vector3Int cell)
        {
            if (!TryGetWorldPointCell(worldPoint, origin, range, out cell)) return false;
            return !onLadder || IsLadderPointerCell(foregroundTilemap, origin, cell);
        }

        /// <summary>사다리에서는 같은 높이의 다른 x 칸만 마우스 목표로 허용한다.</summary>
        public static bool IsLadderPointerCell(Tilemap tilemap, Vector2 origin, Vector3Int targetCell)
        {
            if (tilemap == null) return false;
            Vector3Int playerCell = tilemap.WorldToCell(origin);
            return targetCell.y == playerCell.y && targetCell.x != playerCell.x;
        }

        /// <summary>채굴 시작 전에 칸이 캘 수 있는 지형인지(보호·타일·잠금·드릴 레벨) 상태 변경 없이 확인한다. 전력은 보지 않는다.</summary>
        public bool IsTargetTerrainMineable(Vector3Int cell)
        {
            ResolveServices();
            return GetTerrainFailure(cell, out _, out _) == MiningFailureReason.None;
        }

        /// <summary>
        /// 실패 후 플레이어가 실제로 채굴 가능한 지형 앞으로 이동했으면 남은 실패 표시 상태를 지운다.
        /// 입력 없이 상태만 확인하므로 타일, 전력, 화물은 변경하지 않는다.
        /// </summary>
        public bool ClearFailureIfDirectionalTargetMineable(
            Vector2 origin,
            float facingDirection,
            float range)
        {
            if (IsMining || LastFailure == MiningFailureReason.None)
            {
                return false;
            }

            ResolveServices();
            if (!TryGetDirectionalCell(origin, facingDirection, range, out var cell)
                || GetTerrainFailure(cell, out _, out _) != MiningFailureReason.None)
            {
                return false;
            }

            LastFailure = MiningFailureReason.None;
            Publish(MiningPhase.Idle);
            return true;
        }

        public bool TryStartMiningAtWorldPoint(Vector2 worldPoint, Vector2 origin, float range)
        {
            return TryGetWorldPointCell(worldPoint, origin, range, out var cell)
                && TryStartMining(cell);
        }

        public bool CanStartMiningAtWorldPoint(Vector2 worldPoint, Vector2 origin, float range)
        {
            ResolveServices();
            return HasMiningPower
                && TryGetWorldPointCell(worldPoint, origin, range, out var cell)
                && GetTerrainFailure(cell, out _, out var definition) == MiningFailureReason.None
                && GetEnergyFailure(CalculateEnergyCost(definition.energyCost, recordRemainder: false))
                    == MiningFailureReason.None;
        }

        public bool TryMineInstant(Vector3Int cell)
        {
            if (!TryStartMining(cell))
            {
                return false;
            }

            return IsMining ? CompleteMining() : LastFailure == MiningFailureReason.None;
        }

        public bool TryMineInstantFrom(Vector2 origin, float facingDirection, float range)
        {
            return TryGetDirectionalCell(origin, facingDirection, range, out var cell)
                && TryMineInstant(cell);
        }

        public bool TryMineInstantAtWorldPoint(Vector2 worldPoint, Vector2 origin, float range)
        {
            return TryGetWorldPointCell(worldPoint, origin, range, out var cell)
                && TryMineInstant(cell);
        }

        public void TickMining(float deltaTime)
        {
            using var tickSample = TickMarker.Auto();
            if (!ValidateActiveMining())
            {
                return;
            }

            elapsed += Mathf.Max(0f, deltaTime);
            Progress = Mathf.Clamp01(elapsed / EffectiveDuration);
            Publish(MiningPhase.Mining);
            if (Progress >= 1f)
            {
                CompleteMining();
            }
        }

        public void TickMining(float deltaTime, Vector2 origin, float range)
        {
            if (IsMining && !IsCellInRange(activeCell, origin, range))
            {
                Fail(MiningFailureReason.OutOfRange);
                return;
            }

            TickMining(deltaTime);
        }

        public void CancelMining()
        {
            if (!IsMining)
            {
                return;
            }

            IsMining = false;
            elapsed = 0f;
            Progress = 0f;
            LastFailure = MiningFailureReason.None;
            Publish(MiningPhase.Cancelled);
        }

        private bool ValidateActiveMining()
        {
            if (!IsMining)
            {
                return false;
            }

            if (!HasMiningPower
                || (RequiredEnergy > 0
                    && (miningTransaction == null
                        || !miningTransaction.CanAffordEnergy(RequiredEnergy))))
            {
                Fail(miningTransaction == null && HasMiningPower
                    ? MiningFailureReason.DependencyMissing
                    : MiningFailureReason.InsufficientEnergy);
                return false;
            }

            if (IsCellProtected(activeCell))
            {
                Fail(MiningFailureReason.NotMineable);
                return false;
            }

            if (foregroundTilemap.GetTile(activeCell) != activeTileAsset)
            {
                Fail(MiningFailureReason.TargetChanged);
                return false;
            }

            return true;
        }

        private bool IsCellProtected(Vector3Int cell)
        {
            return Array.IndexOf(protectedCells, cell) >= 0
                || (cellProtectionPredicate != null && cellProtectionPredicate(cell));
        }

        private MiningFailureReason GetTerrainFailure(Vector3Int cell, out TileBase tile, out MiningTileDto definition)
        {
            tile = null;
            definition = default;
            if (foregroundTilemap == null || tileResolver == null)
            {
                return MiningFailureReason.DependencyMissing;
            }

            if (IsCellProtected(cell))
            {
                return MiningFailureReason.NotMineable;
            }

            tile = foregroundTilemap.GetTile(cell);
            if (!TryResolveTile(tile, out definition))
            {
                return MiningFailureReason.InvalidTarget;
            }

            if ((definition.tileId == LockedSignalTileId || IsDeepZoneCell(cell))
                && deepZoneAccess?.IsDeepZoneUnlocked != true)
            {
                return MiningFailureReason.DeepZoneLocked;
            }

            if (!definition.isMineable)
            {
                return MiningFailureReason.NotMineable;
            }

            int drillLevel = upgradeEffects?.GetDrillLevel() ?? 0;
            return drillLevel < Mathf.Max(0, definition.requiredDrillLevel)
                ? MiningFailureReason.DrillLevelTooLow
                : MiningFailureReason.None;
        }

        private MiningFailureReason GetEnergyFailure(int requiredEnergy)
        {
            if (requiredEnergy <= 0) return MiningFailureReason.None;
            if (miningTransaction == null) return MiningFailureReason.DependencyMissing;
            return miningTransaction.CanAffordEnergy(requiredEnergy)
                ? MiningFailureReason.None
                : MiningFailureReason.InsufficientEnergy;
        }

        private bool IsDeepZoneCell(Vector3Int cell)
        {
            if (!hasDeepZoneBoundary)
            {
                return false;
            }

            int depth = deepZoneTopY - cell.y + 1;
            return depth >= deepZoneMinDepth && depth <= deepZoneMaxDepth;
        }

        private bool CompleteMining()
        {
            using var completeSample = CompleteMarker.Auto();
            if (!ValidateActiveMining())
            {
                return false;
            }

            if (activeTileAsset == depthScaledGoldTile && activeTile.goldDrop > 0)
            {
                long depth = Math.Max(1L, (long)depthScaledGoldTopY - activeCell.y + 1);
                activeTile.goldDrop = (int)Math.Min(int.MaxValue, depth * activeTile.goldDrop);
            }

            if (miningTransaction != null)
            {
                using var transactionSample = TransactionMarker.Auto();
                var commit = miningTransaction.TryCommitMining(
                    activeTile.mineralId,
                    activeTile.quantity,
                    RequiredEnergy,
                    activeTile.goldDrop);
                if (!commit.Succeeded)
                {
                    Fail(ToFailureReason(commit.Status));
                    return false;
                }
            }
            else if (RequiredEnergy > 0 || activeTile.goldDrop > 0)
            {
                return Fail(MiningFailureReason.DependencyMissing);
            }

            // 성공한 채굴만 소수점 비용을 다음 채굴로 넘긴다. 취소·실패는 누적값을 바꾸지 않는다.
            energyRoundingRemainder = pendingEnergyRoundingRemainder;

            TileBase tile = foregroundTilemap.GetTile(activeCell);
            if (tile != activeTileAsset)
            {
                return Fail(MiningFailureReason.TargetChanged);
            }

            Sprite minedSprite = foregroundTilemap.GetSprite(activeCell);
            Color minedColor = tile is Tile coloredTile ? coloredTile.color : Color.white;
            using (RemoveTileMarker.Auto()) foregroundTilemap.SetTile(activeCell, null);

            if (miningTransaction == null
                && rewardReceiver != null
                && !string.IsNullOrEmpty(activeTile.mineralId)
                && activeTile.quantity > 0)
            {
                rewardReceiver.AddMineral(activeTile.mineralId, activeTile.quantity);
            }
            else if (miningTransaction == null
                && rewardReceiver == null
                && !string.IsNullOrEmpty(activeTile.mineralId))
            {
                // Inventory 소유자가 없을 때만 월드 드롭을 만든다. 두 보상 경로를 동시에 만들지 않는다.
                SpawnResourceDrop(activeCell, activeTile.mineralId, minedSprite, minedColor);
            }

            IsMining = false;
            Progress = 1f;
            LastFailure = MiningFailureReason.None;
            if (activeTile.tileId == LockedSignalTileId)
            {
                DeepZoneSignalAccessed?.Invoke(activeCell);
            }

            using (SubscribersMarker.Auto()) TileMined?.Invoke(activeCell, activeTile);
            Publish(MiningPhase.Completed);
            return true;
        }

        private bool TryGetDirectionalCell(
            Vector2 origin,
            float facingDirection,
            float range,
            out Vector3Int cell)
        {
            return TryGetDirectionalCell(foregroundTilemap, origin, facingDirection, range, out cell);
        }

        public static bool TryGetDirectionalCell(
            Tilemap tilemap,
            Vector2 origin,
            float facingDirection,
            float range,
            out Vector3Int cell)
        {
            cell = default;
            if (tilemap == null || Mathf.Approximately(facingDirection, 0f))
            {
                return false;
            }

            int horizontalDirection = facingDirection > 0f ? 1 : -1;
            Vector3Int sideCell = tilemap.WorldToCell(origin);
            float sideCellCenterX = tilemap.GetCellCenterWorld(sideCell).x;
            if ((horizontalDirection > 0 && sideCellCenterX <= origin.x)
                || (horizontalDirection < 0 && sideCellCenterX >= origin.x))
            {
                sideCell.x += horizontalDirection;
            }

            // 엔터 채굴은 가까운 방향의 바로 옆을 먼저 보고, 빈칸이면 위와 아래를 차례로 확인한다.
            if (IsDirectionalCandidate(tilemap, sideCell, origin, range))
            {
                cell = sideCell;
                return true;
            }

            Vector3Int upperCell = sideCell + Vector3Int.up;
            if (IsDirectionalCandidate(tilemap, upperCell, origin, range))
            {
                cell = upperCell;
                return true;
            }

            Vector3Int lowerCell = sideCell + Vector3Int.down;
            if (IsDirectionalCandidate(tilemap, lowerCell, origin, range))
            {
                cell = lowerCell;
                return true;
            }

            return false;
        }

        private static bool IsDirectionalCandidate(Tilemap tilemap, Vector3Int cell, Vector2 origin, float range)
        {
            return tilemap.HasTile(cell) && IsCellInRange(tilemap, cell, origin, range);
        }

        private bool TryGetAdjacentCell(Vector2 origin, Vector2 direction, float range, out Vector3Int cell)
        {
            cell = default;
            if (foregroundTilemap == null || direction == Vector2.zero) return false;
            var offset = Mathf.Abs(direction.y) >= Mathf.Abs(direction.x)
                ? new Vector3Int(0, direction.y > 0f ? 1 : -1, 0)
                : new Vector3Int(direction.x > 0f ? 1 : -1, 0, 0);
            cell = foregroundTilemap.WorldToCell(origin) + offset;
            return IsCellInRange(cell, origin, range);
        }

        private bool TryGetWorldPointCell(
            Vector2 worldPoint,
            Vector2 origin,
            float range,
            out Vector3Int cell)
        {
            cell = default;
            if (foregroundTilemap == null)
            {
                return false;
            }

            cell = foregroundTilemap.WorldToCell(worldPoint);
            return IsCellInRange(cell, origin, range);
        }

        internal bool IsCellInRange(Vector3Int cell, Vector2 origin, float range)
        {
            return foregroundTilemap != null && IsCellInRange(foregroundTilemap, cell, origin, range);
        }

        private static bool IsCellInRange(Tilemap tilemap, Vector3Int cell, Vector2 origin, float range)
        {
            Vector3 center = tilemap.GetCellCenterWorld(cell);
            float allowed = Mathf.Max(0f, range) + 0.5f;
            return Mathf.Abs(center.x - origin.x) <= allowed
                && Mathf.Abs(center.y - origin.y) <= allowed;
        }

        private float CalculateDuration(float baseDuration)
        {
            var duration = baseDuration > 0f ? baseDuration : defaultMiningDuration;
            var speed = upgradeEffects?.GetDrillSpeedMultiplier() ?? 1f;
            if (speed <= 0f || float.IsNaN(speed) || float.IsInfinity(speed))
            {
                speed = 1f;
            }

            return Mathf.Max(0.01f, duration / speed);
        }

        private int CalculateEnergyCost(int baseCost, bool recordRemainder)
        {
            var efficiency = upgradeEffects?.GetEnergyEfficiencyMultiplier() ?? 1f;
            if (efficiency <= 0f || float.IsNaN(efficiency) || float.IsInfinity(efficiency))
            {
                efficiency = 1f;
            }

            bool efficiencyChanged = !Mathf.Approximately(efficiency, lastEnergyEfficiency);
            int cost = MiningEnergyCostCalculator.Calculate(
                baseCost,
                efficiency,
                efficiencyChanged ? 0f : energyRoundingRemainder,
                out var nextRemainder);
            if (recordRemainder)
            {
                pendingEnergyRoundingRemainder = nextRemainder;
                if (efficiencyChanged)
                {
                    energyRoundingRemainder = 0f;
                    lastEnergyEfficiency = efficiency;
                }
            }

            return cost;
        }

        private bool Fail(MiningFailureReason reason)
        {
            IsMining = false;
            elapsed = 0f;
            LastFailure = reason;
            Publish(MiningPhase.Failed);
            return false;
        }

        private void Publish(MiningPhase phase)
        {
            ProgressChanged?.Invoke(new MiningProgressState(
                phase,
                LastFailure,
                Progress,
                EffectiveDuration,
                RequiredEnergy));
        }

        private static MiningFailureReason ToFailureReason(MiningCommitStatus status)
        {
            return status switch
            {
                MiningCommitStatus.InsufficientEnergy => MiningFailureReason.InsufficientEnergy,
                MiningCommitStatus.InventoryFull => MiningFailureReason.InventoryFull,
                MiningCommitStatus.InvalidReward => MiningFailureReason.InvalidReward,
                MiningCommitStatus.DependencyMissing => MiningFailureReason.DependencyMissing,
                _ => MiningFailureReason.None
            };
        }

        private void SpawnResourceDrop(
            Vector3Int cell,
            string mineralId,
            Sprite minedSprite,
            Color minedColor)
        {
            Transform dropRoot = transform.Find("MinedResourceDrops");
            if (dropRoot == null)
            {
                dropRoot = new GameObject("MinedResourceDrops").transform;
                dropRoot.SetParent(transform, false);
            }

            var drop = new GameObject("MinedResource_" + mineralId.Replace('.', '_'));
            drop.transform.SetParent(dropRoot, false);
            drop.transform.position = foregroundTilemap.GetCellCenterWorld(cell) + Vector3.up * 0.2f;
            var renderer = drop.AddComponent<SpriteRenderer>();
            renderer.sprite = resourceDropSprite != null ? resourceDropSprite : minedSprite;
            renderer.color = minedColor;
            renderer.drawMode = SpriteDrawMode.Sliced;
            renderer.size = Vector2.one * resourceDropSize;
            renderer.sortingOrder = 12;
            SpawnedResourceDropCount++;
        }

        private void ResolveServices()
        {
            rewardReceiver = rewardReceiverBehaviour as IMiningRewardReceiver;
            miningTransaction ??= miningTransactionBehaviour as IMiningTransaction;
            upgradeEffects ??= upgradeEffectProviderBehaviour as IUpgradeEffectProvider;
        }
    }
}
