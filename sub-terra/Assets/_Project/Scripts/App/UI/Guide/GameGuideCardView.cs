using static SubTerra.Shared.Localization.LocalizationService;
using System;
using System.Collections.Generic;
using SubTerra.App.Core.Data;
using SubTerra.Shared.Localization;
using SubTerra.App.UI.Sell;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SubTerra.App.UI.Guide
{
    /// <summary>
    /// 목록 카드 한 장. 조작·메커니즘 카드(제목·정지 썸네일·키 또는 요약)와 자원·시설 카드(아이콘 또는 썸네일·이름·분류·요약)가
    /// 같은 컴포넌트를 쓴다. 선택은 청록 테두리와 면 색 차이로 구분한다.
    /// </summary>
    public sealed class GameGuideCardView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public enum Layout
        {
            Wide = 0,
            Icon = 1
        }

        public const float WideWidth = 390f;
        public const float WideHeight = 218f;
        public const float WideTitleY = 8f;
        public const float WideTitleHeight = 36f;
        public const float IconWidth = 256f;
        public const float IconHeight = 112f;

        private static readonly Color FaceIdle = new Color(0.035f, 0.07f, 0.10f, 0.96f);
        private static readonly Color FaceHover = new Color(0.06f, 0.13f, 0.18f, 0.98f);
        private static readonly Color FaceSelected = new Color(0.05f, 0.19f, 0.24f, 1f);

        private Image face;
        private Image border;
        private Image glow;
        private float hover;
        private float lastHover = -1f;
        private bool hovered;
        private bool selected;
        private bool lastSelected;

        public GuideCardDef Def { get; private set; }
        public GameGuideStageView Stage { get; private set; }
        public Button Button { get; private set; }
        public Layout CardLayout { get; private set; }
        public bool IsSelected => selected;
        public Color FaceColor => face != null ? face.color : Color.clear;
        public Color BorderColor => border != null ? border.color : Color.clear;
        public RectTransform Rect => (RectTransform)transform;

        public event Action<string> Clicked;

        public void SetSelected(bool value)
        {
            if (selected == value && lastHover >= 0f)
            {
                return;
            }

            selected = value;
            Apply(true);
        }

        public void OnPointerEnter(PointerEventData eventData) => hovered = true;

        public void OnPointerExit(PointerEventData eventData) => hovered = false;

        private void OnDisable()
        {
            hovered = false;
            hover = 0f;
            Apply(true);
        }

        private void Update()
        {
            var target = hovered ? 1f : 0f;
            if (!Mathf.Approximately(hover, target))
            {
                hover = Mathf.MoveTowards(hover, target, Time.unscaledDeltaTime / 0.1f);
                Apply(false);
            }
        }

        private void Apply(bool force)
        {
            if (!force && Mathf.Approximately(hover, lastHover) && selected == lastSelected)
            {
                return;
            }

            lastHover = hover;
            lastSelected = selected;
            var baseFace = selected ? FaceSelected : Color.Lerp(FaceIdle, FaceHover, hover);
            face.color = baseFace;
            border.color = ResourceSellUi.WithAlpha(ResourceSellUi.Teal, selected ? 1f : Mathf.Lerp(0.26f, 0.7f, hover));
            glow.color = ResourceSellUi.WithAlpha(ResourceSellUi.Teal, selected ? 0.34f : hover * 0.14f);
        }

        internal static string IconKeyFor(GuideCardDef def)
        {
            if (def.Kind == GuideCardKind.Resource)
            {
                return def.SourceId == DataIds.Currency.Gold ? "icon.gold" : "item:" + def.SourceId;
            }

            if (def.Kind == GuideCardKind.Facility)
            {
                return string.IsNullOrEmpty(def.SourceId) ? "fac.elevator" : "bld:" + def.SourceId;
            }

            return string.Empty;
        }

        internal static GameGuideCardView Create(
            Transform parent,
            GuideCardDef def,
            Layout layout,
            float x,
            float y,
            TMP_FontAsset font,
            IGuideSprites sprites)
        {
            var width = layout == Layout.Wide ? WideWidth : IconWidth;
            var height = layout == Layout.Wide ? WideHeight : IconHeight;
            var rect = ResourceSellUi.Place(parent, "Card_" + def.Id, x, y, width, height);
            var glowImage = ResourceSellUi.Image(rect, "Glow", ResourceSellArt.SoftRect(), Color.clear);
            glowImage.rectTransform.offsetMin = new Vector2(-10f, -10f);
            glowImage.rectTransform.offsetMax = new Vector2(10f, 10f);
            var faceImage = ResourceSellUi.Image(rect, "Face", ResourceSellArt.ChamferFill(), FaceIdle);
            faceImage.raycastTarget = true;
            var borderImage = ResourceSellUi.Image(rect, "Border", ResourceSellArt.ChamferOutline(), ResourceSellUi.Teal);

            var view = rect.gameObject.AddComponent<GameGuideCardView>();
            view.Def = def;
            view.CardLayout = layout;
            view.face = faceImage;
            view.border = borderImage;
            view.glow = glowImage;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = faceImage;
            button.transition = Selectable.Transition.None;
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            button.onClick.AddListener(() => view.Clicked?.Invoke(def.Id));
            view.Button = button;

            if (layout == Layout.Wide)
            {
                BuildWide(view, rect, def, font, sprites);
            }
            else
            {
                BuildIcon(view, rect, def, font, sprites);
            }

            view.Apply(true);
            return view;
        }

        public const float StepWidth = 236f;
        public const float StepHeight = 164f;

        /// <summary>첫 탐사 안내의 단계 타일(번호·제목·작은 장면·설명). 선택하면 대상 카드로 이동한다.</summary>
        internal static GameGuideCardView CreateStepTile(
            Transform parent,
            GuideFirstStep step,
            int stepIndex,
            float x,
            float y,
            TMP_FontAsset font,
            IGuideSprites sprites)
        {
            var rect = ResourceSellUi.Place(parent, "Step_" + step.Number, x, y, StepWidth, StepHeight);
            var glowImage = ResourceSellUi.Image(rect, "Glow", ResourceSellArt.SoftRect(), Color.clear);
            glowImage.rectTransform.offsetMin = new Vector2(-10f, -10f);
            glowImage.rectTransform.offsetMax = new Vector2(10f, 10f);
            var faceImage = ResourceSellUi.Image(rect, "Face", ResourceSellArt.ChamferFill(), FaceIdle);
            faceImage.raycastTarget = true;
            var borderImage = ResourceSellUi.Image(rect, "Border", ResourceSellArt.ChamferOutline(), ResourceSellUi.Teal);

            var view = rect.gameObject.AddComponent<GameGuideCardView>();
            view.Def = GameGuideCatalog.Get(step.TargetCardId);
            view.CardLayout = Layout.Wide;
            view.face = faceImage;
            view.border = borderImage;
            view.glow = glowImage;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = faceImage;
            button.transition = Selectable.Transition.None;
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            var targetId = step.TargetCardId;
            button.onClick.AddListener(() => view.Clicked?.Invoke(targetId));
            view.Button = button;

            var chipRect = ResourceSellUi.Place(rect, "Number", 10f, 10f, 42f, 26f);
            ResourceSellUi.AddImage(chipRect, ResourceSellArt.ChamferFill(), ResourceSellUi.TealDeep);
            var number = ResourceSellUi.Label(chipRect, "Text", 0f, 0f, 42f, 26f, font, 18f, FontStyles.Bold,
                ResourceSellUi.Navy, TextAlignmentOptions.Center);
            number.text = step.Number;
            var title = ResourceSellUi.Label(rect, "Title", 60f, 8f, StepWidth - 68f, 30f, font, 20f, FontStyles.Bold,
                Color.white, TextAlignmentOptions.MidlineLeft);
            LocalizedUiText.Bind(title, () => GameGuideCatalog.FirstSteps[stepIndex].Title);
            title.overflowMode = TextOverflowModes.Ellipsis;

            var stageWidth = StepWidth - 20f;
            view.Stage = GameGuideStageView.Create(rect, "Thumb", 10f, 42f, stageWidth, stageWidth * 0.375f, font, sprites);
            view.Stage.EnableVideo(GuideVideoMode.Thumbnail, step.DemoId);
            if (GuideDemoLibrary.TryGet(step.DemoId, out var clip))
            {
                view.Stage.Bind(clip, false);
                view.Stage.ShowThumb();
            }

            var caption = ResourceSellUi.Label(rect, "Caption", 10f, 42f + stageWidth * 0.375f + 4f, stageWidth, 28f, font,
                16f, FontStyles.Normal, ResourceSellUi.TextMuted, TextAlignmentOptions.MidlineLeft);
            LocalizedUiText.Bind(caption, () => GameGuideCatalog.FirstSteps[stepIndex].Caption);
            caption.overflowMode = TextOverflowModes.Ellipsis;
            view.Apply(true);
            return view;
        }

        private static void BuildWide(GameGuideCardView view, RectTransform rect, GuideCardDef def, TMP_FontAsset font,
            IGuideSprites sprites)
        {
            // 24pt 글자의 줄 높이(약 34.8)보다 칸이 낮으면 Ellipsis가 글자를 통째로 지운다.
            var title = ResourceSellUi.Label(rect, "Title", 16f, WideTitleY, WideWidth - 32f, WideTitleHeight, font, 24f,
                FontStyles.Bold, Color.white, TextAlignmentOptions.MidlineLeft);
            title.text = def.Title;
            title.overflowMode = TextOverflowModes.Ellipsis;

            view.Stage = GameGuideStageView.Create(rect, "Thumb", 12f, 46f, WideWidth - 24f, (WideWidth - 24f) * 0.375f, font, sprites);
            view.Stage.EnableVideo(GuideVideoMode.Thumbnail);
            if (GuideDemoLibrary.TryGet(def.DemoId, out var clip))
            {
                view.Stage.Bind(clip, false);
                view.Stage.ShowThumb();
            }

            const float rowY = 46f + (WideWidth - 24f) * 0.375f + 6f;
            if (!string.IsNullOrEmpty(def.Keys))
            {
                GuideKeyCapView.BuildRow(rect, def.Keys, 16f, rowY, 28f, font, null);
            }
            else
            {
                var summary = ResourceSellUi.Label(rect, "Summary", 16f, rowY, WideWidth - 32f, 28f, font, 17f,
                    FontStyles.Normal, ResourceSellUi.TextMuted, TextAlignmentOptions.MidlineLeft);
                summary.text = def.Summary;
                summary.overflowMode = TextOverflowModes.Ellipsis;
            }
        }

        private static void BuildIcon(GameGuideCardView view, RectTransform rect, GuideCardDef def, TMP_FontAsset font,
            IGuideSprites sprites)
        {
            var english = Current == GameLanguage.English;
            if (def.Kind == GuideCardKind.Facility && GuideDemoLibrary.TryGet(def.DemoId, out var clip))
            {
                view.Stage = GameGuideStageView.Create(rect, "Thumb", 8f, 32f, 92f, 48f, font, sprites);
                view.Stage.EnableVideo(GuideVideoMode.Thumbnail);
                view.Stage.Bind(clip, false);
                view.Stage.ShowThumb();
            }
            else
            {
                var iconRect = ResourceSellUi.Place(rect, "Icon", 12f, 16f, 80f, 80f);
                var icon = ResourceSellUi.AddImage(iconRect, sprites != null ? sprites.Get(IconKeyFor(def)) : null, Color.white);
                icon.preserveAspect = true;
                icon.enabled = icon.sprite != null;
            }

            // 영어 제목 두 줄에 필요한 높이를 확보하되 한글 카드 위치와 3열 그리드는 유지한다.
            var name = ResourceSellUi.Label(rect, "Name", english ? 100f : 104f, english ? 1f : 10f,
                IconWidth - (english ? 104f : 112f), english ? 47f : 32f,
                font, 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.MidlineLeft);
            name.text = def.Title;
            name.enableAutoSizing = true;
            name.fontSizeMax = 22f;
            name.fontSizeMin = 15f;
            if (english)
            {
                name.textWrappingMode = TextWrappingModes.Normal;
                // 자동 크기 맞춤이 글자 외곽선을 카드 경계까지 밀지 않도록 여유를 둔다.
                name.margin = new Vector4(0f, 0f, 3f, 0f);
                name.overflowMode = TextOverflowModes.Ellipsis;
            }

            var tagText = def.Kind == GuideCardKind.Resource ? LocalizationService.Get("guide.badge.resource") : LocalizationService.Get("guide.badge.facility");
            // 기준 크기(영어 74x22, 한국어 52x24)에서 가로/세로 10% 확대, 세로 중심은 유지
            var baseTagHeight = english ? 22f : 24f;
            var tagWidth = (english ? 74f : 52f) * 1.1f;
            var tagHeight = baseTagHeight * 1.1f;
            var tagY = (english ? 51f : 46f) - (tagHeight - baseTagHeight) * 0.5f;
            var tagRect = ResourceSellUi.Place(rect, "Tag", 104f, tagY, tagWidth, tagHeight);
            ResourceSellUi.AddImage(tagRect, ResourceSellArt.ChamferFill(), new Color(0.10f, 0.20f, 0.27f, 1f));
            var tagBorder = ResourceSellUi.Image(tagRect, "Line", ResourceSellArt.ChamferOutline(),
                ResourceSellUi.WithAlpha(ResourceSellUi.Teal, 0.35f));
            tagBorder.raycastTarget = false;
            var tag = ResourceSellUi.Label(tagRect, "Text", 0f, 0f, tagWidth, tagHeight, font, 15f, FontStyles.Bold,
                new Color(0.78f, 0.92f, 0.97f, 1f), TextAlignmentOptions.Center);
            tag.text = tagText;

            var summary = ResourceSellUi.Label(rect, "Summary", 104f, english ? 75f : 72f, IconWidth - 112f, 36f,
                font, 14f, FontStyles.Normal, ResourceSellUi.TextMuted, TextAlignmentOptions.TopLeft);
            summary.textWrappingMode = TextWrappingModes.Normal;
            summary.text = def.Summary;
            if (english)
            {
                summary.enableAutoSizing = true;
                summary.fontSizeMin = 11f;
                summary.fontSizeMax = 14f;
                summary.overflowMode = TextOverflowModes.Ellipsis;
            }
        }
    }
}
