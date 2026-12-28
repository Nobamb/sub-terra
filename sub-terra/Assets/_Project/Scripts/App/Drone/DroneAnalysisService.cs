using System;
using System.Collections.Generic;
using System.Globalization;
using SubTerra.App.Core.Data;
using SubTerra.Shared;
using static SubTerra.Shared.Localization.LocalizationService;

namespace SubTerra.App.Drone
{
    /// <summary>
    /// A가 제공한 실제 상태만 점수화한다. 시간·난수·컬렉션 열거 순서는 추천에 관여하지 않는다.
    /// </summary>
    public sealed class DroneAnalysisService
    {
        private static readonly DroneAction[] TieBreakOrder =
        {
            DroneAction.LeaveGasZone,
            DroneAction.InstallSupport,
            DroneAction.Recharge,
            DroneAction.ReturnToBase,
            DroneAction.MineNearbyMineral,
            DroneAction.BuildOutpost,
            DroneAction.ContinueDescending
        };

        private readonly DroneAnalysisSettings settings;

        public DroneAnalysisService(DroneAnalysisSettings analysisSettings)
        {
            settings = analysisSettings
                ? analysisSettings
                : throw new ArgumentNullException(nameof(analysisSettings));
        }

        public DroneAnalysisResult Analyze(DroneContextDto context)
        {
            if (context == null)
            {
                return CreateFallback();
            }

            var builders = CreateBuilders();
            var hasStructural = IsUnitValue(context.structuralIntegrity);
            var hasGas = IsUnitValue(context.gasRisk);
            var hasEnergy = context.currentEnergy >= 0 && context.returnEnergyEstimate >= 0;
            var hasCargoValue = context.unsettledCargoValue >= 0;
            var hasCargoCapacity = context.cargoWeight >= 0f
                && !float.IsNaN(context.cargoWeight)
                && !float.IsInfinity(context.cargoWeight)
                && context.maxCargoWeight > 0f
                && !float.IsNaN(context.maxCargoWeight)
                && !float.IsInfinity(context.maxCargoWeight);
            var hasDistance = context.nearestBaseDistance >= 0f
                && !float.IsNaN(context.nearestBaseDistance)
                && !float.IsInfinity(context.nearestBaseDistance);
            var hasDepth = context.depth >= 0;
            var hasCompleteSafetyContext = hasStructural && hasGas && hasEnergy;
            var lowEnergy = hasEnergy
                && context.currentEnergy <= context.returnEnergyEstimate + settings.EnergyReserve;
            var structuralWarning = hasStructural
                && context.structuralIntegrity <= settings.StructuralWarningThreshold;
            var structuralCritical = hasStructural
                && context.structuralIntegrity <= settings.StructuralCriticalThreshold;
            var gasWarning = hasGas && context.gasRisk >= settings.GasWarningThreshold;
            var gasCritical = hasGas && context.gasRisk >= settings.GasCriticalThreshold;
            var cargoFull = hasCargoCapacity
                && context.cargoWeight >= context.maxCargoWeight;
            var lithiumNearby = ContainsOrdinal(
                context.nearbyMineralIds,
                DataIds.Minerals.Lithium);
            var engineFuelNearby = ContainsOrdinal(
                context.nearbyMineralIds,
                DataIds.RareItems.EngineFuel);

            if (gasWarning)
            {
                var score = settings.GasExitScore
                    + (gasCritical ? settings.CriticalRiskBonus : 0);
                builders[DroneAction.LeaveGasZone].Add(
                    "gas_risk",
                    new ReasonText("drone.reason.gas", Format(context.gasRisk)),
                    context.gasRisk,
                    "risk",
                    score,
                    gasCritical ? 400 : 300);
            }

            if (structuralWarning)
            {
                var score = settings.SupportScore
                    + (structuralCritical ? settings.CriticalRiskBonus : 0);
                builders[DroneAction.InstallSupport].Add(
                    "structural_integrity",
                    new ReasonText("drone.reason.structural"),
                    context.structuralIntegrity,
                    "ratio",
                    score,
                    structuralCritical ? 350 : 250);
            }

            if (lowEnergy)
            {
                if (context.returnPathAvailable)
                {
                    builders[DroneAction.ReturnToBase].Add(
                        "low_energy",
                        new ReasonText("drone.reason.energy", context.currentEnergy, context.returnEnergyEstimate),
                        context.currentEnergy,
                        "energy",
                        settings.LowEnergyReturnScore,
                        200);
                }
                else
                {
                    builders[DroneAction.BuildOutpost].Add(
                        "return_path_unavailable",
                        new ReasonText("drone.reason.no_route", context.currentEnergy, context.returnEnergyEstimate),
                        context.currentEnergy,
                        "energy",
                        settings.LowEnergyReturnScore,
                        450);
                }

                if (hasDistance
                    && context.nearestBaseDistance <= settings.NearbyBaseDistance)
                {
                    builders[DroneAction.Recharge].Add(
                        "base_nearby",
                        new ReasonText("drone.reason.distance", Format(context.nearestBaseDistance)),
                        context.nearestBaseDistance,
                        "m",
                        settings.RechargeScore,
                        210);
                }
            }

            if (hasCargoValue
                && context.unsettledCargoValue >= settings.HighCargoValueThreshold
                && context.returnPathAvailable)
            {
                builders[DroneAction.ReturnToBase].Add(
                    "valuable_cargo",
                    new ReasonText("drone.reason.value", context.unsettledCargoValue),
                    context.unsettledCargoValue,
                    "gold",
                    settings.CargoReturnScore,
                    0);
            }

            if (cargoFull && context.returnPathAvailable)
            {
                builders[DroneAction.ReturnToBase].Add(
                    "inventory_full",
                    new ReasonText("drone.reason.cargo", Format(context.cargoWeight), Format(context.maxCargoWeight)),
                    context.cargoWeight,
                    "weight",
                    settings.CargoReturnScore,
                    100);
            }

            if (engineFuelNearby)
            {
                builders[DroneAction.MineNearbyMineral].Add(
                    "rare_signal",
                    new ReasonText("drone.reason.rare"),
                    1,
                    "detected",
                    settings.LithiumScore + 5,
                    0);
            }
            else if (lithiumNearby)
            {
                builders[DroneAction.MineNearbyMineral].Add(
                    "nearby_lithium",
                    new ReasonText("drone.reason.lithium"),
                    1,
                    "detected",
                    settings.LithiumScore,
                    0);
            }

            if (hasDepth
                && hasDistance
                && context.depth >= settings.OutpostMinimumDepth
                && context.nearestBaseDistance >= settings.OutpostDistance)
            {
                builders[DroneAction.BuildOutpost].Add(
                    "outpost_gap",
                    new ReasonText("drone.reason.depth_distance", context.depth, Format(context.nearestBaseDistance)),
                    context.nearestBaseDistance,
                    "m",
                    settings.OutpostScore,
                    0);
            }

            if (!context.returnPathAvailable && !lowEnergy)
            {
                builders[DroneAction.BuildOutpost].Add(
                    "return_path_unavailable",
                    new ReasonText("drone.reason.route_unavailable"),
                    double.NaN,
                    string.Empty,
                    settings.OutpostScore,
                    150);
            }

            var usedFallback = !hasCompleteSafetyContext;
            if (usedFallback)
            {
                var hasKnownImmediateRisk = gasWarning || structuralWarning || lowEnergy;
                builders[DroneAction.ReturnToBase].Add(
                    "context_incomplete",
                    new ReasonText("drone.reason.incomplete"),
                    double.NaN,
                    string.Empty,
                    0,
                    hasKnownImmediateRisk ? 100 : 500);
            }

            if (hasCompleteSafetyContext
                && !gasWarning
                && !structuralWarning
                && !lowEnergy)
            {
                builders[DroneAction.ContinueDescending].Add(
                    "exploration_safe",
                    hasDepth ? new ReasonText("drone.reason.depth", context.depth) : new ReasonText("drone.reason.safe"),
                    hasDepth ? context.depth : double.NaN,
                    hasDepth ? "depth" : string.Empty,
                    settings.DescendScore,
                    0);
            }

            var candidates = BuildCandidates(builders);
            var recommendation = SelectRecommendation(candidates);
            var dialogue = CreateDialogueRequest(
                context,
                recommendation,
                structuralWarning,
                structuralCritical,
                gasWarning,
                lowEnergy,
                cargoFull,
                lithiumNearby,
                engineFuelNearby);
            return new DroneAnalysisResult(recommendation, candidates, dialogue, usedFallback);
        }

        private DroneAnalysisResult CreateFallback()
        {
            var reason = new DroneReason(
                "context_unavailable",
                new ReasonText("drone.reason.unavailable"),
                double.NaN,
                string.Empty,
                0);
            var recommendation = new DroneActionScore(
                DroneAction.ReturnToBase,
                0,
                500,
                new[] { reason });
            var candidates = new List<DroneActionScore>();
            for (var i = 0; i < TieBreakOrder.Length; i++)
            {
                candidates.Add(TieBreakOrder[i] == DroneAction.ReturnToBase
                    ? recommendation
                    : new DroneActionScore(
                        TieBreakOrder[i],
                        0,
                        0,
                        Array.Empty<DroneReason>()));
            }

            Dictionary<string, string> EmergencyTokens() => new Dictionary<string, string>
            {
                ["action"] = FormatAction(DroneAction.ReturnToBase),
                ["reason"] = reason.Message
            };
            return new DroneAnalysisResult(
                recommendation,
                candidates,
                new DroneDialogueRequest(DataIds.Dialogue.DroneEmergency, EmergencyTokens, true),
                true);
        }

        private static Dictionary<DroneAction, CandidateBuilder> CreateBuilders()
        {
            var builders = new Dictionary<DroneAction, CandidateBuilder>();
            for (var i = 0; i < TieBreakOrder.Length; i++)
            {
                builders.Add(TieBreakOrder[i], new CandidateBuilder(TieBreakOrder[i]));
            }

            return builders;
        }

        private static IReadOnlyList<DroneActionScore> BuildCandidates(
            IReadOnlyDictionary<DroneAction, CandidateBuilder> builders)
        {
            var candidates = new List<DroneActionScore>(TieBreakOrder.Length);
            for (var i = 0; i < TieBreakOrder.Length; i++)
            {
                candidates.Add(builders[TieBreakOrder[i]].Build());
            }

            return candidates;
        }

        private static DroneActionScore SelectRecommendation(
            IReadOnlyList<DroneActionScore> candidates)
        {
            var best = candidates[0];
            for (var i = 1; i < candidates.Count; i++)
            {
                var candidate = candidates[i];
                if (candidate.SafetyPriority > best.SafetyPriority
                    || (candidate.SafetyPriority == best.SafetyPriority
                        && candidate.Score > best.Score))
                {
                    best = candidate;
                }
            }

            return best;
        }

        private static DroneDialogueRequest CreateDialogueRequest(
            DroneContextDto context,
            DroneActionScore recommendation,
            bool structuralWarning,
            bool structuralCritical,
            bool gasWarning,
            bool lowEnergy,
            bool cargoFull,
            bool lithiumNearby,
            bool engineFuelNearby)
        {
            string templateId;
            var urgent = false;
            if (HasReason(recommendation, "context_incomplete"))
            {
                templateId = DataIds.Dialogue.DroneEmergency;
                urgent = true;
            }
            else if (lowEnergy && !context.returnPathAvailable)
            {
                templateId = DataIds.Dialogue.DroneEmergency;
                urgent = true;
            }
            else if (structuralCritical)
            {
                templateId = DataIds.Dialogue.DroneStructuralWarning;
                urgent = true;
            }
            else if (gasWarning)
            {
                templateId = DataIds.Dialogue.DroneGasWarning;
                // 가스 진입은 일반 탐사 대사의 전역 쿨다운을 기다리지 않고 즉시 알린다.
                urgent = true;
            }
            else if (structuralWarning)
            {
                templateId = DataIds.Dialogue.DroneStructuralWarning;
            }
            else if (lowEnergy)
            {
                templateId = DataIds.Dialogue.LowPowerWarning;
                urgent = true;
            }
            else if (cargoFull && HasReason(recommendation, "inventory_full"))
            {
                templateId = DataIds.Dialogue.DroneCargoFull;
            }
            else if (recommendation.Action == DroneAction.ReturnToBase)
            {
                templateId = DataIds.Dialogue.DroneReturn;
            }
            else if (engineFuelNearby)
            {
                templateId = DataIds.Dialogue.DroneExplore;
            }
            else if (lithiumNearby)
            {
                templateId = DataIds.Dialogue.DroneLithium;
            }
            else if (recommendation.Action == DroneAction.BuildOutpost)
            {
                templateId = DataIds.Dialogue.DroneOutpost;
            }
            else
            {
                templateId = DataIds.Dialogue.DroneExplore;
            }

            var tokens = new Dictionary<string, string>();

            if (context.currentEnergy >= 0)
            {
                tokens["currentEnergy"] =
                    context.currentEnergy.ToString(CultureInfo.InvariantCulture);
            }

            if (context.returnEnergyEstimate >= 0)
            {
                tokens["returnEnergyEstimate"] =
                    context.returnEnergyEstimate.ToString(CultureInfo.InvariantCulture);
            }

            if (IsUnitValue(context.structuralIntegrity))
            {
                tokens["structuralIntegrity"] = Format(context.structuralIntegrity);
            }

            if (IsUnitValue(context.gasRisk))
            {
                tokens["gasRisk"] = Format(context.gasRisk);
            }

            if (context.unsettledCargoValue >= 0)
            {
                tokens["unsettledCargoValue"] =
                    context.unsettledCargoValue.ToString(CultureInfo.InvariantCulture);
            }

            if (context.cargoWeight >= 0f
                && !float.IsNaN(context.cargoWeight)
                && !float.IsInfinity(context.cargoWeight))
            {
                tokens["cargoWeight"] = Format(context.cargoWeight);
            }

            if (context.maxCargoWeight > 0f
                && !float.IsNaN(context.maxCargoWeight)
                && !float.IsInfinity(context.maxCargoWeight))
            {
                tokens["maxCargoWeight"] = Format(context.maxCargoWeight);
            }

            if (context.nearestBaseDistance >= 0f
                && !float.IsNaN(context.nearestBaseDistance)
                && !float.IsInfinity(context.nearestBaseDistance))
            {
                tokens["nearestBaseDistance"] = Format(context.nearestBaseDistance);
            }

            if (context.depth >= 0)
            {
                tokens["depth"] = context.depth.ToString(CultureInfo.InvariantCulture);
            }

            if (engineFuelNearby)
            {
                tokens["mineralId"] = DataIds.RareItems.EngineFuel;
            }
            else if (lithiumNearby)
            {
                tokens["mineralId"] = DataIds.Minerals.Lithium;
            }

            // Snapshot the measurements, but resolve language-dependent tokens at display time.
            var gasRisk = context.gasRisk;
            return new DroneDialogueRequest(templateId, () => new Dictionary<string, string>(tokens)
            {
                ["action"] = FormatAction(recommendation.Action),
                ["reason"] = recommendation.Reasons.Count > 0
                    ? recommendation.Reasons[0].Message
                    : string.Empty,
                ["safetyGuidance"] = CreateSafetyGuidance(gasRisk, structuralWarning, gasWarning)
            }, urgent);
        }

        private static string CreateSafetyGuidance(
            float gasRisk,
            bool structuralWarning,
            bool gasWarning)
        {
            var guidance = string.Empty;
            if (gasWarning)
            {
                guidance = string.Format(Get("drone.guidance.gas_warning"), Format(gasRisk),
                    ItemDisplayNames.LocalizedBuilding(DataIds.Buildings.OutpostCoreBasic));
            }

            if (structuralWarning)
            {
                if (guidance.Length > 0)
                {
                    guidance += " ";
                }

                guidance += StructuralGuidance;
            }

            return guidance;
        }

        private static string StructuralGuidance => Get("drone.reason.structural");

        private static bool HasReason(DroneActionScore candidate, string reasonId)
        {
            for (var i = 0; i < candidate.Reasons.Count; i++)
            {
                if (string.Equals(
                    candidate.Reasons[i].Id,
                    reasonId,
                    StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsUnitValue(float value)
        {
            return !float.IsNaN(value)
                && !float.IsInfinity(value)
                && value >= 0f
                && value <= 1f;
        }

        private static bool ContainsOrdinal(IReadOnlyList<string> values, string expected)
        {
            if (values == null)
            {
                return false;
            }

            for (var i = 0; i < values.Count; i++)
            {
                if (string.Equals(values[i], expected, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static string Format(double value)
        {
            return double.IsNaN(value) || double.IsInfinity(value)
                ? string.Empty
                : value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        public static string FormatAction(DroneAction action)
        {
            switch (action)
            {
                case DroneAction.ReturnToBase:
                    return Get("drone.action.return");
                case DroneAction.InstallSupport:
                    return Get("drone.action.support");
                case DroneAction.LeaveGasZone:
                    return Get("drone.action.gas");
                case DroneAction.MineNearbyMineral:
                    return Get("drone.action.mine");
                case DroneAction.BuildOutpost:
                    return Get("drone.action.outpost");
                case DroneAction.Recharge:
                    return Get("drone.action.recharge");
                default:
                    return Get("drone.action.descend");
            }
        }

        private sealed class CandidateBuilder
        {
            private readonly List<DroneReason> reasons = new List<DroneReason>();
            private int score;
            private int safetyPriority;

            public DroneAction Action { get; }

            public CandidateBuilder(DroneAction action)
            {
                Action = action;
            }

            public void Add(
                string id,
                ReasonText message,
                double actualValue,
                string unit,
                int addedScore,
                int addedSafetyPriority)
            {
                score += addedScore;
                safetyPriority = Math.Max(safetyPriority, addedSafetyPriority);
                reasons.Add(new DroneReason(
                    id,
                    message,
                    actualValue,
                    unit,
                    addedScore));
            }

            public DroneActionScore Build()
            {
                return new DroneActionScore(Action, score, safetyPriority, reasons.ToArray());
            }
        }
    }
}
