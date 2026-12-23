using System.Collections.Generic;
using SubTerra.Shared.Localization;

namespace SubTerra.App.Tutorial
{
    /// <summary>prompt-B 60/86에서 지정한 데모 퀘스트 19개의 문구와 순서.</summary>
    public static class DemoObjectiveCatalog
    {
        public static string IntroductionGuidanceTitle => LocalizationService.Get("quest.briefing_title");
        public static string DemoCompleteTitle => LocalizationService.Get("quest.demo_complete_title");
        public static string DemoCompleteDescription => LocalizationService.Get("quest.demo_complete_body");
        public static string IntroductionGuidanceBody => LocalizationService.Get("quest.briefing_body");
        public static string IntroductionGuidanceConfirmLabel => LocalizationService.Get("quest.briefing_confirm");

        private static readonly Dictionary<string, DemoObjectiveDefinition> ById;
        private static readonly DemoObjectiveDefinition[] OrderedDefinitions;

        static DemoObjectiveCatalog()
        {
            OrderedDefinitions = new[]
            {
                Define(
                    DemoObjectiveIds.MineBlock,
                    DemoProgressSignal.BlockMined,
                    DemoObjectiveIds.MineCopper,
                    R(copper: 3),
                    true,
                    "quest.briefing_title",
                    "quest.briefing_body"),
                Define(DemoObjectiveIds.MineCopper, DemoProgressSignal.CopperMined, DemoObjectiveIds.UpgradeDrillSpeed, R(copper: 3, gold: 50)),
                Define(DemoObjectiveIds.UpgradeDrillSpeed, DemoProgressSignal.DrillSpeedUpgraded, DemoObjectiveIds.TravelToSurface, R(copper: 5, iron: 1, gold: 40)),
                Define(DemoObjectiveIds.TravelToSurface, DemoProgressSignal.SurfaceReachedByElevator, DemoObjectiveIds.ReturnToMine, R(gold: 100)),
                Define(DemoObjectiveIds.ReturnToMine, DemoProgressSignal.MineReachedByElevator, DemoObjectiveIds.MineIron, R(copper: 2)),
                Define(DemoObjectiveIds.MineIron, DemoProgressSignal.IronMined, DemoObjectiveIds.PlaceSupportInDanger, R(iron: 2)),
                Define(DemoObjectiveIds.PlaceSupportInDanger, DemoProgressSignal.SupportPlacedInDanger, DemoObjectiveIds.PlaceLadder, R(copper: 3, iron: 1)),
                Define(DemoObjectiveIds.PlaceLadder, DemoProgressSignal.LadderPlaced, DemoObjectiveIds.PlaceLightAtDepth, R(iron: 3)),
                Define(DemoObjectiveIds.PlaceLightAtDepth, DemoProgressSignal.LightPlacedAtDepth, DemoObjectiveIds.StoreMineral, R(iron: 3)),
                Define(DemoObjectiveIds.StoreMineral, DemoProgressSignal.MineralStored, DemoObjectiveIds.InstallOutpostCore, R(copper: 3, iron: 2)),
                Define(DemoObjectiveIds.InstallOutpostCore, DemoProgressSignal.OutpostCoreInstalled, DemoObjectiveIds.ChargeNearOutpost, R(copper: 3, iron: 3, gold: 200)),
                Define(DemoObjectiveIds.ChargeNearOutpost, DemoProgressSignal.ChargedNearOutpost, DemoObjectiveIds.HealNearOutpost, R(copper: 3, iron: 2)),
                Define(DemoObjectiveIds.HealNearOutpost, DemoProgressSignal.HealedNearOutpost, DemoObjectiveIds.OxygenNearOutpost, R(copper: 3, iron: 2)),
                Define(DemoObjectiveIds.OxygenNearOutpost, DemoProgressSignal.OxygenRefilledNearOutpost, DemoObjectiveIds.UnlockDeepZone, R(copper: 3, iron: 2)),
                Define(DemoObjectiveIds.UnlockDeepZone, DemoProgressSignal.DeepZoneUnlocked, DemoObjectiveIds.MineLithium, R(iron: 2, lithium: 1, gold: 80)),
                Define(DemoObjectiveIds.MineLithium, DemoProgressSignal.LithiumMined, DemoObjectiveIds.PurifyGasWithOutpost, R(lithium: 2)),
                Define(DemoObjectiveIds.PurifyGasWithOutpost, DemoProgressSignal.GasPurifiedByOutpost, DemoObjectiveIds.SellAtSettlement, R(lithium: 3)),
                Define(DemoObjectiveIds.SellAtSettlement, DemoProgressSignal.MineralSoldAtSettlement, DemoObjectiveIds.EmergencyEscapeReturn, R(iron: 2, lithium: 2, gold: 100)),
                new DemoObjectiveDefinition(
                    DemoObjectiveIds.EmergencyEscapeReturn,
                    DemoProgressSignal.EmergencyEscapeSucceeded,
                    string.Empty,
                    isTerminal: true,
                    reward: R(lithium: 5, gold: 300))
            };

            ById = new Dictionary<string, DemoObjectiveDefinition>(OrderedDefinitions.Length);
            for (var i = 0; i < OrderedDefinitions.Length; i++)
            {
                ById[OrderedDefinitions[i].Id] = OrderedDefinitions[i];
            }
        }

        public static IReadOnlyList<DemoObjectiveDefinition> All => OrderedDefinitions;

        public static bool TryGet(string objectiveId, out DemoObjectiveDefinition definition)
        {
            if (string.IsNullOrEmpty(objectiveId))
            {
                definition = null;
                return false;
            }

            return ById.TryGetValue(objectiveId, out definition);
        }

        public static DemoObjectiveDefinition GetRequired(string objectiveId) =>
            TryGet(objectiveId, out var definition) ? definition : null;

        public static int IndexOf(string objectiveId)
        {
            for (var i = 0; i < OrderedDefinitions.Length; i++)
            {
                if (OrderedDefinitions[i].Id == objectiveId)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>이전 13단계 세이브를 포함해 ID/개수가 어긋나면 완료 개수 기준 새 퀘스트로 안전하게 이동한다.</summary>
        public static string ResolveObjectiveId(string savedObjectiveId, int completedCount)
        {
            if (completedCount < 0)
            {
                completedCount = 0;
            }

            if (completedCount >= OrderedDefinitions.Length)
            {
                return DemoObjectiveIds.DemoEnd;
            }

            return TryGet(savedObjectiveId, out _)
                && IndexOf(savedObjectiveId) == completedCount
                    ? savedObjectiveId
                    : OrderedDefinitions[completedCount].Id;
        }

        public static DemoObjectiveReadModel ToReadModel(
            string objectiveId,
            int completedCount,
            bool isDemoComplete)
        {
            var resolved = ResolveObjectiveId(objectiveId, completedCount);
            if (!TryGet(resolved, out var definition))
            {
                definition = OrderedDefinitions[0];
            }

            // 마지막 퀘스트 완료 뒤에도 같은 영구 ID를 유지하므로, 완료 전 작업 문구를
            // 그대로 내보내면 실제 State가 완료됐어도 HUD에서는 미완료처럼 보인다.
            var title = isDemoComplete
                ? DemoCompleteTitle
                : definition.Title;
            var description = isDemoComplete
                ? DemoCompleteDescription
                : definition.Description;
            var nextActionHint = isDemoComplete ? string.Empty : definition.NextActionHint;

            return new DemoObjectiveReadModel(
                definition.Id,
                title,
                description,
                nextActionHint,
                completedCount,
                DemoObjectiveIds.RequiredCount,
                definition.IsTerminal,
                isDemoComplete,
                definition.ShowsDismissibleGuidance,
                definition.GuidanceTitle,
                definition.GuidanceBody);
        }

        private static QuestReward R(int copper = 0, int iron = 0, int lithium = 0, int gold = 0)
        {
            return new QuestReward(copper, iron, lithium, gold);
        }

        private static DemoObjectiveDefinition Define(
            string id,
            DemoProgressSignal signal,
            string nextId,
            QuestReward reward,
            bool guidance = false,
            string guidanceTitleKey = "",
            string guidanceBodyKey = "")
        {
            return new DemoObjectiveDefinition(
                id,
                signal,
                nextId,
                showsDismissibleGuidance: guidance,
                guidanceTitleKey: guidanceTitleKey,
                guidanceBodyKey: guidanceBodyKey,
                reward: reward);
        }
    }
}
