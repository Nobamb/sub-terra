using System;
using System.Collections.Generic;
using SubTerra.App.Tutorial;
using SubTerra.App.UI.EmergencyRescue;
using SubTerra.Shared;
using SubTerra.Shared.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SubTerra.App.UI.Tutorial
{
    /// <summary>
    /// B-228 스포트라이트와 조작키 표시. 레이캐스터가 없는 전용 Canvas라 클릭과 키 입력을 막지 않는다.
    /// 대상 찾기는 하지 않고, 호출자가 넘긴 화면 좌표(픽셀) 사각형만 비춘다.
    /// </summary>
    public sealed class TutorialHintOverlay : MonoBehaviour
    {
        public const int MaxHoles = 4;
        private const int MaskWidth = 256;
        private const int MaskHeight = 144;
        private const float HolePadding = 10f;
        private const float HoleCorner = 14f;
        private const float HoleFeather = 14f;
        private const float DimAlpha = 0.5f;
        private const float CapHeight = 44f;
        private const float PanelHeight = 68f;
        private const float PanelGap = 16f;
        private const float EdgeMargin = 28f;

        private const float PointerWidth = 104f;
        private const float PointerLength = 130f;
        private const float PointerPeriod = 1.2f;
        private const float PointerStretch = 0.12f;

        private static readonly Color DimColor = new Color(0.01f, 0.03f, 0.06f, 1f);
        private static readonly Color PanelColor = new Color(0.02f, 0.08f, 0.12f, 0.94f);
        private static readonly Color CapTextColor = new Color(0.92f, 1f, 1f, 1f);

        private readonly Color32[] mask = new Color32[MaskWidth * MaskHeight];
        private readonly List<Rect> holes = new List<Rect>();
        private readonly List<Rect> drawnHoles = new List<Rect>();
        private readonly List<Image> frames = new List<Image>();
        private readonly List<TutorialHintAction> shownActions = new List<TutorialHintAction>();
        private readonly Vector2[] candidates = new Vector2[4];

        private Canvas canvas;
        private CanvasGroup group;
        private RectTransform root;
        private Texture2D texture;
        private RawImage dim;
        private RectTransform panel;
        private RectTransform content;
        private RectTransform pointer;
        private readonly Image[] pointerLayers = new Image[TutorialHintArt.ArrowLayers];
        private TMP_FontAsset font;
        private ControlScheme shownScheme;
        private bool contentDirty = true;
        private float panelWidth;

        public bool IsShowing => canvas != null && canvas.enabled;
        public int SortingOrder => canvas != null ? canvas.sortingOrder : 0;
        /// <summary>지금 표시 중인 글자(확인·테스트용).</summary>
        public string ShownText { get; private set; } = string.Empty;

        public static TutorialHintOverlay Create(Transform parent, TMP_FontAsset font)
        {
            var go = new GameObject("TutorialHintOverlay", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var overlay = go.AddComponent<TutorialHintOverlay>();
            overlay.font = font;
            overlay.Build();
            return overlay;
        }

        public static float Pulse(float low, float high) => AccessibilityPreferences.ReduceMotion
            ? high
            : Mathf.Lerp(low, high, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f));

        /// <summary>표식이 가리키는 방향으로 늘어났다가 원래 길이로 돌아오는 값(0~1).</summary>
        public static float PointerStroke(float time) =>
            0.5f - 0.5f * Mathf.Cos(time / PointerPeriod * Mathf.PI * 2f);

        private void OnEnable() => LocalizationService.LanguageChanged += MarkDirty;
        private void OnDisable() => LocalizationService.LanguageChanged -= MarkDirty;
        private void MarkDirty() => contentDirty = true;

        private void OnDestroy()
        {
            if (texture == null) return;
            if (Application.isPlaying) Destroy(texture);
            else DestroyImmediate(texture);
        }

        public void Hide()
        {
            if (canvas != null) canvas.enabled = false;
        }

        /// <summary>첫 사각형이 주 대상이다. 화면 밖이면 어둡게 하지 않고 가장자리에 방향과 키만 보인다.</summary>
        public void Show(IReadOnlyList<Rect> screenRects, IReadOnlyList<TutorialHintAction> actions, int sortingOrder)
        {
            if (canvas == null || screenRects == null || screenRects.Count == 0)
            {
                Hide();
                return;
            }

            if (!canvas.enabled)
            {
                canvas.enabled = true;
                group.alpha = 0f;
            }

            canvas.sortingOrder = sortingOrder;
            var step = AccessibilityPreferences.ReduceMotion ? 1f : Time.unscaledDeltaTime * 6f;
            group.alpha = Mathf.MoveTowards(group.alpha, 1f, step);

            var size = root.rect.size;
            var scale = new Vector2(size.x / Mathf.Max(1, Screen.width), size.y / Mathf.Max(1, Screen.height));
            var screen = new Rect(Vector2.zero, size);
            holes.Clear();
            for (var i = 0; i < screenRects.Count && holes.Count < MaxHoles; i++)
            {
                var r = screenRects[i];
                var hole = new Rect(r.x * scale.x - HolePadding, r.y * scale.y - HolePadding,
                    r.width * scale.x + HolePadding * 2f, r.height * scale.y + HolePadding * 2f);
                if (i > 0 && !hole.Overlaps(screen)) continue;
                holes.Add(hole);
            }

            RefreshContent(actions);
            var onScreen = screen.Contains(holes[0].center) || holes[0].Overlaps(Shrink(screen, EdgeMargin));
            dim.enabled = onScreen;
            if (onScreen) DrawMask(size);
            DrawFrames(onScreen);
            pointer.gameObject.SetActive(!onScreen);
            if (onScreen) PlaceBeside(screen);
            else PlaceAtEdge(screen);
        }

        private static Rect Shrink(Rect rect, float amount) =>
            new Rect(rect.x + amount, rect.y + amount, rect.width - amount * 2f, rect.height - amount * 2f);

        private void Build()
        {
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = UiLayerPriority.TutorialSpotlight;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1
                | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            group = gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            root = (RectTransform)transform;

            texture = new Texture2D(MaskWidth, MaskHeight, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            var dimObject = new GameObject("Dim", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            dimObject.transform.SetParent(root, false);
            EmergencyRescueUi.Stretch((RectTransform)dimObject.transform);
            dim = dimObject.GetComponent<RawImage>();
            dim.texture = texture;
            dim.color = EmergencyRescueUi.WithAlpha(DimColor, DimAlpha);
            dim.raycastTarget = false;

            for (var i = 0; i < MaxHoles; i++)
            {
                var frame = Picture(root, "Frame" + i, TutorialHintArt.Frame(), EmergencyRescueUi.Teal);
                frame.gameObject.SetActive(false);
                frames.Add(frame);
            }

            var back = Picture(root, "KeyPanel", TutorialHintArt.Panel(), PanelColor);
            panel = back.rectTransform;
            var edge = Picture(panel, "Edge", TutorialHintArt.Frame(), EmergencyRescueUi.WithAlpha(EmergencyRescueUi.TealDeep, 0.7f));
            EmergencyRescueUi.Stretch(edge.rectTransform);
            pointer = new GameObject("Pointer", typeof(RectTransform)).GetComponent<RectTransform>();
            pointer.SetParent(root, false);
            pointer.anchorMin = pointer.anchorMax = Vector2.zero;
            pointer.sizeDelta = new Vector2(PointerWidth, PointerLength);
            for (var i = 0; i < pointerLayers.Length; i++)
            {
                pointerLayers[i] = Picture(pointer, "Layer" + i, TutorialHintArt.Arrow(i), EmergencyRescueUi.Teal);
                EmergencyRescueUi.Stretch(pointerLayers[i].rectTransform);
            }

            canvas.enabled = false;
        }

        private static Image Picture(Transform parent, string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.type = sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            image.color = color;
            image.raycastTarget = false;
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
            return image;
        }

        // 대상이 움직일 때만 다시 그린다. 낮은 해상도지만 가장자리를 거리로 계산해 움직임이 끊기지 않는다.
        private void DrawMask(Vector2 size)
        {
            var same = drawnHoles.Count == holes.Count;
            for (var i = 0; same && i < holes.Count; i++)
            {
                same = Mathf.Abs(drawnHoles[i].x - holes[i].x) < 0.5f && Mathf.Abs(drawnHoles[i].y - holes[i].y) < 0.5f
                    && Mathf.Abs(drawnHoles[i].width - holes[i].width) < 0.5f
                    && Mathf.Abs(drawnHoles[i].height - holes[i].height) < 0.5f;
            }

            if (same) return;
            drawnHoles.Clear();
            drawnHoles.AddRange(holes);
            Array.Fill(mask, new Color32(255, 255, 255, 255));
            var cell = new Vector2(size.x / MaskWidth, size.y / MaskHeight);
            foreach (var hole in holes)
            {
                var x0 = Mathf.Clamp(Mathf.FloorToInt((hole.xMin - HoleFeather) / cell.x), 0, MaskWidth);
                var x1 = Mathf.Clamp(Mathf.CeilToInt((hole.xMax + HoleFeather) / cell.x), 0, MaskWidth);
                var y0 = Mathf.Clamp(Mathf.FloorToInt((hole.yMin - HoleFeather) / cell.y), 0, MaskHeight);
                var y1 = Mathf.Clamp(Mathf.CeilToInt((hole.yMax + HoleFeather) / cell.y), 0, MaskHeight);
                for (var y = y0; y < y1; y++)
                {
                    for (var x = x0; x < x1; x++)
                    {
                        var distance = TutorialHintArt.RoundedDistance(
                            (x + 0.5f) * cell.x - hole.center.x, (y + 0.5f) * cell.y - hole.center.y,
                            hole.width * 0.5f, hole.height * 0.5f, HoleCorner);
                        var alpha = (byte)(255f * Mathf.Clamp01(distance / HoleFeather));
                        var index = y * MaskWidth + x;
                        if (alpha < mask[index].a) mask[index].a = alpha;
                    }
                }
            }

            texture.SetPixels32(mask);
            texture.Apply(false, false);
        }

        private void DrawFrames(bool visible)
        {
            var color = EmergencyRescueUi.WithAlpha(EmergencyRescueUi.Teal, Pulse(0.55f, 1f));
            for (var i = 0; i < frames.Count; i++)
            {
                var on = visible && i < holes.Count;
                if (frames[i].gameObject.activeSelf != on) frames[i].gameObject.SetActive(on);
                if (!on) continue;
                frames[i].color = color;
                frames[i].rectTransform.anchoredPosition = holes[i].center;
                frames[i].rectTransform.sizeDelta = holes[i].size + Vector2.one * (TutorialHintArt.FrameGlow * 2f);
            }
        }

        private void PlaceBeside(Rect screen)
        {
            if (!panel.gameObject.activeSelf) return;
            var hole = holes[0];
            var half = new Vector2(panelWidth, PanelHeight) * 0.5f;
            var below = new Vector2(hole.center.x, hole.yMin - PanelGap - half.y);
            var above = new Vector2(hole.center.x, hole.yMax + PanelGap + half.y);
            var right = new Vector2(hole.xMax + PanelGap + half.x, hole.center.y);
            var left = new Vector2(hole.xMin - PanelGap - half.x, hole.center.y);
            // 좌우 가장자리의 세로 메뉴에서는 위아래 버튼을 가리지 않게 화면 안쪽 옆에 둔다.
            var atRight = hole.center.x > screen.width * 0.85f;
            var atLeft = hole.center.x < screen.width * 0.15f;
            candidates[0] = atRight ? left : atLeft ? right : below;
            candidates[1] = atRight || atLeft ? below : above;
            candidates[2] = atRight || atLeft ? above : right;
            candidates[3] = atRight ? right : left;
            var best = Clamp(candidates[0], half, screen);
            foreach (var candidate in candidates)
            {
                var center = Clamp(candidate, half, screen);
                var rect = new Rect(center - half, half * 2f);
                var free = true;
                foreach (var other in holes) free &= !rect.Overlaps(other);
                if (!free) continue;
                best = center;
                break;
            }

            panel.anchoredPosition = best;
        }

        private void PlaceAtEdge(Rect screen)
        {
            var half = new Vector2(panelWidth, PanelHeight) * 0.5f;
            var direction = holes[0].center - screen.center;
            if (direction.sqrMagnitude < 1f) direction = Vector2.down;
            direction.Normalize();
            // 화면 테두리의 HUD를 덮지 않도록 가운데 타원 위에 둔다.
            var at = screen.center + new Vector2(direction.x * screen.width * 0.27f, direction.y * screen.height * 0.27f);
            var still = AccessibilityPreferences.ReduceMotion;
            var stroke = still ? 0f : PointerStroke(Time.unscaledTime);
            // 폭은 그대로 두고 꼬리를 고정한 채 머리 쪽으로만 늘인다.
            var stretch = PointerStretch * stroke;
            pointer.anchoredPosition = at + direction * (PointerLength * stretch * 0.5f);
            pointer.localScale = new Vector3(1f, 1f + stretch, 1f);
            AnimatePointerLayers(still);
            pointer.localRotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.up, direction));
            if (!panel.gameObject.activeSelf) return;
            var below = direction.y <= 0.3f ? 1f : -1f;
            // 가장 길게 늘어난 상태의 표식에도 키 안내가 가리지 않게 띄운다.
            var reach = Mathf.Abs(direction.y) * PointerLength * (0.5f + PointerStretch)
                + Mathf.Abs(direction.x) * PointerWidth * 0.5f;
            panel.anchoredPosition = Clamp(at + new Vector2(0f, below * (half.y + reach + 8f)), half, screen);
        }

        // 꼬리에서 머리 쪽으로 빛이 차례로 흐른다. 머리는 항상 가장 밝다.
        private void AnimatePointerLayers(bool still)
        {
            var last = pointerLayers.Length - 1;
            for (var i = 0; i <= last; i++)
            {
                var wave = still ? 1f
                    : 0.5f + 0.5f * Mathf.Cos((Time.unscaledTime / PointerPeriod - i * 0.22f) * Mathf.PI * 2f);
                var alpha = i == last ? 1f : Mathf.Lerp(0.6f, 0.9f, wave);
                pointerLayers[i].color = EmergencyRescueUi.WithAlpha(EmergencyRescueUi.Teal, alpha);
            }
        }

        private static Vector2 Clamp(Vector2 center, Vector2 half, Rect screen) => new Vector2(
            Mathf.Clamp(center.x, screen.xMin + half.x + 8f, screen.xMax - half.x - 8f),
            Mathf.Clamp(center.y, screen.yMin + half.y + 8f, screen.yMax - half.y - 8f));

        private void RefreshContent(IReadOnlyList<TutorialHintAction> actions)
        {
            var scheme = ControlPreferences.Scheme;
            var same = !contentDirty && scheme == shownScheme && actions.Count == shownActions.Count;
            for (var i = 0; same && i < actions.Count; i++) same = actions[i] == shownActions[i];
            if (same) return;

            contentDirty = false;
            shownScheme = scheme;
            shownActions.Clear();
            for (var i = 0; i < actions.Count; i++) shownActions.Add(actions[i]);
            if (content != null)
            {
                content.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(content.gameObject);
                else DestroyImmediate(content.gameObject);
            }

            // 꺼진 패널 아래의 글자는 초기화 전이라 폭이 짧게 나온다. 글자를 만들기 전에 켠다.
            panel.gameObject.SetActive(shownActions.Count > 0);
            content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(panel, false);
            content.anchorMin = content.anchorMax = new Vector2(0f, 0.5f);
            content.pivot = new Vector2(0f, 0.5f);
            content.sizeDelta = Vector2.zero;
            ShownText = string.Empty;
            var x = 20f;
            for (var i = 0; i < shownActions.Count; i++)
            {
                if (i > 0) x += 22f;
                var caps = TutorialHintKeys.Caps(shownActions[i], scheme);
                for (var k = 0; k < caps.Length; k++)
                {
                    if (k > 0) x = AddText("/", x + 6f, 22f, EmergencyRescueUi.TextMuted) + 6f;
                    x = AddCap(caps[k], x);
                }

                var key = TutorialHintKeys.CaptionKey(shownActions[i]);
                if (key != null) x = AddText(LocalizationService.Get(key), x + 12f, 24f, EmergencyRescueUi.TextMain);
            }

            panelWidth = x + 20f;
            panel.sizeDelta = new Vector2(panelWidth, PanelHeight);
        }

        private float AddCap(string cap, float x)
        {
            var arrows = cap == TutorialHintKeys.Arrows ? 4 : cap == TutorialHintKeys.UpDownArrows ? 2 : 0;
            if (arrows > 0)
            {
                // ← ↑ ↓ → 순서. 글꼴에 화살표가 없을 수 있어 그림으로 그린다.
                var angles = arrows == 4 ? new[] { 90f, 0f, 180f, -90f } : new[] { 0f, 180f };
                foreach (var angle in angles)
                {
                    var body = Cap(x, CapHeight);
                    var arrow = Picture(body, "Arrow", EmergencyRescueArt.Arrow(), CapTextColor).rectTransform;
                    arrow.anchorMin = arrow.anchorMax = new Vector2(0.5f, 0.5f);
                    arrow.anchoredPosition = new Vector2(0f, 2.5f);
                    arrow.sizeDelta = new Vector2(14f, 18f);
                    arrow.localRotation = Quaternion.Euler(0f, 0f, angle);
                    x += CapHeight + 2f;
                }

                ShownText += arrows == 4 ? "←↑↓→ " : "↑↓ ";
                return x - 2f;
            }

            var text = cap == TutorialHintKeys.Mouse ? LocalizationService.Get(TutorialHintKeys.MouseKey) : cap;
            var holder = Cap(x, CapHeight);
            var label = Label(holder, text, 21f, CapTextColor);
            var width = Mathf.Max(CapHeight, label.preferredWidth + 24f);
            holder.sizeDelta = new Vector2(width, CapHeight);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(0f, 5f);
            label.rectTransform.offsetMax = Vector2.zero;
            label.alignment = TextAlignmentOptions.Center;
            return x + width;
        }

        private RectTransform Cap(float x, float width)
        {
            var rect = Picture(content, "Keycap", TutorialHintArt.Keycap(), Color.white).rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(x, 0f);
            rect.sizeDelta = new Vector2(width, CapHeight);
            return rect;
        }

        private float AddText(string text, float x, float size, Color color)
        {
            var label = Label(content, text, size, color);
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(x, 0f);
            var width = label.preferredWidth;
            rect.sizeDelta = new Vector2(width + 2f, CapHeight);
            return x + width;
        }

        private TextMeshProUGUI Label(Transform parent, string text, float size, Color color)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer));
            go.transform.SetParent(parent, false);
            var label = go.AddComponent<TextMeshProUGUI>();
            if (font != null) label.font = font;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            label.text = text;
            ShownText += text + " ";
            return label;
        }
    }

    /// <summary>UI 사각형 → 화면 픽셀 변환과 창 Canvas 찾기.</summary>
    public static class TutorialHintRects
    {
        private static readonly Vector3[] Corners = new Vector3[4];

        public static bool TryAdd(RectTransform target, List<Rect> results)
        {
            if (target == null || !target.gameObject.activeInHierarchy) return false;
            var canvas = target.GetComponentInParent<Canvas>();
            if (canvas == null) return false;
            var root = canvas.rootCanvas;
            var camera = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
            target.GetWorldCorners(Corners);
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            foreach (var corner in Corners)
            {
                var point = RectTransformUtility.WorldToScreenPoint(camera, corner);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }

            if (max.x - min.x < 1f || max.y - min.y < 1f) return false;
            results.Add(Rect.MinMaxRect(min.x, min.y, max.x, max.y));
            return true;
        }

        /// <summary>실제로 그리는 순서를 정하는 가장 가까운 Canvas.</summary>
        public static Canvas SortingCanvas(Transform target)
        {
            var canvas = target != null ? target.GetComponentInParent<Canvas>() : null;
            while (canvas != null && !canvas.overrideSorting && !canvas.isRootCanvas)
                canvas = canvas.transform.parent.GetComponentInParent<Canvas>();
            return canvas;
        }

        /// <summary>눈에 보이는 맨 위 팝업. 투명하게 숨긴 창은 세지 않는다.</summary>
        public static Canvas TopPopup() => PopupWindowSorting.FindTop(window =>
        {
            var windowGroup = window.GetComponentInParent<CanvasGroup>();
            return windowGroup == null || windowGroup.alpha > 0f || windowGroup.blocksRaycasts;
        });
    }
}
