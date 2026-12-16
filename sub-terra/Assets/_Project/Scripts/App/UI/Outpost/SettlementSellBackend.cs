using static SubTerra.Shared.Localization.LocalizationService;
using System;
using System.Collections.Generic;
using SubTerra.App.Core.Data;
using SubTerra.App.Outpost;
using SubTerra.App.UI.Sell;
using UnityEngine;

namespace SubTerra.App.UI.Outpost
{
    /// <summary>
    /// 정산 콘솔 규칙을 공통 판매 창에 넘기는 어댑터.
    /// 플레이어 화물만 대상, 희귀 품목은 정산 콘솔에서 판매 불가(행은 보이되 조절 불가),
    /// 골드 보너스는 기존 화물 전체 정산처럼 합계에 한 번 적용. 거래는 OutpostPanelPresenter → OutpostService.
    /// </summary>
    public sealed class SettlementSellBackend : IResourceSellBackend
    {
        private OutpostPanelPresenter presenter;
        private OutpostService service;
        private Func<string, Sprite> iconResolver;
        private OutpostSnapshot latest;

        public SettlementSellBackend(
            OutpostPanelPresenter presenter,
            OutpostService service,
            Func<string, Sprite> iconResolver)
        {
            this.presenter = presenter;
            this.service = service;
            this.iconResolver = iconResolver;
            if (service != null)
            {
                service.SnapshotChanged += OnSnapshotChanged;
            }
        }

        public event Action Changed;

        public string Hint => Get("settlement.sell.hint");
        public string BulkRuleNotice => Get("settlement.sell.rare_bulk_rule");

        public void SetIconResolver(Func<string, Sprite> resolver)
        {
            iconResolver = resolver;
        }

        public ResourceSellSnapshot Read(bool fresh)
        {
            if (service == null)
            {
                return ResourceSellSnapshot.Empty;
            }

            var snapshot = fresh || latest == null ? service.GetSnapshot() : latest;
            latest = snapshot;
            var cargo = snapshot != null ? snapshot.PlayerCargo : null;
            var lines = new List<ResourceSellLine>();
            var stacks = cargo != null ? cargo.Stacks : null;
            for (var i = 0; stacks != null && i < stacks.Count; i++)
            {
                var stack = stacks[i];
                if (stack.Quantity <= 0)
                {
                    continue;
                }

                var rare = DataIds.RareItems.IsRare(stack.MineralId);
                lines.Add(new ResourceSellLine(
                    stack.MineralId,
                    ItemDisplayNames.LocalizedInventory(stack.MineralId, stack.DisplayName),
                    stack.Quantity,
                    stack.UnitPrice,
                    stack.UnitWeight,
                    iconResolver != null ? iconResolver(stack.MineralId) : null,
                    canSell: !rare,
                    inBulk: !rare,
                    note: rare ? Get("settlement.sell.rare_row_note") : string.Empty));
            }

            return new ResourceSellSnapshot(
                lines,
                service.PlayerGold,
                cargo != null ? cargo.CurrentWeight : 0f,
                cargo != null ? cargo.MaxCapacity : 0f,
                service.GoldGainBonusPercent,
                ResourceSellBonusMode.OnTotal);
        }

        public ResourceSellCommitResult Commit(IReadOnlyList<KeyValuePair<string, int>> items)
        {
            if (presenter == null)
            {
                return new ResourceSellCommitResult(false, 0, Get("settlement.sell.service_disconnected"));
            }

            var result = presenter.RequestSellBatch(items);
            return new ResourceSellCommitResult(result.IsSuccess, result.GoldDelta, result.Message);
        }

        public void Dispose()
        {
            if (service != null)
            {
                service.SnapshotChanged -= OnSnapshotChanged;
            }

            presenter = null;
            service = null;
            iconResolver = null;
            latest = null;
            Changed = null;
        }

        private void OnSnapshotChanged(OutpostSnapshot snapshot)
        {
            latest = snapshot;
            Changed?.Invoke();
        }
    }
}
