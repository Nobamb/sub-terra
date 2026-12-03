using System;
using SubTerra.App.Core.Data;
using SubTerra.App.State;
using SubTerra.App.UI.Hazards;
using SubTerra.Gameplay.Hazards;
using SubTerra.Gameplay.Power;
using SubTerra.Gameplay.Player;
using SubTerra.Gameplay.Structural;
using SubTerra.Shared;
using SubTerra.Shared.Audio;
using SubTerra.Shared.Localization;
using UnityEngine;
using static SubTerra.Shared.Localization.LocalizationService;
using AppGasRiskLevel = SubTerra.App.State.GasRiskLevel;
using AppStructuralRiskLevel = SubTerra.App.State.StructuralRiskLevel;
using GameplayGasRiskLevel = SubTerra.Gameplay.Hazards.GasRiskLevel;
using GameplayStructuralRiskLevel = SubTerra.Gameplay.Structural.StructuralRiskLevel;

namespace SubTerra.App.Integration
{
    /// <summary>
    /// A의 확정 위험/전력 이벤트를 B 읽기 모델과 GameState로 번역한다.
    /// 임계치 계산은 하지 않고 A가 결정한 enum·snapshot 값만 사용한다.
    /// </summary>
    public sealed class GameplayHazardStatusBridge :
        MonoBehaviour,
        IHazardStatusSource,
        IGameplayEventSink
    {
        [SerializeField] private StructuralIntegritySystem structuralSystem;
        [SerializeField] private GasHazardSystem gasSystem;
        [SerializeField] private GasExposureEffectController gasEffectController;
        [SerializeField] private PowerNetworkSystem powerSystem;
        [SerializeField] private Transform playerTarget;

        private const string NoPowerNetworkInfo = "power_network_unknown";
        private const string CheckPowerConnection = "check_power_connection";
        private const string NoPowerNetworkInfoKorean = "전력망 정보 없음";
        private const string SettlementPromptKorean = "상호작용: 광물 정산";
        private const string SettlementPromptEnglish = "Interact: Settle minerals";

        private GameState gameState;
        private string powerReasonId = NoPowerNetworkInfo;
        private Vector3Int lastStructuralCell;
        private bool hasStructuralCell;
        private bool hasStructuralStatus;
        // 경보 기준 단계. 씬에 새로 들어온 첫 상태도 Stable에서 바뀐 것으로 보고, OnEnable에서 되돌리지 않는다.
        private GameplayStructuralRiskLevel alarmLevel = GameplayStructuralRiskLevel.Stable;
        private readonly StructuralAlarmGate alarmGate = new StructuralAlarmGate();

        public HazardStatusReadModel StructuralStatus { get; private set; } =
            new(HazardSeverity.Safe, "안전", string.Empty);
        public HazardStatusReadModel GasStatus { get; private set; } =
            new(HazardSeverity.Safe, "안전", string.Empty);
        public PowerStatusReadModel PowerStatus { get; private set; } =
            new(false, 0, 0, 0, NoPowerNetworkInfoKorean);

        public event Action<HazardStatusReadModel> StructuralStatusChanged;
        public event Action<HazardStatusReadModel> GasStatusChanged;
        public event Action<PowerStatusReadModel> PowerStatusChanged;

        private void OnEnable()
        {
            LocalizationService.LanguageChanged += RefreshFacilityLanguage;
            RefreshFacilityLanguage();

            if (structuralSystem != null && structuralSystem.IsEnabledForWorld)
            {
                structuralSystem.StructuralStatusChanged += OnStructuralStatusChanged;
                ResolvePlayerTarget();
                RefreshLocalStructuralStatus(true);
            }

            LanguageChanged += RefreshLocalizedGas;
            if (gasEffectController != null)
            {
                gasEffectController.EffectStateChanged += OnGasEffectStateChanged;
                OnGasEffectStateChanged(gasEffectController.CurrentState);
            }
            else if (gasSystem != null)
            {
                gasSystem.ExposureChanged += OnGasExposureChanged;
                OnGasExposureChanged(gasSystem.CurrentExposure);
            }

            if (powerSystem != null)
            {
                powerSystem.NetworkRebuilt += OnPowerNetworkRebuilt;
                OnPowerNetworkRebuilt(powerSystem.CurrentSnapshot);
            }
        }

        private void OnDisable()
        {
            LocalizationService.LanguageChanged -= RefreshFacilityLanguage;

            if (structuralSystem != null)
            {
                structuralSystem.StructuralStatusChanged -= OnStructuralStatusChanged;
            }

            LanguageChanged -= RefreshLocalizedGas;
            if (gasEffectController != null)
            {
                gasEffectController.EffectStateChanged -= OnGasEffectStateChanged;
            }
            else if (gasSystem != null)
            {
                gasSystem.ExposureChanged -= OnGasExposureChanged;
            }

            if (powerSystem != null)
            {
                powerSystem.NetworkRebuilt -= OnPowerNetworkRebuilt;
            }
        }

        private void Update()
        {
            RefreshLocalStructuralStatus(false);
        }

        public void BindGameState(GameState state)
        {
            gameState = state;
            ApplyGameState();
        }

        /// <summary>
        /// Shared 전진기지 이벤트의 연결·활성·원인 값을 HUD에 반영한다.
        /// 충전/정산 가능 여부를 B에서 다시 계산하지 않고 A의 isActive를 그대로 사용한다.
        /// </summary>
        public void Publish(GameplayEventDto gameplayEvent)
        {
            if (gameplayEvent == null
                || gameplayEvent.type != GameplayEventType.OutpostStatusChanged
                || gameplayEvent.outpostStatus == null)
            {
                return;
            }

            ApplyOutpostStatus(gameplayEvent.outpostStatus);
        }

        public void ApplyOutpostStatus(OutpostStatusDto status)
        {
            if (status == null)
            {
                return;
            }

            SetPowerStatus(
                status.isActive,
                status.totalPowerSupply,
                status.totalPowerConsumption,
                CountActiveFacilities(status),
                status.inactiveReasonId);

            if (gameState != null)
            {
                gameState.SetInteractionPrompt(BuildInteractionPrompt(status));
            }
        }

        private void OnStructuralStatusChanged()
        {
            RefreshLocalStructuralStatus(true);
        }

        private void RefreshLocalStructuralStatus(bool force)
        {
            if (structuralSystem == null || !structuralSystem.IsEnabledForWorld) return;
            ResolvePlayerTarget();
            if (playerTarget == null)
            {
                if (!force) return;
                // 전체 위험도로 대신한 상태는 HUD에만 쓰고 경보는 내지 않는다.
                ApplyStructuralStatus(new StructuralRiskStatus(
                    Vector3Int.zero,
                    0f,
                    structuralSystem.CurrentRisk,
                    StructuralRiskCause.None,
                    structuralSystem.CurrentRisk == GameplayStructuralRiskLevel.CollapseImminent),
                    false);
                return;
            }

            Vector3Int cell = structuralSystem.WorldToCell(playerTarget.position);
            if (!force && hasStructuralCell && cell == lastStructuralCell) return;
            lastStructuralCell = cell;
            hasStructuralCell = true;
            ApplyStructuralStatus(structuralSystem.EvaluateStatusAt(cell), true);
        }

        /// <summary>단계가 바뀔 때만 소리를 낸다. 원인 문구만 바뀌면 무음.</summary>
        private void PlayAlarmOnLevelChange(GameplayStructuralRiskLevel risk)
        {
            if (risk == alarmLevel)
            {
                return;
            }

            var previous = alarmLevel;
            alarmLevel = risk;
            switch (alarmGate.Evaluate(previous, risk))
            {
                case StructuralRiskFeedback.RiskSound.Alarm:
                    SfxRequests.PlayAlarm(
                        SfxId.AlarmMineWail,
                        StructuralRiskFeedback.ResolveAlarmRepeat(risk),
                        StructuralRiskFeedback.ResolveAlarmInterval(risk),
                        StructuralRiskFeedback.GetPitch(risk));
                    break;
                case StructuralRiskFeedback.RiskSound.Tick:
                    SfxRequests.Play(SfxId.AlertRiskTick);
                    break;
            }
        }

        private void ResolvePlayerTarget()
        {
            if (playerTarget != null) return;
            PlayerMovement movement = FindAnyObjectByType<PlayerMovement>();
            if (movement != null) playerTarget = movement.transform;
        }

        private void ApplyStructuralStatus(StructuralRiskStatus status, bool playerBased)
        {
            GameplayStructuralRiskLevel risk = status.Level;
            if (playerBased)
            {
                PlayAlarmOnLevelChange(risk);
            }

            var severity = risk == GameplayStructuralRiskLevel.CollapseImminent
                ? HazardSeverity.Imminent
                : risk == GameplayStructuralRiskLevel.Danger
                ? HazardSeverity.Critical
                : risk == GameplayStructuralRiskLevel.Caution
                    ? HazardSeverity.Caution
                    : HazardSeverity.Safe;
            var next = new HazardStatusReadModel(
                severity,
                severity == HazardSeverity.Safe ? "안전"
                    : severity == HazardSeverity.Caution ? "주의"
                    : "위험",
                string.Empty);
            if (hasStructuralStatus
                && StructuralStatus.Severity == next.Severity
                && StructuralStatus.Label == next.Label
                && StructuralStatus.ValueText == next.ValueText)
            {
                return;
            }

            StructuralStatus = next;
            hasStructuralStatus = true;
            gameState?.SetStructuralRisk(ToAppStructuralRisk(risk));
            StructuralStatusChanged?.Invoke(StructuralStatus);
        }

        private void RefreshLocalizedGas()
        {
            if (gasEffectController != null)
                OnGasEffectStateChanged(gasEffectController.CurrentState);
            else if (gasSystem != null)
                OnGasExposureChanged(gasSystem.CurrentExposure);
        }

        private void OnGasExposureChanged(GasExposureState exposure)
        {
            var severity = exposure.Risk == GameplayGasRiskLevel.Critical
                ? HazardSeverity.Critical
                : exposure.Risk == GameplayGasRiskLevel.Caution
                    ? HazardSeverity.Caution
                    : HazardSeverity.Safe;
            var duration = exposure.IsExposed
                ? string.Format(Text("잔여 {0:0.0}초", "Remaining {0:0.0}s"),
                    Mathf.Max(0f, exposure.RemainingDuration))
                : string.Empty;
            GasStatus = new HazardStatusReadModel(
                severity,
                GasSeverityLabel(severity),
                duration);
            gameState?.SetGasExposure(ToAppGasRisk(exposure.Risk));
            GasStatusChanged?.Invoke(GasStatus);
        }

        private void OnGasEffectStateChanged(GasExposureEffectState effect)
        {
            var severity = effect.Risk == GameplayGasRiskLevel.Critical
                ? HazardSeverity.Critical
                : effect.Risk == GameplayGasRiskLevel.Caution
                    ? HazardSeverity.Caution
                    : HazardSeverity.Safe;
            var value = effect.IsSheltered
                ? Text("전진기지 정화 보호", "Protected by Outpost purification")
                : effect.IsExposed
                    ? string.Format(Text("노출 {0:0.0}초 · 한계 {1:0.0}초",
                        "Exposure {0:0.0}s · Limit {1:0.0}s"), effect.CumulativeExposure, effect.FailureThreshold)
                    : string.Empty;
            GasStatus = new HazardStatusReadModel(
                severity,
                GasSeverityLabel(severity),
                value);
            gameState?.SetGasExposure(ToAppGasRisk(effect.Risk));
            GasStatusChanged?.Invoke(GasStatus);
        }

        private static string GasSeverityLabel(HazardSeverity severity)
        {
            return severity switch
            {
                HazardSeverity.Safe => Text("안전", "Safe"),
                HazardSeverity.Caution => Text("주의", "Caution"),
                _ => Text("위험", "Danger")
            };
        }

        private void OnPowerNetworkRebuilt(PowerNetworkSnapshot snapshot)
        {
            // NetworkSnapshot의 활성 시설 수는 A가 연결 그래프를 계산한 확정 결과다.
            var connected = snapshot.ActiveFacilityCount > 0 || snapshot.Supply > 0;
            SetPowerStatus(
                connected,
                snapshot.Supply,
                snapshot.Demand,
                snapshot.ActiveFacilityCount,
                CheckPowerConnection);
        }

        private void SetPowerStatus(bool connected, float supply, float demand, int activeFacilityCount, string reasonId)
        {
            powerReasonId = reasonId;
            PowerStatus = new PowerStatusReadModel(
                connected, supply, demand, activeFacilityCount,
                connected ? string.Empty : FormatReason(reasonId));
            PowerStatusChanged?.Invoke(PowerStatus);
        }

        private void RefreshFacilityLanguage()
        {
            var status = PowerStatus;
            SetPowerStatus(status.IsConnected, status.Supply, status.Demand, status.ActiveFacilityCount, powerReasonId);

            var prompt = gameState?.InteractionPrompt;
            if (prompt == SettlementPromptKorean || prompt == SettlementPromptEnglish)
            {
                gameState.SetInteractionPrompt(LocalizationService.Text(SettlementPromptKorean, SettlementPromptEnglish));
            }
        }

        private void ApplyGameState()
        {
            if (gameState == null)
            {
                return;
            }

            gameState.SetStructuralRisk(StructuralStatus.Severity == HazardSeverity.Imminent
                ? AppStructuralRiskLevel.Imminent
                : StructuralStatus.Severity == HazardSeverity.Critical
                ? AppStructuralRiskLevel.Critical
                : StructuralStatus.Severity == HazardSeverity.Caution
                    ? AppStructuralRiskLevel.Caution
                    : AppStructuralRiskLevel.Safe);
            gameState.SetGasExposure(GasStatus.Severity == HazardSeverity.Critical
                ? AppGasRiskLevel.Hazard
                : GasStatus.Severity == HazardSeverity.Caution
                    ? AppGasRiskLevel.Elevated
                    : AppGasRiskLevel.Safe);
        }

        private static AppStructuralRiskLevel ToAppStructuralRisk(GameplayStructuralRiskLevel risk)
        {
            return risk == GameplayStructuralRiskLevel.CollapseImminent
                ? AppStructuralRiskLevel.Imminent
                : risk == GameplayStructuralRiskLevel.Danger
                ? AppStructuralRiskLevel.Critical
                : risk == GameplayStructuralRiskLevel.Caution
                    ? AppStructuralRiskLevel.Caution
                    : AppStructuralRiskLevel.Safe;
        }

        private static AppGasRiskLevel ToAppGasRisk(GameplayGasRiskLevel risk)
        {
            return risk == GameplayGasRiskLevel.Critical
                ? AppGasRiskLevel.Hazard
                : risk == GameplayGasRiskLevel.Caution
                    ? AppGasRiskLevel.Elevated
                    : AppGasRiskLevel.Safe;
        }

        private static int CountActiveFacilities(OutpostStatusDto status)
        {
            if (status.connectedFacilities == null)
            {
                return 0;
            }

            var count = 0;
            for (var i = 0; i < status.connectedFacilities.Count; i++)
            {
                if (status.connectedFacilities[i] != null
                    && status.connectedFacilities[i].isActive)
                {
                    count++;
                }
            }

            return count;
        }

        private static string BuildInteractionPrompt(OutpostStatusDto status)
        {
            if (!status.isInInteractionRange || status.connectedFacilities == null)
            {
                return string.Empty;
            }

            for (var i = 0; i < status.connectedFacilities.Count; i++)
            {
                var facility = status.connectedFacilities[i];
                if (facility == null || !IsCurrentInteractionFacility(status, facility))
                {
                    continue;
                }

                if (facility.buildingId == DataIds.Buildings.SettlementBasic)
                {
                    return facility.isActive
                        ? LocalizationService.Text(SettlementPromptKorean, SettlementPromptEnglish)
                        : string.Empty;
                }
            }

            return string.Empty;
        }

        private static bool IsCurrentInteractionFacility(
            OutpostStatusDto status,
            ConnectedFacilityStatusDto facility)
        {
            if (!string.IsNullOrEmpty(status.interactionFacilityInstanceId))
            {
                return facility.instanceId == status.interactionFacilityInstanceId;
            }

            return facility.buildingId == status.interactionFacilityBuildingId;
        }

        private static string FormatReason(string reasonId)
        {
            switch (reasonId)
            {
                case NoPowerNetworkInfo:
                    return LocalizationService.Text(NoPowerNetworkInfoKorean, "No power network information");
                case CheckPowerConnection:
                    return LocalizationService.Text(
                        ItemDisplayNames.OutpostName + " 또는 케이블 연결을 확인하세요.",
                        "Check the Outpost or cable connections.");
                case "power_disconnected":
                    return LocalizationService.Text("전력망 미연결", "Disconnected from the power grid");
                case "insufficient_power":
                    return LocalizationService.Text("전력 부족", "Insufficient power");
                case "out_of_range":
                    return LocalizationService.Text("상호작용 거리 밖", "Out of interaction range");
                case "core_inactive":
                    return LocalizationService.Text(ItemDisplayNames.OutpostName + " 비활성", "Outpost inactive");
                default:
                    return string.IsNullOrEmpty(reasonId)
                        ? LocalizationService.Text("원인 정보 없음", "Reason unknown")
                        : reasonId;
            }
        }
    }
}
