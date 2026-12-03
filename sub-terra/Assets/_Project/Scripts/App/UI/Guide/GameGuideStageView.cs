using System.Collections.Generic;
using SubTerra.App.State;
using SubTerra.App.UI.Sell;
using SubTerra.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SubTerra.App.UI.Guide
{
    /// <summary>
    /// 시연 무대. 320x120 가상 좌표의 장면(DemoClip)을 이미지·글자 층으로 그리고 시각 t의 값을 적용한다.
    /// 목록 썸네일은 Show(thumbTime)로 한 장면만 그리고, 상세 화면은 Play로 반복 재생한다.
    /// 연출 시간은 unscaledDeltaTime이라 정지 상태에서도 진행된다.
    /// </summary>
    public sealed class GameGuideStageView : MonoBehaviour
    {
        private sealed class LayerView
        {
            public DemoLayer Def;
            public RectTransform Rect;
            public Image Image;
            public TMP_Text Text;
            public Sprite[] Frames;
            public Sprite Idle;
            public Sprite Single;
            public float Aspect = 1f;
            public bool Visible = true;
        }

        // 같은 폴백 경고를 창을 열 때마다 되풀이하지 않는다.
        private static readonly HashSet<string> WarnedFallbacks = new HashSet<string>();

        private readonly List<LayerView> layers = new List<LayerView>();
        private readonly List<GuideKeyCapView> keyViews = new List<GuideKeyCapView>();
        private readonly List<DemoKeyCap> keyDefs = new List<DemoKeyCap>();

        private RectTransform world;
        private RectTransform keyLayer;
        private Image frame;
        private Image frameBorder;
        private TMP_FontAsset font;
        private IGuideSprites sprites;
        private DemoClip clip;
        private DemoClip sourceClip;
        private PlayerGender boundGender;
        private PlayerGender? lockedGender;
        private bool playing;
        private bool showKeys = true;
        private float clock;
        private float lastScaleWidth = -1f;
        // B-217: 조작·메커니즘·첫 탐사 칸은 실제 플레이 영상이 있으면 코드 시연 대신 영상을 보여 준다.
        private GuideVideoSurface video;
        private GuideVideoMode videoMode;
        // 첫 탐사 채굴·귀환 단계는 기본 조작과 같은 코드 시연을 쓰므로 영상 id를 따로 지정한다.
        private string videoId;
        private bool videoActive;

        public DemoClip Clip => clip;
        /// <summary>B-217: 지금 이 칸이 영상(코드 시연 대신)을 보여 주는지.</summary>
        public bool VideoActive => videoActive;
        public GuideVideoSurface Video => video;
        /// <summary>B-208: 지금 그리는 플레이어 그림 성별.</summary>
        public PlayerGender BoundGender => boundGender;
        private PlayerGender CurrentGender => lockedGender ?? PlayerGenderPresentation.Current;
        public bool IsPlaying => playing;
        public float Clock => clock;
        public int LayerCount => layers.Count;
        public int KeyCount => keyViews.Count;
        public bool KeysVisible => keyLayer != null && keyLayer.gameObject.activeSelf;

        /// <summary>parent 안에 왼쪽 위 (x, y) 크기 (w, h) 무대를 만든다. 가로세로 비는 8:3을 권한다.</summary>
        internal static GameGuideStageView Create(Transform parent, string name, float x, float y, float w, float h,
            TMP_FontAsset font, IGuideSprites sprites)
        {
            var rect = ResourceSellUi.Place(parent, name, x, y, w, h);
            rect.gameObject.AddComponent<RectMask2D>();
            var view = rect.gameObject.AddComponent<GameGuideStageView>();
            view.font = font;
            view.sprites = sprites;
            view.world = ResourceSellUi.Centered(rect, "World", Vector2.zero,
                new Vector2(GuideDemoLibrary.StageWidth, GuideDemoLibrary.StageHeight));
            view.keyLayer = ResourceSellUi.Centered(rect, "Keys", Vector2.zero, new Vector2(w, h));
            view.frame = ResourceSellUi.Image(rect, "FrameFill", null, Color.clear);
            view.frame.enabled = false;
            view.frameBorder = ResourceSellUi.Image(rect, "FrameLine", ResourceSellArt.ChamferOutline(),
                ResourceSellUi.WithAlpha(ResourceSellUi.Teal, 0.5f));
            view.frameBorder.type = Image.Type.Sliced;
            view.FitWorld();
            return view;
        }

        /// <summary>
        /// B-217: 이 칸이 가이드 영상(guide-*.mp4)을 쓸 수 있게 한다. 파일이 없거나 실패하면 코드 시연이 그대로 나온다.
        /// fixedVideoId를 주면 장면 id 대신 그 영상을 쓴다. 다음 Bind부터 적용된다.
        /// </summary>
        internal void EnableVideo(GuideVideoMode mode, string fixedVideoId = null)
        {
            videoMode = mode;
            videoId = fixedVideoId;
            if (mode == GuideVideoMode.None || video != null)
            {
                return;
            }

            video = GuideVideoSurface.Create(transform);
            video.transform.SetSiblingIndex(world.GetSiblingIndex() + 1);
            video.Failed += OnVideoFailed;
        }

        public void SetSprites(IGuideSprites value)
        {
            sprites = value;
        }

        /// <summary>B-208: 메인 메뉴처럼 게임 성별과 상관없이 한 성별만 보여 줄 때 쓴다.</summary>
        public void LockGender(PlayerGender gender)
        {
            lockedGender = gender;
            RefreshGender();
        }

        /// <summary>현재 성별이 바뀌었으면 같은 장면·시각·재생 상태로 그림만 다시 만든다.</summary>
        public void RefreshGender()
        {
            if (sourceClip == null || boundGender == CurrentGender)
            {
                return;
            }

            var time = clock;
            var wasPlaying = playing;
            Bind(sourceClip, showKeys);
            if (videoActive)
            {
                // B-217: 성별이 바뀌면 영상 파일을 다시 고른다. 재생 중이었다면 새 영상을 처음부터 재생한다.
                if (wasPlaying)
                {
                    Play();
                }

                return;
            }

            playing = wasPlaying;
            Show(time);
        }

        // 꺼져 있던 동안(조작 단말 화면 닫힘 등) 바뀐 성별을 다시 보일 때 바로 맞춘다.
        private void OnEnable()
        {
            RefreshGender();
        }

        private void Update()
        {
            if (sourceClip != null && boundGender != CurrentGender)
            {
                RefreshGender();
            }
        }

        /// <summary>장면을 바꾼다. 이전 장면의 층은 모두 정리하고 재생은 멈춘다.</summary>
        public void Bind(DemoClip next, bool withKeys)
        {
            Clear();
            sourceClip = next;
            boundGender = CurrentGender;
            clip = GuidePlayerArt.ForGender(next, boundGender);
            showKeys = withKeys;
            clock = 0f;
            playing = false;
            FitWorld();
            if (clip == null)
            {
                return;
            }

            if (TryBindVideo(next))
            {
                return;
            }

            BuildCode();
        }

        // 영상 파일이 있으면 코드 시연 층은 만들지 않는다(두 겹으로 보이지 않게). 키캡도 영상 위에 올리지 않는다.
        private bool TryBindVideo(DemoClip source)
        {
            if (video == null || videoMode == GuideVideoMode.None || source == null)
            {
                return false;
            }

            var relative = GuideVideoPolicy.Resolve(videoId ?? source.Id, boundGender, out var fellBack);
            if (relative == null)
            {
                return false;
            }

            if (fellBack && WarnedFallbacks.Add(boundGender + ":" + relative))
            {
                Debug.LogWarning("[SubTerra] Guide video for " + boundGender + " not found; falling back to " + relative + ".");
            }

            videoActive = true;
            video.Begin(GuideVideoPolicy.PathFor(relative), videoMode, false);
            return true;
        }

        private void OnVideoFailed()
        {
            if (!videoActive)
            {
                return;
            }

            // 이 카드만 지금 코드 시연으로 넘어간다. 다른 카드·탭은 그대로다.
            videoActive = false;
            if (clip == null)
            {
                return;
            }

            BuildCode();
            if (playing)
            {
                Apply(clock);
            }
            else
            {
                Show(clip.ThumbTime);
            }
        }

        private void BuildCode()
        {
            for (var i = 0; i < clip.Layers.Count; i++)
            {
                layers.Add(BuildLayer(clip.Layers[i], i));
            }

            keyLayer.gameObject.SetActive(showKeys && clip.Keys.Count > 0);
            if (showKeys)
            {
                var scale = world.localScale.x;
                for (var i = 0; i < clip.Keys.Count; i++)
                {
                    var def = clip.Keys[i];
                    var size = 26f;
                    var px = (def.X * scale) + ((RectTransform)transform).rect.width * 0.5f;
                    var py = ((RectTransform)transform).rect.height * 0.5f - def.Y * scale;
                    var cap = GuideKeyCapView.Create(keyLayer, def.Label, def.Mouse, px - 13f, py - 13f, size, font);
                    keyViews.Add(cap);
                    keyDefs.Add(def);
                }
            }
        }

        public void Show(float time)
        {
            clock = time;
            Apply(time);
        }

        /// <summary>정지 썸네일 장면(ThumbTime)을 그린다.</summary>
        public void ShowThumb()
        {
            playing = false;
            Show(clip != null ? clip.ThumbTime : 0f);
        }

        public void Play()
        {
            if (clip == null)
            {
                return;
            }

            playing = true;
            clock = 0f;
            if (videoActive)
            {
                video.Play();
                return;
            }

            Apply(0f);
        }

        public void Stop()
        {
            playing = false;
            if (video != null)
            {
                video.Stop();
            }
        }

        /// <summary>재생 중일 때만 시간을 진행한다. 반복 장면은 끝나면 처음으로 돌아간다.</summary>
        public void Tick(float dt)
        {
            if (!playing || clip == null || videoActive)
            {
                return;
            }

            clock += dt;
            if (clip.Duration > 0.01f && clock >= clip.Duration)
            {
                clock %= clip.Duration;
            }

            Apply(clock);
        }

        public void Clear()
        {
            playing = false;
            clip = null;
            sourceClip = null;
            videoActive = false;
            if (video != null)
            {
                video.Clear();
            }

            for (var i = 0; i < layers.Count; i++)
            {
                if (layers[i].Rect != null)
                {
                    GuideUtil.Dispose(layers[i].Rect.gameObject);
                }
            }

            layers.Clear();
            for (var i = 0; i < keyViews.Count; i++)
            {
                if (keyViews[i] != null)
                {
                    GuideUtil.Dispose(keyViews[i].gameObject);
                }
            }

            keyViews.Clear();
            keyDefs.Clear();
        }

        private void OnDisable()
        {
            playing = false;
            if (video != null)
            {
                video.Stop();
            }
        }

        private void FitWorld()
        {
            var rect = (RectTransform)transform;
            var width = rect.rect.width;
            if (width <= 1f)
            {
                width = rect.sizeDelta.x;
            }

            if (Mathf.Approximately(width, lastScaleWidth))
            {
                return;
            }

            lastScaleWidth = width;
            var scale = width / GuideDemoLibrary.StageWidth;
            world.localScale = new Vector3(scale, scale, 1f);
        }

        private LayerView BuildLayer(DemoLayer def, int index)
        {
            var go = new GameObject("L" + index + "_" + (def.Kind == DemoLayerKind.Text ? "text" : def.SpriteKey), typeof(RectTransform));
            go.layer = world.gameObject.layer;
            go.transform.SetParent(world, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = def.Pivot;
            var view = new LayerView { Def = def, Rect = rect };

            switch (def.Kind)
            {
                case DemoLayerKind.Rect:
                    view.Image = go.AddComponent<Image>();
                    view.Image.color = def.Tint;
                    view.Image.raycastTarget = false;
                    rect.sizeDelta = def.Size;
                    break;
                case DemoLayerKind.Text:
                    view.Text = ResourceSellUi.Text(rect, font, def.FontSize, def.Bold ? FontStyles.Bold : FontStyles.Normal,
                        def.Tint, TextAlignmentOptions.Center);
                    view.Text.text = def.Content;
                    rect.sizeDelta = def.Size;
                    break;
                default:
                    view.Image = go.AddComponent<Image>();
                    view.Image.raycastTarget = false;
                    view.Image.preserveAspect = !def.SizeIsRect;
                    view.Single = sprites != null ? sprites.Get(def.SpriteKey) : null;
                    if (def.FrameKeys != null && sprites != null)
                    {
                        view.Frames = new Sprite[def.FrameKeys.Length];
                        for (var i = 0; i < def.FrameKeys.Length; i++)
                        {
                            view.Frames[i] = sprites.Get(def.FrameKeys[i]);
                        }

                        view.Idle = sprites.Get(def.IdleKey);
                    }

                    var first = view.Single ?? view.Idle ?? (view.Frames != null && view.Frames.Length > 0 ? view.Frames[0] : null);
                    view.Image.sprite = first;
                    view.Image.enabled = first != null;
                    view.Image.color = def.Tint;
                    if (first != null && first.border != Vector4.zero)
                    {
                        view.Image.type = Image.Type.Sliced;
                    }

                    if (def.SizeIsRect)
                    {
                        rect.sizeDelta = def.Size;
                    }
                    else
                    {
                        view.Aspect = first != null && first.rect.height > 0f ? first.rect.width / first.rect.height : 1f;
                        rect.sizeDelta = new Vector2(def.Size.y * view.Aspect, def.Size.y);
                    }

                    break;
            }

            return view;
        }

        private void Apply(float time)
        {
            for (var i = 0; i < layers.Count; i++)
            {
                var layer = layers[i];
                var def = layer.Def;
                var alpha = def.Alpha.Eval(time);
                var visible = alpha > 0.004f;
                if (visible != layer.Visible)
                {
                    layer.Visible = visible;
                    layer.Rect.gameObject.SetActive(visible);
                }

                if (!visible)
                {
                    continue;
                }

                layer.Rect.anchoredPosition = new Vector2(def.X.Eval(time), def.Y.Eval(time));
                layer.Rect.localScale = new Vector3(def.ScaleX.Eval(time), def.ScaleY.Eval(time), 1f);
                layer.Rect.localRotation = Quaternion.Euler(0f, 0f, def.Rotation.Eval(time));

                if (layer.Text != null)
                {
                    var color = def.Tint;
                    color.a *= alpha;
                    layer.Text.color = color;
                    continue;
                }

                if (layer.Image == null)
                {
                    continue;
                }

                var tint = def.Tint;
                tint.a *= alpha;
                layer.Image.color = tint;
                if (layer.Frames != null && layer.Frames.Length > 0)
                {
                    var active = def.FrameActive == null || def.FrameActive.Eval(time) > 0.5f;
                    Sprite next;
                    if (active)
                    {
                        var index = def.FrameIndex != null
                            ? Mathf.FloorToInt(def.FrameIndex.Eval(time))
                            : Mathf.FloorToInt(time * def.Fps) % layer.Frames.Length;
                        next = layer.Frames[index];
                    }
                    else
                    {
                        next = layer.Idle != null ? layer.Idle : layer.Frames[0];
                    }

                    if (next != null && layer.Image.sprite != next)
                    {
                        layer.Image.sprite = next;
                    }
                }
            }

            if (showKeys)
            {
                for (var i = 0; i < keyViews.Count; i++)
                {
                    keyViews[i].SetPress(keyDefs[i].Press.Eval(time));
                }
            }
        }
    }
}
