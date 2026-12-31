using System;
using System.Collections;
using System.Collections.Generic;
using SubTerra.App.Audio;
using SubTerra.App.Core;
using SubTerra.App.Core.Data;
using SubTerra.App.Inventory;
using SubTerra.App.Outpost;
using SubTerra.App.Save;
using SubTerra.App.State;
using SubTerra.App.UI;
using SubTerra.App.UI.HUD;
using SubTerra.App.UI.Inventory;
using SubTerra.App.UI.Outpost;
using SubTerra.App.UI.PlayerStatus;
using SubTerra.App.UI.Progression;
using SubTerra.App.UI.Tutorial;
using SubTerra.Gameplay.Building;
using SubTerra.Gameplay.Drone;
using SubTerra.Gameplay.Integration;
using GasHazardSystem = SubTerra.Gameplay.Hazards.GasHazardSystem;
using SubTerra.Gameplay.Mining;
using SubTerra.Gameplay.Player;
using SubTerra.Shared;
using SubTerra.Shared.Audio;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace SubTerra.App.Integration
{
    /// <summary>
    /// Mine_Demo_Integration Scene 로컬 binder.
    /// Bootstrap 전역 서비스를 중복 생성하지 않고 Shared 5경계를 A Runtime에 연결한다.
    /// 이어하기 시 HUD/입력은 SaveRuntime이 월드 복원·파생 재계산을 끝낸 뒤에만 활성화한다.
    /// 씬 재생성·머지로 직렬화 참조가 비거나 stale 이어도 런타임 탐색으로 동일 환경을 복구한다.
    /// </summary>
    public sealed class IntegrationRuntimeBinder :
        MonoBehaviour,
        IMiningRewardReceiver,
        IMiningTransaction,
        IGameplayEventSink,
        IIntegrationRestoreListener,
        IPlayerPositionPersistence,
        IPlayerOxygenPersistence,
        IPlayerHealthPersistence
    {
        [SerializeField] private BuildingPlacementSystem buildingPlacementSystem;
        [SerializeField] private HudBinder hudBinder;
        private PlayerSurvivalController oxygenSurvival;
        [SerializeField] private GameplayHazardStatusBridge hazardBridge;
        [SerializeField] private GameplayDepthStatusBridge depthBridge;
        [SerializeField] private DepthDarknessOverlayController depthDarknessOverlay;
        [SerializeField] private GasExposureEffectController gasEffectController;
        [SerializeField] private OutpostRuntimeBridge outpostBridge;
        [SerializeField] private GameplayEventBridge gameplayEventBridge;
        [SerializeField] private BuildingUiIntegrationBinder buildingUiBinder;
        [SerializeField] private InventoryPanelBinder inventoryPanelBinder;
        [SerializeField] private OutpostPanelBinder outpostPanelBinder;
        [SerializeField] private ProgressionPanelBinder progressionPanelBinder;
        [SerializeField] private GameplayBuildingPlacementBridge placementBridge;
        [SerializeField] private DroneContextProviderAdapter droneContextAdapter;
        [SerializeField] private DroneSensor droneSensor;
        [SerializeField] private MonoBehaviour worldSnapshotProviderBehaviour;
        [SerializeField] private CanvasGroup hudCanvasGroup;
        [SerializeField] private Behaviour[] deferredInputBehaviours;
        [SerializeField] private TutorialDirectorBinder tutorialDirector;
        [SerializeField] private MiningSystem miningSystem;
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private MiningProgressHud miningProgressHud;
        [SerializeField] private GoldPickupVfx goldPickupVfx;
        private ResourcePickupVfx resourcePickupVfx;
        private PlayerHeadMessageStack playerHeadMessages;
        [SerializeField] private RunFailureRuntimeController runFailureController;
        private EmergencyRescueRuntimeController emergencyRescueController;
        private LowOxygenDroneWarningController lowOxygenWarningController;
        private ExplorationMinimap minimap;

        private SaveRuntimeController runtime;
        private GameBootstrapper bootstrap;
        private OutpostService outpostService;
        private IntegrationEventFanOut eventFanOut;
        private IntegrationContractRegistry contracts;
        private IntegrationActivationGate activationGate;
        private bool contractsWired;
        private bool uiActivated;
        private bool inventorySpeedBound;
        private bool tileMinedSfxBound;
        private DroneScanPingSfx droneScanPing;
        private DroneScanMarkSfx droneScanMark;
        private PowerOnSfx powerOnSfx;
        private readonly CargoHeavySfxGate cargoHeavySfx = new CargoHeavySfxGate();
        private bool droneReadingsBound;
        private Action unbindProgressionPanel;

        public IntegrationContractRegistry Contracts => contracts;
        public IntegrationActivationGate ActivationGate => activationGate;
        public bool AreContractsWired => contractsWired;
        public bool IsUiActivated => uiActivated;

        private void Awake()
        {
            activationGate = new IntegrationActivationGate();
            contracts = new IntegrationContractRegistry();
            // 복원 전 HUD/입력을 끈다. 게이트가 열릴 때만 ActivateUi가 성공한다.
            // 참조가 비어 있어도 끄기 대상(HUD/입력)을 씬에서 먼저 찾는다.
            ResolveSceneReferences();
            SetHudVisible(false);
            SetDeferredInputEnabled(false);
        }

        private IEnumerator Start()
        {
            runtime = SaveRuntimeController.Instance;
            bootstrap = GameBootstrapper.Instance;
            if (runtime == null || bootstrap == null)
            {
                Debug.LogWarning(
                    "[SubTerra] Integration scene opened without the Bootstrap runtime. " +
                    "Play from Bootstrap.unity (or enable Bootstrap Play Mode Start Scene) " +
                    "so HUD/input activate consistently on every machine.");
                yield break;
            }

            // B-209: 새 게임 인트로 영상은 광부 선택 화면 직후(메인 메뉴)에서 재생한다.
            // 첫 광산 진입에서는 영상을 다시 틀지 않고, 시작 브리핑은 WireContracts에서 그대로 바인딩한다.

            // 개별 바인딩 실패가 Start 코루틴을 죽여 HUD/입력이 영구 비활성 되는 것을 막는다.
            try
            {
                WireContracts();
            }
            catch (Exception ex)
            {
                Debug.LogError(
                    "[SubTerra] WireContracts failed; continuing toward UI activation if ready. " +
                    ex);
            }

            // ContinueRoutine은 월드 복원·재계산 후 IsUiReady=true.
            // 새 게임 탐사는 SurfaceBase 진입 시 이미 true인 경우가 많다.
            const int maximumWaitFrames = 300;
            var waited = 0;
            while (runtime != null && !runtime.IsUiReady && waited < maximumWaitFrames)
            {
                waited++;
                yield return null;
            }

            if (runtime == null || !runtime.IsUiReady)
            {
                // 이어하기 실패·타임아웃 시 HUD를 강제 열지 않는다.
                Debug.LogWarning(
                    "[SubTerra] Integration UI kept disabled: IsUiReady never became true.");
                yield break;
            }

            // SaveRuntime이 복원 순서를 끝냈거나, 새 세션으로 이미 준비된 상태.
            // NotifyWorldRestored 없이도 IsUiReady=true면 순서가 보장된 것으로 본다.
            if (activationGate != null && !activationGate.IsDerivedRecalculated)
            {
                activationGate.MarkReadyForNewSession();
            }

            try
            {
                ActivateUi();
            }
            catch (Exception ex)
            {
                Debug.LogError(
                    "[SubTerra] ActivateUi failed; forcing HUD/input enable as last resort. " +
                    ex);
                ForceEnableHudAndInput();
            }
        }

        private void BindTutorialDirector()
        {
            if (tutorialDirector == null || runtime == null || bootstrap == null)
            {
                return;
            }

            tutorialDirector.BindTo(
                bootstrap.State,
                runtime.InventoryService,
                runtime.Economy,
                runtime.Progression,
                outpostService);
        }

        /// <summary>
        /// 직렬화 참조가 null/missing/stale 이어도 씬 내 동일 타입 컴포넌트로 채운다.
        /// 작업자·머지 결과와 무관하게 Integration 진입 환경을 맞춘다.
        /// </summary>
        public void ResolveSceneReferences()
        {
            buildingPlacementSystem = Resolve(buildingPlacementSystem);
            hudBinder = Resolve(hudBinder);
            hazardBridge = Resolve(hazardBridge);
            depthBridge = Resolve(depthBridge);
            depthDarknessOverlay = Resolve(depthDarknessOverlay, FindObjectsInactive.Include);
            gasEffectController = Resolve(gasEffectController);
            outpostBridge = Resolve(outpostBridge);
            gameplayEventBridge = Resolve(gameplayEventBridge);
            buildingUiBinder = Resolve(buildingUiBinder);
            inventoryPanelBinder = Resolve(inventoryPanelBinder, FindObjectsInactive.Include);
            outpostPanelBinder = Resolve(outpostPanelBinder, FindObjectsInactive.Include);
            progressionPanelBinder = Resolve(progressionPanelBinder, FindObjectsInactive.Include);
            placementBridge = Resolve(placementBridge);
            droneContextAdapter = Resolve(droneContextAdapter);
            droneSensor = Resolve(droneSensor);
            tutorialDirector = Resolve(tutorialDirector, FindObjectsInactive.Include);
            miningSystem = Resolve(miningSystem);
            playerMovement = Resolve(playerMovement);
            miningProgressHud = Resolve(miningProgressHud, FindObjectsInactive.Include);
            goldPickupVfx = Resolve(goldPickupVfx, FindObjectsInactive.Include);
            runFailureController = Resolve(runFailureController);
            emergencyRescueController = Resolve(emergencyRescueController, FindObjectsInactive.Include);

            if (worldSnapshotProviderBehaviour == null)
            {
                worldSnapshotProviderBehaviour = FindWorldSnapshotProviderBehaviour();
            }

            if (hudCanvasGroup == null)
            {
                hudCanvasGroup = ResolveHudCanvasGroup();
            }

            ResolveDeferredInputBehaviours();
        }

        /// <summary>
        /// Shared 5경계를 Bootstrap 서비스와 Scene A 컴포넌트에 연결한다.
        /// Inventory/Economy는 SaveRuntimeController가 소유하며 여기서 새로 만들지 않는다.
        /// </summary>
        public void WireContracts()
        {
            if (contractsWired || runtime == null || bootstrap == null)
            {
                return;
            }

            ResolveSceneReferences();

            TryStep("EnsureGameplayServices", () => runtime.EnsureGameplayServices());
            TryStep("MineBackdrop", EnsureMineBackdrop);
            TryStep("PlayerGenderVisual", BindPlayerGenderVisual);
            TryStep(
                "BindGameState",
                () =>
                {
                    if (runtime.InventoryService != null)
                    {
                        runtime.InventoryService.BindGameState(bootstrap.State);
                    }
                });

            TryStep(
                "MiningRuntimeServices",
                () =>
                {
                    if (miningSystem != null)
                    {
                        miningSystem.SetRuntimeServices(
                            this,
                            runtime.Progression != null ? runtime.Progression.Effects : null,
                            runtime);
                        miningSystem.SetCellProtectionPredicate(
                            buildingPlacementSystem != null
                                ? buildingPlacementSystem.IsGroundSupportingBuilding
                                : null);
                    }
                });

            // 시작 브리핑처럼 진행을 멈추는 팝업이 뜨면 월드 입력을 끈다.
            TryStep(
                "PauseInputSuspender",
                () =>
                {
                    if (GetComponent<PauseInputSuspender>() == null)
                    {
                        gameObject.AddComponent<PauseInputSuspender>();
                    }
                });

            TryStep("BindCargoSpeed", BindCargoSpeed);
            TryStep("BindDroneReadings", BindDroneReadings);

            // IResourceWallet: A BuildingPlacementSystem → B EconomyService
            TryStep(
                "ResourceWallet",
                () =>
                {
                    if (buildingPlacementSystem != null && runtime.Economy != null)
                    {
                        buildingPlacementSystem.SetResourceWallet(runtime.Economy);
                    }
                });

            // 전진기지 Consumer (Scene 로컬 서비스, 전역 중복 생성 아님)
            TryStep(
                "OutpostService",
                () =>
                {
                    if (outpostBridge == null || runtime.InventoryService == null)
                    {
                        return;
                    }

                    var catalog = bootstrap.AssignedCatalog as GameDataCatalog;
                    IMineralCatalogLookup mineralLookup = catalog != null
                        ? (IMineralCatalogLookup)new GameDataCatalogMineralLookup(catalog)
                        : new InMemoryMineralCatalog();
                    outpostService = new OutpostService(
                        runtime.InventoryService,
                        mineralLookup,
                        bootstrap.State,
                        healthCommand: runFailureController != null
                            ? runFailureController.SurvivalController
                            : null,
                        effects: runtime.Progression?.Effects,
                        oxygenCommand: runFailureController != null
                            ? runFailureController.SurvivalController
                            : null);
                    outpostBridge.BindTo(outpostService);
                    runtime.BindAutoSaveEvents(
                        runtime.Economy,
                        runtime.Progression,
                        outpostService);
                });

            TryStep(
                "HazardBridge",
                () =>
                {
                    if (hazardBridge != null)
                    {
                        hazardBridge.BindGameState(bootstrap.State);
                    }
                });

            // 플레이어 Y → Run.Depth → HUD 깊이 텍스트 실시간 반영.
            TryStep("DepthBridge", BindDepthBridge);
            TryStep("DepthDarkness", BindDepthDarkness);
            TryStep("FacilityProximityLabel", EnsureFacilityProximityLabel);

            TryStep(
                "GasEffect",
                () =>
                {
                    if (gasEffectController == null)
                    {
                        return;
                    }

                    gasEffectController.FailureInputRaised += OnGasFailureInputRaised;
                    gasEffectController.EffectStateChanged += OnGasEffectStateChanged;
                    gasEffectController.Bind(
                        runtime.Progression != null ? runtime.Progression.Effects : null);
                });

            TryStep(
                "RunFailure",
                () =>
                {
                    if (runFailureController == null)
                    {
                        return;
                    }

                    runFailureController.Bind(runtime, bootstrap.State);
                    if (gameplayEventBridge != null)
                    {
                        gameplayEventBridge.SetCollapseDamageReceiver(
                            runFailureController.SurvivalController,
                            ResolveCollapseDamageMultiplier);
                    }
                    if (hudBinder != null)
                    {
                        hudBinder.BindHealthSource(runFailureController.SurvivalController);
                    }
                    runFailureController.PlayerRescued += OnPlayerRescued;
                });

            TryStep(
                "EmergencyRescue",
                () =>
                {
                    if (emergencyRescueController == null)
                    {
                        emergencyRescueController = gameObject.AddComponent<EmergencyRescueRuntimeController>();
                    }

                    emergencyRescueController.Bind(
                        runtime,
                        bootstrap.State,
                        playerMovement != null ? playerMovement.transform : null,
                        hudBinder,
                        runFailureController != null ? runFailureController.SurvivalController : null,
                        Resolve<ElevatorController>(null));
                });

            // B-213: 구출 표식 갱신과 섞지 않고 산소 부족 드론 경고만 따로 구독한다.
            TryStep(
                "LowOxygenDroneWarning",
                () =>
                {
                    if (lowOxygenWarningController == null)
                    {
                        lowOxygenWarningController = GetComponent<LowOxygenDroneWarningController>();
                    }

                    if (lowOxygenWarningController == null)
                    {
                        lowOxygenWarningController = gameObject.AddComponent<LowOxygenDroneWarningController>();
                    }

                    lowOxygenWarningController.Bind(
                        runFailureController != null ? runFailureController.SurvivalController : null);
                });

            TryStep("WorldSfx", BindWorldSfx);

            var dataCatalog = bootstrap.AssignedCatalog as GameDataCatalog;
            TryStep(
                "PlacementBridge",
                () =>
                {
                    if (placementBridge != null && runtime.Economy != null)
                    {
                        placementBridge.BindWallet(runtime.Economy, dataCatalog);
                    }
                });

            TryStep(
                "BuildingUi",
                () =>
                {
                    if (buildingUiBinder != null)
                    {
                        buildingUiBinder.BindTo(
                            runtime.Economy,
                            runtime.InventoryService,
                            bootstrap.State);
                    }
                });

            // IDroneContextProvider: A DroneSensor → B adapter
            TryStep(
                "DroneAdapter",
                () =>
                {
                    if (droneContextAdapter != null && droneSensor != null)
                    {
                        droneContextAdapter.BindTo(droneSensor);
                    }
                });

            // UnityEngine.Object의 null 조건부 연산자는 파괴된 객체를 걸러내지 못한다.
            // 씬 레이아웃 재생성으로 직렬화 참조가 stale 상태여도 활성화가 계속되게 한다.
            TryStep(
                "InventoryPanel",
                () =>
                {
                    if (inventoryPanelBinder != null && runtime.InventoryService != null)
                    {
                        inventoryPanelBinder.BindTo(runtime.InventoryService);
                    }
                });

            TryStep(
                "ProgressionPanel",
                () =>
                {
                    if (progressionPanelBinder == null)
                    {
                        return;
                    }

                    // 비활성 창은 Unity OnDestroy가 호출되지 않을 수 있다.
                    // 파괴 순서와 무관하게 CLR 참조로 구독 해제 경로를 보관한다.
                    unbindProgressionPanel = progressionPanelBinder.Unbind;
                    progressionPanelBinder.BindTo(
                        runtime.Progression,
                        () => bootstrap != null
                            && bootstrap.State != null
                            && bootstrap.State.Progress != null
                            ? bootstrap.State.Progress.CompletedObjectives
                            : 0);
                });

            // 인벤토리 변경 시 업그레이드 구매 가능 표시를 즉시 갱신한다.
            TryStep(
                "InventoryProgressionHook",
                () =>
                {
                    if (runtime.InventoryService == null)
                    {
                        return;
                    }

                    runtime.InventoryService.InventoryChanged -= OnInventoryChangedForProgression;
                    runtime.InventoryService.InventoryChanged += OnInventoryChangedForProgression;
                });

            TryStep(
                "DroneUpgradeEffects",
                () =>
                {
                    if (droneSensor != null && runtime.Progression != null)
                    {
                        droneSensor.SetUpgradeEffects(runtime.Progression.Effects);
                    }
                });

            eventFanOut = new IntegrationEventFanOut();
            if (hazardBridge != null)
            {
                eventFanOut.Add(hazardBridge);
            }

            if (outpostBridge != null)
            {
                eventFanOut.Add(outpostBridge);
            }

            if (runFailureController != null)
            {
                eventFanOut.Add(runFailureController);
            }

            if (tutorialDirector == null)
            {
                tutorialDirector = Resolve<TutorialDirectorBinder>(null);
            }

            TryStep(
                "TutorialDirector",
                () =>
                {
                    if (tutorialDirector == null)
                    {
                        return;
                    }

                    eventFanOut.Add(tutorialDirector);
                    BindTutorialDirector();
                });

            // GameplayEventBridge가 초기 전력 스냅샷을 발행하기 전에 모든
            // 전진기지 소비자와 팬아웃을 준비한다. SetInteractionOrigin은
            // 준비가 끝난 뒤 현재 거리 상태를 즉시 다시 발행한다.
            if (gameplayEventBridge == null)
            {
                gameplayEventBridge = Resolve<GameplayEventBridge>(null);
            }

            TryStep(
                "EventSink",
                () =>
                {
                    if (gameplayEventBridge != null)
                    {
                        gameplayEventBridge.SetEventSink(this);
                    }
                });

            TryStep("OutpostPanelUi", BindOutpostPanelUi);

            var worldProvider = worldSnapshotProviderBehaviour as IWorldSnapshotProvider
                ?? runtime.Resolve();

            TryStep(
                "ContractsBind",
                () =>
                {
                    contracts.Bind(
                        miningRewardReceiver: this,
                        resourceWallet: runtime.Economy,
                        gameplayEventSink: this,
                        worldSnapshotProvider: worldProvider,
                        droneContextProvider: ResolveDroneProvider());
                });

            // 부분 실패가 있어도 게이트·UI 활성은 계속 진행한다. 환경 차이를 줄이기 위함.
            contractsWired = true;
            if (activationGate == null)
            {
                activationGate = new IntegrationActivationGate();
            }

            activationGate.MarkStateReady();
        }

        public PlayerPositionSaveData CapturePlayerPosition()
        {
            if (playerMovement == null) playerMovement = Resolve<PlayerMovement>(null);
            return playerMovement != null && playerMovement.gameObject.scene == gameObject.scene
                ? PlayerResumePosition.Capture(playerMovement) : null;
        }

        public bool TryRestorePlayerPosition(PlayerPositionSaveData position)
        {
            if (playerMovement == null) playerMovement = Resolve<PlayerMovement>(null);
            if (miningSystem == null) miningSystem = Resolve<MiningSystem>(null);
            return miningSystem != null
                && PlayerResumePosition.TryRestore(playerMovement, miningSystem.ForegroundTilemap, position);
        }

        public float? CapturePlayerHealth()
        {
            var survival = runFailureController != null ? runFailureController.SurvivalController : null;
            return survival != null ? survival.GetHealth().Current : null;
        }

        public bool TryRestorePlayerHealth(float health)
        {
            runFailureController = Resolve(runFailureController);
            var survival = runFailureController != null ? runFailureController.SurvivalController : null;
            if (survival == null) return false;
            survival.RestoreSavedHealth(health);
            return true;
        }

        public float? CapturePlayerOxygen()
        {
            var survival = runFailureController != null ? runFailureController.SurvivalController : null;
            return survival != null && survival.OxygenMaximum > 0f
                ? survival.OxygenRemaining : null;
        }

        public bool TryRestorePlayerOxygen(float remaining)
        {
            runFailureController = Resolve(runFailureController);
            if (runFailureController == null || runFailureController.SurvivalController == null)
            {
                return false;
            }

            // B-213: 저장 복원으로 바뀐 산소 위험 단계는 "떨어지는 순간"이 아니므로 경고하지 않는다.
            if (lowOxygenWarningController != null) lowOxygenWarningController.BeginRestore();
            try
            {
                runFailureController.SurvivalController.RestoreOxygen(remaining);
            }
            finally
            {
                if (lowOxygenWarningController != null) lowOxygenWarningController.EndRestore();
            }

            return true;
        }

        /// <summary>SaveRuntime Continue 경로에서 월드 복원 직후 호출한다.</summary>
        public void NotifyWorldRestored()
        {
            if (activationGate == null)
            {
                activationGate = new IntegrationActivationGate();
            }

            activationGate.MarkWorldRestored();
            if (minimap != null && worldSnapshotProviderBehaviour is IWorldSnapshotProvider provider)
                minimap.RestoreMining(provider.CaptureSnapshot());
        }

        /// <summary>SaveRuntime Continue 경로에서 파생 재계산 직후 호출한다.</summary>
        public void NotifyDerivedRecalculated()
        {
            if (activationGate == null)
            {
                activationGate = new IntegrationActivationGate();
            }

            activationGate.MarkDerivedRecalculated();
        }

        /// <summary>
        /// 게이트가 열렸을 때만 HUD/입력을 켠다. 강제 MarkReady 우회 경로 없음.
        /// </summary>
        public bool ActivateUi()
        {
            if (uiActivated)
            {
                return true;
            }

            if (activationGate == null)
            {
                activationGate = new IntegrationActivationGate();
            }

            // SaveRuntime IsUiReady가 true이면 복원 순서가 끝난 것으로 인정해 게이트를 채운다.
            // 게이트가 비어 있고 IsUiReady도 아니면 강제 MarkReady 우회 없음.
            if (!activationGate.IsDerivedRecalculated
                && runtime != null
                && runtime.IsUiReady)
            {
                activationGate.MarkReadyForNewSession();
            }

            if (!activationGate.TryActivateUi())
            {
                return false;
            }

            ResolveSceneReferences();

            BindOxygen();
            if (hudBinder != null && bootstrap != null)
            {
                try
                {
                    hudBinder.BindTo(bootstrap.State);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[SubTerra] HudBinder.BindTo failed: " + ex.Message);
                }
            }

            // I 키 인벤토리 패널: 전역 InventoryService에 구독만 연결 (중복 생성 없음).
            try
            {
                BindInventoryPanelUi();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SubTerra] BindInventoryPanelUi failed: " + ex.Message);
            }

            playerHeadMessages = EnsurePlayerHeadMessageStack(playerMovement != null ? playerMovement.transform : null);

            if (miningProgressHud != null)
            {
                try
                {
                    miningProgressHud.BindTo(
                        miningSystem,
                        playerMovement != null ? playerMovement.transform : null);
                    miningProgressHud.SetMessageStack(playerHeadMessages);
                    miningProgressHud.SetPlacementProbe(
                        () => buildingPlacementSystem != null && buildingPlacementSystem.Selection != null);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[SubTerra] MiningProgressHud.BindTo failed: " + ex.Message);
                }
            }

            if (goldPickupVfx != null)
            {
                try
                {
                    goldPickupVfx.BindTo(
                        miningSystem,
                        playerMovement != null ? playerMovement.transform : null);
                    goldPickupVfx.SetMessageStack(playerHeadMessages);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[SubTerra] GoldPickupVfx.BindTo failed: " + ex.Message);
                }
            }

            TryStep("BindResourcePickupVfx", () =>
            {
                resourcePickupVfx = GetComponent<ResourcePickupVfx>();
                if (resourcePickupVfx == null) resourcePickupVfx = gameObject.AddComponent<ResourcePickupVfx>();
                var catalog = bootstrap != null ? bootstrap.AssignedCatalog as GameDataCatalog : null;
                resourcePickupVfx.BindTo(miningSystem, playerHeadMessages,
                    id => catalog != null && catalog.TryGetInventoryItem(id, out var item) ? item.Icon : null);
            });
            TryStep("BindMinimap", BindMinimap);
            TryStep("BindTutorialHints", BindTutorialHints);
            TryStep("BindTutorialDialogue", BindTutorialDialogue);
            SetHudVisible(true);
            SetDeferredInputEnabled(true);
            uiActivated = true;
            return true;
        }

        /// <summary>B-230 튜토리얼 대화창과 특수 대화 조건. 씬에 넣지 않고 런타임에 붙인다.</summary>
        private void BindTutorialDialogue()
        {
            var dialogue = GetComponent<TutorialDialogueRuntimeController>();
            if (dialogue == null) dialogue = gameObject.AddComponent<TutorialDialogueRuntimeController>();
            dialogue.Bind(this, bootstrap != null ? bootstrap.State : null, runtime, miningSystem, droneSensor,
                emergencyRescueController, runFailureController);
        }

        /// <summary>B-228 튜토리얼 스포트라이트·조작키 안내. 씬에 넣지 않고 런타임에 붙인다.</summary>
        private void BindTutorialHints()
        {
            var hints = GetComponent<TutorialHintRuntimeController>();
            if (hints == null) hints = gameObject.AddComponent<TutorialHintRuntimeController>();
            hints.Bind(this, tutorialDirector, miningSystem, playerMovement, buildingPlacementSystem, placementBridge,
                outpostPanelBinder, emergencyRescueController, runFailureController,
                bootstrap != null ? bootstrap.State : null, runtime != null ? runtime.Progression : null);
        }

        private void BindMinimap()
        {
            if (hudCanvasGroup == null || playerMovement == null) return;
            if (minimap == null)
            {
                var root = new GameObject(
                    "ExplorationMinimap",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(CanvasGroup));
                root.transform.SetParent(hudCanvasGroup.transform, false);
                minimap = root.AddComponent<ExplorationMinimap>();
            }
            var snapshot = worldSnapshotProviderBehaviour is IWorldSnapshotProvider provider
                ? provider.CaptureSnapshot() : null;
            minimap.Bind(FindForegroundTilemap(), playerMovement.transform, snapshot);
            // 시설은 건설/복원 이벤트와 엘리베이터 승강로 범위로만 관측한다.
            minimap.BindFacilities(buildingPlacementSystem, Resolve<ElevatorController>(null));
            // 이름표 팝업이 뜬 시설의 표식만 불투명하게 강조한다.
            var labelController = GetComponent<FacilityProximityLabelController>();
            if (labelController == null) labelController = Resolve<FacilityProximityLabelController>(null);
            minimap.SetLabelSource(labelController);
            minimap.ApplyHudLayout();
        }

        private void BindInventoryPanelUi()
        {
            if (runtime == null || runtime.InventoryService == null)
            {
                return;
            }

            if (inventoryPanelBinder == null)
            {
                inventoryPanelBinder = Resolve<InventoryPanelBinder>(null, FindObjectsInactive.Include);
            }

            if (inventoryPanelBinder != null)
            {
                inventoryPanelBinder.BindTo(runtime.InventoryService);
            }
        }

        private void BindOutpostPanelUi()
        {
            if (outpostService == null)
            {
                return;
            }

            if (gameplayEventBridge == null)
            {
                gameplayEventBridge = Resolve<GameplayEventBridge>(null);
            }

            var elevator = Resolve<ElevatorController>(null);
            var follower = Resolve<DroneFollower>(null, FindObjectsInactive.Include);
            if (elevator != null && follower != null)
            {
                var door = elevator.GetComponent<ElevatorDoorVisual>();
                bool onArrival = SaveRuntimeController.Instance?.ElevatorState == ElevatorTravelState.Arrived;
                follower.SetCabinCheck(() =>
                {
                    if (elevator == null) return false;
                    if (elevator.IsRiding) onArrival = true;
                    if (!elevator.IsRiding && (door == null || door.ClosedFraction <= 0f)) onArrival = false;
                    return onArrival;
                }, () => door != null && door.ClosedFraction >= 0.999f);
            }
            if (gameplayEventBridge != null)
            {
                gameplayEventBridge.SetElevatorPowerOrigin(
                    elevator != null ? elevator.transform : null);
                gameplayEventBridge.SetInteractionOrigin(
                    playerMovement != null ? playerMovement.transform : null);
            }

            if (outpostPanelBinder == null)
            {
                outpostPanelBinder = Resolve<OutpostPanelBinder>(null, FindObjectsInactive.Include);
            }

            if (outpostPanelBinder != null)
            {
                outpostPanelBinder.SetPrimaryInteractionClaim(
                    () => (elevator != null && elevator.TryClaimInteractionPriority())
                        || EmergencyEscapePortal.AnyClaimsInteractionPriority());
                outpostPanelBinder.BindTo(outpostService);
                var catalog = bootstrap != null ? bootstrap.AssignedCatalog as GameDataCatalog : null;
                outpostPanelBinder.SetFacilityPresentation(
                    new BuildingInstanceFacilityLocator(),
                    buildingId => catalog != null
                        && catalog.TryGetBuilding(buildingId, out var building)
                        ? building.Icon
                        : null);
                outpostPanelBinder.SetItemIconResolver(
                    itemId => catalog != null
                        && catalog.TryGetInventoryItem(itemId, out var item)
                        ? item.Icon
                        : null);
            }
        }

        public void AddMineral(string mineralId, int quantity)
        {
            if (runtime == null)
            {
                runtime = SaveRuntimeController.Instance;
            }

            if (runtime != null && runtime.InventoryService != null)
            {
                runtime.InventoryService.AddMineral(mineralId, quantity);
            }
        }

        public bool CanAffordEnergy(int energyCost)
        {
            var state = bootstrap != null
                ? bootstrap.State
                : GameBootstrapper.Instance != null
                    ? GameBootstrapper.Instance.State
                    : null;
            return state != null && state.Player.Energy >= Mathf.Max(0, energyCost);
        }

        public MiningCommitResult TryCommitMining(
            string mineralId,
            int quantity,
            int energyCost,
            int goldGrant)
        {
            if (runtime == null)
            {
                runtime = SaveRuntimeController.Instance;
            }

            if (bootstrap == null)
            {
                bootstrap = GameBootstrapper.Instance;
            }

            var inventory = runtime != null ? runtime.InventoryService : null;
            var state = bootstrap != null ? bootstrap.State : null;
            var effects = runtime != null && runtime.Progression != null
                ? runtime.Progression.Effects
                : null;
            var result = MiningYieldCommit.TryCommit(
                inventory,
                state,
                effects,
                mineralId,
                quantity,
                energyCost,
                goldGrant);
            if (result.Succeeded && miningProgressHud != null)
            {
                miningProgressHud.SetPendingYieldFeedback(
                    MiningYieldCommit.FormatHudFeedback(
                        mineralId,
                        result.AcceptedBaseQuantity,
                        result.AcceptedBonusQuantity,
                        result.AcceptedGold, result.AcceptedGoldBonus));
            }

            if (result.Succeeded && result.AcceptedGold > 0 && goldPickupVfx != null)
            {
                goldPickupVfx.SetPendingGold(result.AcceptedGold, result.AcceptedGoldBonus);
            }

            // 아이콘은 지급이 확정된 광물 수량으로만 띄운다. 실패·0개·골드만 있는 블록은 0이라 안 뜬다.
            if (resourcePickupVfx != null)
            {
                resourcePickupVfx.QueueAccepted(
                    mineralId,
                    result.Succeeded ? result.AcceptedBaseQuantity + result.AcceptedBonusQuantity : 0);
            }

            return result.ToShared();
        }

        private void BindCargoSpeed()
        {
            if (inventorySpeedBound
                || runtime == null
                || runtime.InventoryService == null
                || playerMovement == null)
            {
                return;
            }

            runtime.InventoryService.InventoryChanged += OnInventoryChangedForMovement;
            inventorySpeedBound = true;
            ApplyCargoSpeed(runtime.InventoryService.GetSnapshot());
        }

        /// <summary>
        /// B-164: 드릴·엘리베이터 승강 반복 소리와 블록 파괴·자원 획득음을 연결한다. B-168: 가스 맥박·체력 경고.
        /// 반복 소리는 씬 오브젝트(플레이어·엘리베이터)에 붙여 씬과 함께 사라진다.
        /// </summary>
        private void BindWorldSfx()
        {
            Func<bool> failureHandling = () => runFailureController != null && runFailureController.IsHandling;
            Func<bool> playerCanAct = () =>
            {
                var survival = runFailureController != null ? runFailureController.SurvivalController : null;
                return survival == null || survival.State == null || survival.State.CanAct;
            };

            var movement = playerMovement;
            var mining = miningSystem;
            if (movement != null && mining != null)
            {
                // 엘리베이터에 탑승해 잠긴 동안(CanMove 꺼짐)은 드릴 소리를 내지 않는다.
                WorldLoopAudio.Attach(
                    movement.gameObject,
                    SfxId.DrillLoop,
                    () => mining != null && mining.IsMining && movement != null && movement.CanMove,
                    failureHandling,
                    playerCanAct);
            }

            var elevator = Resolve<ElevatorController>(null);
            if (elevator != null)
            {
                WorldLoopAudio.Attach(
                    elevator.gameObject,
                    SfxId.ElevatorMoveLoop,
                    () => elevator != null && elevator.State == ElevatorTravelState.Moving,
                    failureHandling,
                    playerCanAct);
            }

            // B-168: 가스 맥박은 초록 비네팅 위상을 따라가고, 엘리베이터 탑승 중에는 멈춘다.
            GasPulseAudio.Attach(
                Resolve<GasPoisonOverlayView>(null, FindObjectsInactive.Include),
                failureHandling,
                playerCanAct,
                () => elevator != null && elevator.IsRiding);

            // B-184: 월드 복원 뒤 바인딩한다. 기존 가스는 수집하지 않아 이어하기는 무음이다.
            var gasFlow = GetComponent<GasFlowLoopAudio>();
            if (gasFlow == null) gasFlow = gameObject.AddComponent<GasFlowLoopAudio>();
            gasFlow.Configure(Resolve<GasHazardSystem>(null), movement != null ? movement.transform : null,
                failureHandling, playerCanAct, () => elevator != null && elevator.IsRiding);

            var survivalController = runFailureController != null ? runFailureController.SurvivalController : null;
            if (survivalController != null)
            {
                // B-168: 체력 30% 경고. 기다리는 동안 실패 처리·행동불능이 되면 취소한다.
                LowHealthWarningAudio.Attach(
                    survivalController.gameObject,
                    survivalController,
                    () => failureHandling() || !playerCanAct());
            }

            if (mining != null && !tileMinedSfxBound)
            {
                mining.TileMined += OnTileMinedForSfx;
                tileMinedSfxBound = true;
            }

            // B-178: 스캔 링 "핑". 설정창(일시정지 아님)·UiPauseGate 중에는 그 회차만 생략한다.
            if (droneSensor != null)
            {
                UndergroundMenuController menu = null;
                droneScanPing?.Dispose();
                droneScanPing = new DroneScanPingSfx(() =>
                {
                    // 30초에 한 번만 부르므로 없을 때만 다시 찾는다.
                    menu = Resolve(menu, FindObjectsInactive.Include);
                    return menu != null && menu.IsSettingsOpen;
                });
                droneScanPing.Bind(droneSensor);
                droneScanMark?.Dispose();
                droneScanMark = new DroneScanMarkSfx(() =>
                {
                    menu = Resolve(menu, FindObjectsInactive.Include);
                    return menu != null && menu.IsSettingsOpen;
                });
                droneScanMark.Bind(droneSensor);
            }

            // B-186: 시설 전력 켜짐 "지직". 범위 판정당 한 번(BatchStarted)만 듣는다.
            if (powerOnSfx == null)
            {
                powerOnSfx = new PowerOnSfx();
                powerOnSfx.Bind();
            }
        }

        private static void OnTileMinedForSfx(Vector3Int _, MiningTileDto tile)
        {
            // 드릴 루프는 같은 프레임 LateUpdate에서 IsMining이 꺼져 줄어들며 끝난다.
            SfxPlayer.Play(SfxId.BlockBreak);
            SfxPlayer.Play(MiningPickupSfx.Resolve(tile.mineralId, tile.quantity, tile.goldDrop));
        }

        private void OnInventoryChangedForMovement(InventorySnapshot snapshot)
        {
            ApplyCargoSpeed(snapshot);
        }

        private void ApplyCargoSpeed(InventorySnapshot snapshot)
        {
            if (playerMovement == null || snapshot == null)
            {
                return;
            }

            playerMovement.SetCargoSpeedMultiplier(
                CargoSpeedPolicy.Evaluate(snapshot.CurrentWeight, snapshot.MaxCapacity));
            playerMovement.SetCargoJumpMultiplier(
                CargoLoadEffectPolicy.EvaluateJumpMultiplier(
                    snapshot.CurrentWeight,
                    snapshot.MaxCapacity));
            if (cargoHeavySfx.Observe(
                    CargoLoadEffectPolicy.EvaluateLoadRatio(snapshot.CurrentWeight, snapshot.MaxCapacity)))
            {
                SfxPlayer.Play(SfxId.CargoHeavyWarning);
            }

            var survival = runFailureController != null
                ? runFailureController.SurvivalController
                : null;
            if (survival != null)
            {
                survival.SetOxygenCargoLoadRatio(CargoLoadEffectPolicy.EvaluateLoadRatio(
                    snapshot.CurrentWeight, snapshot.MaxCapacity));
                survival.SetCargoFallImpactMultiplier(
                    CargoLoadEffectPolicy.EvaluateFallImpactMultiplier(
                        snapshot.CurrentWeight,
                        snapshot.MaxCapacity));
            }
        }

        private void OnInventoryChangedForProgression(InventorySnapshot _)
        {
            if (progressionPanelBinder == null || progressionPanelBinder.Presenter == null)
            {
                return;
            }

            progressionPanelBinder.Presenter.Refresh();
        }

        private void OnEnable()
        {
            if (droneScanMark != null) droneScanMark.Bind(droneSensor);
        }

        private void OnDisable()
        {
            droneScanMark?.Unbind();
        }

        private float ResolveCollapseDamageMultiplier(TileBase tile)
        {
            if (miningSystem == null || !miningSystem.TryResolveTile(tile, out var definition))
            {
                return 1f;
            }

            var catalog = bootstrap != null ? bootstrap.AssignedCatalog as GameDataCatalog : null;
            return GetCollapseDamageMultiplier(definition, catalog);
        }

        public static float GetCollapseDamageMultiplier(MiningTileDto tile, GameDataCatalog catalog)
        {
            float weight = catalog != null && catalog.TryGetMineral(tile.mineralId, out var mineral)
                ? mineral.UnitWeight
                : 1f;
            return tile.tileId?.EndsWith(".gold", StringComparison.Ordinal) == true ? weight * 1.3f : weight;
        }

        private void OnDestroy()
        {
            if (oxygenSurvival != null)
            {
                oxygenSurvival.OxygenRiskChanged -= RenderOxygenRisk;
                oxygenSurvival.OxygenChanged -= RenderOxygenLevel;
                oxygenSurvival.BindOxygenDepth(null);
            }
            if (resourcePickupVfx != null) resourcePickupVfx.Unbind();
            unbindProgressionPanel?.Invoke();
            unbindProgressionPanel = null;
            if (inventorySpeedBound && runtime != null && runtime.InventoryService != null)
            {
                runtime.InventoryService.InventoryChanged -= OnInventoryChangedForMovement;
            }

            if (runtime != null && runtime.InventoryService != null)
            {
                runtime.InventoryService.InventoryChanged -= OnInventoryChangedForProgression;
            }

            inventorySpeedBound = false;
            if (tileMinedSfxBound && miningSystem != null)
            {
                miningSystem.TileMined -= OnTileMinedForSfx;
            }

            tileMinedSfxBound = false;
            droneScanPing?.Dispose();
            droneScanPing = null;
            droneScanMark?.Dispose();
            droneScanMark = null;
            powerOnSfx?.Dispose();
            powerOnSfx = null;
            if (droneReadingsBound && bootstrap != null && bootstrap.State != null)
            {
                bootstrap.State.EnergyChanged -= OnEnergyChangedForDrone;
            }

            if (droneReadingsBound && runtime != null && runtime.InventoryService != null)
            {
                runtime.InventoryService.InventoryChanged -= OnInventoryChangedForDrone;
            }

            droneReadingsBound = false;
            if (gasEffectController != null)
            {
                gasEffectController.FailureInputRaised -= OnGasFailureInputRaised;
                gasEffectController.EffectStateChanged -= OnGasEffectStateChanged;
            }

            if (runFailureController != null)
            {
                if (gameplayEventBridge != null)
                {
                    gameplayEventBridge.SetCollapseDamageReceiver(null);
                }
                if (hudBinder != null)
                {
                    hudBinder.BindHealthSource(null);
                }
                runFailureController.PlayerRescued -= OnPlayerRescued;
                runFailureController.Unbind();
            }

            if (emergencyRescueController != null)
            {
                emergencyRescueController.Unbind();
            }

            if (lowOxygenWarningController != null)
            {
                lowOxygenWarningController.Unbind();
            }
        }

        /// <summary>플레이어 머리 위 문구 스택을 한 번만 만든다. 런타임에 만들어 씬 YAML을 건드리지 않는다.</summary>
        private PlayerHeadMessageStack EnsurePlayerHeadMessageStack(Transform player)
        {
            if (playerHeadMessages == null)
            {
                var go = new GameObject("PlayerHeadMessageStack");
                playerHeadMessages = go.AddComponent<PlayerHeadMessageStack>();
                playerHeadMessages.SetFont(FacilityProximityLabelController.ResolveKoreanFont());
            }

            playerHeadMessages.SetPlayer(player);
            return playerHeadMessages;
        }

        /// <summary>
        /// 시설 근접 시설명 말풍선. 씬에 없어도 ApplicationRoot에 런타임 생성한다.
        /// </summary>
        private void EnsureFacilityProximityLabel()
        {
            var controller = GetComponent<FacilityProximityLabelController>();
            if (controller == null)
            {
                controller = Resolve<FacilityProximityLabelController>(null);
            }

            if (controller == null)
            {
                controller = gameObject.AddComponent<FacilityProximityLabelController>();
            }

            if (playerMovement != null)
            {
                controller.SetPlayer(playerMovement.transform);
            }

            // 런타임 생성 말풍선이 LiberationSans로 한글이 깨지지 않게 HUD 한글 폰트를 넘긴다.
            var koreanFont = FacilityProximityLabelController.ResolveKoreanFont();
            if (FacilityProximityLabelController.IsKoreanFont(koreanFont))
            {
                controller.SetFont(koreanFont);
            }
        }

        /// <summary>
        /// 플레이어 위치를 깊이(m)로 변환해 GameState에 연결한다.
        /// Scene에 브리지가 없으면 ApplicationRoot에 런타임 생성한다.
        /// </summary>
        private void BindOxygen()
        {
            if (runFailureController == null || depthBridge == null) return;
            oxygenSurvival = runFailureController.SurvivalController;
            if (oxygenSurvival == null) return;
            oxygenSurvival.BindOxygenDepth(depthBridge.GetCurrentDepthMeters, IsExposedToUnpurifiedGas);
            oxygenSurvival.OxygenRiskChanged += RenderOxygenRisk;
            oxygenSurvival.OxygenChanged += RenderOxygenLevel;
            RenderOxygenRisk(oxygenSurvival.OxygenRisk);
            RenderOxygenLevel(oxygenSurvival.OxygenRemaining, oxygenSurvival.OxygenMaximum);
        }

        private bool IsExposedToUnpurifiedGas()
        {
            if (gasEffectController == null) return false;
            var exposure = gasEffectController.CurrentState;
            return exposure.IsExposed && !exposure.IsSheltered;
        }

        private void RenderOxygenLevel(float current, float maximum)
        {
            if (hudBinder == null || hudBinder.BasicHud == null) return;
            hudBinder.BasicHud.SetOxygenLevel(current, maximum);
        }

        private void RenderOxygenRisk(OxygenRiskLevel risk)
        {
            if (hudBinder == null || hudBinder.StructuralHud == null) return;
            var row = hudBinder.StructuralHud;
            row.SetOxygenRisk(risk switch
            {
                OxygenRiskLevel.Caution => StructuralStatusKind.Caution,
                OxygenRiskLevel.Critical => StructuralStatusKind.Critical,
                _ => StructuralStatusKind.Safe
            });
            row.gameObject.SetActive(true);
        }

        private void BindDepthBridge()
        {
            if (bootstrap == null || bootstrap.State == null)
            {
                return;
            }

            if (depthBridge == null)
            {
                depthBridge = Resolve<GameplayDepthStatusBridge>(null);
            }

            if (depthBridge == null)
            {
                depthBridge = gameObject.AddComponent<GameplayDepthStatusBridge>();
            }

            // DroneSensor와 동일한 지표면 기준을 사용해 드론 문맥·HUD 깊이를 맞춘다.
            if (droneSensor != null)
            {
                depthBridge.SetSurfaceY(droneSensor.SurfaceY);
            }

            if (playerMovement != null)
            {
                depthBridge.SetPlayer(playerMovement.transform);
            }

            depthBridge.BindGameState(bootstrap.State);
        }

        private void EnsureMineBackdrop()
        {
            if (playerMovement == null) return;
            var terrain = FindForegroundTilemap();
            var backdrop = MineBackdropController.AttachTo(transform, Camera.main, playerMovement.transform,
                terrain != null ? terrain.GetComponent<TilemapRenderer>() : null);
            if (backdrop != null && terrain != null)
                backdrop.FocusCellYProvider = () => terrain != null && playerMovement != null
                    ? terrain.WorldToCell(playerMovement.transform.position).y : 0f;
        }

        // B-208: 저장된 성별 그림을 첫 그리기 전에 넣고 이후 변경(gender 명령)을 따른다.
        private void BindPlayerGenderVisual()
        {
            if (playerMovement == null) return;
            if (bootstrap != null && bootstrap.State != null && bootstrap.State.Player != null)
            {
                PlayerGenderPresentation.Set(bootstrap.State.Player.Gender);
            }

            PlayerGenderVisualBridge.Attach(playerMovement.GetComponentInChildren<PlayerAnimationController>(true));
        }

        private void BindDepthDarkness()
        {
            if (bootstrap == null || bootstrap.State == null || playerMovement == null)
            {
                return;
            }

            if (depthDarknessOverlay == null)
            {
                depthDarknessOverlay = Resolve<DepthDarknessOverlayController>(
                    null,
                    FindObjectsInactive.Include);
            }

            if (depthDarknessOverlay == null)
            {
                if (hudCanvasGroup == null)
                {
                    hudCanvasGroup = ResolveHudCanvasGroup();
                }

                if (hudCanvasGroup == null)
                {
                    return;
                }

                var overlayObject = new GameObject(
                    "DepthDarknessOverlay",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image),
                    typeof(CanvasGroup));
                var rect = overlayObject.GetComponent<RectTransform>();
                rect.SetParent(hudCanvasGroup.transform, false);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                rect.SetAsFirstSibling();
                depthDarknessOverlay = overlayObject.AddComponent<DepthDarknessOverlayController>();
            }

            depthDarknessOverlay.SetTerrainTilemap(FindForegroundTilemap());
            depthDarknessOverlay.SetDroneSensor(droneSensor);
            depthDarknessOverlay.Bind(bootstrap.State, playerMovement.transform);
        }

        private static Tilemap FindForegroundTilemap()
        {
            var maps = FindObjectsByType<Tilemap>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (var i = 0; i < maps.Length; i++)
            {
                var map = maps[i];
                if (map != null && map.name == DepthDarknessBlockVisual.ForegroundTilemapName)
                {
                    return map;
                }
            }

            return null;
        }

        private void BindDroneReadings()
        {
            if (droneReadingsBound
                || droneSensor == null
                || bootstrap == null
                || bootstrap.State == null
                || runtime == null
                || runtime.InventoryService == null)
            {
                return;
            }

            bootstrap.State.EnergyChanged += OnEnergyChangedForDrone;
            runtime.InventoryService.InventoryChanged += OnInventoryChangedForDrone;
            droneReadingsBound = true;
            SyncDroneReadings(runtime.InventoryService.GetSnapshot());
        }

        private void OnEnergyChangedForDrone(EnergyReadModel _)
        {
            if (runtime != null && runtime.InventoryService != null)
            {
                SyncDroneReadings(runtime.InventoryService.GetSnapshot());
            }
        }

        private void OnInventoryChangedForDrone(InventorySnapshot snapshot)
        {
            SyncDroneReadings(snapshot);
        }

        private void SyncDroneReadings(InventorySnapshot snapshot)
        {
            if (droneSensor == null || bootstrap == null || bootstrap.State == null || snapshot == null)
            {
                return;
            }

            droneSensor.SetAppStateReadings(
                bootstrap.State.Player.Energy,
                Mathf.RoundToInt(snapshot.UnsettledValue),
                snapshot.CurrentWeight,
                snapshot.MaxCapacity);
        }

        public void Publish(GameplayEventDto gameplayEvent)
        {
            if (minimap != null) minimap.RecordMining(gameplayEvent);
            var state = GameBootstrapper.Instance != null
                ? GameBootstrapper.Instance.State
                : null;
            if (state == null || gameplayEvent == null)
            {
                return;
            }

            if (gameplayEvent.type == GameplayEventType.StructuralRiskChanged)
            {
                state.SetStructuralRisk(ToStructuralRisk(gameplayEvent.structuralIntegrity));
            }
            else if (gameplayEvent.type == GameplayEventType.GasTriggered)
            {
                // 효과 컨트롤러가 있으면 저항·전진기지 보호가 반영된 값만 RunState에 기록한다.
                if (gasEffectController == null)
                {
                    state.SetGasExposure(ToGasRisk(gameplayEvent.gasRisk));
                }
            }
            else if (gameplayEvent.type == GameplayEventType.OutpostStatusChanged)
            {
                if (gasEffectController != null)
                {
                    gasEffectController.ApplyOutpostStatus(gameplayEvent.outpostStatus);
                }
            }

            if (eventFanOut != null)
            {
                eventFanOut.Publish(gameplayEvent);
            }
        }

        private SubTerra.Shared.IDroneContextProvider ResolveDroneProvider()
        {
            if (droneContextAdapter != null && droneContextAdapter.HasRequiredReferences())
            {
                return droneContextAdapter;
            }

            if (droneSensor != null)
            {
                return droneSensor;
            }

            return droneContextAdapter;
        }

        private void OnGasFailureInputRaised(GasExposureFailureInputDto input)
        {
            Publish(new GameplayEventDto
            {
                type = GameplayEventType.GasExposureThreshold,
                entityId = "player",
                instanceId = input != null ? input.gasZoneId ?? string.Empty : string.Empty,
                reasonId = "gas_exposure_threshold",
                gasExposureFailure = input
            });
        }

        private void OnGasEffectStateChanged(
            SubTerra.Gameplay.Hazards.GasExposureEffectState effect)
        {
            if (droneSensor != null)
            {
                droneSensor.SetAppliedGasRisk(effect.Risk);
            }

            // 실제 가스 노출과 활성 전진기지 보호가 동시에 확정된 경우만 퀘스트에 전달한다.
            if (effect.IsExposed && effect.IsSheltered && eventFanOut != null)
            {
                eventFanOut.Publish(new GameplayEventDto
                {
                    type = GameplayEventType.GasPurified,
                    entityId = "player",
                    instanceId = effect.GasZoneId,
                    reasonId = "outpost_shelter"
                });
            }
        }

        private void OnPlayerRescued(PlayerRescueResultDto rescue)
        {
            if (rescue == null)
            {
                return;
            }

            if (eventFanOut != null)
            {
                eventFanOut.Publish(new GameplayEventDto
                {
                    type = GameplayEventType.PlayerRescued,
                    entityId = "player",
                    instanceId = rescue.failureToken,
                    reasonId = rescue.cause.ToString(),
                    x = rescue.returnX,
                    y = rescue.returnY,
                    playerRescue = rescue
                });
            }
        }

        private void SetHudVisible(bool visible)
        {
            if (hudCanvasGroup == null)
            {
                hudCanvasGroup = ResolveHudCanvasGroup();
            }

            if (hudCanvasGroup == null)
            {
                return;
            }

            hudCanvasGroup.alpha = visible ? 1f : 0f;
            hudCanvasGroup.interactable = visible;
            hudCanvasGroup.blocksRaycasts = visible;
        }

        private void SetDeferredInputEnabled(bool enabled)
        {
            if (droneSensor != null) droneSensor.SetScanWorldReady(enabled);
            ResolveDeferredInputBehaviours();
            if (deferredInputBehaviours == null)
            {
                return;
            }

            var suspender = GetComponent<PauseInputSuspender>();
            for (var i = 0; i < deferredInputBehaviours.Length; i++)
            {
                var behaviour = deferredInputBehaviours[i];
                if (behaviour == null) continue;
                if (suspender != null && (behaviour is PlayerMiningController || behaviour is PlayerController))
                    suspender.SetInputReady(behaviour, enabled);
                else
                    behaviour.enabled = enabled;
            }
        }

        /// <summary>
        /// ActivateUi 본문 예외 시에도 최소한 HUD/입력은 동일하게 켠다.
        /// 게이트를 우회하지 않은 경로에서만 호출한다(게이트는 이미 통과했거나 실패 복구).
        /// </summary>
        private void ForceEnableHudAndInput()
        {
            ResolveSceneReferences();
            SetHudVisible(true);
            SetDeferredInputEnabled(true);
            uiActivated = true;
        }

        private void ResolveDeferredInputBehaviours()
        {
            var miningController = FindAnyObjectByType<PlayerMiningController>(
                FindObjectsInactive.Exclude);
            if (miningController != null)
            {
                miningController.SetPointerMiningBlocker(PlacementOwnsPointerInput);
                miningController.SetGameplayInputBlocker(() =>
                    UiPauseGate.IsInputBlocked || tutorialDirector?.Presenter?.IsGuidanceOpen == true);
                if (tutorialDirector != null)
                    tutorialDirector.BriefingInputReleased = miningController.GuardBriefingSubmit;
            }

            var chrome = Resolve<HudPanelChromeController>(null);
            if (chrome != null)
            {
                chrome.ConfigureDiggerWorldClick(
                    world => PlacementOwnsPointerInput()
                        || (miningController != null && miningController.CanPrioritizePointerMining(world)),
                    () =>
                    {
                        if (miningController != null) miningController.SuppressPointerUntilReleased();
                    });
            }

            if (HasAnyValidDeferredInput())
            {
                return;
            }

            var resolved = new List<Behaviour>(4);
            if (playerMovement == null)
            {
                playerMovement = Resolve<PlayerMovement>(null);
            }

            if (playerMovement != null)
            {
                resolved.Add(playerMovement);
            }

            if (miningController != null)
            {
                resolved.Add(miningController);
            }

            var playerController = FindAnyObjectByType<PlayerController>(
                FindObjectsInactive.Exclude);
            if (playerController != null)
            {
                resolved.Add(playerController);
            }

            if (resolved.Count > 0)
            {
                deferredInputBehaviours = resolved.ToArray();
            }
        }

        private bool PlacementOwnsPointerInput()
        {
            return placementBridge != null
                ? placementBridge.OwnsPointerInput
                : buildingPlacementSystem != null && buildingPlacementSystem.Selection != null;
        }

        private bool HasAnyValidDeferredInput()
        {
            if (deferredInputBehaviours == null || deferredInputBehaviours.Length == 0)
            {
                return false;
            }

            for (var i = 0; i < deferredInputBehaviours.Length; i++)
            {
                if (deferredInputBehaviours[i] != null)
                {
                    return true;
                }
            }

            return false;
        }

        private static CanvasGroup ResolveHudCanvasGroup()
        {
            var hudRoot = GameObject.Find("HUDCanvas");
            if (hudRoot != null)
            {
                var group = hudRoot.GetComponent<CanvasGroup>();
                if (group != null)
                {
                    return group;
                }
            }

            return FindAnyObjectByType<CanvasGroup>(FindObjectsInactive.Include);
        }

        private static MonoBehaviour FindWorldSnapshotProviderBehaviour()
        {
            var behaviours = FindObjectsByType<MonoBehaviour>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            for (var i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] is IWorldSnapshotProvider)
                {
                    return behaviours[i];
                }
            }

            return null;
        }

        /// <summary>
        /// UnityEngine.Object는 C# null 조건부(?. / ??=)가 파괴·Missing 객체를 걸러내지 못한다.
        /// Unity 오버로드 == null 로 판정한 뒤 씬에서 재탐색한다.
        /// </summary>
        private static T Resolve<T>(
            T current,
            FindObjectsInactive inactive = FindObjectsInactive.Exclude)
            where T : UnityEngine.Object
        {
            if (current != null)
            {
                return current;
            }

            return FindAnyObjectByType<T>(inactive);
        }

        private static void TryStep(string stepName, Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                Debug.LogWarning(
                    "[SubTerra] Integration wire step '" + stepName + "' failed: " + ex.Message);
            }
        }

        private static StructuralRiskLevel ToStructuralRisk(float integrity)
        {
            if (integrity <= 0.25f)
            {
                return StructuralRiskLevel.Critical;
            }

            return integrity <= 0.75f
                ? StructuralRiskLevel.Caution
                : StructuralRiskLevel.Safe;
        }

        private static GasRiskLevel ToGasRisk(float risk)
        {
            if (risk >= 0.7f)
            {
                return GasRiskLevel.Hazard;
            }

            return risk >= 0.3f
                ? GasRiskLevel.Elevated
                : GasRiskLevel.Safe;
        }
    }
}
