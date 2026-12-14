using System;
using System.Linq;
using SubTerra.App.Audio;
using SubTerra.App.Tutorial;
using SubTerra.App.RuntimeInfo;
using SubTerra.App.UI.SurfaceBase;
using SubTerra.Shared.Audio;
using SubTerra.Shared.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SubTerra.App.UI.MainMenu
{
    /// <summary>Main Menu 표시 전용. 골드/인벤토리/레벨을 직접 변경하지 않는다.</summary>
    public sealed class MainMenuView : MonoBehaviour, IMainMenuView
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private RectTransform menuContent;
        [SerializeField] private Button[] slotButtons = new Button[3];
        [SerializeField] private TMP_Text[] slotTexts = new TMP_Text[3];
        [SerializeField] private Button continueButton;
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private TMP_Text versionText;

        [Header("Overwrite Confirm")]
        [SerializeField] private GameObject overwriteConfirmRoot;
        [SerializeField] private TMP_Text overwriteMessageText;
        [SerializeField] private Button overwriteConfirmButton;
        [SerializeField] private Button overwriteCancelButton;
        [SerializeField] private Button overwriteCloseButton;

        [Header("Delete Confirm (B-150)")]
        [SerializeField] private GameObject deleteConfirmRoot;
        [SerializeField] private TMP_Text deleteMessageText;
        [SerializeField] private Button deleteConfirmButton;
        [SerializeField] private Button deleteCancelButton;
        [SerializeField] private Button deleteCloseButton;

        [Header("Boot / Frame (B-150)")]
        [SerializeField] private MainMenuIntroDirector intro;
        [SerializeField] private SlotFrameMagnetSettings frameSettings = new SlotFrameMagnetSettings();
        private SlotFrameMagnetTimeline frameTimeline;
        private EmptySlotNoiseAudio slotNoise;

        [Header("Settings")]
        [SerializeField] private GameObject settingsRoot;
        private ControlSchemePanel controlSchemePanel;
        // B-209: 새 게임 전 광부 선택 화면. 처음 열 때 코드로 만든다.
        private MinerSelectPanel minerSelect;
        private CanvasGroup menuContentGroup;
        private float menuContentAlpha = 1f;
        private bool menuContentHidden;

        public bool TryCloseControlSchemePanel() => controlSchemePanel != null && controlSchemePanel.Close();
        public bool IsOverwriteConfirmVisible => overwriteConfirmRoot != null && overwriteConfirmRoot.activeSelf;
        public bool IsTopOverwriteWindow(Canvas canvas) =>
            IsOverwriteConfirmVisible && PopupWindowSorting.Contains(canvas, overwriteConfirmRoot);
        public bool IsDeleteConfirmVisible => deleteConfirmRoot != null && deleteConfirmRoot.activeSelf;
        public bool IsTopDeleteWindow(Canvas canvas) =>
            IsDeleteConfirmVisible && PopupWindowSorting.Contains(canvas, deleteConfirmRoot);
        public MainMenuIntroDirector Intro => intro;
        public SlotFrameMagnetTimeline FrameTimeline =>
            frameTimeline ?? (frameTimeline = new SlotFrameMagnetTimeline(3, frameSettings));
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
        // prompt-B 33-1: 언어는 드롭다운(한국어 기본, 영어 선택).
        [SerializeField] private TMP_Dropdown languageDropdown;
        // prompt-B 33-2: 프레임 설정 드롭다운.
        [SerializeField] private TMP_Text frameRateLabel;
        [SerializeField] private TMP_Dropdown frameRateDropdown;
        [SerializeField] private TMP_Text bgmHintLabel;
        [SerializeField] private Button settingsApplyButton;
        [SerializeField] private Button settingsCancelButton;
        [SerializeField] private Button settingsDefaultsButton;

        private int draftResolutionWidth = 1920;
        private int draftResolutionHeight = 1080;
        private bool draftResolutionAutomatic = true;
        private string draftLanguageCode = GameLanguageCodes.Korean;
        private string[] menuLanguageCodes;

        private string[] MenuLanguageCodes => menuLanguageCodes ??= LocalizationService.FileLanguageCodes
            .Concat(new[] { GameLanguageCodes.Korean, GameLanguageCodes.English })
            .Distinct(StringComparer.Ordinal)
            .OrderBy(code => code == GameLanguageCodes.Korean ? 0 : code == GameLanguageCodes.English ? 1 : 2)
            .ThenBy(code => code, StringComparer.Ordinal)
            .ToArray();
        private FrameRateMode draftFrameRate = FrameRateMode.Auto;
        private readonly Color[] slotDefaultColors = new Color[3];
        private readonly bool[] hasSlotDefaultColor = new bool[3];

        public event Action<int> SlotSelected;
        public event Action ContinueClicked;
        public event Action NewGameClicked;
        public event Action SettingsClicked;
        public event Action QuitClicked;
        public event Action OverwriteConfirmClicked;
        public event Action OverwriteCancelClicked;
        public event Action<int> DeleteSlotClicked;
        public event Action DeleteConfirmClicked;
        public event Action DeleteCancelClicked;
        public event Action SettingsApplyClicked;
        public event Action SettingsCancelClicked;
        public event Action SettingsDefaultsClicked;
        /// <summary>슬라이더 조작 시 즉시 음량 미리듣기용.</summary>
        public event Action<float> MasterVolumePreviewChanged;

        private void OnEnable()
        {
            actionButtonHighlightPending = true;
            slotNoise = GetComponent<EmptySlotNoiseAudio>();
            if (slotNoise == null) slotNoise = gameObject.AddComponent<EmptySlotNoiseAudio>();
            RefreshLayout();
            RefreshMenuLabels();
            WireSlot(0, SelectSlot1);
            WireSlot(1, SelectSlot2);
            WireSlot(2, SelectSlot3);
            continueButton?.onClick.AddListener(OnContinue);
            newGameButton?.onClick.AddListener(OnNewGame);
            settingsButton?.onClick.AddListener(OnSettings);
            quitButton?.onClick.AddListener(OnQuit);
            overwriteConfirmButton?.onClick.AddListener(OnOverwriteConfirm);
            overwriteCancelButton?.onClick.AddListener(OnOverwriteCancel);
            if (overwriteCloseButton != null) overwriteCloseButton.onClick.AddListener(OnOverwriteCancel);
            if (deleteConfirmButton != null) deleteConfirmButton.onClick.AddListener(OnDeleteConfirm);
            if (deleteCancelButton != null) deleteCancelButton.onClick.AddListener(OnDeleteCancel);
            if (deleteCloseButton != null) deleteCloseButton.onClick.AddListener(OnDeleteCancel);
            AttachButtonSfx();
            WireCards(true);
            if (intro != null) intro.BootSkipped += OnBootSkipped;
            settingsApplyButton?.onClick.AddListener(OnSettingsApply);
            settingsCancelButton?.onClick.RemoveListener(OnSettingsCancel);
            settingsCancelButton?.onClick.AddListener(OnSettingsCancel);
            settingsDefaultsButton?.onClick.AddListener(OnSettingsDefaults);
            resolutionPrevButton?.onClick.AddListener(OnResolutionPrev);
            resolutionNextButton?.onClick.AddListener(OnResolutionNext);
            languageCycleButton?.onClick.AddListener(OnLanguageCycle);
            if (resolutionDropdown != null)
            {
                resolutionDropdown.onValueChanged.AddListener(OnResolutionDropdownChanged);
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
        }

        // 바인더가 클릭 소리를 내는 버튼은 호버만 붙인다. 슬롯 카드는 선택 소리(UiSlotSelect)만 낸다.
        private void AttachButtonSfx()
        {
            UiSfx.Attach(settingsButton, SfxId.None, hover: true);
            // B-170: 종료 확인 창 등장음이 클릭음을 대신한다.
            UiSfx.Attach(quitButton, SfxId.None, hover: true);
            UiSfx.Attach(continueButton, SfxId.None, hover: true);
            UiSfx.Attach(newGameButton, SfxId.None, hover: true);
            UiSfx.Attach(overwriteConfirmButton, SfxId.None, hover: true);
            UiSfx.Attach(overwriteCancelButton, SfxId.None, hover: true);
            UiSfx.Attach(overwriteCloseButton, SfxId.None, hover: true);
            // B-180: 삭제 확인 창의 소리는 MainMenuBinder가 결과에 따라 낸다.
            UiSfx.Attach(deleteConfirmButton, SfxId.None, hover: true);
            UiSfx.Attach(deleteCancelButton, SfxId.None, hover: true);
            UiSfx.Attach(deleteCloseButton, SfxId.None, hover: true);
        }

        private void OnRectTransformDimensionsChange() => RefreshLayout();

        public void RefreshLayout()
        {
            if (menuContent == null) return;
            var rect = (RectTransform)transform;
            var scale = Mathf.Min(1f, rect.rect.height / 1080f, rect.rect.width / 1040f);
            menuContent.localScale = Vector3.one * Mathf.Max(0.01f, scale);
        }

        private void OnDisable()
        {
            if (slotNoise != null) slotNoise.StopNow();
            UnwireSlot(0, SelectSlot1);
            UnwireSlot(1, SelectSlot2);
            UnwireSlot(2, SelectSlot3);
            continueButton?.onClick.RemoveListener(OnContinue);
            newGameButton?.onClick.RemoveListener(OnNewGame);
            settingsButton?.onClick.RemoveListener(OnSettings);
            quitButton?.onClick.RemoveListener(OnQuit);
            overwriteConfirmButton?.onClick.RemoveListener(OnOverwriteConfirm);
            overwriteCancelButton?.onClick.RemoveListener(OnOverwriteCancel);
            if (overwriteCloseButton != null) overwriteCloseButton.onClick.RemoveListener(OnOverwriteCancel);
            if (deleteConfirmButton != null) deleteConfirmButton.onClick.RemoveListener(OnDeleteConfirm);
            if (deleteCancelButton != null) deleteCancelButton.onClick.RemoveListener(OnDeleteCancel);
            if (deleteCloseButton != null) deleteCloseButton.onClick.RemoveListener(OnDeleteCancel);
            WireCards(false);
            if (intro != null) intro.BootSkipped -= OnBootSkipped;
            settingsApplyButton?.onClick.RemoveListener(OnSettingsApply);
            settingsCancelButton?.onClick.RemoveListener(OnSettingsCancel);
            settingsDefaultsButton?.onClick.RemoveListener(OnSettingsDefaults);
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

        public void SetSlotDisplay(int slotId, string label, bool canContinue, string statusText)
        {
            if (slotId < 1 || slotId > 3)
            {
                return;
            }

            var index = slotId - 1;
            if (slotButtons != null && index < slotButtons.Length && slotButtons[index] != null)
            {
                var card = slotButtons[index].GetComponent<SaveSlotCardView>();
                if (card != null) card.ShowThumbnail(slotId, canContinue);
            }
            if (slotTexts != null && index < slotTexts.Length && slotTexts[index] != null)
            {
                slotTexts[index].text = label ?? string.Empty;
            }
        }

        public void SetSlotKind(int slotId, SaveSlotCardKind kind)
        {
            var card = GetCard(slotId - 1);
            if (card != null && card.Kind != kind && slotNoise != null) slotNoise.StopNow();
            if (card != null) card.SetKind(kind);
        }

        public void PlaySlotSelectedNoise(int slotId)
        {
            if (slotNoise == null || IsAnyModalOpen || (intro != null && intro.BlocksInput)) return;
            var card = GetCard(slotId - 1);
            slotNoise.SelectSlot(card != null && card.Kind == SaveSlotCardKind.Empty);
        }

        public void SetDeleteConfirmVisible(bool visible, int slotId)
        {
            if (visible && slotNoise != null) slotNoise.StopNow();
            if (deleteConfirmRoot != null)
            {
                deleteConfirmRoot.SetActive(visible);
            }

            if (visible && deleteMessageText != null)
            {
                RefreshDeleteMessage(slotId);
            }
        }

        /// <summary>B-150: 선택 카드가 번쩍인 뒤 TV 꺼지듯 접히고 onClosed를 호출한다. 연출이 없으면 바로 호출.</summary>
        public void PlayExitTransition(Action onClosed)
        {
            if (slotNoise != null) slotNoise.StopNow();
            if (intro == null)
            {
                onClosed?.Invoke();
                return;
            }

            intro.PlayExit(currentSelectedSlotId - 1, onClosed);
        }

        public void CancelExitTransition()
        {
            if (intro != null) intro.CancelExit();
        }

        private int currentSelectedSlotId = 1;
        public int CurrentSelectedSlotId => currentSelectedSlotId;

        // 104-4번: 세이브 슬롯 외 이어하기/새게임/설정/종료 좌우 키 포커스. -1이면 아직 없음.
        private int actionButtonIndex = 0;
        private bool actionButtonHighlightPending;
        public int CurrentActionButtonIndex => actionButtonIndex;

        public void SetSelectedSlot(int slotId, bool canContinue, string message)
        {
            currentSelectedSlotId = slotId;
            // 철제 프레임은 선택 카드 하나에만 붙는다. 에디터(테스트)에서는 바로 끝 상태.
            if (Application.isPlaying) FrameTimeline.Select(slotId - 1);
            else FrameTimeline.Snap(slotId - 1);
            ApplyFrames();
            if (continueButton != null)
            {
                continueButton.interactable = canContinue;
                // 기록이 없거나 손상된 슬롯이면 이어하기 글자도 흐리게 둔다.
                var continueLabel = continueButton.GetComponentInChildren<TMP_Text>(true);
                if (continueLabel != null) continueLabel.alpha = canContinue ? 1f : 0.4f;
            }

            if (messageText != null && !string.IsNullOrEmpty(message))
            {
                messageText.text = message;
            }

            RefreshSlotSelection(slotId);
        }

        public void SetPrimaryAction(string label, bool enabled)
        {
            if (continueButton == null) return;
            continueButton.interactable = enabled;
            var text = continueButton.GetComponentInChildren<TMP_Text>(true);
            if (text != null)
            {
                text.text = label;
                text.alpha = enabled ? 1f : 0.4f;
                var icon = continueButton.transform.Find("Icon") as RectTransform;
                if (icon != null) ApplyPrimaryActionLayout((RectTransform)continueButton.transform, text, icon);
            }
        }

        public const float PrimaryActionIconSize = 70f;
        public const float PrimaryActionIconGap = 20f;

        public static void ApplyPrimaryActionLayout(RectTransform button, TMP_Text label, RectTransform icon)
        {
            const float labelPadding = 16f;
            var maxTextWidth = Mathf.Max(1f, button.rect.width - PrimaryActionIconSize
                - PrimaryActionIconGap - labelPadding * 2f);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            var textWidth = Mathf.Min(label.GetPreferredValues(label.text).x, maxTextWidth);
            var left = -(PrimaryActionIconSize + PrimaryActionIconGap + textWidth) * 0.5f;
            var center = new Vector2(0.5f, 0.5f);

            icon.anchorMin = icon.anchorMax = icon.pivot = center;
            icon.sizeDelta = new Vector2(PrimaryActionIconSize, PrimaryActionIconSize);
            icon.anchoredPosition = new Vector2(left + PrimaryActionIconSize * 0.5f, -2f);

            var textRect = label.rectTransform;
            textRect.anchorMin = textRect.anchorMax = textRect.pivot = center;
            textRect.sizeDelta = new Vector2(textWidth + labelPadding, button.rect.height - 8f);
            textRect.anchoredPosition = new Vector2(left + PrimaryActionIconSize
                + PrimaryActionIconGap + textWidth * 0.5f, -4f);
        }

        public void RefreshMenuLabels()
        {
            SetButtonLabel(newGameButton, "main_menu.new_game");
            SetButtonLabel(settingsButton, "main_menu.settings");
            SetButtonLabel(quitButton, "main_menu.quit");
            SetButtonLabel(overwriteConfirmButton, "main_menu.confirm");
            SetButtonLabel(overwriteCancelButton, "settings.cancel");
            SetButtonLabel(deleteConfirmButton, "main_menu.delete");
            SetButtonLabel(deleteCancelButton, "settings.cancel");
            SetNamedLabel(overwriteConfirmRoot, "OverwriteTitle", "main_menu.overwrite_title");
            SetNamedLabel(deleteConfirmRoot, "DeleteTitle", "main_menu.delete_title");
            if (IsOverwriteConfirmVisible && overwriteMessageText != null)
                RefreshOverwriteMessage(currentSelectedSlotId);
            if (IsDeleteConfirmVisible && deleteMessageText != null)
                RefreshDeleteMessage(currentSelectedSlotId);
        }

        private void RefreshDeleteMessage(int slotId)
        {
            deleteMessageText.text = string.Format(LocalizationService.Get("main_menu.delete_question"),
                SaveSlotCardFormatter.Title(slotId))
                + "\n<size=85%><color=#E6A23C>" + LocalizationService.Get("main_menu.delete_warning") + "</color></size>";
        }

        private void RefreshOverwriteMessage(int slotId)
        {
            overwriteMessageText.text = string.Format(LocalizationService.Get("main_menu.overwrite_question"), slotId);
        }

        private static void SetButtonLabel(Button button, string key)
        {
            if (button == null) return;
            var label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = LocalizationService.Get(key);
        }

        private static void SetNamedLabel(GameObject root, string name, string key)
        {
            if (root == null) return;
            foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (label.name != name) continue;
                label.text = LocalizationService.Get(key);
                return;
            }
        }

        /// <summary>
        /// 메인 메뉴에서 위/아래 방향키 조작을 통해 세이브 슬롯을 선택한다.
        /// direction &lt; 0: 위 방향키 (상단 슬롯 방향으로 이동, 최소 1)
        /// direction &gt; 0: 아래 방향키 (하단 슬롯 방향으로 이동, 최대 3)
        /// </summary>
        public void NavigateSlot(int direction)
        {
            var targetSlot = Mathf.Clamp(currentSelectedSlotId + direction, 1, 3);
            if (targetSlot != currentSelectedSlotId)
            {
                SlotSelected?.Invoke(targetSlot);
            }
        }

        /// <summary>
        /// 이어하기/새게임/설정/종료를 좌우로 순환한다.
        /// direction &lt; 0: 왼쪽, direction &gt; 0: 오른쪽.
        /// </summary>
        public void NavigateActionButton(int direction)
        {
            if (direction == 0) return;
            const int count = 4;
            actionButtonIndex = (actionButtonIndex + (direction > 0 ? 1 : -1) + count) % count;

            RefreshActionButtonHighlight();
        }

        /// <summary>현재 선택된 액션 버튼을 스페이스/엔터와 동일하게 실행한다.</summary>
        public void ActivateFocusedActionButton()
        {
            if (BlocksMenuKeyboard) return;
            var button = GetActionButton(actionButtonIndex);
            if (button == null || !button.interactable) return;
            button.onClick.Invoke();
        }

        private void Update()
        {
            UpdateFrames();
            HandleKeyboardNavigation();
            if (slotNoise != null) slotNoise.Tick(Time.unscaledDeltaTime,
                IsAnyModalOpen || (intro != null && intro.BlocksInput));
        }

        private void UpdateFrames()
        {
            var timeline = FrameTimeline;
            // 설정·확인 창이 열리거나 전환 연출이 시작되면 호버 프레임은 떼어 낸다.
            if (timeline.Hover >= 0 && (IsAnyModalOpen || (intro != null && intro.BlocksInput))) timeline.SetHover(-1);
            // 부팅 중에는 선택 카드가 보일 때까지 프레임을 붙이지 않는다.
            if (intro == null || intro.IsCardShown(timeline.Holder < 0 ? 0 : timeline.Holder))
            {
                timeline.Tick(Time.unscaledDeltaTime);
            }

            ApplyFrames();
        }

        private void ApplyFrames()
        {
            var timeline = FrameTimeline;
            for (var i = 0; i < 3; i++)
            {
                var card = GetCard(i);
                if (card != null) card.ApplyFrame(timeline.Sample(i));
            }
        }

        private void OnBootSkipped()
        {
            FrameTimeline.Snap(currentSelectedSlotId - 1);
            ApplyFrames();
        }

        private bool IsAnyModalOpen =>
            (settingsRoot != null && settingsRoot.activeSelf)
            || IsOverwriteConfirmVisible
            || IsDeleteConfirmVisible
            || IsMinerSelectOpen;

        private bool BlocksMenuKeyboard =>
            UiPauseGate.IsDebugTerminalOpen || IsAnyModalOpen || (intro != null && intro.BlocksInput);

        public MinerSelectPanel MinerSelect => minerSelect;
        public bool IsMinerSelectOpen => minerSelect != null && minerSelect.IsOpen;

        /// <summary>B-209: 메뉴 내용(로고·슬롯·버튼)을 숨기고 광부 선택 화면을 처음 상태로 연다. 배경은 그대로 비친다.</summary>
        public MinerSelectPanel ShowMinerSelect(MinerSelectSession session)
        {
            if (minerSelect == null)
            {
                minerSelect = MinerSelectPanel.Create((RectTransform)transform, MenuFont());
            }

            if (minerSelect == null || session == null) return null;
            if (slotNoise != null) slotNoise.StopNow();
            FrameTimeline.SetHover(-1);
            SetMenuContentHidden(true);
            minerSelect.Open(session);
            return minerSelect;
        }

        /// <summary>선택 화면을 닫고 메뉴를 다시 보이게 한다(돌아가기).</summary>
        public void HideMinerSelect()
        {
            if (minerSelect != null) minerSelect.Close();
            SetMenuContentHidden(false);
        }

        private TMP_FontAsset MenuFont()
        {
            if (messageText != null && messageText.font != null) return messageText.font;
            var sample = GetComponentInChildren<TMP_Text>(true);
            return sample != null ? sample.font : null;
        }

        private void SetMenuContentHidden(bool hidden)
        {
            if (menuContent == null || hidden == menuContentHidden) return;
            if (menuContentGroup == null)
            {
                menuContentGroup = menuContent.GetComponent<CanvasGroup>();
                if (menuContentGroup == null) menuContentGroup = menuContent.gameObject.AddComponent<CanvasGroup>();
            }

            menuContentHidden = hidden;
            if (hidden)
            {
                menuContentAlpha = menuContentGroup.alpha;
                menuContentGroup.alpha = 0f;
            }
            else
            {
                menuContentGroup.alpha = menuContentAlpha;
            }
        }

        private SaveSlotCardView GetCard(int index)
        {
            if (slotButtons == null || index < 0 || index >= slotButtons.Length || slotButtons[index] == null)
            {
                return null;
            }

            return slotButtons[index].GetComponent<SaveSlotCardView>();
        }

        private void WireCards(bool wire)
        {
            for (var i = 0; i < 3; i++)
            {
                var card = GetCard(i);
                if (card == null) continue;
                card.Hovered -= OnCardHovered;
                card.Unhovered -= OnCardUnhovered;
                card.DeleteClicked -= OnCardDeleteClicked;
                if (!wire) continue;
                card.Hovered += OnCardHovered;
                card.Unhovered += OnCardUnhovered;
                card.DeleteClicked += OnCardDeleteClicked;
            }
        }

        private int IndexOf(SaveSlotCardView card)
        {
            for (var i = 0; i < 3; i++)
                if (GetCard(i) == card) return i;
            return -1;
        }

        // 호버는 철제 프레임만 붙인다. 슬롯 선택(내부 빛, 이어하기 상태)은 클릭이나 위/아래 키로만 바뀐다.
        private void OnCardHovered(SaveSlotCardView card)
        {
            if ((intro != null && intro.BlocksInput) || IsAnyModalOpen) return;
            var index = IndexOf(card);
            if (index >= 0) FrameTimeline.SetHover(index);
            if (index >= 0 && slotNoise != null) slotNoise.SetHover(card.Kind == SaveSlotCardKind.Empty);
        }

        private void OnCardUnhovered(SaveSlotCardView card)
        {
            if (slotNoise != null) slotNoise.SetHover(false);
            var index = IndexOf(card);
            if (index >= 0 && FrameTimeline.Hover == index) FrameTimeline.SetHover(-1);
        }

        private void OnCardDeleteClicked(SaveSlotCardView card)
        {
            if ((intro != null && intro.BlocksInput) || IsAnyModalOpen) return;
            var slot = IndexOf(card) + 1;
            if (slot > 0) DeleteSlotClicked?.Invoke(slot);
        }

        private void HandleKeyboardNavigation()
        {
            // 설정 창·덮어쓰기/삭제 확인창이 열려 있거나 부팅·전환 연출 중이면 슬롯/액션 키보드 탐색을 차단한다.
            if (BlocksMenuKeyboard)
            {
                return;
            }

            if (actionButtonHighlightPending)
            {
                RefreshActionButtonHighlight();
                actionButtonHighlightPending = false;
            }

            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.upArrowKey.wasPressedThisFrame)
            {
                NavigateSlot(-1);
            }
            else if (keyboard.downArrowKey.wasPressedThisFrame)
            {
                NavigateSlot(1);
            }
            else if (keyboard.leftArrowKey.wasPressedThisFrame)
            {
                NavigateActionButton(-1);
            }
            else if (keyboard.rightArrowKey.wasPressedThisFrame)
            {
                NavigateActionButton(1);
            }
            else if (keyboard.spaceKey.wasPressedThisFrame
                || keyboard.enterKey.wasPressedThisFrame
                || keyboard.numpadEnterKey.wasPressedThisFrame)
            {
                ActivateFocusedActionButton();
            }
        }

        private Button GetActionButton(int index)
        {
            switch (index)
            {
                case 0: return continueButton;
                case 1: return newGameButton;
                case 2: return settingsButton;
                case 3: return quitButton;
                default: return null;
            }
        }

        private void RefreshActionButtonHighlight()
        {
            for (var i = 0; i < 4; i++)
            {
                var button = GetActionButton(i);
                if (button == null) continue;
                var skin = button.GetComponent<MenuSpriteButtonSkin>();
                if (skin != null) skin.SetKeyboardActive(i == actionButtonIndex);
                var feedback = button.GetComponent<SurfaceBaseButtonFeedback>();
                if (feedback != null) feedback.SetKeyboardActive(i == actionButtonIndex);
            }
        }

        public void SetOverwriteConfirmVisible(bool visible, int slotId)
        {
            if (visible && slotNoise != null) slotNoise.StopNow();
            if (overwriteConfirmRoot != null)
            {
                overwriteConfirmRoot.SetActive(visible);
            }

            if (visible && overwriteMessageText != null)
            {
                RefreshOverwriteMessage(slotId);
            }
        }

        public void PlaySettingsApplySound()
        {
            var skin = settingsRoot != null ? settingsRoot.GetComponent<SettingsMenuSkin>() : null;
            if (skin != null) skin.PlayApplySound();
        }

        private ControlSchemePanel AttachControlSchemePanel()
        {
            var panel = ControlSchemePanel.Attach(settingsRoot);
            if (panel != null) panel.LockGuideGender(SubTerra.Shared.PlayerGender.Male);
            return panel;
        }

        public void SetSettingsVisible(bool visible)
        {
            if (visible && slotNoise != null) slotNoise.StopNow();
            if (settingsRoot != null)
            {
                if (visible && controlSchemePanel == null) controlSchemePanel = AttachControlSchemePanel();
                if (!visible)
                {
                    var skin = settingsRoot.GetComponent<SettingsMenuSkin>();
                    if (skin != null && skin.isActiveAndEnabled && Application.isPlaying)
                    {
                        skin.PlayCloseAnimation(() => settingsRoot.SetActive(false));
                        return;
                    }
                }
                settingsRoot.SetActive(visible);
                if (visible)
                {
                    BringSettingsToFront();
                }
            }
        }

        public void RaiseSettingsAbovePopups()
        {
            if (settingsRoot == null) return;
            var canvas = settingsRoot.GetComponent<Canvas>();
            if (canvas != null) canvas.sortingOrder = PopupWindowSorting.SettingsSortOrder;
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
            draftLanguageCode = LocalizationService.NormalizeLanguageCode(values.LanguageCode);
            draftFrameRate = values.FrameRate;
            if (controlSchemePanel == null) controlSchemePanel = AttachControlSchemePanel();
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

        public void SetVersionLabel(string version)
        {
            if (versionText != null)
            {
                versionText.text = BuildVersionInfo.Format(version);
            }
        }

        public void SetMessage(string message)
        {
            if (messageText != null)
            {
                messageText.text = message ?? string.Empty;
            }
        }

        public void SetQuitBlockedMessage(string message)
        {
            SetMessage(message);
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
                draftLanguageCode = MenuLanguageCodes[languageDropdown.value];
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
            return continueButton != null
                && newGameButton != null
                && settingsButton != null
                && quitButton != null
                && versionText != null
                && messageText != null
                && slotButtons != null
                && slotButtons.Length == 3
                && slotTexts != null
                && slotTexts.Length == 3
                && overwriteConfirmRoot != null
                && overwriteConfirmButton != null
                && overwriteCancelButton != null
                && settingsRoot != null
                && settingsApplyButton != null
                && settingsCancelButton != null
                && settingsDefaultsButton != null;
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
            SetNamedLabel(settingsRoot, "SettingsTitle", "settings.title");
            SetButtonLabel(settingsApplyButton, "settings.apply");
            SetButtonLabel(settingsCancelButton, "settings.cancel");
            SetButtonLabel(settingsDefaultsButton, "settings.defaults");
            SetAutomaticOptionLabel(resolutionDropdown, "settings.resolution.auto");
            FrameRatePresets.ApplyOptionLabels(frameRateDropdown);
            EnsureLanguageDropdownOptions();

            if (masterVolumeLabel != null)
            {
                masterVolumeLabel.text = SettingsMenuSkin.FormatVolume(settingsRoot, volume);
            }

            if (resolutionLabel != null)
            {
                if (resolutionDropdown != null)
                {
                    resolutionLabel.text = LocalizationService.Get("settings.resolution");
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
                reduceMotionLabel.text = LocalizationService.Get("settings.reduce_animation_effects");
            }

            var displayRows = DisplayRows();
            if (displayRows != null)
            {
                displayRows.RefreshLabel();
            }

            if (languageLabel != null)
            {
                // 드롭다운이 있으면 라벨은 "언어"만, 없으면 기존 사이클 표기.
                if (languageDropdown != null)
                {
                    languageLabel.text = LocalizationService.Get("settings.language");
                }
                else
                {
                    languageLabel.text = LocalizationService.Get("settings.language")
                        + ": "
                        + MenuLanguageName(draftLanguageCode);
                }
            }

            if (frameRateLabel != null)
            {
                frameRateLabel.text = LocalizationService.Get("settings.frame_rate");
            }

            if (bgmHintLabel != null)
            {
                bgmHintLabel.text = LocalizationService.Get("settings.bgm_hint");
            }
        }

        private static void SetAutomaticOptionLabel(TMP_Dropdown dropdown, string key)
        {
            if (dropdown == null || dropdown.options.Count == 0) return;
            dropdown.options[0].text = LocalizationService.Get(key);
            dropdown.RefreshShownValue();
        }

        private void RefreshSettingsLanguagePreview(float volume)
        {
            LocalizationService.PreviewLanguage(draftLanguageCode, () => RefreshSettingsLabels(volume));
            // B-219: 키 조작 변경 버튼은 ControlSchemePanel이 그리므로 초안 언어를 따로 넘긴다.
            if (controlSchemePanel != null) controlSchemePanel.SetLanguagePreview(draftLanguageCode);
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
            languageDropdown.SetValueWithoutNotify(Array.IndexOf(MenuLanguageCodes, draftLanguageCode));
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

            SettingsDropdownLabels.Apply(languageDropdown, MenuLanguageCodes.Select(MenuLanguageName).ToList());
        }

        private static string MenuLanguageName(string code)
        {
            var name = LocalizationService.GetLanguageName(code);
            if (name != code) return name;
            return code == GameLanguageCodes.Korean ? LanguageOptionLabels.Korean : LanguageOptionLabels.English;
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
            draftLanguageCode = MenuLanguageCodes[index];
            RefreshSettingsLanguagePreview(masterVolumeSlider != null ? masterVolumeSlider.value : 0.5f);
        }

        private void OnFrameRateDropdownChanged(int index)
        {
            draftFrameRate = FrameRatePresets.FromIndex(index);
        }

        private void OnMasterVolumeChanged(float value)
        {
            if (LocalizationService.CurrentCode != draftLanguageCode)
            {
                RefreshSettingsLanguagePreview(value);
            }
            else if (masterVolumeLabel != null)
            {
                masterVolumeLabel.text = SettingsMenuSkin.FormatVolume(settingsRoot, value);
            }

            MasterVolumePreviewChanged?.Invoke(value);
        }

        private void BringSettingsToFront()
        {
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

        private void RefreshSlotSelection(int selectedSlotId)
        {
            if (slotButtons == null)
            {
                return;
            }

            for (var i = 0; i < slotButtons.Length && i < 3; i++)
            {
                var button = slotButtons[i];
                if (button == null)
                {
                    continue;
                }

                var colors = button.colors;
                var card = button.GetComponent<SaveSlotCardView>();
                if (card != null) card.SetSelected(i == selectedSlotId - 1);
                if (!hasSlotDefaultColor[i])
                {
                    slotDefaultColors[i] = colors.normalColor;
                    hasSlotDefaultColor[i] = true;
                }

                colors.normalColor = i == selectedSlotId - 1
                    ? colors.pressedColor
                    : slotDefaultColors[i];
                // 호버는 프레임만 붙이므로 판 색은 호버로 밝아지지 않는다.
                // 클릭 뒤 EventSystem 선택 상태에서도 판 색이 달라지지 않게 같은 색으로 맞춘다.
                colors.highlightedColor = colors.normalColor;
                colors.selectedColor = colors.normalColor;
                button.colors = colors;
            }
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
            var codes = MenuLanguageCodes;
            draftLanguageCode = codes[(Array.IndexOf(codes, draftLanguageCode) + 1) % codes.Length];
            SyncLanguageDropdown();
            // 라벨 미리보기는 선택 언어 기준으로 갱신(적용 전 미리보기).
            RefreshSettingsLanguagePreview(masterVolumeSlider != null ? masterVolumeSlider.value : 0.5f);
        }

        private void WireSlot(int index, UnityEngine.Events.UnityAction action)
        {
            if (slotButtons != null && index < slotButtons.Length)
            {
                slotButtons[index]?.onClick.AddListener(action);
            }
        }

        private void UnwireSlot(int index, UnityEngine.Events.UnityAction action)
        {
            if (slotButtons != null && index < slotButtons.Length)
            {
                slotButtons[index]?.onClick.RemoveListener(action);
            }
        }

        private void SelectSlot1() => SlotSelected?.Invoke(1);
        private void SelectSlot2() => SlotSelected?.Invoke(2);
        private void SelectSlot3() => SlotSelected?.Invoke(3);
        private void OnContinue() => ContinueClicked?.Invoke();
        private void OnNewGame() => NewGameClicked?.Invoke();
        private void OnSettings() => SettingsClicked?.Invoke();
        private void OnQuit() => QuitClicked?.Invoke();
        private void OnOverwriteConfirm() => OverwriteConfirmClicked?.Invoke();
        private void OnOverwriteCancel() => OverwriteCancelClicked?.Invoke();
        private void OnDeleteConfirm() => DeleteConfirmClicked?.Invoke();
        private void OnDeleteCancel() => DeleteCancelClicked?.Invoke();
        private void OnSettingsApply() => SettingsApplyClicked?.Invoke();
        private void OnSettingsCancel() => SettingsCancelClicked?.Invoke();
        private void OnSettingsDefaults() => SettingsDefaultsClicked?.Invoke();
    }
}
