using System;
using SubTerra.App.State;
using SubTerra.App.Tutorial;
using SubTerra.App.UI.EmergencyRescue;
using SubTerra.App.UI.HUD;
using SubTerra.App.UI.Sell;
using SubTerra.Shared;
using SubTerra.Shared.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SubTerra.App.UI.Tutorial
{
    /// <summary>
    /// B-230 화면 아래 대화창. 창 안에는 이름·대사와 아래쪽 조작 줄(다음·건너뛰기·AUTO)만 두고, 말하는 캐릭터는 창 위에 선다
    /// (드론 왼쪽, 광부 오른쪽). 처음 열리거나 말하는 쪽이 바뀌면 TV처럼 켜진 뒤 글자가 나온다.
    /// 씬·프리팹에 넣지 않고 런타임에 만든다. 입력 판정은 TutorialDialogueController가 한다.
    /// </summary>
    public sealed class TutorialDialogueView : MonoBehaviour, IPointerClickHandler
    {
        /// <summary>건설창·퀘스트 안내·재사용 대기 창 위, 긴급 구출(31,000)·설정(32,760) 아래.</summary>
        public const int SortingOrder = 30_800;
        public const string PortraitRoot = "TutorialDialogue/";
        public const string FrameName = "dialogue_frame";

        private static readonly Vector2 WindowSize = new Vector2(1500f, 270f);
        private const float WindowBottom = 28f;
        private const float PortraitX = 560f;
        private const float PortraitSize = 310f;
        /// <summary>초상 아래 끝이 놓이는 높이. 창 위 끝보다 조금 낮아 잘린 면이 프레임 뒤에 가려진다.</summary>
        private const float PortraitBottom = WindowBottom + 258f;
        /// <summary>드론 그림은 아래 여백이 커서 그만큼 내려 창 바로 위에 띄운다.</summary>
        private const float DroneDrop = 45f;
        /// <summary>창 가운데 기준 조작 줄(다음·건너뛰기·AUTO)의 높이.</summary>
        private const float ControlsY = -73f;
        /// <summary>프레임 그림의 모서리 조각(9-slice)이 화면에서 차지하는 크기.</summary>
        private const float FrameCorner = 103f;

        private RectTransform window;
        private Image portrait;
        private Image flash;
        private TMP_Text speaker;
        private TMP_Text body;
        private TMP_Text nextLabel;
        private TMP_Text skipLabel;
        private TMP_Text autoLabel;
        private RectTransform nextMark;
        private Button skipButton;
        private ResourceSellButton autoButton;
        private TutorialDialogueLine line;
        private float appearDuration;
        private float elapsed;
        private int characterCount;

        public event Action AdvanceRequested;
        public event Action SkipRequested;
        public event Action AutoToggleRequested;

        public bool IsShown => gameObject.activeSelf;
        public bool IsAppearing => elapsed < appearDuration;
        /// <summary>창이 켜지는 중이거나 글자가 아직 다 나오지 않았는지.</summary>
        public bool IsRevealing => IsAppearing || body.maxVisibleCharacters < characterCount;
        public TMP_Text Body => body;
        public int CharacterCount => characterCount;
        public string SpeakerName => speaker.text;
        public string SkipText => skipLabel.text;
        public string AutoText => autoLabel.text;
        public Image Portrait => portrait;
        public RectTransform Window => window;
        public Button SkipButton => skipButton;
        public Button AutoButton => autoButton.Button;

        public static TutorialDialogueView Create()
        {
            var go = new GameObject("TutorialDialogue", typeof(RectTransform));
            var view = go.AddComponent<TutorialDialogueView>();
            view.Build(ResolveFont());
            go.SetActive(false);
            return view;
        }

        private static TMP_FontAsset ResolveFont()
        {
            // 브리핑 전용 고정 글꼴을 잡지 않도록 본문 글꼴을 가진 에셋에서 직접 가져온다.
            var skin = Resources.Load<MineResetTimedPopupSkin>(MineResetTimedPopupSkin.ResourcePath);
            return skin != null && skin.font != null ? skin.font : TMP_Settings.defaultFontAsset;
        }

        /// <param name="opening">대화 묶음의 첫 줄. 말하는 쪽이 그대로여도 TV 켜짐을 보인다.</param>
        public void Show(TutorialDialogueLine next, bool opening = false)
        {
            var powerOn = opening || !gameObject.activeSelf || next.Speaker != line.Speaker;
            gameObject.SetActive(true);
            line = next;
            elapsed = 0f;
            appearDuration = powerOn && !AccessibilityPreferences.ReduceMotion ? TutorialDialogueMotion.Duration : 0f;
            Render();
            ApplyMotion();
            body.maxVisibleCharacters = 0;
        }

        public void Hide() => gameObject.SetActive(false);

        public void RevealAll()
        {
            elapsed = Mathf.Max(elapsed, appearDuration);
            ApplyMotion();
            body.maxVisibleCharacters = characterCount;
        }

        /// <summary>멈춤 중에도 돌도록 unscaled 시간을 받는다.</summary>
        public void Tick(float deltaTime)
        {
            if (IsRevealing)
            {
                var appearing = IsAppearing;
                elapsed += deltaTime;
                if (appearing) ApplyMotion();
                if (!IsAppearing)
                    body.maxVisibleCharacters = TutorialDialoguePreferences.VisibleCharacters(
                        TutorialDialoguePreferences.TextSpeed, elapsed - appearDuration, characterCount);
            }

            var bob = AccessibilityPreferences.ReduceMotion ? 0f : Mathf.Sin(Time.unscaledTime * 6f) * 4f;
            nextMark.anchoredPosition = new Vector2(nextMark.anchoredPosition.x, ControlsY + bob);
        }

        public void RefreshAuto()
        {
            var on = TutorialDialoguePreferences.AutoAdvance;
            autoLabel.text = LocalizationService.Get(on ? "tutorial.dialogue.auto_on" : "tutorial.dialogue.auto_off");
            autoButton.SetVariant(on ? ResourceSellButton.Variant.Primary : ResourceSellButton.Variant.Normal);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData == null || eventData.button == PointerEventData.InputButton.Left) AdvanceRequested?.Invoke();
        }

        private void OnEnable()
        {
            LocalizationService.LanguageChanged += OnLanguageChanged;
            PlayerGenderPresentation.Changed += OnGenderChanged;
        }

        private void OnDisable()
        {
            LocalizationService.LanguageChanged -= OnLanguageChanged;
            PlayerGenderPresentation.Changed -= OnGenderChanged;
        }

        private void OnLanguageChanged()
        {
            var finished = !IsRevealing;
            var visible = body.maxVisibleCharacters;
            Render();
            body.maxVisibleCharacters = finished ? characterCount : Mathf.Min(visible, characterCount);
        }

        private void OnGenderChanged(PlayerGender gender) => ApplyPortrait();

        private void Render()
        {
            var isDrone = line.Speaker == TutorialSpeaker.Drone;
            ApplyPortrait();
            speaker.text = LocalizationService.Get(
                isDrone ? "tutorial.dialogue.speaker.drone" : "tutorial.dialogue.speaker.miner");
            speaker.color = isDrone ? ResourceSellUi.Teal : ResourceSellUi.Gold;
            speaker.alignment = isDrone ? TextAlignmentOptions.Left : TextAlignmentOptions.Right;
            nextLabel.text = LocalizationService.Get("tutorial.dialogue.next") + "  Enter";
            skipLabel.text = LocalizationService.Get("tutorial.dialogue.skip") + "  Esc";
            RefreshAuto();
            body.text = string.IsNullOrEmpty(line.Key) ? string.Empty : LocalizationService.Get(line.Key);
            body.maxVisibleCharacters = int.MaxValue;
            body.ForceMeshUpdate(true);
            characterCount = body.textInfo.characterCount;
        }

        private void ApplyPortrait()
        {
            var isDrone = line.Speaker == TutorialSpeaker.Drone;
            var name = isDrone ? "portrait_drone"
                : PlayerGenderPresentation.Current == PlayerGender.Female ? "portrait_miner_female" : "portrait_miner_male";
            portrait.sprite = Resources.Load<Sprite>(PortraitRoot + name);
            portrait.rectTransform.anchoredPosition =
                isDrone ? new Vector2(-PortraitX, PortraitBottom - DroneDrop) : new Vector2(PortraitX, PortraitBottom);
        }

        private void ApplyMotion()
        {
            var on = !IsAppearing;
            var width = on ? 1f : TutorialDialogueMotion.Width(elapsed);
            var height = on ? 1f : TutorialDialogueMotion.Height(elapsed);
            window.localScale = new Vector3(width, height, 1f);
            // 광부 원본은 오른쪽을 보고 있어 화면 안쪽을 보도록 뒤집는다.
            portrait.rectTransform.localScale =
                new Vector3(line.Speaker == TutorialSpeaker.Drone ? 1f : -1f, height, 1f);
            flash.enabled = !on;
            flash.color = new Color(0.8f, 1f, 1f, on ? 0f : TutorialDialogueMotion.Flash(elapsed));
        }

        private void Build(TMP_FontAsset font)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            // 화면 전체가 클릭을 받아 뒤의 버튼·월드가 눌리지 않는다.
            var dim = ResourceSellUi.Image(transform, "Dim", null, new Color(0f, 0f, 0f, 0.35f));
            dim.raycastTarget = true;

            // 창보다 먼저 만들어 아래 끝이 프레임 뒤에 가려진다.
            portrait = ResourceSellUi.AddImage(Bottom("Portrait", new Vector2(0.5f, 0f),
                PortraitBottom, new Vector2(PortraitSize, PortraitSize)), null, Color.white);
            portrait.preserveAspect = true;

            window = Bottom("Window", new Vector2(0.5f, 0.5f), WindowBottom + WindowSize.y * 0.5f, WindowSize);
            BuildWindow(font);
        }

        private void BuildWindow(TMP_FontAsset font)
        {
            // 자원 판매 창과 같은 남색 바탕·육각 무늬에 모서리가 직각인 프레임을 얹는다.
            var panel = ResourceSellUi.Image(window, "Panel", null,
                ResourceSellUi.WithAlpha(ResourceSellUi.Card, 1f));
            Inset(panel.rectTransform, 12f);
            var hex = ResourceSellUi.Image(window, "Hex", ResourceSellArt.HexTile(),
                ResourceSellUi.WithAlpha(ResourceSellUi.Teal, 0.06f));
            hex.type = Image.Type.Tiled;
            Inset(hex.rectTransform, 28f);
            var frameSprite = Resources.Load<Sprite>(PortraitRoot + FrameName);
            var frame = ResourceSellUi.Image(window, "Frame",
                frameSprite != null ? frameSprite : ResourceSellArt.ChamferOutline(),
                frameSprite != null ? Color.white : ResourceSellUi.Teal);
            if (frameSprite != null)
                frame.pixelsPerUnitMultiplier =
                    frameSprite.border.x * 100f / (frameSprite.pixelsPerUnit * FrameCorner);

            speaker = EmergencyRescueUi.Text(window, "Speaker", font, 30f, FontStyles.Bold, ResourceSellUi.Teal,
                TextAlignmentOptions.Left, new Vector2(0f, 72f), new Vector2(1364f, 42f));
            body = EmergencyRescueUi.Text(window, "Body", font, 31f, FontStyles.Normal, ResourceSellUi.TextMain,
                TextAlignmentOptions.TopLeft, new Vector2(0f, -1f), new Vector2(1364f, 98f));
            body.textWrappingMode = TextWrappingModes.Normal;
            body.enableAutoSizing = true;
            body.fontSizeMin = 24f;
            body.fontSizeMax = 31f;
            body.lineSpacing = 6f;

            // 조작 줄: 오른쪽 끝부터 AUTO, 건너뛰기, 다음.
            nextLabel = EmergencyRescueUi.Text(window, "NextLabel", font, 20f, FontStyles.Bold,
                ResourceSellUi.TextMuted, TextAlignmentOptions.Right, new Vector2(131f, ControlsY), new Vector2(260f, 34f));
            nextMark = EmergencyRescueUi.Image(window, "NextMark",
                TutorialHintArt.Arrow(TutorialHintArt.ArrowLayers - 1),
                new Vector2(284f, ControlsY), new Vector2(26f, 33f), ResourceSellUi.Teal).rectTransform;
            nextMark.localRotation = Quaternion.Euler(0f, 0f, 180f);
            var skip = ResourceSellButton.Create(window, "Skip", 1068f, 186f, 202f, 44f, font, "-", 20f,
                ResourceSellButton.Variant.Normal);
            skipButton = skip.Button;
            skipLabel = skip.GetComponentInChildren<TMP_Text>(true);
            skipButton.onClick.AddListener(() => SkipRequested?.Invoke());
            autoButton = ResourceSellButton.Create(window, "Auto", 1286f, 186f, 146f, 44f, font, "-", 20f,
                ResourceSellButton.Variant.Primary);
            autoLabel = autoButton.GetComponentInChildren<TMP_Text>(true);
            autoButton.Button.onClick.AddListener(() => AutoToggleRequested?.Invoke());

            flash = ResourceSellUi.Image(window, "Flash", null, Color.clear);
            Inset(flash.rectTransform, 6f);
            flash.enabled = false;
        }

        /// <summary>화면 아래 가운데에서 y만큼 올린 자리.</summary>
        private RectTransform Bottom(string name, Vector2 pivot, float y, Vector2 size)
        {
            var rect = EmergencyRescueUi.Rect(transform, name, Vector2.zero, size);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = pivot;
            rect.anchoredPosition = new Vector2(0f, y);
            return rect;
        }

        private static void Inset(RectTransform rect, float inset)
        {
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }
    }
}
