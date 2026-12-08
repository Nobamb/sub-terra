using System;
using System.Globalization;
using SubTerra.App.Audio;
using SubTerra.App.Core;
using SubTerra.App.Save;
using SubTerra.App.Tutorial;
using SubTerra.App.UI.MainMenu;
using SubTerra.App.UI.Inventory;
using SubTerra.Shared.Audio;
using SubTerra.Shared.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SubTerra.App.UI.SurfaceBase
{
    /// <summary>
    /// Surface Base 표시. 경제 수치는 Economy/Progression 패널이 담당한다.
    /// prompt-B 31-1/31-3: 설정(음량·해상도·진동 억제·언어)과 종료를 제공한다.
    /// </summary>
    public sealed class SurfaceBaseView : MonoBehaviour, ISurfaceBaseView
    {
        [SerializeField] private TMP_Text goalsText;
        [SerializeField] private TMP_Text energyText;
        [SerializeField] private TMP_Text deepZoneText;
        [SerializeField] private TMP_Text recentRunText;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private Button exploreButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private TMP_Text cargoText;
        [SerializeField] private TMP_Text goldText;
        [SerializeField] private Button upgradeButton;
        [SerializeField] private Button upgradeCloseButton;
        [SerializeField] private GameObject upgradeRoot;
        [SerializeField] private RectTransform upgradeCard;
        [SerializeField] private Button inventoryButton;
        [SerializeField] private GameObject inventoryRoot;
        [SerializeField] private InventoryPanelView inventoryPanel;
        private bool inventoryVisible;

        private UpgradeWindowMotion upgradeMotion;

        // 닫힘 요청과 루트 비활성화 사이에도 다른 창이 겹쳐 열리지 않도록 구분한다.
        public bool IsUpgradeVisible => upgradeRoot != null && upgradeRoot.activeSelf
            && (upgradeMotion == null || !upgradeMotion.IsClosing);
        public bool IsInventoryVisible => inventoryVisible && inventoryRoot != null && inventoryRoot.activeSelf;
        public bool IsSecondaryClosing => (upgradeMotion != null && upgradeMotion.IsClosing)
            || (inventoryRoot != null && inventoryRoot.activeSelf && !inventoryVisible);
        public InventoryPanelView InventoryPanel => inventoryPanel;
        public bool ContainsInventoryWindow(Canvas canvas) => inventoryRoot != null && PopupWindowSorting.Contains(canvas, inventoryRoot);
        public bool ContainsUpgradeWindow(Canvas canvas) => upgradeRoot != null && PopupWindowSorting.Contains(canvas, upgradeRoot);
        public bool IsTopUpgradeWindow(Canvas canvas) =>
            IsUpgradeVisible && PopupWindowSorting.Contains(canvas, upgradeRoot);
        public event Action UpgradeClicked;
        public event Action UpgradeCloseClicked;
        public event Action InventoryClicked;
        public event Action InventoryCloseClicked;

        /// <summary>B-167 열기·닫기 연출. upgradeRoot가 없으면 null.</summary>
        public UpgradeWindowMotion UpgradeMotion => EnsureUpgradeMotion();

        public void SetResources(float cargo, int gold)
        {
            if (cargoText != null) cargoText.text = LocalizationService.Text("화물 ", "Cargo ") + cargo.ToString("0.##");
            if (goldText != null) goldText.text = LocalizationService.Text("골드 ", "Gold ") + "<color=#FFE66B>" + gold + "G</color>";
        }

        /// <summary>업그레이드 버튼과 U 키에서 쓰는 열기 경로. 자물쇠가 부서지며 창이 펼쳐진다.</summary>
        public void RequestUpgradeOpen()
        {
            var motion = EnsureUpgradeMotion();
            if (motion == null) return;
            if (motion.IsOpening || motion.IsSettled) return;
            ShowUpgradeRoot();
            motion.BeginOpen();
        }

        /// <summary>함께 쓰는 닫기 경로. 루트 비활성화는 닫기 연출이 끝난 뒤.</summary>
        public void RequestUpgradeClose()
        {
            var motion = EnsureUpgradeMotion();
            if (motion == null || !IsUpgradeVisible) return;
            motion.BeginClose(HideUpgradeRoot);
        }

        /// <summary>연출 없이 즉시 켜고 끈다(설정 창 강제 숨김·Bind·OnDisable·기존 검사). 진행 중 연출은 끝 상태로 정리한다.</summary>
        public void SetUpgradeVisible(bool visible)
        {
            if (upgradeRoot == null) return;
            var motion = EnsureUpgradeMotion();
            if (!visible)
            {
                if (motion != null) motion.CompleteImmediately(false);
                HideUpgradeRoot();
                return;
            }

            ShowUpgradeRoot();
            if (motion != null) motion.CompleteImmediately(true);
        }

        private UpgradeWindowMotion EnsureUpgradeMotion()
        {
            if (upgradeMotion != null || upgradeRoot == null) return upgradeMotion;
            upgradeMotion = upgradeRoot.GetComponent<UpgradeWindowMotion>();
            if (upgradeMotion == null) upgradeMotion = upgradeRoot.AddComponent<UpgradeWindowMotion>();
            // B-169: 자물쇠 연출 훅에 소리를 한 번만 붙인다(광산 PanelToggleController와 같은 연결).
            UpgradeWindowMotionSfx.Attach(upgradeMotion);
            return upgradeMotion;
        }

        private void HideUpgradeRoot()
        {
            if (upgradeRoot == null) return;
            PopupWindowSorting.Remove(upgradeRoot.GetComponent<Canvas>());
            if (upgradeCard != null) PopupWindowSorting.Remove(upgradeCard.GetComponent<Canvas>());
            upgradeRoot.SetActive(false);
        }

        private void ShowUpgradeRoot()
        {
            if (upgradeRoot == null) return;
            var dimmer = upgradeRoot.GetComponent<Canvas>();
            upgradeRoot.SetActive(true);
            upgradeRoot.transform.SetAsLastSibling();
            // 딤 이미지가 카드 캔버스보다 앞에 있으면 반투명 검은 막이 업그레이드 클릭을 전부 삼킨다.
            var card = upgradeRoot.GetComponentInChildren<PopupWindowDrag>(true);
            var cardCanvas = card != null ? card.GetComponent<Canvas>() : null;
            if (cardCanvas != null && cardCanvas != dimmer)
            {
                PopupWindowSorting.BringToFront(dimmer);
                PopupWindowSorting.BringToFront(cardCanvas);
            }
            else
            {
                PopupWindowSorting.BringToFront(dimmer);
            }
        }

        public void SetInventoryVisible(bool visible)
        {
            if (inventoryRoot == null || inventoryPanel == null) return;
            bool wasVisible = IsInventoryVisible;
            inventoryVisible = visible;
            if (!visible)
            {
                TerminalWindowOpenMotion.Close(inventoryPanel.gameObject, HideInventoryImmediately);
                return;
            }
            inventoryRoot.SetActive(true);
            inventoryRoot.transform.SetAsLastSibling();
            inventoryPanel.SetVisible(true);
            PopupWindowSorting.BringToFront(inventoryRoot.GetComponent<Canvas>());
            PopupWindowSorting.BringToFront(inventoryPanel.GetComponent<Canvas>());
            if (!wasVisible) TerminalWindowOpenMotion.Open(inventoryPanel.gameObject);
        }

        private void HideInventoryImmediately()
        {
            if (inventoryRoot == null) return;
            PopupWindowSorting.Remove(inventoryRoot.GetComponent<Canvas>());
            if (inventoryPanel != null) PopupWindowSorting.Remove(inventoryPanel.GetComponent<Canvas>());
            inventoryRoot.SetActive(false);
        }

        [Header("Mine reset")]
        [SerializeField] private Button resetMineButton;
        [SerializeField] private TMP_Text resetMineFeeText;
        [SerializeField] private GameObject resetMineConfirmRoot;
        [SerializeField] private TMP_Text resetMineConfirmTitleText;
        [SerializeField] private TMP_Text resetMineConfirmBodyText;
        [SerializeField] private Button resetMineConfirmYesButton;
        [SerializeField] private Button resetMineConfirmNoButton;
        [SerializeField] private TMP_Text resetMineConfirmCostText;
        [SerializeField] private TMP_Text resetMineConfirmBalanceText;
        [SerializeField] private TMP_Text[] resetMineConfirmRowTitleTexts;
        [SerializeField] private TMP_Text[] resetMineConfirmRowDescTexts;
        // 실행 버튼의 청록 강조·호버 오버레이. 골드 부족 시 함께 끈다.
        [SerializeField] private GameObject resetMineConfirmAccentRoot;
        // 등장(TV 켜짐)·유지 발광·닫기 연출. 없으면 즉시 켜고 끈다.
        [SerializeField] private MineResetPopupMotion resetMineConfirmMotion;
        private bool mineResetBusy;
        private bool mineResetAffordable = true;

        [Header("Settings")]
        [SerializeField] private GameObject settingsRoot;
        private ControlSchemePanel controlSchemePanel;

        public bool TryCloseControlSchemePanel() => controlSchemePanel != null && controlSchemePanel.Close();
        // 닫히는 연출 중에는 이미 닫힌 것으로 본다. 실행 버튼 연타가 두 번째 차감으로 이어지지 않는다.
        public bool IsMineResetConfirmVisible => resetMineConfirmRoot != null && resetMineConfirmRoot.activeSelf
            && (resetMineConfirmMotion == null || !resetMineConfirmMotion.IsClosing);
        public bool IsTopMineResetConfirmWindow(Canvas canvas) =>
            IsMineResetConfirmVisible && PopupWindowSorting.Contains(canvas, resetMineConfirmRoot);
        [SerializeField] private Slider masterVolumeSlider;
        [SerializeField] private TMP_Text masterVolumeLabel;
        [SerializeField] private Toggle reduceMotionToggle;
        [SerializeField] private TMP_Text reduceMotionLabel;
        [SerializeField] private TMP_Text resolutionLabel;
        [SerializeField] private Button resolutionPrevButton;
        [SerializeField] private Button resolutionNextButton;
        // 해상도 드롭다운(프리셋). 있으면 prev/next 버튼을 대체한다.
        [SerializeField] private TMP_Dropdown resolutionDropdown;
        [SerializeField] private TMP_Text languageLabel;
        [SerializeField] private Button languageCycleButton;
        // prompt-B 33-1: 언어 드롭다운(한국어 기본, 영어 선택).
        [SerializeField] private TMP_Dropdown languageDropdown;
        // prompt-B 33-2: 프레임 설정 드롭다운.
        [SerializeField] private TMP_Text frameRateLabel;
        [SerializeField] private TMP_Dropdown frameRateDropdown;
        [SerializeField] private TMP_Text bgmHintLabel;
        [SerializeField] private Button settingsApplyButton;
        [SerializeField] private Button settingsCancelButton;
        [SerializeField] private Button settingsDefaultsButton;

        // 구 버전 Prefab 호환(비활성 유지). 더 이상 사용하지 않는다.
        [SerializeField] private Button refreshButton;

        private int draftResolutionWidth = 1920;
        private int draftResolutionHeight = 1080;
        private bool draftResolutionAutomatic = true;
        private string draftLanguageCode = GameLanguageCodes.Korean;
        private FrameRateMode draftFrameRate = FrameRateMode.Auto;

        public event Action ExploreClicked;
        public event Action SettingsClicked;
        public event Action QuitClicked;
        public event Action SettingsApplyClicked;
        public event Action SettingsCancelClicked;
        public event Action SettingsDefaultsClicked;
        public event Action<float> MasterVolumePreviewChanged;
        public event Action ResetMineClicked;
        public event Action ResetMineConfirmed;
        public event Action ResetMineCancelled;

        private void OnEnable()
        {
            RefreshBaseLabels();
            if (upgradeButton != null) upgradeButton.onClick.AddListener(OnUpgrade);
            if (upgradeCloseButton != null) upgradeCloseButton.onClick.AddListener(OnUpgradeClose);
            if (inventoryButton != null) inventoryButton.onClick.AddListener(OnInventory);
            if (inventoryPanel != null && inventoryPanel.CloseButton != null)
                inventoryPanel.CloseButton.onClick.AddListener(OnInventoryClose);
            exploreButton?.onClick.AddListener(OnExplore);
            settingsButton?.onClick.AddListener(OnSettings);
            quitButton?.onClick.AddListener(OnQuit);
            settingsApplyButton?.onClick.AddListener(OnSettingsApply);
            settingsCancelButton?.onClick.RemoveListener(OnSettingsCancel);
            settingsCancelButton?.onClick.AddListener(OnSettingsCancel);
            settingsDefaultsButton?.onClick.AddListener(OnSettingsDefaults);
            resetMineButton?.onClick.AddListener(OnResetMine);
            resetMineConfirmYesButton?.onClick.RemoveListener(OnResetMineConfirm);
            resetMineConfirmYesButton?.onClick.AddListener(OnResetMineConfirm);
            resetMineConfirmNoButton?.onClick.RemoveListener(OnResetMineCancel);
            resetMineConfirmNoButton?.onClick.AddListener(OnResetMineCancel);
            // 클릭 소리는 창 열림·바인더 결과음이 맡아 호버만 붙인다. 골드 부족으로 꺼진 실행 버튼은 지금처럼 무음.
            UiSfx.Attach(resetMineButton, SfxId.None, hover: true);
            UiSfx.Attach(upgradeButton, SfxId.None, hover: true);
            UiSfx.Attach(settingsButton, SfxId.None, hover: true);
            UiSfx.Attach(inventoryButton, SfxId.None, hover: true);
            UiSfx.Attach(exploreButton, SfxId.None, hover: true);
            UiSfx.Attach(resetMineConfirmYesButton, SfxId.None, hover: true, failWhenDisabled: false);
            UiSfx.Attach(resetMineConfirmNoButton, SfxId.None, hover: true);
            // B-170: 종료 확인 창 등장음이 클릭음을 대신한다.
            UiSfx.Attach(quitButton, SfxId.None, hover: true);
            resolutionPrevButton?.onClick.AddListener(OnResolutionPrev);
            resolutionNextButton?.onClick.AddListener(OnResolutionNext);
            languageCycleButton?.onClick.AddListener(OnLanguageCycle);
            if (resolutionDropdown != null)
            {
                resolutionDropdown.onValueChanged.AddListener(OnResolutionDropdownChanged);
                // 드롭다운이 있으면 구 prev/next 사이클 버튼 숨김.
                if (resolutionPrevButton != null)
                {
                    resolutionPrevButton.gameObject.SetActive(false);
                }

                if (resolutionNextButton != null)
                {
                    resolutionNextButton.gameObject.SetActive(false);
                }
            }

            if (languageDropdown != null)
            {
                languageDropdown.onValueChanged.AddListener(OnLanguageDropdownChanged);
            }

            if (frameRateDropdown != null)
            {
                frameRateDropdown.onValueChanged.AddListener(OnFrameRateDropdownChanged);
            }

            if (masterVolumeSlider != null)
            {
                masterVolumeSlider.onValueChanged.AddListener(OnMasterVolumeChanged);
            }

            // 남아 있는 새로고침 버튼은 숨긴다.
            if (refreshButton != null)
            {
                refreshButton.gameObject.SetActive(false);
            }
        }

        private void OnDisable()
        {
            if (upgradeButton != null) upgradeButton.onClick.RemoveListener(OnUpgrade);
            if (upgradeCloseButton != null) upgradeCloseButton.onClick.RemoveListener(OnUpgradeClose);
            if (inventoryButton != null) inventoryButton.onClick.RemoveListener(OnInventory);
            if (inventoryPanel != null && inventoryPanel.CloseButton != null)
                inventoryPanel.CloseButton.onClick.RemoveListener(OnInventoryClose);
            exploreButton?.onClick.RemoveListener(OnExplore);
            settingsButton?.onClick.RemoveListener(OnSettings);
            quitButton?.onClick.RemoveListener(OnQuit);
            settingsApplyButton?.onClick.RemoveListener(OnSettingsApply);
            settingsCancelButton?.onClick.RemoveListener(OnSettingsCancel);
            settingsDefaultsButton?.onClick.RemoveListener(OnSettingsDefaults);
            resetMineButton?.onClick.RemoveListener(OnResetMine);
            resetMineConfirmYesButton?.onClick.RemoveListener(OnResetMineConfirm);
            resetMineConfirmNoButton?.onClick.RemoveListener(OnResetMineCancel);
            resolutionPrevButton?.onClick.RemoveListener(OnResolutionPrev);
            resolutionNextButton?.onClick.RemoveListener(OnResolutionNext);
            languageCycleButton?.onClick.RemoveListener(OnLanguageCycle);
            if (resolutionDropdown != null)
            {
                resolutionDropdown.onValueChanged.RemoveListener(OnResolutionDropdownChanged);
            }

            if (languageDropdown != null)
            {
                languageDropdown.onValueChanged.RemoveListener(OnLanguageDropdownChanged);
            }

            if (frameRateDropdown != null)
            {
                frameRateDropdown.onValueChanged.RemoveListener(OnFrameRateDropdownChanged);
            }

            if (masterVolumeSlider != null)
            {
                masterVolumeSlider.onValueChanged.RemoveListener(OnMasterVolumeChanged);
            }
        }

        public void RefreshBaseLabels()
        {
            SetButtonLabel(settingsButton, LocalizationService.Get("main_menu.settings"));
            var content = transform.Find("SurfaceBaseContent");
            if (content == null) return;

            var title = content.Find("Title")?.GetComponent<TMP_Text>();
            if (title != null) title.text = LocalizationService.Text("지상 기지", "Surface Base");
            var secondaryTitle = content.Find("EnglishTitle");
            if (secondaryTitle != null) secondaryTitle.gameObject.SetActive(LocalizationService.Current != GameLanguage.English);
            SetButtonLabel(exploreButton, LocalizationService.Text("지하 탐사 시작", "Explore Mine"));
            SetButtonLabel(quitButton, LocalizationService.Get("main_menu.quit"));
            SetButtonLabel(upgradeButton, LocalizationService.Text("업그레이드", "Upgrades"));
            SetButtonLabel(inventoryButton, LocalizationService.Text("인벤토리", "Inventory"));
            SetButtonLabel(content.Find("QuestButton")?.GetComponent<Button>(), LocalizationService.Text("퀘스트", "Quests"));
            SetButtonLabel(content.Find("OpenSellButton")?.GetComponent<Button>(), LocalizationService.Get("economy.sell.title"));
        }

        public void SetGoals(int completedObjectives, string summary)
        {
            if (goalsText != null)
            {
                goalsText.text = summary ?? string.Format(
                    LocalizationService.Text("목표 {0}", "Objectives {0}"), completedObjectives);
            }
        }

        public void SetDeepZoneLock(bool unlocked, string reason)
        {
            if (deepZoneText != null)
            {
                deepZoneText.text = unlocked
                    ? LocalizationService.Text("심층 구역: 해금", "Deep Zone: Unlocked")
                    : LocalizationService.Text("심층 잠금: ", "Deep Zone Locked: ") + (reason ?? string.Empty);
            }
        }

        public void SetEnergy(int current, int max, int explorationCost)
        {
            if (energyText == null)
            {
                return;
            }

            var safeCurrent = Mathf.Max(0, current);
            var safeMax = Mathf.Max(0, max);
            var safeCost = Mathf.Max(0, explorationCost);
            var afterDeparture = Mathf.Max(0, safeCurrent - safeCost);
            energyText.text = string.Format(LocalizationService.Text(
                "전력 {0} / {1}  ·  지하행 {2} 소모  ·  도착 예상 {3}",
                "Power {0} / {1}  ·  Descent costs {2}  ·  Arrival {3}"),
                safeCurrent, safeMax, safeCost, afterDeparture);
        }

        public void SetRecentRun(int depth, bool isSafe, string structural, string gas)
        {
            if (recentRunText != null)
            {
                recentRunText.text = string.Format(LocalizationService.Text(
                    "최근 탐사 깊이 {0} / {1} / 구조 {2} / 가스 {3}",
                    "Last Depth {0} / {1} / Structure {2} / Gas {3}"), depth, RiskLabel(isSafe), structural, gas);
            }
        }

        public void SetReturnResult(SurfaceRunResultReadModel result)
        {
            if (recentRunText == null || !result.HasCompletedReturn)
            {
                return;
            }

            recentRunText.text = string.Format(LocalizationService.Text(
                "귀환 결과 · 최고 깊이 {0} / 화물 {1:0.##} / 판매 예상 {2:0.##} / {3} / 구조 {4} / 가스 {5}",
                "Return · Max Depth {0} / Cargo {1:0.##} / Est. Sale {2:0.##} / {3} / Structure {4} / Gas {5}"),
                result.MaximumDepth, result.CargoWeight, result.UnsettledValue, RiskLabel(result.IsSafe),
                result.StructuralRisk, result.GasExposure);
        }

        private static string RiskLabel(bool safe) =>
            safe ? LocalizationService.Text("안전", "Safe") : LocalizationService.Text("위험", "Danger");

        public void SetExplorationBusy(bool busy)
        {
            if (exploreButton != null)
            {
                exploreButton.interactable = !busy;
            }

            // prompt-B 33-4: 탐사 시작 busy 중에는 버튼 뒤/겹침 메시지가 보이지 않게 한다.
            if (busy && messageText != null)
            {
                messageText.text = string.Empty;
            }
        }

        public void SetMessage(string message)
        {
            if (messageText != null)
            {
                messageText.text = message ?? string.Empty;
            }
        }

        public void SetMineResetButtonFee(int feeGold)
        {
            var fee = Mathf.Max(0, feeGold);
            if (resetMineFeeText != null)
            {
                SetButtonLabel(resetMineButton,
                    LocalizationService.Get("mine_reset.button", "새 광산 초기화 ({0}G)")
                        .Replace(" ({0}G)", string.Empty));
                resetMineFeeText.text = fee + "G";
                return;
            }
            SetButtonLabel(
                resetMineButton,
                string.Format(
                    LocalizationService.Get("mine_reset.button", "새 광산 초기화 ({0}G)"),
                    fee));
        }

        public void SetMineResetConfirmVisible(bool visible, int currentGold = 0, int feeGold = -1)
        {
            if (resetMineConfirmRoot == null)
            {
                return;
            }

            var fee = feeGold >= 0 ? feeGold : MineResetService.GetFeeGold(GameBootstrapper.Instance?.State);
            if (feeGold >= 0 || visible)
            {
                SetMineResetButtonFee(fee);
            }

            if (!visible)
            {
                HideMineResetConfirm();
                return;
            }

            RefreshMineResetConfirmContent(Mathf.Max(0, currentGold), fee);
            resetMineConfirmRoot.SetActive(true);
            var canvas = resetMineConfirmRoot.GetComponent<Canvas>();
            if (canvas != null)
            {
                canvas.overrideSorting = true;
                canvas.sortingOrder = 700;
            }
            resetMineConfirmRoot.transform.SetAsLastSibling();

            if (resetMineConfirmMotion != null)
            {
                if (Application.isPlaying && resetMineConfirmMotion.isActiveAndEnabled)
                {
                    SfxPlayer.Play(SfxId.UiPopupOpen);
                    resetMineConfirmMotion.PlayOpen();
                }
                else
                {
                    resetMineConfirmMotion.SnapOpen();
                }
            }
        }

        private void HideMineResetConfirm()
        {
            if (resetMineConfirmMotion != null
                && Application.isPlaying
                && resetMineConfirmMotion.isActiveAndEnabled)
            {
                var root = resetMineConfirmRoot;
                if (!resetMineConfirmMotion.IsClosing)
                {
                    SfxPlayer.Play(SfxId.UiPopupClose);
                }

                resetMineConfirmMotion.PlayClose(() =>
                {
                    if (root != null) root.SetActive(false);
                });
                return;
            }

            if (resetMineConfirmMotion != null)
            {
                resetMineConfirmMotion.ResetHidden();
            }

            resetMineConfirmRoot.SetActive(false);
        }

        private void RefreshMineResetConfirmContent(int currentGold, int fee)
        {
            // 골드가 모자라면 실행 버튼을 막고, 차감 후 잔액 대신 부족분을 보여 준다(음수 표기 없음).
            mineResetAffordable = currentGold >= fee;

            if (resetMineConfirmTitleText != null)
            {
                resetMineConfirmTitleText.text = LocalizationService.Get(
                    "mine_reset.confirm.title",
                    "새 광산 구역");
            }

            if (resetMineConfirmBodyText != null)
            {
                resetMineConfirmBodyText.text = LocalizationService.Get("mine_reset.confirm.desc");
            }

            if (resetMineConfirmCostText != null)
            {
                resetMineConfirmCostText.text = FormatGold("mine_reset.confirm.cost", fee);
                resetMineConfirmCostText.color = mineResetAffordable ? CostColor : ShortageColor;
            }

            if (resetMineConfirmBalanceText != null)
            {
                resetMineConfirmBalanceText.text = mineResetAffordable
                    ? FormatGold("mine_reset.confirm.balance", currentGold, currentGold - fee)
                    : FormatGold("mine_reset.confirm.shortage", currentGold, fee - currentGold);
                resetMineConfirmBalanceText.color = mineResetAffordable ? BalanceColor : ShortageColor;
            }

            var hours = Mathf.RoundToInt((float)(MineResetService.CycleDurationSeconds / 3600d));
            SetConfirmRow(0, "mine_reset.confirm.reset.title", "mine_reset.confirm.reset.desc", null);
            SetConfirmRow(1, "mine_reset.confirm.keep.title", "mine_reset.confirm.keep.desc", null);
            SetConfirmRow(2, "mine_reset.confirm.timer.title", "mine_reset.confirm.timer.desc", hours);

            SetButtonLabel(resetMineConfirmYesButton, FormatGold("mine_reset.confirm.create", fee));
            SetButtonLabel(
                resetMineConfirmNoButton,
                LocalizationService.Get("mine_reset.confirm.no", "취소"));
            ApplyMineResetConfirmInteractable();
        }

        /// <summary>골드는 언어와 무관하게 천 단위 쉼표로 표기한다(예: 3,000 G).</summary>
        public static string FormatGold(string key, params object[] values)
        {
            return string.Format(CultureInfo.InvariantCulture, LocalizationService.Get(key), values);
        }

        private void SetConfirmRow(int index, string titleKey, string descKey, object arg)
        {
            if (resetMineConfirmRowTitleTexts != null
                && index < resetMineConfirmRowTitleTexts.Length
                && resetMineConfirmRowTitleTexts[index] != null)
            {
                resetMineConfirmRowTitleTexts[index].text = LocalizationService.Get(titleKey);
            }

            if (resetMineConfirmRowDescTexts != null
                && index < resetMineConfirmRowDescTexts.Length
                && resetMineConfirmRowDescTexts[index] != null)
            {
                var desc = LocalizationService.Get(descKey);
                resetMineConfirmRowDescTexts[index].text = arg != null ? string.Format(desc, arg) : desc;
            }
        }

        private static readonly Color CostColor = new Color(1f, 0.9f, 0.42f, 1f);
        private static readonly Color BalanceColor = new Color(0.78f, 0.88f, 0.9f, 1f);
        private static readonly Color ShortageColor = new Color(1f, 0.5f, 0.45f, 1f);
        private static readonly Color DisabledLabelColor = new Color(0.55f, 0.62f, 0.65f, 1f);

        private void ApplyMineResetConfirmInteractable()
        {
            if (resetMineConfirmYesButton != null)
            {
                resetMineConfirmYesButton.interactable = !mineResetBusy && mineResetAffordable;
                var label = resetMineConfirmYesButton.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    label.color = mineResetAffordable ? Color.white : DisabledLabelColor;
                }
            }

            if (resetMineConfirmAccentRoot != null)
            {
                resetMineConfirmAccentRoot.SetActive(mineResetAffordable);
            }

            if (resetMineConfirmNoButton != null)
            {
                resetMineConfirmNoButton.interactable = !mineResetBusy;
            }
        }

        public void SetMineResetBusy(bool busy)
        {
            mineResetBusy = busy;
            if (resetMineButton != null)
            {
                resetMineButton.interactable = !busy;
            }

            ApplyMineResetConfirmInteractable();
        }

        public void PlaySettingsApplySound()
        {
            var skin = settingsRoot != null ? settingsRoot.GetComponent<SettingsMenuSkin>() : null;
            if (skin != null) skin.PlayApplySound();
        }

        public void SetSettingsVisible(bool visible, Action onClosed = null)
        {
            if (settingsRoot == null)
            {
                if (!visible) onClosed?.Invoke();
                return;
            }

            if (visible && controlSchemePanel == null) controlSchemePanel = ControlSchemePanel.Attach(settingsRoot);
            if (!visible)
            {
                var skin = settingsRoot.GetComponent<SubTerra.App.UI.MainMenu.SettingsMenuSkin>();
                if (skin != null && skin.isActiveAndEnabled && Application.isPlaying)
                {
                    skin.PlayCloseAnimation(() =>
                    {
                        if (settingsRoot != null) settingsRoot.SetActive(false);
                        onClosed?.Invoke();
                    });
                    return;
                }
            }
            settingsRoot.SetActive(visible);
            if (visible)
            {
                // prompt-B 44: 설정창을 Surface Base 본문(레벨 요약 포함)보다 상위 레이어로 올린다.
                BringSettingsToFront();
            }
            else
            {
                onClosed?.Invoke();
            }
        }

        public void RaiseSettingsAbovePopups()
        {
            if (settingsRoot == null) return;
            var canvas = settingsRoot.GetComponent<Canvas>();
            if (canvas != null) canvas.sortingOrder = PopupWindowSorting.SettingsSortOrder;
        }

        /// <summary>
        /// 설정 모달을 SurfaceBaseContent(레벨 요약 등) 형제 중 최후방 + 높은 sortingOrder로 올린다.
        /// </summary>
        private void BringSettingsToFront()
        {
            if (settingsRoot == null)
            {
                return;
            }

            settingsRoot.transform.SetAsLastSibling();

            var canvas = settingsRoot.GetComponent<Canvas>();
            if (canvas == null)
            {
                canvas = settingsRoot.AddComponent<Canvas>();
            }

            canvas.overrideSorting = true;
            canvas.sortingOrder = UiLayerPriority.SettingsModal;

            if (settingsRoot.GetComponent<GraphicRaycaster>() == null)
            {
                settingsRoot.AddComponent<GraphicRaycaster>();
            }
        }

        public void SetSettingsDraft(SettingsValues values)
        {
            if (values == null)
            {
                return;
            }

            draftResolutionAutomatic = values.ResolutionAutomatic;
            draftResolutionWidth = values.ResolutionWidth > 0 ? values.ResolutionWidth : 1920;
            draftResolutionHeight = values.ResolutionHeight > 0 ? values.ResolutionHeight : 1080;
            draftLanguageCode = string.IsNullOrEmpty(values.LanguageCode)
                ? GameLanguageCodes.Korean
                : values.LanguageCode;
            draftFrameRate = values.FrameRate;
            if (controlSchemePanel == null) controlSchemePanel = ControlSchemePanel.Attach(settingsRoot);
            if (controlSchemePanel != null) controlSchemePanel.SetDraft(values.Controls);

            if (masterVolumeSlider != null)
            {
                masterVolumeSlider.SetValueWithoutNotify(values.MasterVolume);
            }

            var audioRows = AudioRows();
            if (audioRows != null)
            {
                audioRows.SetValues(values.BgmVolume, values.SfxVolume);
            }
            var skin = settingsRoot != null ? settingsRoot.GetComponent<SettingsMenuSkin>() : null;
            if (skin != null) skin.RefreshVolumeSoundSteps();

            if (reduceMotionToggle != null)
            {
                reduceMotionToggle.SetIsOnWithoutNotify(values.ReduceMotion);
            }

            var displayRows = DisplayRows();
            if (displayRows != null)
            {
                displayRows.Toggle.SetIsOnWithoutNotify(values.ShowDroneSpeechBubbles);
            }

            SyncResolutionDropdown();
            SyncLanguageDropdown();
            SyncFrameRateDropdown();
            RefreshSettingsLanguagePreview(values.MasterVolume);
        }

        /// <summary>
        /// B-219: 설정 창 글자를 초안 언어로 다시 그린다. 적용 전 미리보기라 설정 밖 화면은 바꾸지 않는다.
        /// </summary>
        public void RefreshSettingsLanguagePreview()
        {
            if (settingsRoot == null || !settingsRoot.activeSelf) return;
            RefreshSettingsLanguagePreview(masterVolumeSlider != null ? masterVolumeSlider.value : 0.5f);
        }

        private void RefreshSettingsLanguagePreview(float volume)
        {
            LocalizationService.PreviewLanguage(draftLanguageCode, () => RefreshSettingsLabels(volume));
            // 키 조작 변경 버튼은 ControlSchemePanel이 그리므로 초안 언어를 따로 넘긴다.
            if (controlSchemePanel != null) controlSchemePanel.SetLanguagePreview(draftLanguageCode);
        }

        public SettingsValues ReadSettingsDraft(SettingsValues fallback)
        {
            var result = fallback != null ? fallback.Clone() : SettingsValues.CreateDefaults();
            if (masterVolumeSlider != null)
            {
                result.MasterVolume = masterVolumeSlider.value;
            }

            var audioRows = AudioRows();
            if (audioRows != null)
            {
                result.BgmVolume = audioRows.Bgm.Slider.value;
                result.SfxVolume = audioRows.Sfx.Slider.value;
            }

            if (reduceMotionToggle != null)
            {
                result.ReduceMotion = reduceMotionToggle.isOn;
            }

            var displayRows = DisplayRows();
            if (displayRows != null)
            {
                result.ShowDroneSpeechBubbles = displayRows.Toggle.isOn;
            }

            if (resolutionDropdown != null)
            {
                ApplyResolutionIndex(resolutionDropdown.value);
            }

            if (languageDropdown != null)
            {
                draftLanguageCode = languageDropdown.value == 1
                    ? GameLanguageCodes.English
                    : GameLanguageCodes.Korean;
            }

            if (frameRateDropdown != null)
            {
                draftFrameRate = FrameRatePresets.FromIndex(frameRateDropdown.value);
            }

            result.ResolutionAutomatic = draftResolutionAutomatic;
            result.ResolutionWidth = draftResolutionWidth;
            result.ResolutionHeight = draftResolutionHeight;
            result.LanguageCode = draftLanguageCode;
            result.FrameRate = draftFrameRate;
            result.Controls = ControlSchemePanel.PeekSelected(
                settingsRoot,
                controlSchemePanel != null ? controlSchemePanel.Selected : result.Controls);
            return result;
        }

        public bool HasRequiredReferences()
        {
            return goalsText != null
                && energyText != null
                && deepZoneText != null
                && recentRunText != null
                && messageText != null
                && exploreButton != null
                && settingsButton != null
                && quitButton != null
                && resetMineButton != null
                && resetMineConfirmRoot != null
                && resetMineConfirmTitleText != null
                && resetMineConfirmBodyText != null
                && resetMineConfirmYesButton != null
                && resetMineConfirmNoButton != null;
        }

        private static void SetButtonLabel(Button button, string label)
        {
            var text = button != null ? button.GetComponentInChildren<TMP_Text>(true) : null;
            if (text != null)
            {
                text.text = label ?? string.Empty;
            }
        }

        // 배경음·효과음 줄은 설정창 스킨이 런타임에 만든다. 아직 열린 적이 없어도 여기서 만들어 받는다.
        private SettingsAudioRows AudioRows()
        {
            var skin = settingsRoot != null ? settingsRoot.GetComponent<SettingsMenuSkin>() : null;
            return skin != null ? skin.EnsureAudioRows() : null;
        }

        // B-220 드론 말풍선 줄도 스킨이 런타임에 만든다(연출 감소 줄 복제).
        private SettingsDisplayRows DisplayRows()
        {
            var skin = settingsRoot != null ? settingsRoot.GetComponent<SettingsMenuSkin>() : null;
            var rows = skin != null ? skin.EnsureDisplayRows() : null;
            return rows != null && rows.IsAlive ? rows : null;
        }

        private void RefreshSettingsLabels(float volume)
        {
            SetSettingsTitle(LocalizationService.Get("settings.title", "설정"));
            SetButtonLabel(settingsApplyButton, LocalizationService.Get("settings.apply"));
            SetButtonLabel(settingsCancelButton, LocalizationService.Get("settings.cancel"));
            SetButtonLabel(settingsDefaultsButton, LocalizationService.Get("settings.defaults"));
            ResolutionPresets.ApplyOptionLabels(resolutionDropdown);
            LanguageOptionLabels.Apply(languageDropdown);

            if (masterVolumeLabel != null)
            {
                masterVolumeLabel.text = SettingsMenuSkin.FormatVolume(settingsRoot, volume);
            }

            if (resolutionLabel != null)
            {
                if (resolutionDropdown != null)
                {
                    resolutionLabel.text = LocalizationService.Get("settings.resolution", "해상도");
                }
                else
                {
                    resolutionLabel.text = LocalizationService.FormatResolution(
                        draftResolutionWidth,
                        draftResolutionHeight);
                }
            }

            if (reduceMotionLabel != null)
            {
                reduceMotionLabel.text = LocalizationService.Get(
                    "settings.reduce_animation_effects",
                    "애니메이션 연출 감소");
            }

            var displayRows = DisplayRows();
            if (displayRows != null)
            {
                displayRows.RefreshLabel();
            }

            if (languageLabel != null)
            {
                if (languageDropdown != null)
                {
                    languageLabel.text = LocalizationService.Get("settings.language", "언어");
                }
                else
                {
                    var language = GameLanguageCodes.FromCode(draftLanguageCode);
                    languageLabel.text = LocalizationService.Get("settings.language", "언어")
                        + ": "
                        + LocalizationService.FormatLanguage(language);
                }
            }

            if (frameRateLabel != null)
            {
                frameRateLabel.text = LocalizationService.Get("settings.frame_rate", "프레임");
            }

            FrameRatePresets.ApplyOptionLabels(frameRateDropdown);

            if (bgmHintLabel != null)
            {
                bgmHintLabel.text = LocalizationService.Get(
                    "settings.bgm_hint",
                    "배경음은 배경음 슬라이더로 조절됩니다.");
            }
        }

        private void SetSettingsTitle(string text)
        {
            if (settingsRoot == null) return;
            foreach (var label in settingsRoot.GetComponentsInChildren<TMP_Text>(true))
            {
                if (label.name != "SettingsTitle") continue;
                label.text = text;
                return;
            }
        }

        private void SyncResolutionDropdown()
        {
            if (resolutionDropdown == null)
            {
                return;
            }

            EnsureResolutionDropdownOptions();
            resolutionDropdown.SetValueWithoutNotify(
                ResolutionPresets.IndexFor(
                    draftResolutionAutomatic,
                    draftResolutionWidth,
                    draftResolutionHeight));
        }

        private void SyncLanguageDropdown()
        {
            if (languageDropdown == null)
            {
                return;
            }

            EnsureLanguageDropdownOptions();
            var index = draftLanguageCode == GameLanguageCodes.English ? 1 : 0;
            languageDropdown.SetValueWithoutNotify(index);
        }

        private void SyncFrameRateDropdown()
        {
            if (frameRateDropdown == null)
            {
                return;
            }

            EnsureFrameRateDropdownOptions();
            frameRateDropdown.SetValueWithoutNotify(FrameRatePresets.ToIndex(draftFrameRate));
        }

        private void EnsureResolutionDropdownOptions()
        {
            if (resolutionDropdown == null)
            {
                return;
            }

            ResolutionPresets.ApplyOptionLabels(resolutionDropdown);
        }

        private void EnsureLanguageDropdownOptions()
        {
            if (languageDropdown == null)
            {
                return;
            }

            LanguageOptionLabels.Apply(languageDropdown);
        }

        private void EnsureFrameRateDropdownOptions()
        {
            if (frameRateDropdown == null)
            {
                return;
            }

            FrameRatePresets.ApplyOptionLabels(frameRateDropdown);
        }

        private void OnResolutionDropdownChanged(int index)
        {
            ApplyResolutionIndex(index);
            if (resolutionLabel != null && resolutionDropdown == null && !draftResolutionAutomatic)
            {
                resolutionLabel.text = LocalizationService.FormatResolution(
                    draftResolutionWidth,
                    draftResolutionHeight);
            }
        }

        private void ApplyResolutionIndex(int index)
        {
            if (ResolutionPresets.IsAutomaticIndex(index))
            {
                draftResolutionAutomatic = true;
                return;
            }

            var preset = ResolutionPresets.Get(index);
            draftResolutionAutomatic = false;
            draftResolutionWidth = preset.width;
            draftResolutionHeight = preset.height;
        }

        private void OnLanguageDropdownChanged(int index)
        {
            draftLanguageCode = index == 1
                ? GameLanguageCodes.English
                : GameLanguageCodes.Korean;
            RefreshSettingsLanguagePreview(masterVolumeSlider != null ? masterVolumeSlider.value : 0.5f);
        }

        private void OnFrameRateDropdownChanged(int index)
        {
            draftFrameRate = FrameRatePresets.FromIndex(index);
        }

        private void OnMasterVolumeChanged(float value)
        {
            if (LocalizationService.Current != GameLanguageCodes.FromCode(draftLanguageCode))
            {
                // FormatVolume은 섹션 제목도 다시 쓰므로 미리보기 언어 안에서 그린다.
                RefreshSettingsLanguagePreview(value);
            }
            else if (masterVolumeLabel != null)
            {
                masterVolumeLabel.text = SettingsMenuSkin.FormatVolume(settingsRoot, value);
            }

            MasterVolumePreviewChanged?.Invoke(value);
        }

        private void OnResolutionPrev()
        {
            CycleResolution(-1);
        }

        private void OnResolutionNext()
        {
            CycleResolution(1);
        }

        private void CycleResolution(int delta)
        {
            var next = ResolutionPresets.Cycle(
                draftResolutionAutomatic,
                draftResolutionWidth,
                draftResolutionHeight,
                delta);
            draftResolutionAutomatic = next.automatic;
            if (!next.automatic)
            {
                draftResolutionWidth = next.width;
                draftResolutionHeight = next.height;
            }

            SyncResolutionDropdown();
        }

        private void OnLanguageCycle()
        {
            draftLanguageCode = draftLanguageCode == GameLanguageCodes.English
                ? GameLanguageCodes.Korean
                : GameLanguageCodes.English;
            RefreshSettingsLanguagePreview(masterVolumeSlider != null ? masterVolumeSlider.value : 0.5f);
        }

        private void OnExplore() => ExploreClicked?.Invoke();
        private void OnUpgrade() => UpgradeClicked?.Invoke();
        private void OnUpgradeClose() => UpgradeCloseClicked?.Invoke();
        private void OnInventory() => InventoryClicked?.Invoke();
        private void OnInventoryClose() => InventoryCloseClicked?.Invoke();
        private void OnSettings() => SettingsClicked?.Invoke();
        private void OnQuit() => QuitClicked?.Invoke();
        private void OnSettingsApply() => SettingsApplyClicked?.Invoke();
        private void OnSettingsCancel() => SettingsCancelClicked?.Invoke();
        private void OnSettingsDefaults() => SettingsDefaultsClicked?.Invoke();
        private void OnResetMine() => ResetMineClicked?.Invoke();
        private void OnResetMineConfirm() => ResetMineConfirmed?.Invoke();
        private void OnResetMineCancel() => ResetMineCancelled?.Invoke();
    }
}
