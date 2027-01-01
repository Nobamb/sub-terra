using System;
using System.Collections;
using System.IO;
using SubTerra.App.Audio;
using SubTerra.App.Core;
using SubTerra.App.Core.Data;
using SubTerra.App.Drone;
using SubTerra.App.Drone.Dialogue;
using SubTerra.App.Economy;
using SubTerra.App.Inventory;
using SubTerra.App.Outpost;
using SubTerra.App.Progression;
using SubTerra.App.State;
using SubTerra.App.Tutorial;
using SubTerra.App.UI.EmergencyEscape;
using SubTerra.App.UI.HUD;
using SubTerra.App.UI.Tutorial;
using SubTerra.App.UI.MainMenu;
using SubTerra.Shared;
using SubTerra.Shared.Audio;
using SubTerra.Shared.Localization;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SubTerra.App.Save
{
    /// <summary>
    /// Bootstrap 수명에 붙어 슬롯 선택, 이어하기, 자동 저장과 종료 저장을 실제 Scene에 연결한다.
    /// 세이브 원문과 전체 저장 경로는 로그로 남기지 않는다.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class SaveRuntimeController : MonoBehaviour,
        IRestoredStateReceiver,
        IWorldSnapshotResolver,
        IDerivedStateRecalculator,
        ILoadedUiGate,
        IDeepZoneAccessProvider
    {
        public static SaveRuntimeController Instance { get; private set; }

        [SerializeField] private DroneAnalysisSettings droneSettings;
        [SerializeField, Min(1f)] private float periodicDirtySeconds = 30f;

        private SaveService saveService;
        private LoadService loadService;
        private AutoSaveCoordinator autoSave;
        private AutoSaveEventBinder eventBinder;
        private InventoryState inventory;
        private UpgradeState upgrades;
        private InventoryService inventoryService;
        private EconomyService economy;
        private CraftingService crafting;
        private ProgressionService progression;
        private ProgressionDerivedStateSynchronizer progressionDerivedStateSynchronizer;
        private ISellGate sellGate;
        private TemplateDialogueGenerator dialogueGenerator;
        private GameState boundState;
        private int activeSlot;
        private bool dirty;
        private bool pendingInitialSave;
        private bool uiReady;
        private bool saveInProgress;
        private bool suppressContinueCapture;
        private float nextPeriodicSaveAt;
        private SaveResult lastSaveResult;
        private ContinueResult lastContinueResult;
        private readonly ExplorationStartGuard explorationGuard = new ExplorationStartGuard();
        private ElevatorTravelSession elevatorTravel;
        private string pendingElevatorScene;
        private DemoObjectiveView surfaceClaim;

        internal DemoObjectiveView TakeSurfaceClaim()
        {
            var panel = surfaceClaim;
            surfaceClaim = null;
            return panel;
        }
        private RunLifecycleService runLifecycle;
        private OutpostStatusDto latestOutpostStatus;
        private string pendingInitialScene = SceneNames.SurfaceBase;
        /// <summary>마지막 유효 Mine world. Surface 저장·엘리베이터 왕복 Restore에 사용.</summary>
        private readonly MineWorldCache mineWorldCache = new MineWorldCache();
        private readonly IMineResetSeedSource mineResetSeeds = new UtcMineResetSeedSource();
        private bool pendingMineWorldRestore;
        private bool pendingTimedMineReset;

        /// <summary>시간 만료 초기화의 워프와 알림창 표시가 끝나기 전.</summary>
        public bool IsTimedMineResetRunning => pendingTimedMineReset;
        private bool suppressMineWorldCapture;
        private float mineResetDirtyAccum;
        private MineResetClockOverlay mineResetClockOverlay;
        private MineTimeoutWarpSequence timedResetWarp;

        /// <summary>B-197: 광산 만료 → 지상 글리치 워프. 구출과 같은 설정을 쓰며 검사기에서 조절한다.</summary>
        [SerializeField] private EscapeWarpSettings timedResetWarpSettings = new EscapeWarpSettings();
        private const string TimedResetWarpPauseOwner = "mine-timeout-warp";

        /// <summary>지상 → 지하 탐사 출발 전력. 0이면 차감하지 않는다.</summary>
        public const int MineElevatorEnergyCost = 0;
        private const float ClockPowerOffMaxWaitSeconds = 1f;

        /// <summary>테스트·진단용. 현재 Mine world 캐시 복사본.</summary>
        public WorldSnapshotDto PeekMineWorldCache() => mineWorldCache.Peek();

        public LoadService Loader => loadService;
        public int ActiveSlot => activeSlot;
        public bool IsUiReady => uiReady;
        public bool IsDirty => dirty;
        public bool IsSaveInProgress => saveInProgress;
        public SaveResult LastSaveResult => lastSaveResult;
        public SaveThumbnailService Thumbnails { get; private set; }
        public ContinueResult LastContinueResult => lastContinueResult;
        public InventoryState Inventory => inventory;
        public UpgradeState Upgrades => upgrades;
        public InventoryService InventoryService => inventoryService;
        public EconomyService Economy => economy;
        public CraftingService Crafting => crafting;
        public ProgressionService Progression => progression;
        public bool IsDeepZoneUnlocked => upgrades != null
            && upgrades.IsZoneUnlocked(DataIds.Zones.Deep);
        /// <summary>판매 게이트. 기본 false. SurfaceBaseBinder가 OnEnable/OnDisable에서 토글.</summary>
        public ISellGate SellGate => sellGate;
        public ExplorationStartGuard ExplorationGuard => explorationGuard;
        public ElevatorTravelState ElevatorState =>
            elevatorTravel?.State ?? ElevatorTravelState.Idle;
        public RunLifecyclePhase RunPhase => runLifecycle?.Phase ?? RunLifecyclePhase.Ready;
        public RunReturnTarget LastReturnTarget { get; private set; }
        public double MineResetRemainingSeconds => MineResetService.GetRemainingSeconds(boundState);
        public int CurrentMineResetFee => MineResetService.GetFeeGold(boundState);
        public bool IsMineResetClockVisible =>
            boundState?.MineResetCycle == null || boundState.MineResetCycle.ClockVisible;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            var migrations = new SaveMigrationService();
            var paths = new SavePathPolicy(ResolveSaveRoot());
            var mapper = new SaveDataMapper(new SystemSaveClock());
            var json = new SaveJsonCodec(migrations);
            var fileSystem = new PhysicalSaveFileSystem();
            saveService = new SaveService(fileSystem, paths, mapper, json);
            Thumbnails = new SaveThumbnailService(paths);
            saveService.Saved += CaptureThumbnail;
            loadService = new LoadService(fileSystem, paths, mapper, json);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private IEnumerator Start()
        {
            // GameBootstrapper.Start의 MainMenu 전환이 끝난 다음 기본 런타임 상태를 잡는다.
            yield return null;
            var bootstrap = GameBootstrapper.Instance;
            if (bootstrap != null && GameState.IsComplete(bootstrap.State))
            {
                ApplyRuntimeState(
                    bootstrap.State,
                    new InventoryState(),
                    new UpgradeState(),
                    null);
            }

#if UNITY_EDITOR || SUBTERRA_BUILD_DEVELOPMENT || SUBTERRA_BUILD_QA
            yield return RunDevelopmentSmokeCommand();
#endif
        }

        private void Update()
        {
            TickMineResetCycle();

            if (!dirty
                || autoSave == null
                || Time.unscaledTime < nextPeriodicSaveAt)
            {
                return;
            }

            dirty = false;
            nextPeriodicSaveAt = Time.unscaledTime + periodicDirtySeconds;
            _ = autoSave.RequestAsync(AutoSaveReason.PeriodicDirty);
        }

        private void OnDestroy()
        {
            if (saveService != null) saveService.Saved -= CaptureThumbnail;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            UnbindStateDirtyEvents();
            eventBinder?.Dispose();
            autoSave?.Dispose();
            progressionDerivedStateSynchronizer?.Dispose();
            progressionDerivedStateSynchronizer = null;
            if (timedResetWarp != null)
            {
                timedResetWarp.Abort();
                timedResetWarp = null;
                SubTerra.App.UI.UiPauseGate.Release(TimedResetWarpPauseOwner);
            }

            if (mineResetClockOverlay != null)
            {
                mineResetClockOverlay.DestroyOverlay();
                mineResetClockOverlay = null;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                SaveCurrent(AutoSaveReason.QuitRequested);
            }
        }

        private void OnApplicationQuit()
        {
            SaveCurrent(AutoSaveReason.QuitRequested);
        }

        /// <summary>
        /// B-150: 메인 메뉴 삭제 확인 뒤에만 호출한다. 본 파일·백업·임시 파일과 썸네일을 함께 지운다.
        /// 저장 중이거나 현재 플레이 중인 슬롯은 지우지 않는다.
        /// </summary>
        public bool DeleteSlot(int slotId)
        {
            if (!IsAllowedSlot(slotId) || saveInProgress || (activeSlot > 0 && activeSlot == slotId))
            {
                return false;
            }

            var deleted = saveService.DeleteSlot(slotId);
            if (deleted) Thumbnails.Delete(slotId);
            return deleted;
        }

        /// <summary>
        /// 새 게임 시작. confirmOverwrite가 false이고 슬롯에 세이브가 있으면 거부한다.
        /// 기본 첫 Scene은 Surface Base이며, 탐사는 TryStartExploration으로만 진입한다.
        /// gender는 새 게임 캐릭터 성별이다(B-208: 기본 남자, B-209 선택 화면이 이 값만 넘긴다).
        /// </summary>
        public bool StartNewGame(int slotId, bool confirmOverwrite = false, PlayerGender gender = PlayerGender.Male)
        {
            if (!IsAllowedSlot(slotId))
            {
                return false;
            }

            var metadata = loadService.GetSlotMetadata(slotId);
            var eligibility = SlotContinuePolicy.FromMetadata(metadata);
            if (SlotContinuePolicy.RequiresOverwriteConfirm(eligibility) && !confirmOverwrite)
            {
                // 기존 슬롯 침묵 덮어쓰기 금지. UI 확인 후 confirmOverwrite=true로 재호출.
                return false;
            }

            // 실패 시 기존 슬롯/런타임을 건드리지 않도록 시드를 먼저 준비한다.
            if (!MineResetService.TryCreateNewGameWorld(mineResetSeeds, out var initialWorld))
            {
                Debug.LogWarning("[SubTerra] New game world seed creation failed.");
                return false;
            }
            var state = GameState.CreateNew();
            state.SetPlayerGender(gender);
            if (!ApplyRuntimeState(
                    state,
                    new InventoryState(),
                    new UpgradeState(),
                    null))
            {
                return false;
            }

            // 새 게임은 이전 슬롯 Mine 캐시를 물려받지 않는다.
            mineWorldCache.Clear();
            mineWorldCache.ReplaceFromProvider(initialWorld);
            pendingMineWorldRestore = false;

            suppressContinueCapture = false;
            ActivateSlot(slotId);
            pendingInitialSave = true;
            pendingInitialScene = SceneNames.SurfaceBase;
            uiReady = false;
            explorationGuard.Reset();
            elevatorTravel?.Reset();
            if (!new UnitySceneLoader().Load(SceneNames.SurfaceBase))
            {
                pendingInitialSave = false;
                return false;
            }

            return true;
        }

        /// <summary>
        /// Surface Base에서 탐사(Integration/Mine)로 진입.
        /// 유효 슬롯·State가 없으면 로드하지 않고, 연타 시 Scene 로드는 한 번만 시도한다.
        /// 재진입 시 캐시/세이브 world를 Restore해 채굴 변경점을 유지한다.
        /// </summary>
        public bool TryStartExploration(out string reason)
        {
            if (pendingMineWorldRestore)
            {
                reason = string.Empty;
                return false;
            }
            // 씬 로드/탐사 시작 이벤트의 자동 저장이 복원 전 기본 맵으로 캐시를 덮지 않게 한다.
            pendingMineWorldRestore = true;
            if (!TryElevatorTravel(
                SceneNames.Integration,
                MineElevatorEnergyCost,
                AutoSaveReason.Manual,
                out reason))
            {
                pendingMineWorldRestore = false;
                return false;
            }

            if (runLifecycle == null)
            {
                pendingMineWorldRestore = false;
                reason = string.Empty;
                return false;
            }

            if (!runLifecycle.TryBeginExploration(out reason))
            {
                pendingMineWorldRestore = false;
                return false;
            }

            // Scene Load 직후 한 프레임 뒤 Restore (Awake 지층 생성 이후 변경점 적용).
            StartCoroutine(RestoreMineWorldAfterExplorationEntry());
            return true;
        }

        /// <summary>
        /// Surface Base에서 500G를 지불하고 Mine 캐시를 새 시드의 빈 스냅샷으로 교체한다.
        /// 성공 직후 기존 저장 경로로 골드와 새 월드를 함께 저장한다.
        /// </summary>
        public bool TryResetMine(out string reason)
        {
            reason = string.Empty;
            if (SceneManager.GetActiveScene().name != SceneNames.SurfaceBase)
            {
                reason = "mine_reset.fail.surface";
                return false;
            }

            if (activeSlot == 0
                || saveInProgress
                || explorationGuard.IsInFlight
                || ElevatorState == ElevatorTravelState.Calling
                || ElevatorState == ElevatorTravelState.Moving)
            {
                reason = "mine_reset.fail.busy";
                return false;
            }

            if (!MineResetService.TryReset(
                    boundState,
                    mineWorldCache,
                    mineResetSeeds,
                    out var result))
            {
                reason = result.Status == MineResetStatus.InsufficientGold
                    ? "mine_reset.fail.gold"
                    : "mine_reset.fail.busy";
                return false;
            }

            SfxPlayer.Play(SfxId.UiMineResetWhoosh);
            SaveCurrent(AutoSaveReason.MineReset);
            EnsureMineResetClockOverlay();
            mineResetClockOverlay?.RefreshFromState();
            return true;
        }

        public void ToggleMineResetClock()
        {
            if (!GameState.IsComplete(boundState))
            {
                return;
            }

            boundState.SetMineResetClockVisible(!boundState.MineResetCycle.ClockVisible);
            dirty = true;
            mineResetClockOverlay?.RefreshFromState();
        }

        /// <summary>Mine 정거장에서 Surface Base로 비상 귀환한다. 귀환에는 전력을 차감하지 않는다.</summary>
        public bool TryReturnToSurface(out string reason)
        {
            if (runLifecycle == null)
            {
                reason = LocalizationService.Get("expedition.status.lifecycle_unavailable");
                return false;
            }

            if (!runLifecycle.TryPrepareNormalReturn(
                    latestOutpostStatus,
                    out var returnTarget,
                    out reason))
            {
                return false;
            }

            if (!TryElevatorTravel(
                SceneNames.SurfaceBase,
                0,
                AutoSaveReason.SurfaceReturn,
                out reason))
            {
                runLifecycle.AbortPendingReturn();
                return false;
            }

            if (elevatorTravel.State != ElevatorTravelState.Moving
                && !runLifecycle.CompleteNormalReturn(out reason))
            {
                runLifecycle.AbortPendingReturn();
                return false;
            }

            LastReturnTarget = returnTarget;
            return true;
        }

        public void ReportOutpostStatus(OutpostStatusDto status)
        {
            latestOutpostStatus = status;
        }

        /// <summary>Surface Base UI가 판매·제작·업그레이드 서비스를 쓸 수 있게 보장한다.</summary>
        public void EnsureGameplayServices()
        {
            if (boundState == null || inventory == null || upgrades == null)
            {
                return;
            }

            if (economy != null && progression != null && inventoryService != null)
            {
                return;
            }

            RebuildGameplayServices(boundState, inventory, upgrades);
        }

        public void RequestQuit()
        {
            if (saveInProgress)
            {
                return;
            }

            SaveBeforeQuit();
            ShutdownApplication();
        }

        /// <summary>B-170: 종료 연출 전에 먼저 저장한다. 조건은 RequestQuit과 같다.</summary>
        public void SaveBeforeQuit()
        {
            if (saveInProgress)
            {
                return;
            }

            if (dirty && activeSlot > 0)
            {
                SaveCurrent(AutoSaveReason.QuitRequested);
            }
        }

        /// <summary>B-170: 종료 연출이 끝난 뒤 실제로 끈다(에디터는 재생 멈춤, 빌드는 Application.Quit).</summary>
        public void ShutdownApplication()
        {
            // Editor Play Mode: Application.Quit만으로는 재생이 멈추지 않는다.
            // App 어셈블리는 UnityEditor를 참조하지 않으므로 리플렉션으로 isPlaying을 끈다.
            // Player 빌드: Application.Quit 경로.
            if (Application.isEditor)
            {
                StopEditorPlayMode();
            }
            else
            {
                Application.Quit();
            }
        }

        /// <summary>Editor 전용 종료. 플레이어 빌드에서는 no-op에 가깝다(타입 없음).</summary>
        private static void StopEditorPlayMode()
        {
            var editorApplication = System.Type.GetType(
                "UnityEditor.EditorApplication, UnityEditor");
            if (editorApplication == null)
            {
                Application.Quit();
                return;
            }

            var isPlaying = editorApplication.GetProperty(
                "isPlaying",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            if (isPlaying != null && isPlaying.CanWrite)
            {
                isPlaying.SetValue(null, false);
                return;
            }

            Application.Quit();
        }

        /// <summary>
        /// Unity Scene 활성화 완료를 기다린 뒤 월드를 복원하는 실제 런타임 이어하기 경로.
        /// </summary>
        public void BeginContinue(
            int slotId,
            Action<ContinueResult> completed = null)
        {
            StartCoroutine(ContinueRoutine(slotId, completed));
        }

        public ContinueResult Continue(int slotId)
        {
            if (!IsAllowedSlot(slotId))
            {
                lastContinueResult = new ContinueResult(
                    ContinueStatus.LoadFailed,
                    new LoadResult(LoadStatus.InvalidSlot, slotId));
                return lastContinueResult;
            }

            var playerPersistence = new ScenePlayerPersistence();
            var service = new ContinueService(
                loadService,
                this,
                new UnitySceneLoader(),
                this,
                this,
                this,
                playerPersistence,
                playerPersistence,
                playerPersistence);
            suppressContinueCapture = true;
            lastContinueResult = service.Continue(slotId);
            if (lastContinueResult.IsSuccess)
            {
                suppressContinueCapture = false;
                // 동기 Continue도 Mine 캐시를 시드해 Surface 저장·재진입에 사용한다.
                mineWorldCache.Clear();
                mineWorldCache.SeedFromSave(lastContinueResult.Load?.State?.World);
                ActivateSlot(slotId);
                dirty = false;
            }

            return lastContinueResult;
        }

        public SaveResult SaveCurrent(AutoSaveReason reason = AutoSaveReason.Manual)
        {
            if (activeSlot == 0)
            {
                return new SaveResult(SaveStatus.InvalidSlot, activeSlot);
            }

            saveInProgress = true;
            try
            {
                var context = CaptureContext();
                lastSaveResult = saveService.Save(activeSlot, context);
                if (lastSaveResult.IsSuccess)
                {
                    dirty = false;
                }

                return lastSaveResult;
            }
            finally
            {
                saveInProgress = false;
            }
        }

        private void CaptureThumbnail(int slotId)
        {
            var camera = Camera.main;
            if (camera != null && camera.gameObject.scene.name == SceneNames.Integration)
                Thumbnails.Capture(slotId, camera);
        }

        /// <summary>경제·진행·전진기지 성공 이벤트를 현재 슬롯 자동 저장에 연결한다.</summary>
        public void BindAutoSaveEvents(
            EconomyService economy = null,
            ProgressionService progression = null,
            OutpostService outpost = null)
        {
            eventBinder?.Dispose();
            eventBinder = autoSave == null
                ? null
                : new AutoSaveEventBinder(autoSave, economy, progression, outpost);
        }

        public void NotifyAutoSave(AutoSaveReason reason)
        {
            if (autoSave != null)
            {
                dirty = false;
                _ = autoSave.RequestAsync(reason);
            }
        }

        public bool RestoreBState(RestoredSaveState state)
        {
            return state != null
                && ApplyRuntimeState(
                    state.GameState,
                    state.Inventory,
                    state.Upgrades,
                    state.Drone);
        }

        public IWorldSnapshotProvider Resolve()
        {
            var behaviours = FindObjectsByType<MonoBehaviour>(
                FindObjectsInactive.Exclude);
            for (var i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] is IWorldSnapshotProvider provider)
                {
                    return provider;
                }
            }

            return null;
        }

        public bool Recalculate()
        {
            // A WorldSnapshotSystem.RestoreSnapshot이 전력망 재계산을 요청한 뒤 반환한다.
            return Resolve() != null;
        }

        public void SetReady(bool ready)
        {
            uiReady = ready;
        }

        private bool ApplyRuntimeState(
            GameState state,
            InventoryState restoredInventory,
            UpgradeState restoredUpgrades,
            DroneSaveData restoredDrone)
        {
            var bootstrap = GameBootstrapper.Instance;
            if (bootstrap == null
                || !bootstrap.TryReplaceState(state)
                || restoredInventory == null
                || restoredUpgrades == null)
            {
                return false;
            }

            UnbindStateDirtyEvents();
            inventory = restoredInventory;
            upgrades = restoredUpgrades;
            pendingElevatorScene = null;
            elevatorTravel = new ElevatorTravelSession(state);
            runLifecycle = new RunLifecycleService(state);
            latestOutpostStatus = null;
            LastReturnTarget = default;
            dialogueGenerator = CreateDialogueGenerator();
            if (restoredDrone != null
                && !DroneSaveRestorer.TryRestore(restoredDrone, dialogueGenerator))
            {
                return false;
            }

            RebuildGameplayServices(state, restoredInventory, restoredUpgrades);
            BindStateDirtyEvents(state);
            PlayerGenderPresentation.Set(state.Player.Gender);
            mineResetClockOverlay?.RefreshFromState();
            return true;
        }

        private void RebuildGameplayServices(
            GameState state,
            InventoryState inventoryState,
            UpgradeState upgradeState)
        {
            eventBinder?.Dispose();
            eventBinder = null;
            progressionDerivedStateSynchronizer?.Dispose();
            progressionDerivedStateSynchronizer = null;

            var catalog = GameBootstrapper.Instance?.AssignedCatalog as GameDataCatalog;
            IMineralCatalogLookup mineralLookup = catalog != null
                ? (IMineralCatalogLookup)new GameDataCatalogMineralLookup(catalog)
                : new InMemoryMineralCatalog();
            IUpgradeCatalog upgradeCatalog = catalog != null
                ? (IUpgradeCatalog)new GameDataUpgradeCatalog(catalog)
                : null;

            inventoryService = new InventoryService(mineralLookup, inventoryState, state);
            // 기본 deny. Surface Base Binder만 IsSellAllowed=true. null gate 아님 — 런타임 경로 방어.
            sellGate = new SceneSellGate { IsSellAllowed = false };
            economy = new EconomyService(inventoryService, mineralLookup, state, sellGate,
                new UpgradeEffectProvider(upgradeState, upgradeCatalog));
            crafting = new CraftingService(economy);
            progression = upgradeCatalog != null
                ? new ProgressionService(upgradeState, upgradeCatalog, economy)
                : null;

            if (progression != null)
            {
                progressionDerivedStateSynchronizer = new ProgressionDerivedStateSynchronizer(
                    state,
                    inventoryService);
                progressionDerivedStateSynchronizer.Bind(progression);
            }

            if (autoSave != null)
            {
                BindAutoSaveEvents(economy, progression, null);
            }
        }

        private TemplateDialogueGenerator CreateDialogueGenerator()
        {
            if (droneSettings == null)
            {
                droneSettings = ScriptableObject.CreateInstance<DroneAnalysisSettings>();
            }

            var catalog =
                GameBootstrapper.Instance?.AssignedCatalog as GameDataCatalog;
            return new TemplateDialogueGenerator(
                catalog != null ? catalog.Dialogues : Array.Empty<DialogueTemplateData>(),
                new UnityRealtimeDroneClock(),
                droneSettings);
        }

        private SaveCaptureContext CaptureContext()
        {
            // 복원 중 또는 복원 실패 후의 기본 맵/시작 좌표로 정상 슬롯을 덮지 않는다.
            if (suppressContinueCapture) return null;
            var provider = Resolve();
            bool canCaptureProvider = !suppressMineWorldCapture && !pendingMineWorldRestore;
            if (provider != null && canCaptureProvider)
            {
                // Provider가 살아있는 동안 캡처해 캐시를 최신으로 유지한다.
                // Surface 저장 시 Provider null이면 이 캐시가 폴백으로 쓰인다.
                TryCaptureMineWorldIntoCache(provider);
            }

            var player = uiReady && canCaptureProvider ? ResolvePlayerPosition() : null;
            var sceneName = SceneManager.GetActiveScene().name;
            return new SaveCaptureContext(
                GameBootstrapper.Instance?.State,
                inventory,
                upgrades,
                dialogueGenerator,
                canCaptureProvider ? provider : null,
                sceneName,
                Application.version,
                mineWorldCache.Peek(),
                player?.CapturePlayerPosition(),
                sceneName == SceneNames.Integration ? (player as IPlayerOxygenPersistence)?.CapturePlayerOxygen() : null,
                sceneName == SceneNames.Integration ? (player as IPlayerHealthPersistence)?.CapturePlayerHealth() : null);
        }

        /// <summary>
        /// Mine 탐사 중에만 광산 초기화 시간을 누적한다.
        /// Surface Base로 귀환하면 타이머는 멈추고 전자시계도 숨긴다.
        /// 3시간에 도달하면 월드 초기화 후 지상으로 강제 이동한다.
        /// </summary>
        private void TickMineResetCycle()
        {
            if (pendingTimedMineReset)
            {
                return;
            }

            if (activeSlot == 0 || !GameState.IsComplete(boundState))
            {
                mineResetClockOverlay?.SetSessionVisible(false);
                return;
            }

            var sceneName = SceneManager.GetActiveScene().name;
            if (!IsMineResetSessionScene(sceneName))
            {
                // 지상에서는 시계만 이미 숨겨져 있으며, 초기화 완료 알림은 확인할 때까지 유지한다.
                if (sceneName != SceneNames.SurfaceBase)
                {
                    mineResetClockOverlay?.SetSessionVisible(false);
                }
                return;
            }

            EnsureMineResetClockOverlay();
            // 시작 브리핑 등 정지 게이트가 잡힌 동안은 실시간 시계도 누적하지 않는다.
            if (SubTerra.App.UI.UiPauseGate.IsHeld)
            {
                if (mineResetClockOverlay != null)
                {
                    mineResetClockOverlay.RefreshFromState();
                }

                return;
            }

            boundState.AddMineResetElapsed(Time.unscaledDeltaTime);
            mineResetDirtyAccum += Time.unscaledDeltaTime;
            if (mineResetDirtyAccum >= 15f)
            {
                mineResetDirtyAccum = 0f;
                dirty = true;
            }

            mineResetClockOverlay?.RefreshFromState();
            if (MineResetService.IsCycleExpired(boundState))
            {
                StartCoroutine(ExecuteTimedMineReset());
            }
        }

        private IEnumerator ExecuteTimedMineReset(bool showPopup = true)
        {
            if (pendingTimedMineReset)
            {
                yield break;
            }

            pendingTimedMineReset = true;
            suppressMineWorldCapture = true;

            // 지상으로 이동하기 전에 시계 전원부터 끈다(월드 교체·씬 이동은 꺼진 뒤에 진행).
            if (mineResetClockOverlay != null
                && IsMineResetSessionScene(SceneManager.GetActiveScene().name))
            {
                // 만료 벨·초기화 알림 연출에는 출발 꺼짐음을 겹치지 않는다.
                mineResetClockOverlay.BeginDeparture(playSound: false);
            }

            const int maximumWaitFrames = 600;
            var waited = 0;
            while ((ElevatorState == ElevatorTravelState.Calling
                    || ElevatorState == ElevatorTravelState.Moving
                    || explorationGuard.IsInFlight
                    || saveInProgress)
                   && waited < maximumWaitFrames)
            {
                waited++;
                yield return null;
            }

            var wasInMine = SceneManager.GetActiveScene().name == SceneNames.Integration;
            if (!MineResetService.TryTimedReset(
                    boundState,
                    mineWorldCache,
                    mineResetSeeds,
                    out _))
            {
                if (mineResetClockOverlay != null)
                {
                    mineResetClockOverlay.EndDeparture();
                }

                suppressMineWorldCapture = false;
                pendingTimedMineReset = false;
                yield break;
            }

            elevatorTravel?.Reset();
            explorationGuard.Reset();
            boundState.SetRunLifecyclePhase(RunLifecyclePhase.Ready);

            if (wasInMine)
            {
                boundState.Progress.Dialogues.Queue(TutorialDialogueCatalog.MineReset);
                // B-197: 글리치 암전 → 완전히 검은 동안 시계 OFF·지상 로드·저장 → 켜지면 이미 지상 기지.
                // 구출 글리치와 같은 시간표/설정을 쓰고, 오버레이는 씬 전환 뒤에도 켜짐이 끝날 때까지 남는다.
                yield return RunTimedResetWarp();
            }
            else if (activeSlot > 0)
            {
                SaveCurrent(AutoSaveReason.MineReset);
            }

            EnsureMineResetClockOverlay();
            mineResetClockOverlay?.RefreshFromState();
            // 팝업은 워프(암전·켜짐)가 모두 끝난 뒤에만 연다.
            if (showPopup)
            {
                mineResetClockOverlay?.ShowTimedResetPopup(wasInMine);
            }

            suppressMineWorldCapture = false;
            pendingTimedMineReset = false;
        }

        private IEnumerator RunTimedResetWarp()
        {
            var warp = new MineTimeoutWarpSequence(timedResetWarpSettings, LoadSurfaceWhileBlack);
            timedResetWarp = warp;
            // 연출 중 월드가 흘러 체력 0 전환 등이 끼어들지 않게 잠시 멈춘다(지상이 열리면 바로 푼다).
            SubTerra.App.UI.UiPauseGate.Acquire(TimedResetWarpPauseOwner);
            try
            {
                yield return StartCoroutine(warp.Run());
            }
            finally
            {
                SubTerra.App.UI.UiPauseGate.Release(TimedResetWarpPauseOwner);
                timedResetWarp = null;
            }
        }

        // 화면이 완전히 검은 동안에만 실행된다. 전원 OFF 연출 뒤 지상 Scene을 로드하고 저장한다.
        private IEnumerator LoadSurfaceWhileBlack()
        {
            yield return WaitForClockPowerOff();
            if (new UnitySceneLoader().Load(SceneNames.SurfaceBase))
            {
                const int maximumSceneWaitFrames = 300;
                var frames = 0;
                while (SceneManager.GetActiveScene().name != SceneNames.SurfaceBase
                       && frames < maximumSceneWaitFrames)
                {
                    frames++;
                    yield return null;
                }
            }

            SubTerra.App.UI.UiPauseGate.Release(TimedResetWarpPauseOwner);
            if (activeSlot > 0)
            {
                SaveCurrent(AutoSaveReason.MineReset);
            }
        }

        public const string DebugTerminalPauseOwner = "debug-terminal";

#if UNITY_EDITOR || SUBTERRA_BUILD_DEVELOPMENT

        /// <summary>
        /// AddMineResetElapsed와 달리 일시정지 중에도 경과 시간을 직접 쓴다.
        /// 남은 시간이 0 이하면 기존 만료 경로로 팝업까지 연다.
        /// </summary>
        public void SetMineResetElapsedSeconds(double elapsedSeconds)
        {
            if (boundState == null || boundState.MineResetCycle == null)
            {
                return;
            }

            if (!boundState.MineResetCycle.SetElapsedSeconds(elapsedSeconds))
            {
                return;
            }

            dirty = true;
            boundState.NotifyMineResetCycleChanged();
            if (mineResetClockOverlay != null)
            {
                mineResetClockOverlay.RefreshFromState();
            }

            if (MineResetService.IsCycleExpired(boundState))
            {
                StartCoroutine(ExecuteTimedMineReset());
            }
        }

        /// <summary>
        /// 타임드 초기화의 월드 교체·지상 이동·저장만 수행하고 완료 팝업은 띄우지 않는다.
        /// </summary>
        public void ResetMineWithoutPopup()
        {
            StartCoroutine(ExecuteTimedMineReset(false));
        }
#endif

        private void EnsureMineResetClockOverlay()
        {
            bool shouldShow = activeSlot > 0
                && IsMineResetSessionScene(SceneManager.GetActiveScene().name);
            if (mineResetClockOverlay != null)
            {
                mineResetClockOverlay.SetSessionVisible(shouldShow);
                return;
            }

            mineResetClockOverlay = MineResetClockOverlay.Create(transform);
            mineResetClockOverlay.SetSessionVisible(shouldShow);
        }

        private static bool IsMineResetSessionScene(string sceneName)
        {
            return sceneName == SceneNames.Integration;
        }

        /// <summary>
        /// Integration Scene의 Provider에서 스냅샷을 읽어 Mine 캐시에 넣는다.
        /// 실패 시 이전 캐시를 유지한다(빈 값으로 덮지 않음).
        /// </summary>
        private bool TryCaptureMineWorldIntoCache(IWorldSnapshotProvider provider = null)
        {
            provider ??= Resolve();
            if (provider == null)
            {
                return false;
            }

            try
            {
                var snapshot = provider.CaptureSnapshot();
                if (snapshot == null)
                {
                    Debug.LogWarning(
                        "[SubTerra] Mine world CaptureSnapshot returned null. Keeping previous cache.");
                    return false;
                }

                mineWorldCache.ReplaceFromProvider(snapshot);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning(
                    "[SubTerra] Mine world capture failed. Keeping previous cache. " + ex.Message);
                return false;
            }
        }

        /// <summary>
        /// 캐시(또는 명시 스냅샷)를 Integration Provider에 복원한다.
        /// Continue·엘리베이터 재진입이 공유한다. 빈 스냅샷이면 신규 탐사와 동일하게 통과.
        /// </summary>
        public bool TryRestoreMineWorld(WorldSnapshotDto snapshot, out string reason)
        {
            reason = string.Empty;
            if (!MineWorldCache.HasMeaningfulContent(snapshot))
            {
                // 복원할 변경점 없음 → 풀 맵 유지.
                NotifyIntegrationWorldRestored();
                NotifyIntegrationDerivedRecalculated();
                return true;
            }

            var world = Resolve();
            if (world == null)
            {
                reason = "월드 스냅샷 Provider를 찾을 수 없습니다.";
                return false;
            }

            try
            {
                if (!world.RestoreSnapshot(snapshot))
                {
                    reason = "월드 스냅샷 복원에 실패했습니다.";
                    return false;
                }
            }
            catch (Exception ex)
            {
                reason = "월드 스냅샷 복원 중 예외: " + ex.Message;
                return false;
            }

            // 성공 복원 결과를 캐시에 반영(이어하기 로드 경로와 동일 시맨틱).
            mineWorldCache.ReplaceFromProvider(snapshot);

            NotifyIntegrationWorldRestored();
            if (!Recalculate())
            {
                reason = "월드 복원 후 파생 상태 재계산에 실패했습니다.";
                return false;
            }

            NotifyIntegrationDerivedRecalculated();
            return true;
        }

        private IEnumerator RestoreMineWorldAfterExplorationEntry()
        {
            // MineLayerTilemapGenerator.Awake 풀 재생성 이후 변경점을 얹는다.
            yield return null;
            if (!pendingMineWorldRestore)
            {
                yield break;
            }

            var snapshot = mineWorldCache.Peek();
            bool restored = TryRestoreMineWorld(snapshot, out var restoreReason);
            pendingMineWorldRestore = false;
            if (!restored
                && !string.IsNullOrEmpty(restoreReason))
            {
                Debug.LogWarning(
                    "[SubTerra] Elevator re-entry world restore failed: " + restoreReason);
            }
        }

        private bool TryElevatorTravel(
            string destinationScene,
            int energyCost,
            AutoSaveReason arrivalSaveReason,
            out string reason)
        {
            reason = string.Empty;
            if (activeSlot == 0 || boundState == null || !GameState.IsComplete(boundState))
            {
                reason = string.Empty;
                return false;
            }

            elevatorTravel ??= new ElevatorTravelSession(boundState);
            if (!elevatorTravel.TryCall(
                    destinationScene,
                    energyCost,
                    isExitClear: true,
                    out var callFailure))
            {
                reason = DescribeElevatorFailure(callFailure);
                return false;
            }

            // 지하 → 지상 귀환: Scene 언로드 전에 world를 캡처해 캐시에 확보한다.
            // 도착 후 저장은 Provider가 없어도 캐시 폴백으로 miningChanges를 유지한다.
            if (destinationScene == SceneNames.SurfaceBase)
            {
                TryCaptureMineWorldIntoCache();
            }

            var toSurface = destinationScene == SceneNames.SurfaceBase;
            var sceneLoader = toSurface ? CreateSurfaceSceneLoader(CompleteDeferredElevatorArrival) : new UnitySceneLoader();
            if (!elevatorTravel.TryDepart(sceneLoader, out var departFailure, sceneLoader is ClockOffSceneLoader))
            {
                reason = DescribeElevatorFailure(departFailure);
                return false;
            }

            pendingElevatorScene = destinationScene;
            if (toSurface && !(sceneLoader is ClockOffSceneLoader)) PrepareSurfaceClaim();

            // 목적지 Scene 시스템의 Start가 끝난 다음 프레임에 저장해 생성 seed와 위치를 함께 잡는다.
            StartCoroutine(SaveAfterElevatorArrival(
                arrivalSaveReason,
                sceneLoader is ClockOffSceneLoader ? destinationScene : null));
            if (toSurface)
            {
                StartCoroutine(PlayArrivalDingWhenSurfaceOpens());
            }

            return true;
        }

        /// <summary>
        /// B-164: 지상 도착음. 지상에는 문 그림이 없어 문 소리 없이 "딩"만 낸다.
        /// Surface 씬이 열리고 엘리베이터가 Arrived일 때 한 번. 지연 로드가 실패하면 Blocked라 무음이다.
        /// </summary>
        private IEnumerator PlayArrivalDingWhenSurfaceOpens()
        {
            yield return null;
            var deadline = Time.unscaledTime + ClockPowerOffMaxWaitSeconds + 3f;
            while (SceneManager.GetActiveScene().name != SceneNames.SurfaceBase && Time.unscaledTime < deadline)
            {
                yield return null;
            }

            if (SceneManager.GetActiveScene().name == SceneNames.SurfaceBase
                && ElevatorState == ElevatorTravelState.Arrived)
            {
                SfxPlayer.Play(SfxId.ElevatorArriveDing);
            }
        }

        /// <summary>
        /// 지상으로 가는 Scene 로더. 광산 시계가 켜져 있으면 전원 OFF 연출이 끝난 뒤에 Scene을 로드해
        /// 시계가 지상 도착 이전에 꺼지게 한다. 시계가 없으면 즉시 로드한다.
        /// </summary>
        private void CompleteDeferredElevatorArrival(bool succeeded)
        {
            elevatorTravel.CompleteArrival(succeeded);
            if (!succeeded)
            {
                pendingElevatorScene = null;
                runLifecycle.AbortPendingReturn();
                LastReturnTarget = default;
            }
            else if (runLifecycle.Phase == RunLifecyclePhase.Returning)
            {
                runLifecycle.CompleteNormalReturn(out _);
                PrepareSurfaceClaim();
            }
        }

        public ISceneLoader CreateSurfaceSceneLoader(Action<bool> completed = null)
        {
            if (Application.isPlaying
                && mineResetClockOverlay != null
                && mineResetClockOverlay.IsClockOnScreen
                && IsMineResetSessionScene(SceneManager.GetActiveScene().name))
            {
                return new ClockOffSceneLoader(this, completed);
            }

            return new UnitySceneLoader();
        }

        private sealed class ClockOffSceneLoader : ISceneLoader
        {
            private readonly SaveRuntimeController owner;
            private readonly Action<bool> completed;

            public ClockOffSceneLoader(SaveRuntimeController owner, Action<bool> completed)
            {
                this.owner = owner;
                this.completed = completed;
            }

            public bool Load(string sceneName)
            {
                // 잘못된 이름은 연출을 시작하기 전에 기존 로더로 걸러 같은 실패 경로를 탄다.
                if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
                {
                    return new UnitySceneLoader().Load(sceneName);
                }

                owner.StartCoroutine(owner.LoadAfterClockOff(sceneName, completed));
                return true;
            }
        }

        private IEnumerator LoadAfterClockOff(string sceneName, Action<bool> completed)
        {
            // Load는 접수만 반환한다. 시계가 즉시 꺼져도 호출자의 예약 처리가 끝난 뒤 완료한다.
            yield return null;
            yield return WaitForClockPowerOff();
            var succeeded = new UnitySceneLoader().Load(sceneName);
            if (!succeeded && mineResetClockOverlay != null)
            {
                mineResetClockOverlay.EndDeparture();
            }
            completed?.Invoke(succeeded);
        }

        // 시계 전원 OFF 연출을 시작하고 끝날 때까지 기다린다. 연출이 멈춰도 이동이 막히지 않게 상한을 둔다.
        private IEnumerator WaitForClockPowerOff()
        {
            var overlay = mineResetClockOverlay;
            if (overlay == null || !overlay.IsClockOnScreen)
            {
                yield break;
            }

            overlay.BeginDeparture();
            var deadline = Time.unscaledTime + ClockPowerOffMaxWaitSeconds;
            while (overlay != null && overlay.IsClockOnScreen && Time.unscaledTime < deadline)
            {
                yield return null;
            }
        }

        private IEnumerator SaveAfterElevatorArrival(AutoSaveReason reason, string waitForScene = null)
        {
            yield return null;
            if (!string.IsNullOrEmpty(waitForScene))
            {
                // 시계가 꺼진 뒤에 로드되는 경로는 도착 Scene이 활성화된 다음에 저장한다.
                var deadline = Time.unscaledTime + ClockPowerOffMaxWaitSeconds + 3f;
                while (SceneManager.GetActiveScene().name != waitForScene && Time.unscaledTime < deadline)
                {
                    yield return null;
                }

                if (SceneManager.GetActiveScene().name != waitForScene) yield break;

                yield return null;
            }

            if (activeSlot > 0)
            {
                NotifyAutoSave(reason);
            }
        }

        private static string DescribeElevatorFailure(ElevatorTravelFailure failure)
        {
            return failure switch
            {
                ElevatorTravelFailure.Busy => LocalizationService.Get("elevator.failure.elevator_already_moving"),
                ElevatorTravelFailure.InsufficientEnergy =>
                    string.Format(LocalizationService.Get("elevator.failure.not_enough_elevator_power_required"), MineElevatorEnergyCost),
                ElevatorTravelFailure.BlockedExit => LocalizationService.Get("elevator.failure.destination_blocked"),
                ElevatorTravelFailure.SceneLoadFailed => LocalizationService.Get("elevator.failure.could_not_load_destination"),
                ElevatorTravelFailure.InvalidDestination => LocalizationService.Get("elevator.failure.invalid_elevator_destination"),
                _ => LocalizationService.Get("elevator.failure.elevator_unavailable")
            };
        }

        private void ActivateSlot(int slotId)
        {
            eventBinder?.Dispose();
            eventBinder = null;
            autoSave?.Dispose();
            activeSlot = slotId;
            autoSave = new AutoSaveCoordinator(saveService, CaptureContext, slotId);
            nextPeriodicSaveAt = Time.unscaledTime + periodicDirtySeconds;
        }

        private void PrepareSurfaceClaim()
        {
            if (boundState?.Progress?.CurrentObjectiveId != DemoObjectiveIds.TravelToSurface) return;
            var source = FindAnyObjectByType<DemoObjectiveView>(FindObjectsInactive.Include);
            if (source != null) surfaceClaim = source.TransferClaimPanel(transform);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Load() only schedules the scene. A continued save or a portal must
            // never count as an elevator trip, even if the last state was Arrived.
            if (mode == LoadSceneMode.Single && pendingElevatorScene != null)
            {
                bool arrived = scene.name == pendingElevatorScene && ElevatorState == ElevatorTravelState.Arrived;
                pendingElevatorScene = null;
                if (arrived)
                {
                    var signal = scene.name == SceneNames.SurfaceBase
                        ? DemoProgressSignal.SurfaceReachedByElevator
                        : DemoProgressSignal.MineReachedByElevator;
                    DemoObjectiveDirector.AdvancePersistedState(boundState, signal);
                }
                if ((!arrived || scene.name != SceneNames.SurfaceBase) && surfaceClaim != null)
                {
                    Destroy(surfaceClaim.gameObject);
                    surfaceClaim = null;
                }
            }

            if (scene.name == SceneNames.SurfaceBase
                && GameState.IsComplete(boundState))
            {
                // 지상 기지는 다음 탐사를 준비하는 안전 구역이므로 도착 즉시 완충한다.
                boundState.SetCurrentEnergy(boundState.Player.MaxEnergy);
            }

            if (scene.name == SceneNames.Integration)
            {
                explorationGuard.Complete();
            }

            var inMineResetSession = IsMineResetSessionScene(scene.name);
            if (inMineResetSession && activeSlot > 0)
            {
                if (mineResetClockOverlay != null)
                {
                    mineResetClockOverlay.EndDeparture();
                }

                EnsureMineResetClockOverlay();
                mineResetClockOverlay?.RefreshFromState();
            }
            else
            {
                mineResetClockOverlay?.SetSessionVisible(false);
            }

            if (!pendingInitialSave || scene.name != pendingInitialScene)
            {
                return;
            }

            pendingInitialSave = false;
            uiReady = true;
            lastSaveResult = SaveCurrent(AutoSaveReason.Manual);
            if (lastSaveResult.IsSuccess) Thumbnails.Delete(activeSlot);
        }

        private IEnumerator ContinueRoutine(
            int slotId,
            Action<ContinueResult> completed)
        {
            suppressContinueCapture = true;
            uiReady = false;
            if (!IsAllowedSlot(slotId))
            {
                CompleteContinue(
                    new ContinueResult(
                        ContinueStatus.LoadFailed,
                        new LoadResult(LoadStatus.InvalidSlot, slotId)),
                    completed);
                yield break;
            }

            var load = loadService.Load(slotId);
            if (!load.IsSuccess || load.State == null)
            {
                CompleteContinue(
                    new ContinueResult(ContinueStatus.LoadFailed, load),
                    completed);
                yield break;
            }

            if (!RestoreBState(load.State))
            {
                CompleteContinue(
                    new ContinueResult(ContinueStatus.StateRestoreFailed, load),
                    completed);
                yield break;
            }

            var previousSceneHandle = SceneManager.GetActiveScene().handle;
            if (!new UnitySceneLoader().Load(load.State.TargetSceneName))
            {
                CompleteContinue(
                    new ContinueResult(ContinueStatus.SceneLoadFailed, load),
                    completed);
                yield break;
            }

            const int maximumSceneWaitFrames = 300;
            var waitedFrames = 0;
            // LoadScene finishes on a later frame. A same-scene continue must not
            // restore the outgoing world's provider before its replacement loads.
            while ((SceneManager.GetActiveScene().name != load.State.TargetSceneName
                || SceneManager.GetActiveScene().handle == previousSceneHandle)
                && waitedFrames < maximumSceneWaitFrames)
            {
                waitedFrames++;
                yield return null;
            }

            if (SceneManager.GetActiveScene().name != load.State.TargetSceneName
                || SceneManager.GetActiveScene().handle == previousSceneHandle)
            {
                CompleteContinue(
                    new ContinueResult(ContinueStatus.SceneLoadFailed, load),
                    completed);
                yield break;
            }

            // 세이브 world로 캐시를 시드해 이후 Surface 저장·엘리베이터 왕복에 사용한다.
            mineWorldCache.Clear();
            mineWorldCache.SeedFromSave(load.State.World);

            if (ContinueService.RequiresWorldRestore(load.State.TargetSceneName))
            {
                if (!TryRestoreMineWorld(load.State.World, out var restoreReason))
                {
                    var status = restoreReason != null
                        && restoreReason.IndexOf("Provider", StringComparison.OrdinalIgnoreCase) >= 0
                            ? ContinueStatus.WorldProviderMissing
                            : restoreReason != null
                              && restoreReason.IndexOf("재계산", StringComparison.Ordinal) >= 0
                                ? ContinueStatus.RecalculationFailed
                                : ContinueStatus.WorldRestoreFailed;
                    CompleteContinue(new ContinueResult(status, load), completed);
                    yield break;
                }
            }
            else
            {
                // SurfaceBase 등 월드 복원 불필요 Scene은 게이트를 바로 통과 가능하게 둔다.
                NotifyIntegrationWorldRestored();
                NotifyIntegrationDerivedRecalculated();
            }

            if (ContinueService.RequiresWorldRestore(load.State.TargetSceneName)
                && load.State.ResumePosition != null)
            {
                var position = ResolvePlayerPosition();
                if (position == null || !position.TryRestorePlayerPosition(load.State.ResumePosition))
                {
                    CompleteContinue(new ContinueResult(ContinueStatus.PlayerPositionRestoreFailed, load), completed);
                    yield break;
                }
            }

            var persistence = new ScenePlayerPersistence();
            if (!ContinueService.TryRestoreHealth(load.State, persistence))
            {
                CompleteContinue(new ContinueResult(ContinueStatus.PlayerHealthRestoreFailed, load), completed);
                yield break;
            }

            if (!ContinueService.TryRestoreOxygen(load.State, persistence))
            {
                CompleteContinue(new ContinueResult(ContinueStatus.PlayerOxygenRestoreFailed, load), completed);
                yield break;
            }

            ActivateSlot(slotId);
            dirty = false;
            suppressContinueCapture = false;
            uiReady = true;
            CompleteContinue(
                new ContinueResult(ContinueStatus.Success, load),
                completed);
        }

        /// <summary>
        /// Integration Scene binder에 복원 단계 완료를 알린다.
        /// App→Integration 순환 참조 없이 IIntegrationRestoreListener로 탐색한다.
        /// </summary>
        private static void NotifyIntegrationWorldRestored()
        {
            var behaviours = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude);
            for (var i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] is IIntegrationRestoreListener listener)
                {
                    listener.NotifyWorldRestored();
                }
            }
        }

        private static IPlayerPositionPersistence ResolvePlayerPosition()
        {
            var scene = SceneManager.GetActiveScene();
            foreach (var behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude))
            {
                if (behaviour.gameObject.scene == scene && behaviour is IPlayerPositionPersistence position)
                    return position;
            }
            return null;
        }

        private sealed class ScenePlayerPersistence : IPlayerPositionPersistence, IPlayerOxygenPersistence, IPlayerHealthPersistence
        {
            public PlayerPositionSaveData CapturePlayerPosition() => ResolvePlayerPosition()?.CapturePlayerPosition();
            public bool TryRestorePlayerPosition(PlayerPositionSaveData position)
                => ResolvePlayerPosition()?.TryRestorePlayerPosition(position) == true;
            public float? CapturePlayerHealth() => (ResolvePlayerPosition() as IPlayerHealthPersistence)?.CapturePlayerHealth();
            public bool TryRestorePlayerHealth(float health)
                => (ResolvePlayerPosition() as IPlayerHealthPersistence)?.TryRestorePlayerHealth(health) == true;
            public float? CapturePlayerOxygen() => (ResolvePlayerPosition() as IPlayerOxygenPersistence)?.CapturePlayerOxygen();
            public bool TryRestorePlayerOxygen(float remaining)
                => (ResolvePlayerPosition() as IPlayerOxygenPersistence)?.TryRestorePlayerOxygen(remaining) == true;
        }

        private static void NotifyIntegrationDerivedRecalculated()
        {
            var behaviours = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude);
            for (var i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] is IIntegrationRestoreListener listener)
                {
                    listener.NotifyDerivedRecalculated();
                }
            }
        }

        private void CompleteContinue(
            ContinueResult result,
            Action<ContinueResult> completed)
        {
            lastContinueResult = result;
            completed?.Invoke(result);
        }

        private void BindStateDirtyEvents(GameState state)
        {
            if (state == null)
            {
                return;
            }

            boundState = state;
            state.EnergyChanged += OnPersistentStateChanged;
            state.CreditsChanged += OnPersistentStateChanged;
            state.InventoryChanged += OnPersistentStateChanged;
            state.DepthChanged += OnPersistentStateChanged;
            state.StructuralRiskChanged += OnPersistentStateChanged;
            state.GasExposureChanged += OnPersistentStateChanged;
            state.PlayerGenderChanged += OnPlayerGenderChanged;
        }

        private void UnbindStateDirtyEvents()
        {
            var state = boundState;
            if (state == null)
            {
                return;
            }

            state.EnergyChanged -= OnPersistentStateChanged;
            state.CreditsChanged -= OnPersistentStateChanged;
            state.InventoryChanged -= OnPersistentStateChanged;
            state.DepthChanged -= OnPersistentStateChanged;
            state.StructuralRiskChanged -= OnPersistentStateChanged;
            state.GasExposureChanged -= OnPersistentStateChanged;
            state.PlayerGenderChanged -= OnPlayerGenderChanged;
            boundState = null;
        }

        private void OnPersistentStateChanged<T>(T _)
        {
            dirty = true;
        }

        // 성별은 다음 저장에 남기고 플레이어·가이드 그림에 바로 알린다.
        private void OnPlayerGenderChanged(PlayerGender gender)
        {
            dirty = true;
            PlayerGenderPresentation.Set(gender);
        }

        private static bool IsAllowedSlot(int slotId)
        {
            return slotId >= SavePathPolicy.MinimumSlot
                && slotId <= SavePathPolicy.MaximumSlot;
        }

        private static string ResolveSaveRoot()
        {
#if UNITY_EDITOR || SUBTERRA_BUILD_DEVELOPMENT || SUBTERRA_BUILD_QA
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-subterra-save-root"
                    && !string.IsNullOrWhiteSpace(args[i + 1]))
                {
                    return Path.GetFullPath(args[i + 1]);
                }
            }
#endif
            return Application.persistentDataPath;
        }

#if UNITY_EDITOR || SUBTERRA_BUILD_DEVELOPMENT || SUBTERRA_BUILD_QA
        private IEnumerator RunDevelopmentSmokeCommand()
        {
            var command = GetCommandLineValue("-subterra-save-smoke");
            if (string.IsNullOrEmpty(command))
            {
                yield break;
            }

            var slotText = GetCommandLineValue("-subterra-save-slot");
            var slot = int.TryParse(slotText, out var parsed) ? parsed : 1;
            var success = false;
            if (command == "new")
            {
                // 스모크는 빈 슬롯 전제. 확인 플래그 true로 명시 덮어쓰기 경로를 허용한다.
                success = StartNewGame(slot, confirmOverwrite: true);
                var waitFrames = 0;
                while (success
                    && pendingInitialSave
                    && waitFrames < 300)
                {
                    waitFrames++;
                    yield return null;
                }

                success = success
                    && !pendingInitialSave
                    && lastSaveResult != null
                    && lastSaveResult.IsSuccess
                    && SceneManager.GetActiveScene().name == SceneNames.SurfaceBase;
                if (success)
                {
                    var state = GameBootstrapper.Instance.State;
                    state.SetGold(321);
                    state.SetDepth(12);
                    success = SaveCurrent().IsSuccess;
                }
            }
            else if (command == "continue")
            {
                ContinueResult result = null;
                var finished = false;
                BeginContinue(
                    slot,
                    value =>
                    {
                        result = value;
                        finished = true;
                    });
                var waitFrames = 0;
                while (!finished && waitFrames < 300)
                {
                    waitFrames++;
                    yield return null;
                }

                var state = GameBootstrapper.Instance?.State;
                success = finished
                    && result != null
                    && result.IsSuccess
                    && state != null
                    && state.Player.Gold == 321
                    && state.Run.Depth == 12;
            }

            yield return null;
            Application.Quit(success ? 0 : 2);
        }

        private static string GetCommandLineValue(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == name)
                {
                    return args[i + 1];
                }
            }

            return string.Empty;
        }
#endif
    }
}
