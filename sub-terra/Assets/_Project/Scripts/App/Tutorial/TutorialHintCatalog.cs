using System;
using System.Collections.Generic;
using SubTerra.App.Core.Data;
using SubTerra.Shared;

namespace SubTerra.App.Tutorial
{
    /// <summary>스포트라이트가 비출 대상 종류. 실제 위치는 광산·지상 연결 코드가 찾는다.</summary>
    public enum TutorialHintTarget
    {
        FrontBlock,
        NearestCopper,
        NearestIron,
        NearestLithium,
        UpgradeMenuButton,
        UpgradeNodes,
        Elevator,
        SurfaceExploreButton,
        BuildMenuButton,
        BuildingEntry,
        PlacementSpot,
        DepthReadout,
        PlacedFacility,
        StorageDepositButton,
        GasSourceBlock,
        PurifyRange,
        SellButton,
        EscapeDestinations
    }

    public enum TutorialHintAction
    {
        Move,
        Mine,
        Interact,
        OpenBuildMenu,
        Place,
        ClimbAfterPlacing,
        OpenUpgrades,
        Click,
        ChooseDestination,
        Confirm
    }

    /// <summary>게임 상태에서 읽은 조건. 단계는 자기 조건 중 하나라도 켜지면 지나간 것으로 본다.</summary>
    [Flags]
    public enum TutorialHintState
    {
        None = 0,
        OreInReach = 1 << 0,
        UpgradeWindowOpen = 1 << 1,
        InsideElevator = 1 << 2,
        BuildMenuOpen = 1 << 3,
        FacilitySelected = 1 << 4,
        FacilityReady = 1 << 5,
        DepthReached = 1 << 6,
        FacilityWindowOpen = 1 << 7,
        GasReleased = 1 << 8,
        FacilityInRange = 1 << 9
    }

    public sealed class TutorialHintStep
    {
        public TutorialHintTarget Target { get; }
        public TutorialHintState Until { get; }
        public IReadOnlyList<TutorialHintAction> Actions { get; }

        public TutorialHintStep(TutorialHintTarget target, TutorialHintState until, params TutorialHintAction[] actions)
        {
            Target = target;
            Until = until;
            Actions = actions;
        }
    }

    public sealed class TutorialHint
    {
        public string ObjectiveId { get; }
        /// <summary>건설창에서 강조할 시설 ID. 없으면 빈 값.</summary>
        public string BuildingId { get; }
        public IReadOnlyList<TutorialHintStep> Steps { get; }

        public TutorialHint(string objectiveId, string buildingId, params TutorialHintStep[] steps)
        {
            ObjectiveId = objectiveId;
            BuildingId = buildingId ?? string.Empty;
            Steps = steps;
        }
    }

    /// <summary>
    /// B-228 퀘스트별 조작 안내 표(이슈 #492). 단계는 저장하지 않고 매번 현재 상태로 고르므로
    /// 창을 닫으면 앞 단계로 돌아가고, 이어하기에서도 진행 중인 퀘스트만 보인다.
    /// </summary>
    public static class TutorialHintCatalog
    {
        private static readonly Dictionary<string, TutorialHint> ById = Create();

        public static IReadOnlyCollection<TutorialHint> All => ById.Values;

        public static bool TryGet(string objectiveId, out TutorialHint hint)
        {
            hint = null;
            return !string.IsNullOrEmpty(objectiveId) && ById.TryGetValue(objectiveId, out hint);
        }

        /// <summary>설정이 꺼졌거나 데모가 끝났으면 null.</summary>
        public static TutorialHint ResolveActive(string objectiveId, bool isDemoComplete, bool showHints) =>
            showHints && !isDemoComplete && TryGet(objectiveId, out var hint) ? hint : null;

        public static TutorialHintStep ResolveStep(TutorialHint hint, TutorialHintState state)
        {
            if (hint == null) return null;
            foreach (var step in hint.Steps)
                if ((step.Until & state) == 0) return step;
            return null;
        }

        /// <summary>건설창에서 지금 강조할 시설 ID. 이미 설치했으면 빈 값.</summary>
        public static string ResolveHighlight(TutorialHint hint, TutorialHintState state) =>
            hint == null || (state & TutorialHintState.FacilityReady) != 0 ? string.Empty : hint.BuildingId;

        private static Dictionary<string, TutorialHint> Create()
        {
            var result = new Dictionary<string, TutorialHint>();
            void Add(string id, string buildingId, params TutorialHintStep[] steps) =>
                result.Add(id, new TutorialHint(id, buildingId, steps));

            Add(DemoObjectiveIds.MineBlock, null,
                // 새 게임은 엘리베이터 안에서 시작해 블록이 닿지 않는다. 닿을 때까지는 이동 키도 함께 보인다.
                Step(TutorialHintTarget.FrontBlock, TutorialHintState.OreInReach,
                    TutorialHintAction.Move, TutorialHintAction.Mine),
                Step(TutorialHintTarget.FrontBlock, TutorialHintState.None, TutorialHintAction.Mine));
            Add(DemoObjectiveIds.MineCopper, null, Ore(TutorialHintTarget.NearestCopper));
            Add(DemoObjectiveIds.UpgradeDrillSpeed, null, Upgrade());
            Add(DemoObjectiveIds.TravelToSurface, null,
                Step(TutorialHintTarget.Elevator, TutorialHintState.InsideElevator, TutorialHintAction.Move),
                Step(TutorialHintTarget.Elevator, TutorialHintState.None, TutorialHintAction.Interact));
            Add(DemoObjectiveIds.ReturnToMine, null,
                Step(TutorialHintTarget.SurfaceExploreButton, TutorialHintState.None, TutorialHintAction.Click));
            Add(DemoObjectiveIds.MineIron, null, Ore(TutorialHintTarget.NearestIron));
            Add(DemoObjectiveIds.PlaceSupportInDanger, DataIds.Buildings.SupportBasic, Build());
            Add(DemoObjectiveIds.PlaceLadder, DataIds.Buildings.LadderBasic,
                // 퀘스트가 설치 순간 끝나므로 '설치 뒤 오르내리기'는 설치 단계에 함께 보인다.
                OpenBuild(), PickBuilding(),
                Step(TutorialHintTarget.PlacementSpot, TutorialHintState.FacilityReady,
                    TutorialHintAction.Place, TutorialHintAction.ClimbAfterPlacing));
            Add(DemoObjectiveIds.PlaceLightAtDepth, DataIds.Buildings.LightBasic,
                Join(new[] { Step(TutorialHintTarget.DepthReadout, TutorialHintState.DepthReached) }, Build()));
            Add(DemoObjectiveIds.StoreMineral, DataIds.Buildings.StorageBasic,
                Join(Build(), Use(TutorialHintTarget.StorageDepositButton, TutorialHintAction.Click)));
            Add(DemoObjectiveIds.InstallOutpostCore, DataIds.Buildings.OutpostCoreBasic, Build());
            Add(DemoObjectiveIds.ChargeNearOutpost, DataIds.Buildings.ChargerBasic,
                Join(Build(), UseFacility(TutorialHintState.None)));
            Add(DemoObjectiveIds.HealNearOutpost, DataIds.Buildings.ClinicBasic,
                Join(Build(), UseFacility(TutorialHintState.None)));
            Add(DemoObjectiveIds.OxygenNearOutpost, DataIds.Buildings.OxygenRefillerBasic,
                Join(Build(), UseFacility(TutorialHintState.None)));
            Add(DemoObjectiveIds.UnlockDeepZone, null, Upgrade());
            Add(DemoObjectiveIds.MineLithium, null, Ore(TutorialHintTarget.NearestLithium));
            Add(DemoObjectiveIds.PurifyGasWithOutpost, DataIds.Buildings.OutpostCoreBasic,
                Join(Build(), new[]
                {
                    Step(TutorialHintTarget.GasSourceBlock, TutorialHintState.OreInReach | TutorialHintState.GasReleased,
                        TutorialHintAction.Move, TutorialHintAction.Mine),
                    Step(TutorialHintTarget.GasSourceBlock, TutorialHintState.GasReleased, TutorialHintAction.Mine),
                    Step(TutorialHintTarget.PurifyRange, TutorialHintState.None)
                }));
            Add(DemoObjectiveIds.SellAtSettlement, DataIds.Buildings.SettlementBasic,
                Join(Build(), Use(TutorialHintTarget.SellButton, TutorialHintAction.Click)));
            Add(DemoObjectiveIds.EmergencyEscapeReturn, DataIds.Buildings.EmergencyEscapePortal,
                Join(Build(), Use(TutorialHintTarget.EscapeDestinations,
                    TutorialHintAction.ChooseDestination, TutorialHintAction.Confirm)));
            return result;
        }

        private static TutorialHintStep Step(
            TutorialHintTarget target, TutorialHintState until, params TutorialHintAction[] actions) =>
            new TutorialHintStep(target, until, actions);

        private static TutorialHintStep[] Ore(TutorialHintTarget target) => new[]
        {
            Step(target, TutorialHintState.OreInReach, TutorialHintAction.Move),
            Step(target, TutorialHintState.None, TutorialHintAction.Mine)
        };

        private static TutorialHintStep[] Upgrade() => new[]
        {
            Step(TutorialHintTarget.UpgradeMenuButton, TutorialHintState.UpgradeWindowOpen, TutorialHintAction.OpenUpgrades),
            Step(TutorialHintTarget.UpgradeNodes, TutorialHintState.None, TutorialHintAction.Click)
        };

        private static TutorialHintStep OpenBuild() => Step(TutorialHintTarget.BuildMenuButton,
            TutorialHintState.BuildMenuOpen | TutorialHintState.FacilitySelected | TutorialHintState.FacilityReady,
            TutorialHintAction.OpenBuildMenu);

        private static TutorialHintStep PickBuilding() => Step(TutorialHintTarget.BuildingEntry,
            TutorialHintState.FacilitySelected | TutorialHintState.FacilityReady, TutorialHintAction.Click);

        private static TutorialHintStep[] Build() => new[]
        {
            OpenBuild(),
            PickBuilding(),
            Step(TutorialHintTarget.PlacementSpot, TutorialHintState.FacilityReady, TutorialHintAction.Place)
        };

        // E가 먹히는 거리(포탈은 완전히 안쪽)까지는 이동 키를 먼저 보인다.
        private static TutorialHintStep[] UseFacility(TutorialHintState until) => new[]
        {
            Step(TutorialHintTarget.PlacedFacility, TutorialHintState.FacilityInRange | until, TutorialHintAction.Move),
            Step(TutorialHintTarget.PlacedFacility, until, TutorialHintAction.Interact)
        };

        private static TutorialHintStep[] Use(TutorialHintTarget inside, params TutorialHintAction[] actions) =>
            Join(UseFacility(TutorialHintState.FacilityWindowOpen),
                new[] { Step(inside, TutorialHintState.None, actions) });

        private static TutorialHintStep[] Join(TutorialHintStep[] first, TutorialHintStep[] second)
        {
            var joined = new TutorialHintStep[first.Length + second.Length];
            first.CopyTo(joined, 0);
            second.CopyTo(joined, first.Length);
            return joined;
        }
    }

    /// <summary>행동 → 키캡 글자와 설명 언어 키. 이동·채굴·사다리는 조작 방식을 따른다.</summary>
    public static class TutorialHintKeys
    {
        /// <summary>글자가 아니라 화살표 그림으로 그리는 값.</summary>
        public const string Arrows = "<arrows>";
        public const string UpDownArrows = "<updown>";
        /// <summary>controls.mouse 번역을 넣는 넓은 키캡.</summary>
        public const string Mouse = "<mouse>";
        public const string MouseKey = "controls.mouse";

        public static string[] Caps(TutorialHintAction action, ControlScheme scheme)
        {
            switch (action)
            {
                case TutorialHintAction.Move:
                    return scheme == ControlScheme.WasdMove ? new[] { "WASD" }
                        : scheme == ControlScheme.ArrowsMove ? new[] { Arrows }
                        : new[] { "WASD", Arrows };
                case TutorialHintAction.Mine:
                    return scheme == ControlScheme.WasdMove ? new[] { Arrows, Mouse }
                        : scheme == ControlScheme.ArrowsMove ? new[] { "WASD", Mouse }
                        : new[] { "Enter", Mouse };
                case TutorialHintAction.ClimbAfterPlacing:
                    return scheme == ControlScheme.WasdMove ? new[] { "W", "S" }
                        : scheme == ControlScheme.ArrowsMove ? new[] { UpDownArrows }
                        : new[] { "W", "S", UpDownArrows };
                case TutorialHintAction.Interact: return new[] { "E" };
                case TutorialHintAction.OpenBuildMenu: return new[] { "B" };
                case TutorialHintAction.OpenUpgrades: return new[] { "U" };
                case TutorialHintAction.Place: return new[] { Mouse, "C" };
                case TutorialHintAction.ChooseDestination: return new[] { UpDownArrows };
                case TutorialHintAction.Confirm: return new[] { "Enter" };
                default: return new[] { Mouse };
            }
        }

        /// <summary>설명 언어 키. 설명이 필요 없으면 null.</summary>
        public static string CaptionKey(TutorialHintAction action)
        {
            switch (action)
            {
                case TutorialHintAction.Move: return "controls.move";
                case TutorialHintAction.Mine: return "controls.mine";
                case TutorialHintAction.Interact: return "tutorial.hint.interact";
                case TutorialHintAction.OpenBuildMenu: return "tutorial.hint.open_build";
                case TutorialHintAction.OpenUpgrades: return "tutorial.hint.open_upgrades";
                case TutorialHintAction.Place: return "tutorial.hint.place";
                case TutorialHintAction.ClimbAfterPlacing: return "tutorial.hint.climb_after_placing";
                case TutorialHintAction.ChooseDestination: return "tutorial.hint.choose_destination";
                case TutorialHintAction.Confirm: return "tutorial.hint.confirm";
                default: return null;
            }
        }
    }
}
