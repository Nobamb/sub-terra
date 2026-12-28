using SubTerra.App.Core.Data;
using SubTerra.App.Save;
using SubTerra.App.State;
using SubTerra.App.Tutorial;
using SubTerra.App.UI.Tutorial;
using SubTerra.Gameplay.Drone;
using SubTerra.Gameplay.Mining;
using SubTerra.Gameplay.Player;
using SubTerra.Shared;
using UnityEngine;

namespace SubTerra.App.Integration
{
    /// <summary>
    /// B-230 광산의 튜토리얼 대화. 최초 특수 상황(산소·전력 고갈, 엔진 연료 감지·획득)을 읽어 줄 세우고,
    /// 구출·실패·이동 화면이 끝난 뒤에 대화창이 열리게 한다. 광산 초기화(e3)와 체력 복구(e4)는 각 처리 지점에서 넣는다.
    /// </summary>
    public sealed class TutorialDialogueRuntimeController : MonoBehaviour
    {
        /// <summary>문양이 눈에 들어온 뒤 대화창이 멈추도록 기다리는 시간.</summary>
        private const float GlyphSeenSeconds = 0.6f;

        private IntegrationRuntimeBinder binder;
        private GameState gameState;
        private SaveRuntimeController runtime;
        private MiningSystem mining;
        private DroneSensor sensor;
        private EmergencyRescueRuntimeController rescue;
        private RunFailureRuntimeController runFailure;
        private EmergencyEscapePortalRuntimeBridge escapeBridge;
        private ElevatorController elevator;
        private PlayerSurvivalController survival;
        private TutorialDialogueController dialogue;
        private float glyphShownSeconds;

        public TutorialDialogueController Dialogue => dialogue;

        public void Bind(
            IntegrationRuntimeBinder owner,
            GameState state,
            SaveRuntimeController saveRuntime,
            MiningSystem miningSystem,
            DroneSensor droneSensor,
            EmergencyRescueRuntimeController rescueController,
            RunFailureRuntimeController failureController)
        {
            Unsubscribe();
            binder = owner;
            gameState = state;
            runtime = saveRuntime;
            mining = miningSystem;
            sensor = droneSensor;
            rescue = rescueController;
            runFailure = failureController;
            survival = failureController != null ? failureController.SurvivalController : null;
            escapeBridge = FindFirstObjectByType<EmergencyEscapePortalRuntimeBridge>(FindObjectsInactive.Include);
            elevator = FindFirstObjectByType<ElevatorController>(FindObjectsInactive.Include);
            if (mining != null) mining.TileMined += OnTileMined;
            if (survival != null) survival.OxygenChanged += OnOxygenChanged;
            if (dialogue == null) dialogue = gameObject.AddComponent<TutorialDialogueController>();
            dialogue.Bind(gameState, () => binder != null && binder.IsUiActivated, IsClear, Save);
        }

        private void Update()
        {
            if (binder == null || !binder.IsUiActivated || gameState?.Progress == null || gameState.Player == null) return;
            var record = gameState.Progress.Dialogues;
            // 이어하기로 이미 0인 채 들어온 경우. 떨어지는 순간은 OxygenChanged가 받는다.
            if (survival != null) OnOxygenChanged(survival.OxygenRemaining, survival.OxygenMaximum);
            if (gameState.Player.Energy <= 0) record.Queue(TutorialDialogueCatalog.PowerEmpty);
            if (!record.IsSeen(TutorialDialogueCatalog.FuelDetected)) WatchGlyph(record);
        }

        // 스캔 펄스가 문양 칸을 실제로 비추는 동안만 센다.
        private void WatchGlyph(TutorialDialogueRecord record)
        {
            var pulse = sensor != null ? sensor.ScanPulseView : null;
            var shown = false;
            if (pulse != null)
            {
                var targets = sensor.LastPulseTargets;
                for (var i = 0; i < targets.Count && !shown; i++)
                {
                    shown = targets[i].Kind == DroneScanTargetKind.SealedGlyph
                        && pulse.TryGetActiveTarget(targets[i].Cell, out var kind)
                        && kind == DroneScanTargetKind.SealedGlyph;
                }
            }

            glyphShownSeconds = shown ? glyphShownSeconds + Time.deltaTime : 0f;
            if (glyphShownSeconds >= GlyphSeenSeconds) record.Queue(TutorialDialogueCatalog.FuelDetected);
        }

        private void OnOxygenChanged(float remaining, float maximum)
        {
            if (binder != null && binder.IsUiActivated && maximum > 0f && remaining <= 0f)
                gameState?.Progress?.Dialogues.Queue(TutorialDialogueCatalog.OxygenEmpty);
        }

        private void OnTileMined(Vector3Int cell, MiningTileDto tile)
        {
            if (tile.mineralId == DataIds.RareItems.EngineFuel)
                gameState?.Progress?.Dialogues.Queue(TutorialDialogueCatalog.FuelObtained);
        }

        private bool IsClear()
        {
            if (rescue != null && (rescue.IsPanelOpen || rescue.IsWarping)) return false;
            if (runFailure != null && runFailure.IsHandling) return false;
            if (escapeBridge != null && escapeBridge.IsWarping) return false;
            if (runtime != null && runtime.IsTimedMineResetRunning) return false;
            if (elevator != null && elevator.IsRiding) return false;
            return runtime == null || runtime.ElevatorState != ElevatorTravelState.Moving;
        }

        private void Save()
        {
            if (runtime != null) runtime.NotifyAutoSave(AutoSaveReason.TutorialDialogueSeen);
        }

        private void Unsubscribe()
        {
            if (mining != null) mining.TileMined -= OnTileMined;
            if (survival != null) survival.OxygenChanged -= OnOxygenChanged;
        }

        private void OnDestroy() => Unsubscribe();
    }
}
