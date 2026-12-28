using SubTerra.App.Tutorial;
using SubTerra.App.UI.Tutorial;
using SubTerra.App.Audio;
using SubTerra.App.Core;
using SubTerra.App.Inventory;
using SubTerra.App.Save;
using SubTerra.App.State;
using SubTerra.App.UI.Economy;
using SubTerra.App.UI.MainMenu;
using SubTerra.App.UI.HUD;
using SubTerra.App.UI.Progression;
using SubTerra.App.UI.Inventory;
using SubTerra.App.UI.QuitConfirm;
using SubTerra.Shared;
using SubTerra.Shared.Audio;
using SubTerra.Shared.Localization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SubTerra.App.UI.SurfaceBase
{
    /// <summary>
    /// Surface Base Scene 조립.
    /// 판매·제작·업그레이드는 기존 Economy/Progression 바인더에 연결하고
    /// 목표·잠금·탐사 시작만 Surface Presenter가 담당한다.
    /// 탐사 단일 비행 가드는 SaveRuntimeController.TryStartExploration 한 경로만 사용한다.
    /// prompt-B 31-1/31-3: 설정·종료는 Main Menu와 동일 정책을 재사용한다.
    /// </summary>
    [DefaultExecutionOrder(-300)] // 종료 확인(-400) 다음, EventSystem의 Submit보다 먼저 처리한다.
    public sealed class SurfaceBaseBinder : MonoBehaviour
    {
        [SerializeField] private SurfaceBaseView view;
        [SerializeField] private EconomyPanelBinder economyBinder;
        [SerializeField] private ProgressionPanelBinder progressionBinder;
        [SerializeField] private InventoryPanelBinder inventoryBinder;

        private SurfaceBasePresenter presenter;
        private SettingsSession settings;
        private InventoryService boundInventory;
        private GameState boundCycleState;
        private DemoObjectiveView arrivalPanel;
        private QuestRewardService arrivalRewards;

        // Start runs after sceneLoaded has recorded the successful arrival.
        private void Start()
        {
            var runtime = SaveRuntimeController.Instance;
            if (runtime == null || view == null || boundCycleState == null) return;
            arrivalPanel = runtime.TakeSurfaceClaim();
            if (arrivalPanel == null) return;

            var canvas = view.GetComponentInParent<Canvas>();
            var holder = (RectTransform)arrivalPanel.transform;
            holder.SetParent(canvas != null ? canvas.rootCanvas.transform : view.transform, false);
            holder.anchorMin = Vector2.zero;
            holder.anchorMax = Vector2.one;
            holder.offsetMin = holder.offsetMax = Vector2.zero;
            holder.SetAsLastSibling();

            arrivalRewards = new QuestRewardService();
            arrivalRewards.Bind(boundInventory, boundCycleState);
            arrivalRewards.SyncFromProgress();
            if (arrivalRewards.PendingObjectiveId != DemoObjectiveIds.TravelToSurface) return;
            arrivalPanel.ClaimConfirmRequested += ConfirmArrival;
            RefreshArrival();
            arrivalPanel.SetClaimVisible(true);
        }

        private void RefreshArrival()
        {
            if (arrivalPanel != null && arrivalRewards?.PendingObjectiveId == DemoObjectiveIds.TravelToSurface)
                DemoObjectivePresenter.RenderClaimText(arrivalPanel, arrivalRewards.PendingObjectiveId, arrivalRewards.PendingReward);
        }

        private void ConfirmArrival()
        {
            if (arrivalRewards?.PendingObjectiveId != DemoObjectiveIds.TravelToSurface) return;
            arrivalPanel.ClaimConfirmRequested -= ConfirmArrival;
            arrivalPanel.SetClaimVisible(false);
            arrivalRewards.ClaimPending();
            SaveRuntimeController.Instance?.NotifyAutoSave(AutoSaveReason.SurfaceReturn);
        }

        private void OnDestroy()
        {
            if (arrivalPanel != null) arrivalPanel.ClaimConfirmRequested -= ConfirmArrival;
            arrivalRewards?.Unbind();
        }
        private bool mineResetBusy;
        private SurfaceBaseQuestPanel questPanel;

        public SurfaceBasePresenter Presenter => presenter;
        public bool IsBound => presenter != null;

        private void OnEnable()
        {
            questPanel = GetComponent<SurfaceBaseQuestPanel>();
            if (view == null)
            {
                view = GetComponent<SurfaceBaseView>();
            }

            var runtime = SaveRuntimeController.Instance;
            var bootstrap = GameBootstrapper.Instance;
            if (view == null || runtime == null || bootstrap == null)
            {
                return;
            }

            // 런타임이 Economy/Progression을 소유. Surface는 복제 트랜잭션을 만들지 않는다.
            runtime.EnsureGameplayServices();

            // Surface Base 진입 시 판매 게이트 허용. Binder 대입은 ISellGate setter만 사용.
            if (runtime.SellGate != null)
            {
                runtime.SellGate.IsSellAllowed = true;
            }

            if (economyBinder != null && runtime.Economy != null)
            {
                var state = bootstrap.State;
                var catalog = bootstrap.AssignedCatalog as SubTerra.App.Core.Data.GameDataCatalog;
                // inventory + GameState + optional catalog(아이콘)로 판매 목록/크레딧 배선.
                economyBinder.BindTo(
                    runtime.Economy,
                    runtime.Crafting,
                    runtime.InventoryService,
                    state,
                    catalog);
            }

            if (progressionBinder != null && runtime.Progression != null)
            {
                // 구매 성공 후 TryUnlockDeepZone에 넘길 완료 목표 수(GameState).
                var state = bootstrap.State;
                progressionBinder.BindTo(
                    runtime.Progression,
                    () => state != null && state.Progress != null
                        ? state.Progress.CompletedObjectives
                        : 0);
            }

            // 채굴·판매 후 보유량이 바뀌면 업그레이드 구매 가능 여부를 즉시 갱신한다.
            boundInventory = runtime.InventoryService;
            if (inventoryBinder != null) inventoryBinder.BindTo(boundInventory);
            if (boundInventory != null)
            {
                boundInventory.InventoryChanged += OnInventoryChangedForProgression;
            }

            presenter = new SurfaceBasePresenter(view);
            presenter.Bind(
                bootstrap.State,
                runtime.Progression,
                SaveRuntimeController.MineElevatorEnergyCost);
            boundCycleState = bootstrap.State;
            if (boundCycleState != null)
            {
                boundCycleState.MineResetCycleChanged += OnMineResetCycleChanged;
                boundCycleState.CreditsChanged += OnCreditsChanged;
                boundCycleState.InventoryChanged += OnCargoChanged;
            }

            var initialSettings = SettingsRuntimeApplier.LoadOrDefaults();
            SettingsRuntimeApplier.Apply(initialSettings, applyResolution: false);
            settings = new SettingsSession(initialSettings);
            view.SetSettingsVisible(false);
            view.SetMineResetConfirmVisible(false);
            view.SetMineResetBusy(false);
            view.SetUpgradeVisible(false);
            view.SetInventoryVisible(false);

            view.ExploreClicked += OnExploreClicked;
            view.UpgradeClicked += OnUpgradeClicked;
            view.UpgradeCloseClicked += OnUpgradeCloseClicked;
            view.InventoryClicked += OnInventoryClicked;
            view.InventoryCloseClicked += OnInventoryCloseClicked;
            view.SettingsClicked += OnSettingsClicked;
            view.QuitClicked += OnQuitClicked;
            view.SettingsApplyClicked += OnSettingsApply;
            view.SettingsCancelClicked += OnSettingsCancel;
            view.SettingsDefaultsClicked += OnSettingsDefaults;
            view.MasterVolumePreviewChanged += OnMasterVolumePreview;
            view.ResetMineClicked += OnResetMineClicked;
            view.ResetMineConfirmed += OnResetMineConfirmed;
            view.ResetMineCancelled += OnResetMineCancelled;

            LocalizationService.LanguageChanged += RefreshLanguage;
            RefreshLanguage();

            var tutorialHint = GetComponent<SurfaceTutorialHint>();
            if (tutorialHint == null) tutorialHint = gameObject.AddComponent<SurfaceTutorialHint>();
            tutorialHint.Bind(view, boundCycleState, IsTutorialHintBlocked);

            var dialogue = GetComponent<TutorialDialogueController>();
            if (dialogue == null) dialogue = gameObject.AddComponent<TutorialDialogueController>();
            dialogue.Bind(
                boundCycleState,
                null,
                () => !IsSurfaceWindowBlocking() && !runtime.IsTimedMineResetRunning
                    && runtime.ElevatorState != SubTerra.Shared.ElevatorTravelState.Moving,
                () => runtime.NotifyAutoSave(AutoSaveReason.TutorialDialogueSeen));
        }

        private bool IsTutorialHintBlocked() =>
            TutorialDialogueController.IsBlocking || IsSurfaceWindowBlocking();

        private bool IsSurfaceWindowBlocking() =>
            settings == null || settings.IsOpen || mineResetBusy
            || (arrivalPanel != null && arrivalPanel.ClaimActive)
            || (questPanel != null && questPanel.IsOpen)
            || view.IsUpgradeVisible || view.IsInventoryVisible || view.IsMineResetConfirmVisible;

        private void OnDisable()
        {
            LocalizationService.LanguageChanged -= RefreshLanguage;
            if (view != null)
            {
                view.ExploreClicked -= OnExploreClicked;
                view.UpgradeClicked -= OnUpgradeClicked;
                view.UpgradeCloseClicked -= OnUpgradeCloseClicked;
                view.InventoryClicked -= OnInventoryClicked;
                view.InventoryCloseClicked -= OnInventoryCloseClicked;
                view.SetUpgradeVisible(false);
                view.SetInventoryVisible(false);
                view.SettingsClicked -= OnSettingsClicked;
                view.QuitClicked -= OnQuitClicked;
                view.SettingsApplyClicked -= OnSettingsApply;
                view.SettingsCancelClicked -= OnSettingsCancel;
                view.SettingsDefaultsClicked -= OnSettingsDefaults;
                view.MasterVolumePreviewChanged -= OnMasterVolumePreview;
                view.ResetMineClicked -= OnResetMineClicked;
                view.ResetMineConfirmed -= OnResetMineConfirmed;
                view.ResetMineCancelled -= OnResetMineCancelled;
                view.SetSettingsVisible(false);
                view.SetMineResetConfirmVisible(false);
                view.SetMineResetBusy(false);
            }

            if (boundCycleState != null)
            {
                boundCycleState.MineResetCycleChanged -= OnMineResetCycleChanged;
                boundCycleState.CreditsChanged -= OnCreditsChanged;
                boundCycleState.InventoryChanged -= OnCargoChanged;
                boundCycleState = null;
            }

            if (presenter != null)
            {
                presenter.Dispose();
                presenter = null;
            }

            settings = null;
            if (inventoryBinder != null) inventoryBinder.BindTo(null);
            mineResetBusy = false;
            if (boundInventory != null)
            {
                boundInventory.InventoryChanged -= OnInventoryChangedForProgression;
                boundInventory = null;
            }

            // Surface 이탈 시 판매 게이트 차단.
            var runtimeOnDisable = SaveRuntimeController.Instance;
            if (runtimeOnDisable?.SellGate != null)
            {
                runtimeOnDisable.SellGate.IsSellAllowed = false;
            }

            economyBinder?.Unbind();
            if (progressionBinder != null) progressionBinder.Unbind();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (settings == null || view == null || keyboard == null) return;
            bool submit = keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame;
            if (submit) UiKeyboardSubmitGuard.ClearShortcutSelection(view.ExploreButton);
            if (UiPauseGate.IsDebugTerminalOpen) return;
            // 종료 확인 창이 ESC를 먼저 받고, 같은 프레임의 다른 단축키를 막는다.
            if (QuitConfirmFlow.IsBlockingInput) return;
            // B-230: 대화 중 Esc·단축키는 대화창만 받는다.
            if (TutorialDialogueController.IsBlocking) return;
            if (arrivalPanel != null && arrivalPanel.ClaimActive)
            {
                if (keyboard.escapeKey.wasPressedThisFrame)
                    arrivalPanel.TryCloseClaimPopup(PopupWindowSorting.FindTop(IsSurfaceWindowVisible));
                return;
            }
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (settings.IsOpen)
                {
                    if (!view.TryCloseControlSchemePanel()) OnSettingsCancel();
                }
                else if (!TryCloseSurfaceWindow() && CanOpenSettingsFromEscape()) OnSettingsClicked();
                return;
            }
            if (UiKeyboardSubmitGuard.IsEditingText()) return;
            if (keyboard.iKey.wasPressedThisFrame) { ToggleInventory(); return; }
            if (keyboard.uKey.wasPressedThisFrame) { ToggleUpgrade(); return; }
            if (!UiPauseGate.IsHeld && keyboard.oKey.wasPressedThisFrame) { OnQuitClicked(); return; }
            if (submit) TryStartExplorationFromKeyboard();
        }

        private bool CanStartExploration() => presenter != null && settings != null && view != null
            && !UiPauseGate.IsInputBlocked && !UiPauseGate.IsDebugTerminalOpen
            && !QuitConfirmFlow.IsBlockingInput && !TutorialDialogueController.IsBlocking
            && !(arrivalPanel != null && arrivalPanel.ClaimActive)
            && !settings.IsOpen && !mineResetBusy && !view.IsMineResetConfirmVisible
            && !view.IsSecondaryClosing && !view.IsInventoryVisible && !view.IsUpgradeVisible
            && !(questPanel != null && questPanel.IsOpen)
            && !(economyBinder != null && economyBinder.IsModalVisible)
            && PopupWindowSorting.FindTop(IsSurfaceWindowVisible) == null;

        private void TryStartExplorationFromKeyboard()
        {
            if (!CanStartExploration()) return;
            UiKeyboardSubmitGuard.TrySubmitShortcut(view.ExploreButton);
        }

        private bool TryCloseSurfaceWindow()
        {
            var topWindow = PopupWindowSorting.FindTop(canvas =>
                !view.ContainsInventoryWindow(canvas) && IsSurfaceWindowVisible(canvas));
            if (topWindow != null)
            {
                if (questPanel != null && questPanel.TryCloseTopWindow(topWindow)) return true;
                var deepZone = topWindow.GetComponent<DeepZoneUnlockPopupEscClose>();
                if (deepZone != null) { deepZone.Close(); return true; }
                var clock = topWindow.GetComponentInParent<MineResetClockOverlay>();
                if (clock != null && clock.TryClosePopup(topWindow)) return true;
                if (view.IsTopMineResetConfirmWindow(topWindow))
                { OnResetMineCancelled(); return true; }
                if (view.IsTopUpgradeWindow(topWindow))
                { OnUpgradeCloseClicked(); return true; }
                if (economyBinder != null && economyBinder.IsTopWindow(topWindow))
                { economyBinder.CloseModal(); return true; }
                return false;
            }
            var progressionView = progressionBinder != null
                ? progressionBinder.GetComponentInChildren<ProgressionPanelView>(true) : null;
            if (progressionView != null && progressionView.TryHideDeepZoneUnlockPopup()) return true;
            if (view.IsMineResetConfirmVisible) { OnResetMineCancelled(); return true; }
            if (view.IsUpgradeVisible) { OnUpgradeCloseClicked(); return true; }
            if (economyBinder != null && economyBinder.IsModalVisible) { economyBinder.CloseModal(); return true; }
            return false;
        }

        private static Canvas TopSurfaceWindow()
        {
            var top = PopupWindowSorting.Top;
            while (top != null)
            {
                if (IsSurfaceWindowVisible(top)) return top;
                PopupWindowSorting.Remove(top);
                top = PopupWindowSorting.Top;
            }
            return null;
        }

        private static bool IsSurfaceWindowVisible(Canvas window)
        {
            // 이전 판매 카드처럼 활성 오브젝트를 투명하게 숨기는 창은 모달이 아니다.
            var group = window.GetComponentInParent<CanvasGroup>();
            return group == null || group.alpha > 0f || group.blocksRaycasts;
        }

        private void OnInventoryChangedForProgression(InventorySnapshot _)
        {
            progressionBinder?.Presenter?.Refresh();
            // 판매 후 귀환 요약(미정산 가치 등)도 같이 갱신.
            presenter?.RefreshReadModel();
        }

        public bool HasRequiredReferences()
        {
            return view != null && view.HasRequiredReferences();
        }

        private void OnCreditsChanged(int _) => RefreshResources();
        private void OnCargoChanged(InventoryReadModel _) => RefreshResources();

        private void RefreshResources()
        {
            if (view != null && boundCycleState != null)
                view.SetResources(boundCycleState.Player.Cargo, boundCycleState.Player.Gold);
        }

        private void RefreshLanguage()
        {
            RefreshArrival();
            view?.RefreshBaseLabels();
            // B-219: 적용 직후 닫히는 중인 설정 창도 새 언어로 다시 그린다.
            if (view != null) view.RefreshSettingsLanguagePreview();
            RefreshResources();
            presenter?.RefreshReadModel();
            RefreshMineResetFeeLabel();
        }

        private void OnUpgradeClicked()
        {
            if (view == null || progressionBinder == null || !CanOpenSecondaryWindow()
                || view.IsInventoryVisible || view.IsSecondaryClosing && !view.ContainsUpgradeWindow(TopSurfaceWindow())) return;
            // B-167: 업그레이드 버튼(과 이후 U키 #249)은 이 함수 하나로 연다. 연출은 열기 요청에서만 시작한다.
            view.RequestUpgradeOpen();
            if (progressionBinder.Presenter != null) progressionBinder.Presenter.Refresh();
        }

        // ESC·U·창 X 버튼이 함께 쓰는 닫기 경로.
        private void OnUpgradeCloseClicked()
        {
            if (view != null) view.RequestUpgradeClose();
        }

        private bool CanOpenSecondaryWindow()
        {
            if (settings == null || settings.IsOpen || view == null || mineResetBusy || view.IsMineResetConfirmVisible
                || (questPanel != null && questPanel.IsOpen)
                || (economyBinder != null && economyBinder.IsModalVisible)) return false;
            var top = TopSurfaceWindow();
            return top == null || view.ContainsInventoryWindow(top) || view.ContainsUpgradeWindow(top);
        }

        public void ToggleUpgrade()
        {
            if (view == null) return;
            if (view.IsUpgradeVisible) OnUpgradeCloseClicked();
            else OnUpgradeClicked();
        }

        public void ToggleInventory()
        {
            if (view == null || inventoryBinder == null) return;
            if (view.IsInventoryVisible) { OnInventoryCloseClicked(); return; }
            if (!CanOpenSecondaryWindow() || view.IsUpgradeVisible
                || view.IsSecondaryClosing && !view.ContainsInventoryWindow(TopSurfaceWindow())) return;
            view.SetInventoryVisible(true);
        }

        private void OnInventoryClicked() => ToggleInventory();
        private void OnInventoryCloseClicked() { if (view != null) view.SetInventoryVisible(false); }

        private void OnExploreClicked()
        {
            if (!CanStartExploration()) return;

            // 단일 진입점: 런타임 가드+Scene 로드 결과만 Presenter에 전달한다.
            // Presenter가 자체 가드로 선점 성공 처리하지 않는다.
            presenter.RequestExplorationStart(TryStartExplorationViaRuntime);
        }

        private static bool CanOpenSettingsFromEscape()
        {
#if UNITY_EDITOR || SUBTERRA_BUILD_DEVELOPMENT
            if (SubTerra.App.UI.UiPauseGate.IsHeldBy(
                    SaveRuntimeController.DebugTerminalPauseOwner))
            {
                return false;
            }
#endif
            return true;
        }

        private void OnSettingsClicked()
        {
            if (settings == null || view == null)
            {
                return;
            }

            settings.Open();
            view.SetSettingsDraft(settings.Draft);
            view.SetSettingsVisible(true);
            view.RaiseSettingsAbovePopups();
        }

        private void OnSettingsApply()
        {
            if (settings == null || view == null)
            {
                return;
            }

            var draft = view.ReadSettingsDraft(settings.Draft);
            view.PlaySettingsApplySound();
            settings.Draft.CopyFrom(draft);
            settings.Apply();
            SettingsRuntimeApplier.Apply(settings.Applied, applyResolution: true);
            view.SetSettingsVisible(false);
        }

        private void OnSettingsCancel()
        {
            if (settings == null || view == null)
            {
                return;
            }

            settings.Cancel();
            view.SetSettingsVisible(false);
            SettingsRuntimeApplier.RestoreAppliedVolume(settings.Applied);
        }

        private void OnSettingsDefaults()
        {
            if (settings == null || view == null)
            {
                return;
            }

            settings.ResetDefaults();
            view.SetSettingsDraft(settings.Draft);
        }

        private void OnMasterVolumePreview(float volume)
        {
            SettingsRuntimeApplier.PreviewMasterVolume(volume);
        }

        private void OnResetMineClicked()
        {
            if (presenter == null || view == null)
            {
                return;
            }

            var runtime = SaveRuntimeController.Instance;
            if (mineResetBusy || runtime == null
                || runtime.ActiveSlot == 0
                || runtime.IsSaveInProgress
                || runtime.ExplorationGuard.IsInFlight
                || runtime.ElevatorState == ElevatorTravelState.Calling
                || runtime.ElevatorState == ElevatorTravelState.Moving
                || (settings != null && settings.IsOpen)
                || view.IsUpgradeVisible
                || (economyBinder != null && economyBinder.IsModalVisible))
            {
                SfxPlayer.Play(SfxId.UiCancelFail);
                view.SetMessage(LocalizationService.Get("mine_reset.fail.busy"));
                return;
            }

            // 골드가 모자라도 팝업은 열어 부족분을 보여 준다. 실행은 팝업의 버튼 비활성과 MineResetService 검사가 막는다.
            presenter.TryGetMineResetQuote(out var currentGold, out _, out var feeGold);
            view.SetMessage(string.Empty);
            view.SetMineResetConfirmVisible(true, currentGold, feeGold);
        }

        private void OnResetMineConfirmed()
        {
            if (mineResetBusy || view == null || !view.IsMineResetConfirmVisible)
            {
                return;
            }

            if ((settings != null && settings.IsOpen) || view.IsUpgradeVisible
                || (economyBinder != null && economyBinder.IsModalVisible))
            {
                SfxPlayer.Play(SfxId.UiCancelFail);
                view.SetMessage(LocalizationService.Get("mine_reset.fail.busy"));
                return;
            }

            // 골드 부족 상태에서는 버튼이 꺼져 있지만, 다른 입력 경로로도 차감 시도가 가지 않게 한 번 더 막는다.
            if (presenter != null && !presenter.TryGetMineResetQuote(out _, out _, out _))
            {
                SfxPlayer.Play(SfxId.UiCancelFail);
                return;
            }

            var runtime = SaveRuntimeController.Instance;
            var reason = string.Empty;
            var feeGold = presenter != null && presenter.TryGetMineResetQuote(out _, out _, out var quotedFee)
                ? quotedFee
                : MineResetService.GetFeeGold(GameBootstrapper.Instance?.State);
            mineResetBusy = true;
            view.SetMineResetBusy(true);
            try
            {
                if (runtime == null || !runtime.TryResetMine(out reason))
                {
                    var key = string.IsNullOrEmpty(reason)
                        ? "mine_reset.fail.busy"
                        : reason;
                    var message = LocalizationService.Get(key);
                    if (key == "mine_reset.fail.gold")
                    {
                        var gold = GameBootstrapper.Instance?.State?.Player?.Gold ?? 0;
                        message = string.Format(message, feeGold, gold);
                    }

                    SfxPlayer.Play(SfxId.UiCancelFail);
                    view.SetMessage(message);
                    return;
                }

                SfxPlayer.Play(SfxId.UiConfirm);
                view.SetMessage(string.Format(
                    LocalizationService.Get("mine_reset.success"),
                    feeGold));
                RefreshMineResetFeeLabel();
            }
            finally
            {
                view.SetMineResetConfirmVisible(false);
                view.SetMineResetBusy(false);
                mineResetBusy = false;
            }
        }

        private void OnResetMineCancelled()
        {
            if (mineResetBusy || view == null)
            {
                return;
            }

            SfxPlayer.Play(SfxId.UiClick);
            view.SetMineResetConfirmVisible(false);
        }

        private void OnMineResetCycleChanged()
        {
            RefreshMineResetFeeLabel();
        }

        private void RefreshMineResetFeeLabel()
        {
            if (view == null)
            {
                return;
            }

            view.SetMineResetButtonFee(
                MineResetService.GetFeeGold(GameBootstrapper.Instance?.State));
        }

        private string pendingQuitMessage;

        private void OnQuitClicked()
        {
            var runtime = SaveRuntimeController.Instance;
            if (runtime == null)
            {
                return;
            }

            // B-170: 바로 끄지 않고 종료 확인 창을 띄운다. 설정 창이 열려 있으면 무시한다.
            var result = QuitConfirmFlow.Request(true, null, settings != null && settings.IsOpen);
            if (result == QuitRequestResult.DeferredWhileSaving)
            {
                pendingQuitMessage = LocalizationService.Get("main_menu.quit_blocked");
                view.SetMessage(pendingQuitMessage);
            }
            else if (result == QuitRequestResult.Shown && pendingQuitMessage != null)
            {
                if (view.CurrentMessage == pendingQuitMessage)
                {
                    view.SetMessage(string.Empty);
                }
                pendingQuitMessage = null;
            }
        }

        /// <summary>
        /// 런타임 TryStartExploration만 호출. 실패 시 reason을 그대로 돌려 실패 UI를 연다.
        /// </summary>
        private (bool success, string reason) TryStartExplorationViaRuntime()
        {
            var runtime = SaveRuntimeController.Instance;
            if (runtime == null)
            {
                return (false, string.Empty);
            }

            // 유효 슬롯·State 없거나 로드 실패 시 광산 Scene에 들어가지 않는다.
            if (!runtime.TryStartExploration(out var reason))
            {
                return (false, reason);
            }

            // B-164: 탐사 시작 버튼에는 확인음이 붙어 있지 않다. 지상에는 승강 칸이 없어 승강 루프는 없다.
            SfxPlayer.Play(SfxId.UiConfirm);
            SfxPlayer.Play(SfxId.ElevatorDoor);
            return (true, string.Empty);
        }
    }
}
