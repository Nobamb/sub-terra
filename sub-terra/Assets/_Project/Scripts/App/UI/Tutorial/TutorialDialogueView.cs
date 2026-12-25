using System;
using SubTerra.App.State;
using SubTerra.App.Tutorial;
using SubTerra.App.UI.EmergencyRescue;
using SubTerra.App.UI.HUD;
using SubTerra.Shared;
using SubTerra.Shared.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SubTerra.App.UI.Tutorial
{
    /// <summary>
    /// B-230 화면 아래 대화창. 드론은 왼쪽, 광부는 오른쪽 초상을 쓰고 말하지 않는 쪽은 어둡게 한다.
    /// 씬·프리팹에 넣지 않고 런타임에 만든다. 입력 판정은 TutorialDialogueController가 한다.
    /// </summary>
    public sealed class TutorialDialogueView : MonoBehaviour, IPointerClickHandler
    {
        /// <summary>건설창·퀘스트 안내·재사용 대기 창 위, 긴급 구출(31,000)·설정(32,760) 아래.</summary>
        public const int SortingOrder = 30_800;
        public const float CharactersPerSecond = 45f;
        public const string PortraitRoot = "TutorialDialogue/";

        private static readonly Color PanelColor = new Color(0.035f, 0.065f, 0.095f, 1f);
        private static readonly Color PortraitBack = new Color(0.08f, 0.14f, 0.19f, 1f);
        private static readonly Color Dimmed = new Color(0.34f, 0.36f, 0.42f, 1f);
        private static readonly Color NameText = new Color(0.03f, 0.08f, 0.1f, 1f);

        private sealed class Side
        {
            public RectTransform Root;
            public Image Portrait;
            public Image Edge;
            public GameObject NamePlate;
            public TMP_Text Name;
        }

        private Side drone;
        private Side miner;
        private TMP_Text body;
        private TMP_Text nextLabel;
        private TMP_Text skipLabel;
        private RectTransform nextMark;
        private Button skipButton;
        private TutorialDialogueLine line;
        private float revealTime;
        private int characterCount;

        public event Action AdvanceRequested;
        public event Action SkipRequested;

        public bool IsShown => gameObject.activeSelf;
        public bool IsRevealing => body.maxVisibleCharacters < characterCount;
        public TMP_Text Body => body;
        public string SpeakerName => (line.Speaker == TutorialSpeaker.Drone ? drone : miner).Name.text;
        public string SkipText => skipLabel.text;
        public Sprite MinerPortrait => miner.Portrait.sprite;
        public Button SkipButton => skipButton;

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

        public void Show(TutorialDialogueLine next)
        {
            gameObject.SetActive(true);
            line = next;
            revealTime = 0f;
            Render();
            body.maxVisibleCharacters = 0;
        }

        public void Hide() => gameObject.SetActive(false);

        public void RevealAll() => body.maxVisibleCharacters = characterCount;

        /// <summary>멈춤 중에도 돌도록 unscaled 시간을 받는다.</summary>
        public void Tick(float deltaTime)
        {
            if (IsRevealing)
            {
                revealTime += deltaTime;
                body.maxVisibleCharacters = Mathf.Min(characterCount, Mathf.FloorToInt(revealTime * CharactersPerSecond));
            }

            var bob = AccessibilityPreferences.ReduceMotion ? 0f : Mathf.Sin(Time.unscaledTime * 6f) * 4f;
            nextMark.anchoredPosition = new Vector2(742f, -110f + bob);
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
            var revealing = IsRevealing;
            var visible = body.maxVisibleCharacters;
            Render();
            body.maxVisibleCharacters = revealing ? Mathf.Min(visible, characterCount) : characterCount;
        }

        private void OnGenderChanged(PlayerGender gender) => ApplyMinerPortrait();

        private void Render()
        {
            var isDrone = line.Speaker == TutorialSpeaker.Drone;
            Highlight(drone, isDrone);
            Highlight(miner, !isDrone);
            ApplyMinerPortrait();
            drone.Name.text = LocalizationService.Get("tutorial.dialogue.speaker.drone");
            miner.Name.text = LocalizationService.Get("tutorial.dialogue.speaker.miner");
            nextLabel.text = LocalizationService.Get("tutorial.dialogue.next") + "  Enter";
            skipLabel.text = LocalizationService.Get("tutorial.dialogue.skip") + "  Esc";
            body.text = string.IsNullOrEmpty(line.Key) ? string.Empty : LocalizationService.Get(line.Key);
            body.maxVisibleCharacters = int.MaxValue;
            body.ForceMeshUpdate(true);
            characterCount = body.textInfo.characterCount;
        }

        private static void Highlight(Side side, bool speaking)
        {
            side.Portrait.color = speaking ? Color.white : Dimmed;
            side.Edge.color = EmergencyRescueUi.WithAlpha(EmergencyRescueUi.Teal, speaking ? 0.95f : 0.2f);
            side.NamePlate.SetActive(speaking);
        }

        private void ApplyMinerPortrait()
        {
            var name = PlayerGenderPresentation.Current == PlayerGender.Female
                ? "portrait_miner_female" : "portrait_miner_male";
            miner.Portrait.sprite = Resources.Load<Sprite>(PortraitRoot + name);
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
            var dim = EmergencyRescueUi.Image(transform, "Dim", null, Vector2.zero, Vector2.zero,
                new Color(0f, 0f, 0f, 0.35f));
            EmergencyRescueUi.Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            var panel = Sliced(transform, "Panel", TutorialHintArt.Panel(), Vector2.zero, new Vector2(1640f, 290f), PanelColor);
            panel.raycastTarget = true;
            var panelRect = panel.rectTransform;
            panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = new Vector2(0.5f, 0f);
            panelRect.anchoredPosition = new Vector2(0f, 28f);
            var edge = Sliced(panelRect, "Edge", TutorialHintArt.Frame(), Vector2.zero, Vector2.zero,
                EmergencyRescueUi.WithAlpha(EmergencyRescueUi.TealDeep, 0.8f));
            EmergencyRescueUi.Stretch(edge.rectTransform);

            drone = BuildSide(panelRect, "Drone", -681f, font);
            drone.Portrait.sprite = Resources.Load<Sprite>(PortraitRoot + "portrait_drone");
            miner = BuildSide(panelRect, "Miner", 681f, font);
            // 원본이 오른쪽을 보고 있어 드론을 마주 보도록 뒤집는다.
            miner.Portrait.rectTransform.localScale = new Vector3(-1f, 1f, 1f);

            body = EmergencyRescueUi.Text(panelRect, "Body", font, 32f, FontStyles.Normal, EmergencyRescueUi.TextMain,
                TextAlignmentOptions.TopLeft, new Vector2(0f, 14f), new Vector2(1070f, 208f));
            body.textWrappingMode = TextWrappingModes.Normal;
            body.enableAutoSizing = true;
            body.fontSizeMin = 24f;
            body.fontSizeMax = 32f;
            body.lineSpacing = 8f;

            nextLabel = EmergencyRescueUi.Text(panelRect, "NextLabel", font, 22f, FontStyles.Normal,
                EmergencyRescueUi.TextMuted, TextAlignmentOptions.Right, new Vector2(400f, -112f), new Vector2(260f, 34f));
            var mark = EmergencyRescueUi.Image(panelRect, "NextMark", TutorialHintArt.Arrow(TutorialHintArt.ArrowLayers - 1),
                Vector2.zero, new Vector2(30f, 38f), EmergencyRescueUi.Teal);
            nextMark = mark.rectTransform;
            nextMark.localRotation = Quaternion.Euler(0f, 0f, 180f);
            nextMark.anchoredPosition = new Vector2(542f, -110f);

            var skip = Sliced(panelRect, "Skip", TutorialHintArt.Panel(), new Vector2(690f, 178f),
                new Vector2(252f, 80f), PanelColor);
            skip.raycastTarget = true;
            var skipEdge = Sliced(skip.rectTransform, "Edge", TutorialHintArt.Frame(), Vector2.zero, Vector2.zero,
                EmergencyRescueUi.WithAlpha(EmergencyRescueUi.Teal, 0.7f));
            EmergencyRescueUi.Stretch(skipEdge.rectTransform);
            skipButton = skip.gameObject.AddComponent<Button>();
            skipButton.targetGraphic = skip;
            var colors = skipButton.colors;
            colors.highlightedColor = new Color(2.4f, 2.4f, 2.4f, 1f);
            colors.colorMultiplier = 1f;
            skipButton.colors = colors;
            // Enter·Space가 선택된 버튼을 누르지 않게 키보드 탐색에서 뺀다.
            var navigation = skipButton.navigation;
            navigation.mode = Navigation.Mode.None;
            skipButton.navigation = navigation;
            skipButton.onClick.AddListener(() => SkipRequested?.Invoke());
            skipLabel = EmergencyRescueUi.Text(skip.rectTransform, "Label", font, 24f, FontStyles.Bold,
                EmergencyRescueUi.TextMain, TextAlignmentOptions.Center, Vector2.zero, new Vector2(230f, 40f));
        }

        private static Side BuildSide(RectTransform panel, string name, float x, TMP_FontAsset font)
        {
            var side = new Side { Root = EmergencyRescueUi.Rect(panel, name, new Vector2(x, 0f), new Vector2(230f, 290f)) };
            var back = Sliced(side.Root, "Back", TutorialHintArt.Panel(), new Vector2(0f, 25f),
                new Vector2(220f, 220f), PortraitBack);
            side.Portrait = EmergencyRescueUi.Image(back.rectTransform, "Portrait", null, Vector2.zero,
                new Vector2(188f, 188f), Color.white);
            side.Portrait.preserveAspect = true;
            side.Edge = Sliced(back.rectTransform, "Edge", TutorialHintArt.Frame(), Vector2.zero, Vector2.zero,
                EmergencyRescueUi.Teal);
            EmergencyRescueUi.Stretch(side.Edge.rectTransform);
            var plate = Sliced(side.Root, "NamePlate", TutorialHintArt.Panel(), new Vector2(0f, -106f),
                new Vector2(228f, 68f), EmergencyRescueUi.Teal);
            side.NamePlate = plate.gameObject;
            side.Name = EmergencyRescueUi.Text(plate.rectTransform, "Name", font, 25f, FontStyles.Bold, NameText,
                TextAlignmentOptions.Center, Vector2.zero, new Vector2(210f, 38f));
            return side;
        }

        // Panel·Frame 그림은 사방 14가 빛 여백이라 보이는 크기는 size보다 28 작다.
        private static Image Sliced(Transform parent, string name, Sprite sprite, Vector2 position, Vector2 size, Color color)
        {
            var image = EmergencyRescueUi.Image(parent, name, sprite, position, size, color);
            image.type = sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            return image;
        }
    }
}
