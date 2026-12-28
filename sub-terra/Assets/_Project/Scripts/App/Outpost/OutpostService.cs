using static SubTerra.Shared.Localization.LocalizationService;
using System;
using System.Collections.Generic;
using SubTerra.App.Core.Data;
using SubTerra.App.Inventory;
using SubTerra.App.Economy;
using SubTerra.App.State;
using SubTerra.Shared;

namespace SubTerra.App.Outpost
{
    /// <summary>
    /// A가 판정한 전진기지 상태를 소비해 충전·보관·정산을 원자적으로 처리한다.
    /// 연결, 거리, 활성 여부를 자체 계산하지 않는다.
    /// </summary>
    public sealed class OutpostService
    {
        private readonly InventoryService inventory;
        private readonly IMineralCatalogLookup catalog;
        private readonly GameState gameState;
        private readonly OutpostState state;
        private readonly IPlayerHealthCommand healthCommand;
        private readonly IPlayerHealthSource healthSource;
        private readonly IPlayerOxygenCommand oxygenCommand;
        private readonly IUpgradeEffectProvider effects;
        private readonly HashSet<string> completedSettlementIds = new HashSet<string>();

        private OutpostStatusDto runtimeStatus;
        private int settlementSequence;

        /// <summary>충전소/보건소/산소보충기 인스턴스별 재사용 대기. 성공 사용 후 5분.</summary>
        public const double FacilityUseCooldownSeconds = 5d * 60d;

        public OutpostState State => state;
        public bool IsPanelOpen => IsFacilityInteraction;
        public string InteractionFacilityInstanceId =>
            runtimeStatus?.interactionFacilityInstanceId ?? string.Empty;
        public string InteractionFacilityBuildingId =>
            runtimeStatus?.interactionFacilityBuildingId ?? string.Empty;
        public bool IsFacilityInteraction =>
            runtimeStatus != null
            && runtimeStatus.isInInteractionRange
            && !string.IsNullOrEmpty(runtimeStatus.interactionFacilityBuildingId);

        /// <summary>
        /// 전진기지 코어 전용 정보 모드가 유효한 상호작용인지 나타낸다.
        /// </summary>
        public bool IsOutpostCoreInteraction =>
            runtimeStatus != null
            && runtimeStatus.isInInteractionRange
            && runtimeStatus.interactionFacilityBuildingId == DataIds.Buildings.OutpostCoreBasic;

        public bool IsSettlementNearOutpostCore =>
            IsFacilityInteraction && runtimeStatus.isSettlementNearOutpostCore;

        public event Action<OutpostSnapshot> SnapshotChanged;

        // 전진기지 밖에서 바뀐 적재 한도도 구독자가 바인딩된 동안만 전달한다.
        internal event Action<InventorySnapshot> PlayerCargoChanged
        {
            add { if (inventory != null) inventory.InventoryChanged += value; }
            remove { if (inventory != null) inventory.InventoryChanged -= value; }
        }
        public event Action<OutpostOperationResult> OperationCompleted;
        public event Action<OutpostAutoSaveRequest> AutoSaveRequested;
        public event Action TutorialRequested;

        public OutpostService(
            InventoryService inventory,
            IMineralCatalogLookup catalog,
            GameState gameState,
            OutpostState state = null,
            IPlayerHealthCommand healthCommand = null,
            IUpgradeEffectProvider effects = null,
            IPlayerHealthSource healthSource = null,
            IPlayerOxygenCommand oxygenCommand = null)
        {
            this.inventory = inventory;
            this.catalog = catalog;
            this.gameState = gameState;
            this.state = state ?? gameState?.Outpost ?? new OutpostState();
            this.healthCommand = healthCommand;
            this.effects = effects;
            this.oxygenCommand = oxygenCommand;
            this.healthSource = healthSource ?? healthCommand as IPlayerHealthSource;
        }

        /// <summary>
        /// 충전기(전력)·보건소(체력)·산소보충기(산소) 팝업 게이지용 현재/최대 값. 읽기 전용이며 상태를 바꾸지 않는다.
        /// </summary>
        public bool TryGetPlayerVital(OutpostOperationKind kind, out float current, out float maximum)
        {
            current = 0f;
            maximum = 0f;
            if (kind == OutpostOperationKind.Charge && gameState != null && gameState.Player != null)
            {
                current = gameState.Player.Energy;
                maximum = gameState.Player.MaxEnergy;
                return maximum > 0f;
            }

            if (kind == OutpostOperationKind.Heal && healthSource != null)
            {
                var health = healthSource.GetHealth();
                current = health.Current;
                maximum = health.Maximum;
                return true;
            }

            if (kind == OutpostOperationKind.RefillOxygen && oxygenCommand != null)
            {
                current = oxygenCommand.OxygenRemaining;
                maximum = oxygenCommand.OxygenMaximum;
                return maximum > 0f;
            }

            return false;
        }

        public void ApplyRuntimeStatus(OutpostStatusDto status)
        {
            runtimeStatus = status;
            RaiseSnapshotChanged();
        }

        public void ClearRuntimeStatus()
        {
            if (runtimeStatus == null)
            {
                return;
            }

            runtimeStatus = null;
            RaiseSnapshotChanged();
        }

        public bool TryGetPowerDisconnectedInteractionMessage(out string message)
        {
            message = string.Empty;
            if (runtimeStatus == null || !runtimeStatus.isInInteractionRange)
            {
                return false;
            }

            var buildingId = runtimeStatus.interactionFacilityBuildingId;
            if ((buildingId != DataIds.Buildings.ChargerBasic
                    && buildingId != DataIds.Buildings.ClinicBasic
                    && buildingId != DataIds.Buildings.OxygenRefillerBasic
                    && buildingId != DataIds.Buildings.SettlementBasic)
                || runtimeStatus.connectedFacilities == null)
            {
                return false;
            }

            for (var i = 0; i < runtimeStatus.connectedFacilities.Count; i++)
            {
                var facility = runtimeStatus.connectedFacilities[i];
                if (facility == null
                    || facility.buildingId != buildingId
                    || !IsCurrentInteractionFacility(facility))
                {
                    continue;
                }

                if (facility.isActive || facility.inactiveReasonId != "power_disconnected")
                {
                    return false;
                }

                message = string.Format(Get("facility.interaction.power_disconnected"),
                    ItemDisplayNames.LocalizedBuilding(buildingId),
                    ItemDisplayNames.LocalizedBuilding(DataIds.Buildings.OutpostCoreBasic));
                return true;
            }

            return false;
        }

        public bool TryGetFacilityCooldownMessage(out string message)
        {
            message = string.Empty;
            if (runtimeStatus == null || !runtimeStatus.isInInteractionRange)
            {
                return false;
            }

            var buildingId = runtimeStatus.interactionFacilityBuildingId;
            if (!IsCooldownFacility(buildingId))
            {
                return false;
            }

            if (!TryResolveActiveFacilityInstanceId(buildingId, out var instanceId)
                || !state.TryGetFacilityCooldownRemaining(instanceId, out var remaining)
                || remaining <= 0d)
            {
                return false;
            }

            message = FormatFacilityCooldownMessage(buildingId, remaining);
            return true;
        }

        /// <summary>남은 재사용 시간을 표시용 정수 초로 바꾼다. 0보다 남았으면 최소 1초(올림), 아니면 0.</summary>
        public static int GetCooldownDisplaySeconds(double remainingSeconds)
        {
            if (remainingSeconds <= 0d)
            {
                return 0;
            }

            var total = (int)Math.Ceiling(remainingSeconds - 0.0000001d);
            return total < 1 ? 1 : total;
        }

        public static string FormatFacilityCooldownMessage(string buildingId, double remainingSeconds)
        {
            var facilityName = ItemDisplayNames.LocalizedBuilding(IsCooldownFacility(buildingId)
                ? buildingId : DataIds.Buildings.ChargerBasic);
            var total = Math.Max(1, GetCooldownDisplaySeconds(remainingSeconds));
            var minutes = total / 60;
            var seconds = total % 60;
            if (minutes == 0)
            {
                return string.Format(Get("facility.cooldown.seconds"), facilityName, seconds);
            }

            var key = seconds == 0 ? "facility.cooldown.whole_minutes" : "facility.cooldown.minutes_seconds";
            return string.Format(Get(key), facilityName, minutes, seconds);
        }

        public OutpostOperationResult TryCharge()
        {
            if (!TryValidateFacility(
                    DataIds.Buildings.ChargerBasic,
                    OutpostOperationKind.Charge,
                    out var failure))
            {
                return Complete(failure);
            }

            if (!TryEnsureFacilityCooldownReady(
                    DataIds.Buildings.ChargerBasic,
                    OutpostOperationKind.Charge,
                    out var instanceId,
                    out failure))
            {
                return Complete(failure);
            }

            var before = gameState.Player.Energy;
            var target = gameState.Player.MaxEnergy;
            gameState.SetCurrentEnergy(target);
            state.RecordFacilityUse(instanceId, FacilityUseCooldownSeconds);
            var result = Success(
                OutpostOperationKind.Charge,
                string.Empty,
                target - before,
                0,
                target == before ? Get("facility.charge.already_full") : Get("facility.charge.success"));
            RaiseSnapshotChanged();
            return Complete(result);
        }

        public OutpostOperationResult TryHeal()
        {
            if (!TryValidateFacility(
                    DataIds.Buildings.ClinicBasic,
                    OutpostOperationKind.Heal,
                    out var failure))
            {
                return Complete(failure);
            }

            if (!TryEnsureFacilityCooldownReady(
                    DataIds.Buildings.ClinicBasic,
                    OutpostOperationKind.Heal,
                    out var instanceId,
                    out failure))
            {
                return Complete(failure);
            }

            if (healthCommand == null)
            {
                return Complete(Fail(
                    OutpostOperationStatus.DependencyMissing,
                    OutpostOperationKind.Heal,
                    Get("facility.heal.unavailable")));
            }

            var restored = healthCommand.RestoreFull();
            state.RecordFacilityUse(instanceId, FacilityUseCooldownSeconds);
            var result = Success(
                OutpostOperationKind.Heal,
                string.Empty,
                0,
                0,
                restored ? Get("facility.heal.success") : Get("facility.heal.already_full"));
            RaiseSnapshotChanged();
            return Complete(result);
        }

        public OutpostOperationResult TryRefillOxygen()
        {
            if (!TryValidateFacility(
                    DataIds.Buildings.OxygenRefillerBasic,
                    OutpostOperationKind.RefillOxygen,
                    out var failure))
            {
                return Complete(failure);
            }

            if (!TryEnsureFacilityCooldownReady(
                    DataIds.Buildings.OxygenRefillerBasic,
                    OutpostOperationKind.RefillOxygen,
                    out var instanceId,
                    out failure))
            {
                return Complete(failure);
            }

            if (oxygenCommand == null || oxygenCommand.OxygenMaximum <= 0f)
            {
                return Complete(Fail(
                    OutpostOperationStatus.DependencyMissing,
                    OutpostOperationKind.RefillOxygen,
                    Get("facility.oxygen.unavailable")));
            }

            var refilled = oxygenCommand.RefillOxygenToMaximum();
            state.RecordFacilityUse(instanceId, FacilityUseCooldownSeconds);
            var result = Success(
                OutpostOperationKind.RefillOxygen,
                string.Empty,
                0,
                0,
                refilled ? Get("facility.oxygen.success") : Get("facility.oxygen.already_full"));
            RaiseSnapshotChanged();
            return Complete(result);
        }

        public OutpostOperationResult TryDeposit(string mineralId, int quantity)
        {
            if (!TryValidateFacility(
                    DataIds.Buildings.StorageBasic,
                    OutpostOperationKind.Deposit,
                    out var failure))
            {
                return Complete(failure);
            }

            if (!TryValidateMineralRequest(
                    mineralId,
                    quantity,
                    OutpostOperationKind.Deposit,
                    out _,
                    out failure))
            {
                return Complete(failure);
            }

            var playerQuantity = inventory.State.GetQuantity(mineralId);
            var storageQuantity = state.GetStorageQuantity(mineralId);
            // 10개를 요청해도 8개만 있으면 남은 8개 전부를 보관한다.
            var transferQuantity = OutpostTransferQuantity.ClampToAvailable(quantity, playerQuantity);
            if (transferQuantity <= 0)
            {
                return Complete(Fail(
                    OutpostOperationStatus.InsufficientQuantity,
                    OutpostOperationKind.Deposit,
                    Get("storage.result.cargo_short")));
            }

            if (storageQuantity > int.MaxValue - transferQuantity)
            {
                return Complete(Fail(
                    OutpostOperationStatus.OverflowRisk,
                    OutpostOperationKind.Deposit,
                    Get("storage.result.storage_limit")));
            }

            // 출발지 검증을 모두 마친 뒤 두 상태를 한 경로에서 변경한다.
            var reduction = inventory.TryReduceMineral(mineralId, transferQuantity);
            if (reduction.Status != InventoryMutationStatus.Success)
            {
                return Complete(Fail(
                    OutpostOperationStatus.InsufficientQuantity,
                    OutpostOperationKind.Deposit,
                    Get("storage.result.transfer_failed")));
            }

            state.SetStorageQuantity(mineralId, storageQuantity + transferQuantity);
            var result = Success(
                OutpostOperationKind.Deposit,
                mineralId,
                transferQuantity,
                0,
                string.Format(Get("storage.result.deposited"), transferQuantity));
            RaiseSnapshotChanged();
            return Complete(result);
        }

        public OutpostOperationResult TryWithdraw(string mineralId, int quantity)
        {
            if (!TryValidateFacility(
                    DataIds.Buildings.StorageBasic,
                    OutpostOperationKind.Withdraw,
                    out var failure))
            {
                return Complete(failure);
            }

            if (!TryValidateMineralRequest(
                    mineralId,
                    quantity,
                    OutpostOperationKind.Withdraw,
                    out var info,
                    out failure))
            {
                return Complete(failure);
            }

            var storageQuantity = state.GetStorageQuantity(mineralId);
            // 10개를 꺼내도 보관이 8개면 남은 8개 전부를 꺼낸다.
            var transferQuantity = OutpostTransferQuantity.ClampToAvailable(quantity, storageQuantity);
            if (transferQuantity <= 0)
            {
                return Complete(Fail(
                    OutpostOperationStatus.InsufficientQuantity,
                    OutpostOperationKind.Withdraw,
                    Get("storage.result.storage_short")));
            }

            var playerQuantity = inventory.State.GetQuantity(mineralId);
            if (playerQuantity > int.MaxValue - transferQuantity)
            {
                return Complete(Fail(
                    OutpostOperationStatus.OverflowRisk,
                    OutpostOperationKind.Withdraw,
                    Get("storage.result.cargo_limit")));
            }

            // 화물의 기존 부분 수용 규칙을 사용하고 실제로 받은 양만 보관함에서 차감한다.
            var addition = inventory.TryAddMineral(mineralId, transferQuantity);
            if ((addition.Status != InventoryMutationStatus.Success && addition.Status != InventoryMutationStatus.PartialAccept)
                || addition.AcceptedQuantity <= 0)
            {
                return Complete(Fail(
                    OutpostOperationStatus.CapacityExceeded,
                    OutpostOperationKind.Withdraw,
                    Get("storage.result.no_withdraw_space")));
            }

            int accepted = addition.AcceptedQuantity;
            state.SetStorageQuantity(mineralId, storageQuantity - accepted);
            var result = Success(
                OutpostOperationKind.Withdraw,
                mineralId,
                accepted,
                0,
                accepted < transferQuantity
                    ? string.Format(Get("storage.result.withdrawn_partial"), accepted)
                    : string.Format(Get("storage.result.withdrawn"), accepted));
            RaiseSnapshotChanged();
            return Complete(result);
        }

        public OutpostOperationResult TryDepositAll() => TryTransferAll(true);

        public OutpostOperationResult TryWithdrawAll() => TryTransferAll(false);

        private OutpostOperationResult TryTransferAll(bool deposit)
        {
            var kind = deposit ? OutpostOperationKind.Deposit : OutpostOperationKind.Withdraw;
            if (!TryValidateFacility(DataIds.Buildings.StorageBasic, kind, out var failure))
                return Complete(failure);

            var items = new List<KeyValuePair<string, int>>();
            if (deposit)
            {
                foreach (var stack in inventory.GetSnapshot().Stacks)
                    if (stack.Quantity > 0) items.Add(new KeyValuePair<string, int>(stack.MineralId, stack.Quantity));
            }
            else
            {
                foreach (var stack in state.Storage)
                    if (stack.Quantity > 0) items.Add(new KeyValuePair<string, int>(stack.MineralId, stack.Quantity));
            }

            if (items.Count == 0)
                return Complete(Fail(OutpostOperationStatus.InsufficientQuantity, kind,
                    deposit ? Get("storage.result.no_cargo") : Get("storage.result.empty_storage")));

            long requestedTotal = 0;
            foreach (var item in items)
            {
                if (!TryValidateMineralRequest(item.Key, item.Value, kind, out _, out failure))
                    return Complete(failure);
                var destination = deposit ? state.GetStorageQuantity(item.Key) : inventory.State.GetQuantity(item.Key);
                if (deposit && (destination > int.MaxValue - item.Value || requestedTotal > int.MaxValue - item.Value))
                    return Complete(Fail(OutpostOperationStatus.OverflowRisk, kind, Get("storage.result.transfer_limit")));
                requestedTotal += item.Value;
            }

            int total;
            if (deposit) total = (int)requestedTotal;
            else
            {
                items = PlanBalancedWithdrawal(items, out total);
                if (total == 0)
                    return Complete(Fail(OutpostOperationStatus.CapacityExceeded, kind,
                        Get("storage.result.no_withdraw_space")));
            }

            var mutation = deposit ? inventory.TryReduceMany(items) : inventory.TryAddManyExact(items);
            if (mutation.Status != InventoryMutationStatus.Success)
                return Complete(Fail(deposit ? OutpostOperationStatus.InsufficientQuantity : OutpostOperationStatus.CapacityExceeded,
                    kind, Get("storage.result.transfer_all_failed")));

            foreach (var item in items)
                state.SetStorageQuantity(item.Key, state.GetStorageQuantity(item.Key) + (deposit ? item.Value : -item.Value));
            RaiseSnapshotChanged();
            var partial = !deposit && total < requestedTotal;
            return Complete(new OutpostOperationResult(OutpostOperationStatus.Success, kind, string.Empty, total, 0,
                deposit ? Get("storage.result.deposited_all")
                    : partial ? Get("storage.result.withdrawn_all_partial") : Get("storage.result.withdrawn_all"),
                partial));
        }

        private List<KeyValuePair<string, int>> PlanBalancedWithdrawal(List<KeyValuePair<string, int>> source, out int total)
        {
            source.Sort((a, b) =>
            {
                int quantity = b.Value.CompareTo(a.Value);
                if (quantity != 0) return quantity;
                catalog.TryGetMineral(a.Key, out var aInfo);
                catalog.TryGetMineral(b.Key, out var bInfo);
                int value = bInfo.UnitPrice.CompareTo(aInfo.UnitPrice);
                return value != 0 ? value : StringComparer.Ordinal.Compare(a.Key, b.Key);
            });
            var counts = new int[source.Count];
            var limits = new int[source.Count];
            var weights = new float[source.Count];
            for (int i = 0; i < source.Count; i++)
            {
                catalog.TryGetMineral(source[i].Key, out var info);
                weights[i] = info.UnitWeight;
                limits[i] = Math.Min(source[i].Value, int.MaxValue - inventory.State.GetQuantity(source[i].Key));
            }

            double remaining = Math.Max(0f, inventory.MaxCapacity - inventory.CurrentWeight);
            int plannedTotal = 0;
            var active = new List<int>(source.Count);
            while (plannedTotal < int.MaxValue)
            {
                active.Clear();
                double roundWeight = 0;
                int rounds = int.MaxValue;
                for (int i = 0; i < source.Count; i++)
                {
                    if (counts[i] >= limits[i] || weights[i] > remaining + 0.0001) continue;
                    active.Add(i);
                    roundWeight += weights[i];
                    rounds = Math.Min(rounds, limits[i] - counts[i]);
                }
                if (active.Count == 0) break;
                // 한 바퀴에 각 자원을 한 개씩 꺼내는 것과 같은 결과를 완전한 바퀴 단위로 계산한다.
                rounds = (int)Math.Min(rounds, Math.Floor((remaining + 0.0001) / roundWeight));
                rounds = Math.Min(rounds, (int.MaxValue - plannedTotal) / active.Count);
                if (rounds > 0)
                {
                    foreach (int i in active) counts[i] += rounds;
                    plannedTotal += rounds * active.Count;
                    remaining -= roundWeight * rounds;
                }
                else
                {
                    bool moved = false;
                    foreach (int i in active)
                    {
                        if (plannedTotal == int.MaxValue || weights[i] > remaining + 0.0001) continue;
                        counts[i]++;
                        plannedTotal++;
                        remaining -= weights[i];
                        moved = true;
                    }
                    if (!moved) break;
                }
            }

            // 최종 수용량은 기존 인벤토리와 같은 계산/순서로 검증한다. 상태 변경은 이후 한 번만 한다.
            var result = new List<KeyValuePair<string, int>>(source.Count);
            float capacity = Math.Max(0f, inventory.MaxCapacity - inventory.CurrentWeight);
            total = 0;
            for (int i = 0; i < source.Count; i++)
            {
                int quantity = Math.Min(counts[i], InventoryCalculator.MaxFittingUnits(capacity, weights[i]));
                if (quantity <= 0) continue;
                result.Add(new KeyValuePair<string, int>(source[i].Key, quantity));
                capacity -= quantity * weights[i];
                total += quantity;
            }
            return result;
        }

        public OutpostOperationResult TrySettle(OutpostSettlementSource source)
        {
            settlementSequence++;
            return TrySettle(source, "outpost-settlement-" + settlementSequence);
        }

        public OutpostOperationResult TrySettlePlayerCargo(string mineralId, int quantity)
        {
            settlementSequence++;
            return TrySettlePlayerCargo(
                mineralId,
                quantity,
                "outpost-settlement-" + settlementSequence);
        }

        public OutpostOperationResult TrySettlePlayerCargo(
            string mineralId,
            int quantity,
            string settlementId)
        {
            const OutpostOperationKind kind = OutpostOperationKind.SettlePlayerCargo;
            if (DataIds.RareItems.IsRare(mineralId))
            {
                return Complete(Fail(
                    OutpostOperationStatus.InvalidRequest,
                    kind,
                    Get("settlement.result.rare_surface_only")));
            }
            if (!TryValidateFacility(DataIds.Buildings.SettlementBasic, kind, out var failure))
            {
                return Complete(failure);
            }

            if (!TryValidateMineralRequest(
                    mineralId,
                    quantity,
                    kind,
                    out var info,
                    out failure))
            {
                return Complete(failure);
            }

            if (string.IsNullOrEmpty(settlementId))
            {
                return Complete(Fail(
                    OutpostOperationStatus.InvalidRequest,
                    kind,
                    Get("settlement.result.id_required")));
            }

            if (completedSettlementIds.Contains(settlementId))
            {
                return Complete(Fail(
                    OutpostOperationStatus.AlreadyProcessed,
                    kind,
                    Get("settlement.result.already_processed")));
            }

            if (inventory.State.GetQuantity(mineralId) < quantity)
            {
                return Complete(Fail(
                    OutpostOperationStatus.InsufficientQuantity,
                    kind,
                    Get("settlement.result.cargo_short")));
            }

            if (info.UnitPrice > 0 && quantity > int.MaxValue / info.UnitPrice)
            {
                return Complete(Fail(
                    OutpostOperationStatus.OverflowRisk,
                    kind,
                    Get("settlement.result.value_limit")));
            }

            var goldGain = info.UnitPrice * quantity;
            if (!EconomyPricing.TryAddBonus(goldGain, effects?.GetGoldGainBonusPercent() ?? 0,
                gameState.Player.Gold, out var goldBonus, out goldGain, out _))
            {
                return Complete(Fail(
                    OutpostOperationStatus.OverflowRisk,
                    kind,
                    Get("settlement.result.gold_limit")));
            }

            var reduction = inventory.TryReduceMineral(mineralId, quantity);
            if (reduction.Status != InventoryMutationStatus.Success)
            {
                return Complete(Fail(
                    OutpostOperationStatus.InsufficientQuantity,
                    kind,
                    Get("settlement.result.sale_failed")));
            }

            gameState.AddGold(goldGain);
            completedSettlementIds.Add(settlementId);
            var result = Success(
                kind,
                mineralId,
                quantity,
                goldGain,
                string.Format(Get("settlement.result.success"), EconomyPricing.FormatGoldGain(goldGain, goldBonus)));
            RaiseSnapshotChanged();
            Complete(result);
            AutoSaveRequested?.Invoke(
                new OutpostAutoSaveRequest(OutpostAutoSaveReason.Settlement, settlementId));
            return result;
        }

        public OutpostOperationResult TrySettlePlayerCargoBatch(
            IReadOnlyList<KeyValuePair<string, int>> items)
        {
            settlementSequence++;
            return TrySettlePlayerCargoBatch(items, "outpost-settlement-" + settlementSequence);
        }

        /// <summary>
        /// 정산 콘솔에서 고른 여러 광물을 한 번에 정산한다(B-136).
        /// 희귀 품목 거부·시설 검증·정산 ID 중복 방지는 기존 정산과 같고,
        /// 보너스는 기존 화물 전체 정산(TrySettle)처럼 합계에 한 번 적용한다.
        /// 전 항목 사전 검증 후 TryReduceMany 한 번으로 차감하므로 일부만 정산되는 일이 없다.
        /// </summary>
        public OutpostOperationResult TrySettlePlayerCargoBatch(
            IReadOnlyList<KeyValuePair<string, int>> items,
            string settlementId)
        {
            const OutpostOperationKind kind = OutpostOperationKind.SettlePlayerCargo;
            if (items == null || items.Count == 0)
            {
                return Complete(Fail(OutpostOperationStatus.InvalidRequest, kind, Get("settlement.result.select_resources")));
            }

            for (var i = 0; i < items.Count; i++)
            {
                if (DataIds.RareItems.IsRare(items[i].Key))
                {
                    return Complete(Fail(
                        OutpostOperationStatus.InvalidRequest,
                        kind,
                        Get("settlement.result.rare_surface_only")));
                }
            }

            if (!TryValidateFacility(DataIds.Buildings.SettlementBasic, kind, out var failure))
            {
                return Complete(failure);
            }

            if (string.IsNullOrEmpty(settlementId))
            {
                return Complete(Fail(OutpostOperationStatus.InvalidRequest, kind, Get("settlement.result.id_required")));
            }

            if (completedSettlementIds.Contains(settlementId))
            {
                return Complete(Fail(OutpostOperationStatus.AlreadyProcessed, kind, Get("settlement.result.already_processed")));
            }

            var merged = new List<KeyValuePair<string, int>>(items.Count);
            for (var i = 0; i < items.Count; i++)
            {
                if (!TryValidateMineralRequest(items[i].Key, items[i].Value, kind, out _, out failure))
                {
                    return Complete(failure);
                }

                var index = -1;
                for (var j = 0; j < merged.Count; j++)
                {
                    if (merged[j].Key == items[i].Key)
                    {
                        index = j;
                        break;
                    }
                }

                if (index < 0)
                {
                    merged.Add(items[i]);
                }
                else if (merged[index].Value > int.MaxValue - items[i].Value)
                {
                    return Complete(Fail(OutpostOperationStatus.OverflowRisk, kind, Get("settlement.result.quantity_limit")));
                }
                else
                {
                    merged[index] = new KeyValuePair<string, int>(
                        items[i].Key, merged[index].Value + items[i].Value);
                }
            }

            long baseGold = 0;
            for (var i = 0; i < merged.Count; i++)
            {
                catalog.TryGetMineral(merged[i].Key, out var info);
                if (inventory.State.GetQuantity(merged[i].Key) < merged[i].Value)
                {
                    return Complete(Fail(OutpostOperationStatus.InsufficientQuantity, kind, Get("settlement.result.cargo_short")));
                }

                baseGold += (long)info.UnitPrice * merged[i].Value;
                if (baseGold > int.MaxValue)
                {
                    return Complete(Fail(OutpostOperationStatus.OverflowRisk, kind, Get("settlement.result.value_limit")));
                }
            }

            if (!EconomyPricing.TryAddBonus((int)baseGold, effects?.GetGoldGainBonusPercent() ?? 0,
                gameState.Player.Gold, out var goldBonus, out var goldGain, out _))
            {
                return Complete(Fail(OutpostOperationStatus.OverflowRisk, kind, Get("settlement.result.gold_limit")));
            }

            var reduction = inventory.TryReduceMany(merged);
            if (reduction.Status != InventoryMutationStatus.Success)
            {
                return Complete(Fail(OutpostOperationStatus.InsufficientQuantity, kind, Get("settlement.result.sale_failed")));
            }

            gameState.AddGold(goldGain);
            completedSettlementIds.Add(settlementId);
            var result = Success(
                kind,
                merged.Count == 1 ? merged[0].Key : string.Empty,
                SumQuantities(merged),
                goldGain,
                string.Format(Get("settlement.result.success"), EconomyPricing.FormatGoldGain(goldGain, goldBonus)));
            RaiseSnapshotChanged();
            Complete(result);
            AutoSaveRequested?.Invoke(
                new OutpostAutoSaveRequest(OutpostAutoSaveReason.Settlement, settlementId));
            return result;
        }

        /// <summary>판매 창 표시용 현재 골드. 읽기 전용.</summary>
        public int PlayerGold => gameState != null && gameState.Player != null ? gameState.Player.Gold : 0;

        /// <summary>판매 창 예상 금액 계산용 골드 보너스 비율. 읽기 전용.</summary>
        public int GoldGainBonusPercent => effects != null ? effects.GetGoldGainBonusPercent() : 0;

        public OutpostOperationResult TrySettle(
            OutpostSettlementSource source,
            string settlementId)
        {
            var kind = source == OutpostSettlementSource.PlayerCargo
                ? OutpostOperationKind.SettlePlayerCargo
                : OutpostOperationKind.SettleStorage;

            if (!TryValidateFacility(
                    DataIds.Buildings.SettlementBasic,
                    kind,
                    out var failure))
            {
                return Complete(failure);
            }

            if (string.IsNullOrEmpty(settlementId))
            {
                return Complete(Fail(
                    OutpostOperationStatus.InvalidRequest,
                    kind,
                    Get("settlement.result.id_required")));
            }

            if (completedSettlementIds.Contains(settlementId))
            {
                return Complete(Fail(
                    OutpostOperationStatus.AlreadyProcessed,
                    kind,
                    Get("settlement.result.already_processed")));
            }

            if (!TryBuildSettlement(
                    source,
                    out var reductions,
                    out var goldGain,
                    out failure))
            {
                return Complete(failure);
            }

            var beforeGold = gameState.Player.Gold;
            if (!EconomyPricing.TryAddBonus(goldGain, effects?.GetGoldGainBonusPercent() ?? 0,
                beforeGold, out var goldBonus, out goldGain, out _))
            {
                return Complete(Fail(
                    OutpostOperationStatus.OverflowRisk,
                    kind,
                    Get("settlement.result.gold_limit")));
            }

            if (source == OutpostSettlementSource.PlayerCargo)
            {
                var reduction = inventory.TryReduceMany(reductions);
                if (reduction.Status != InventoryMutationStatus.Success)
                {
                    return Complete(Fail(
                        OutpostOperationStatus.InsufficientQuantity,
                        kind,
                        Get("settlement.result.sale_failed")));
                }
            }
            else
            {
                for (var i = 0; i < reductions.Count; i++)
                {
                    state.SetStorageQuantity(reductions[i].Key, 0);
                }
            }

            gameState.AddGold(goldGain);
            completedSettlementIds.Add(settlementId);
            var result = Success(kind, string.Empty, SumQuantities(reductions), goldGain,
                string.Format(Get("settlement.result.success"), EconomyPricing.FormatGoldGain(goldGain, goldBonus)));
            RaiseSnapshotChanged();
            Complete(result);
            AutoSaveRequested?.Invoke(
                new OutpostAutoSaveRequest(OutpostAutoSaveReason.Settlement, settlementId));
            return result;
        }

        public OutpostOperationResult HandleOutpostInstalled(
            string instanceId,
            string checkpointId,
            int checkpointX,
            int checkpointY)
        {
            if (string.IsNullOrEmpty(instanceId))
            {
                return Complete(Fail(
                    OutpostOperationStatus.InvalidRequest,
                    OutpostOperationKind.Install,
                    Get("outpost.service.outpost_instance_id_required")));
            }

            if (state.HasInstalledOutpost(instanceId))
            {
                return Complete(Fail(
                    OutpostOperationStatus.AlreadyProcessed,
                    OutpostOperationKind.Install,
                    Get("outpost.service.this_outpost_already_registered")));
            }

            state.RecordInstallation(instanceId, checkpointId, checkpointX, checkpointY);
            var showTutorial = gameState != null
                && gameState.Progress != null
                && !gameState.Progress.HasSeenOutpostTutorial;
            if (showTutorial)
            {
                gameState.MarkOutpostTutorialSeen();
                TutorialRequested?.Invoke();
            }

            var result = Success(
                OutpostOperationKind.Install,
                string.Empty,
                1,
                0,
                Get("outpost.service.outpost_checkpoint_registered"));
            RaiseSnapshotChanged();
            Complete(result);
            AutoSaveRequested?.Invoke(
                new OutpostAutoSaveRequest(OutpostAutoSaveReason.Installation, instanceId));
            return result;
        }

        public OutpostSnapshot GetSnapshot()
        {
            var status = runtimeStatus;
            var facilities = CreateFacilityModels(status);
            return new OutpostSnapshot(
                status?.outpostInstanceId,
                status != null && status.isActive,
                status != null && status.isInInteractionRange,
                status?.inactiveReasonId,
                status?.totalPowerSupply ?? 0f,
                status?.totalPowerConsumption ?? 0f,
                facilities,
                inventory?.GetSnapshot(),
                CreateStorageSnapshot(),
                state.CheckpointId,
                state.CheckpointX,
                state.CheckpointY);
        }

        private bool TryValidateFacility(
            string buildingId,
            OutpostOperationKind kind,
            out OutpostOperationResult failure)
        {
            if (inventory == null || catalog == null || gameState == null)
            {
                failure = Fail(
                    OutpostOperationStatus.DependencyMissing,
                    kind,
                    Get("outpost.service.required_services_unavailable"));
                return false;
            }

            if (buildingId == DataIds.Buildings.StorageBasic
                && runtimeStatus != null
                && runtimeStatus.isInInteractionRange
                && (string.IsNullOrEmpty(runtimeStatus.interactionFacilityBuildingId)
                    || runtimeStatus.interactionFacilityBuildingId == buildingId))
            {
                failure = default;
                return true;
            }

            if (runtimeStatus == null
                || !runtimeStatus.isInInteractionRange
                || (!IsProximityPoweredFacility(buildingId) && !runtimeStatus.isActive))
            {
                failure = Fail(
                    OutpostOperationStatus.OutpostUnavailable,
                    kind,
                    runtimeStatus?.inactiveReasonId ?? Get("outpost.service.this_outpost_unavailable"));
                return false;
            }

            if (runtimeStatus.connectedFacilities != null)
            {
                for (var i = 0; i < runtimeStatus.connectedFacilities.Count; i++)
                {
                    var facility = runtimeStatus.connectedFacilities[i];
                    if (facility == null || facility.buildingId != buildingId)
                    {
                        continue;
                    }

                    if (!IsCurrentInteractionFacility(facility))
                    {
                        continue;
                    }

                    if (facility != null && facility.buildingId == buildingId)
                    {
                        if (facility.isActive)
                        {
                            failure = default;
                            return true;
                        }

                        failure = Fail(
                            OutpostOperationStatus.FacilityUnavailable,
                            kind,
                            string.IsNullOrEmpty(facility.inactiveReasonId)
                                ? Get("outpost.service.this_facility_inactive")
                                : facility.inactiveReasonId);
                        return false;
                    }
                }
            }

            if (!runtimeStatus.isActive
                && (runtimeStatus.connectedFacilities == null
                    || runtimeStatus.connectedFacilities.Count == 0))
            {
                failure = Fail(
                    OutpostOperationStatus.OutpostUnavailable,
                    kind,
                    string.IsNullOrEmpty(runtimeStatus.inactiveReasonId)
                        ? Get("outpost.service.this_outpost_unavailable")
                        : runtimeStatus.inactiveReasonId);
                return false;
            }

            failure = Fail(
                OutpostOperationStatus.FacilityUnavailable,
                kind,
                Get("outpost.service.no_connected_facilities"));
            return false;
        }

        private bool TryEnsureFacilityCooldownReady(
            string buildingId,
            OutpostOperationKind kind,
            out string instanceId,
            out OutpostOperationResult failure)
        {
            if (!TryResolveActiveFacilityInstanceId(buildingId, out instanceId))
            {
                failure = Fail(
                    OutpostOperationStatus.FacilityUnavailable,
                    kind,
                    Get("outpost.service.no_connected_facilities"));
                return false;
            }

            if (state.TryGetFacilityCooldownRemaining(instanceId, out var remaining)
                && remaining > 0d)
            {
                failure = Fail(
                    OutpostOperationStatus.FacilityUnavailable,
                    kind,
                    FormatFacilityCooldownMessage(buildingId, remaining));
                return false;
            }

            failure = default;
            return true;
        }

        private bool TryResolveActiveFacilityInstanceId(string buildingId, out string instanceId)
        {
            instanceId = string.Empty;
            if (runtimeStatus == null)
            {
                return false;
            }

            if (runtimeStatus.connectedFacilities != null)
            {
                for (var i = 0; i < runtimeStatus.connectedFacilities.Count; i++)
                {
                    var facility = runtimeStatus.connectedFacilities[i];
                    if (facility == null
                        || facility.buildingId != buildingId
                        || !facility.isActive
                        || !IsCurrentInteractionFacility(facility)
                        || string.IsNullOrEmpty(facility.instanceId))
                    {
                        continue;
                    }

                    instanceId = facility.instanceId;
                    return true;
                }
            }

            if (runtimeStatus.interactionFacilityBuildingId == buildingId
                && !string.IsNullOrEmpty(runtimeStatus.interactionFacilityInstanceId))
            {
                instanceId = runtimeStatus.interactionFacilityInstanceId;
                return true;
            }

            return false;
        }

        private static bool IsCooldownFacility(string buildingId)
        {
            return buildingId == DataIds.Buildings.ChargerBasic
                || buildingId == DataIds.Buildings.ClinicBasic
                || buildingId == DataIds.Buildings.OxygenRefillerBasic;
        }

        private static bool IsProximityPoweredFacility(string buildingId)
        {
            return buildingId == DataIds.Buildings.ChargerBasic
                || buildingId == DataIds.Buildings.ClinicBasic
                || buildingId == DataIds.Buildings.OxygenRefillerBasic
                || buildingId == DataIds.Buildings.SettlementBasic;
        }

        private bool IsCurrentInteractionFacility(ConnectedFacilityStatusDto facility)
        {
            if (string.IsNullOrEmpty(runtimeStatus.interactionFacilityInstanceId)
                && string.IsNullOrEmpty(runtimeStatus.interactionFacilityBuildingId))
            {
                return true;
            }

            return facility.instanceId == runtimeStatus.interactionFacilityInstanceId
                && facility.buildingId == runtimeStatus.interactionFacilityBuildingId;
        }

        private bool TryValidateMineralRequest(
            string mineralId,
            int quantity,
            OutpostOperationKind kind,
            out MineralUnitInfo info,
            out OutpostOperationResult failure)
        {
            info = default;
            if (string.IsNullOrEmpty(mineralId)
                || quantity <= 0
                || !catalog.TryGetMineral(mineralId, out info)
                || info.UnitWeight <= 0f
                || info.UnitPrice < 0)
            {
                failure = Fail(
                    OutpostOperationStatus.InvalidRequest,
                    kind,
                    Get("outpost.service.check_selected_mineral_quantity"));
                return false;
            }

            failure = default;
            return true;
        }

        private bool TryBuildSettlement(
            OutpostSettlementSource source,
            out List<KeyValuePair<string, int>> reductions,
            out int goldGain,
            out OutpostOperationResult failure)
        {
            reductions = new List<KeyValuePair<string, int>>();
            goldGain = 0;
            var kind = source == OutpostSettlementSource.PlayerCargo
                ? OutpostOperationKind.SettlePlayerCargo
                : OutpostOperationKind.SettleStorage;

            if (source == OutpostSettlementSource.PlayerCargo)
            {
                var stacks = inventory.GetSnapshot().Stacks;
                for (var i = 0; i < stacks.Count; i++)
                {
                    if (DataIds.RareItems.IsRare(stacks[i].MineralId)) continue;
                    reductions.Add(new KeyValuePair<string, int>(
                        stacks[i].MineralId,
                        stacks[i].Quantity));
                }
            }
            else
            {
                var stacks = state.Storage;
                for (var i = 0; i < stacks.Count; i++)
                {
                    if (DataIds.RareItems.IsRare(stacks[i].MineralId)) continue;
                    reductions.Add(new KeyValuePair<string, int>(
                        stacks[i].MineralId,
                        stacks[i].Quantity));
                }
            }

            if (reductions.Count == 0)
            {
                failure = Fail(
                    OutpostOperationStatus.InsufficientQuantity,
                    kind,
                    Get("settlement.result.no_minerals"));
                return false;
            }

            for (var i = 0; i < reductions.Count; i++)
            {
                var entry = reductions[i];
                if (entry.Value <= 0
                    || !catalog.TryGetMineral(entry.Key, out var info)
                    || info.UnitPrice < 0)
                {
                    failure = Fail(
                        OutpostOperationStatus.InvalidRequest,
                        kind,
                        Get("settlement.result.unsellable_minerals"));
                    return false;
                }

                if (info.UnitPrice > 0 && entry.Value > int.MaxValue / info.UnitPrice)
                {
                    failure = Fail(
                        OutpostOperationStatus.OverflowRisk,
                        kind,
                        Get("settlement.result.value_limit"));
                    return false;
                }

                var value = info.UnitPrice * entry.Value;
                if (goldGain > int.MaxValue - value)
                {
                    failure = Fail(
                        OutpostOperationStatus.OverflowRisk,
                        kind,
                        Get("settlement.result.value_limit"));
                    return false;
                }

                goldGain += value;
            }

            failure = default;
            return true;
        }

        private InventorySnapshot CreateStorageSnapshot()
        {
            var entries = new List<InventoryStackEntry>(state.Storage.Count);
            var weight = 0f;
            var value = 0f;
            for (var i = 0; i < state.Storage.Count; i++)
            {
                var stack = state.Storage[i];
                var displayName = stack.MineralId;
                var unitWeight = 0f;
                var unitPrice = 0;
                if (catalog != null && catalog.TryGetMineral(stack.MineralId, out var info))
                {
                    displayName = info.DisplayName;
                    unitWeight = info.UnitWeight;
                    unitPrice = info.UnitPrice;
                }

                entries.Add(new InventoryStackEntry(
                    stack.MineralId,
                    displayName,
                    stack.Quantity,
                    unitWeight,
                    unitPrice));
                weight += unitWeight * stack.Quantity;
                value += unitPrice * stack.Quantity;
            }

            entries.Sort((a, b) => string.CompareOrdinal(a.MineralId, b.MineralId));
            return new InventorySnapshot(weight, float.MaxValue, value, entries.ToArray());
        }

        private static OutpostFacilityReadModel[] CreateFacilityModels(OutpostStatusDto status)
        {
            if (status?.connectedFacilities == null)
            {
                return Array.Empty<OutpostFacilityReadModel>();
            }

            var result = new List<OutpostFacilityReadModel>(status.connectedFacilities.Count);
            for (var i = 0; i < status.connectedFacilities.Count; i++)
            {
                var facility = status.connectedFacilities[i];
                if (facility == null || !IsProximityPoweredFacility(facility.buildingId))
                {
                    continue;
                }

                result.Add(new OutpostFacilityReadModel(
                    facility.instanceId,
                    facility.buildingId,
                    facility.isActive,
                    facility.inactiveReasonId));
            }

            return result.ToArray();
        }

        private void RaiseSnapshotChanged()
        {
            SnapshotChanged?.Invoke(GetSnapshot());
        }

        private OutpostOperationResult Complete(OutpostOperationResult result)
        {
            OperationCompleted?.Invoke(result);
            return result;
        }

        private static OutpostOperationResult Success(
            OutpostOperationKind kind,
            string mineralId,
            int quantity,
            int goldDelta,
            string message)
        {
            return new OutpostOperationResult(
                OutpostOperationStatus.Success,
                kind,
                mineralId,
                quantity,
                goldDelta,
                message);
        }

        private static OutpostOperationResult Fail(
            OutpostOperationStatus status,
            OutpostOperationKind kind,
            string message)
        {
            return new OutpostOperationResult(status, kind, string.Empty, 0, 0, message);
        }

        private static int SumQuantities(IReadOnlyList<KeyValuePair<string, int>> entries)
        {
            var total = 0;
            for (var i = 0; i < entries.Count; i++)
            {
                if (total > int.MaxValue - entries[i].Value)
                {
                    return int.MaxValue;
                }

                total += entries[i].Value;
            }

            return total;
        }
    }
}
