using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace SubTerra.App.UI.Guide
{
    /// <summary>
    /// B-217: 가이드 시연 칸 위에 실제 플레이 영상(MP4)을 올리는 면. 무대(GameGuideStageView) 아래에 붙는다.
    /// 카드 썸네일(Thumbnail)은 첫 프레임만 작은 텍스처에 담고 VideoPlayer를 바로 놓아 주고,
    /// 자세히 보기(Loop)는 소리 없이 루프 재생한다. 영상이 8:3이 아니면 늘리지 않고 가운데를 잘라 칸을 채운다.
    /// 상태는 Update에서만 진행하므로 꺼진 탭의 카드는 디코더를 잡지 않는다.
    /// </summary>
    public sealed class GuideVideoSurface : MonoBehaviour
    {
        public const float PrepareTimeoutSeconds = 8f;
        public const int MaxConcurrentThumbnails = 2;
        public const int ThumbnailMaxWidth = 512;
        public const int LoopMaxWidth = 1280;
        private const int ProbeWidth = 16;
        private const int ProbeHeight = 6;

        public enum Phase
        {
            Idle = 0,
            Queued = 1,
            Preparing = 2,
            Starting = 3,
            Poster = 4,
            Playing = 5,
            Failed = 6
        }

        // 카드 11장이 한꺼번에 디코더를 열지 않게 하는 동시 준비 상한.
        private static int thumbnailSlotsInUse;

        private RawImage image;
        private VideoPlayer player;
        private RenderTexture texture;
        private GuideVideoMode mode;
        private string url;
        private bool autoPlay;
        private bool holdsSlot;
        private bool prepared;
        private bool frameReady;
        private bool errored;
        private float deadline;

        public Phase State { get; private set; }
        public GuideVideoMode Mode => mode;
        public string Url => url;
        public bool IsPlaying => State == Phase.Playing;
        public bool HasPlayer => player != null;
        public bool HasTexture => texture != null;
        public bool ImageVisible => image != null && image.enabled;
        public Rect UvRect => image != null ? image.uvRect : new Rect(0f, 0f, 1f, 1f);

        /// <summary>준비·첫 프레임이 실패했을 때(스트림 오류·시간 초과). 무대가 코드 시연으로 넘어간다.</summary>
        public event Action Failed;

        internal static GuideVideoSurface Create(Transform parent)
        {
            var go = new GameObject("Video", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var surface = go.AddComponent<GuideVideoSurface>();
            surface.image = go.GetComponent<RawImage>();
            surface.image.raycastTarget = false;
            surface.image.color = Color.white;
            surface.image.enabled = false;
            return surface;
        }

        /// <summary>영상을 연다. 썸네일은 첫 프레임에서, 루프는 autoPlay면 바로 재생하고 아니면 첫 프레임에서 멈춘다.</summary>
        public void Begin(string videoUrl, GuideVideoMode videoMode, bool startPlaying)
        {
            ReleaseAll(videoMode == GuideVideoMode.Loop && videoMode == mode);
            url = videoUrl;
            mode = videoMode;
            autoPlay = startPlaying && videoMode == GuideVideoMode.Loop;
            State = string.IsNullOrEmpty(url) || mode == GuideVideoMode.None ? Phase.Failed : Phase.Queued;
            if (State == Phase.Failed)
            {
                Failed?.Invoke();
            }
        }

        /// <summary>처음부터 재생한다(루프). 아직 준비 중이면 준비가 끝나는 대로 재생한다.</summary>
        public void Play()
        {
            if (mode != GuideVideoMode.Loop) return;

            switch (State)
            {
                case Phase.Poster:
                    if (player != null)
                    {
                        if (player.canSetTime) player.time = 0d;
                        player.Play();
                        State = Phase.Playing;
                    }
                    break;
                case Phase.Idle:
                    if (!string.IsNullOrEmpty(url)) Begin(url, mode, true);
                    break;
                case Phase.Queued:
                case Phase.Preparing:
                case Phase.Starting:
                    autoPlay = true;
                    break;
            }
        }

        /// <summary>재생을 멈춘다(마지막 장면은 그대로). 디코더는 OnDisable·Clear에서 놓는다.</summary>
        public void Stop()
        {
            autoPlay = false;
            if (State == Phase.Playing && player != null)
            {
                player.Pause();
                State = Phase.Poster;
            }
        }

        /// <summary>영상 칸을 비운다. 자세히 보기용 텍스처는 다음 영상에 재사용한다.</summary>
        public void Clear()
        {
            ReleaseAll(mode == GuideVideoMode.Loop);
            url = null;
            State = Phase.Idle;
        }

        private void OnEnable()
        {
            // 꺼졌다 켜지면(탭 전환·창 다시 열기) 놓았던 디코더를 다시 연다. 정지 그림만 남아 있던 썸네일은 그대로 둔다.
            if (State == Phase.Idle && !string.IsNullOrEmpty(url) && mode != GuideVideoMode.None)
            {
                State = Phase.Queued;
            }
        }

        private void OnDisable()
        {
            if (State == Phase.Poster && player == null && mode == GuideVideoMode.Thumbnail)
            {
                return;
            }

            ReleaseAll(false);
            if (!string.IsNullOrEmpty(url) && State != Phase.Failed)
            {
                State = Phase.Idle;
            }
        }

        private void OnDestroy()
        {
            ReleaseAll(false);
        }

        private void Update()
        {
            try
            {
                Advance();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SubTerra] Guide video failed: " + ex.Message);
                Fail();
            }
        }

        private void Advance()
        {
            switch (State)
            {
                case Phase.Queued:
                    if (mode == GuideVideoMode.Thumbnail)
                    {
                        if (thumbnailSlotsInUse >= MaxConcurrentThumbnails) return;
                        thumbnailSlotsInUse++;
                        holdsSlot = true;
                    }

                    StartPlayer();
                    break;
                case Phase.Preparing:
                    if (errored) Fail();
                    else if (prepared) OnPrepared();
                    else if (Time.realtimeSinceStartup > deadline) Fail();
                    break;
                case Phase.Starting:
                    if (errored) Fail();
                    else if (frameReady && HasPicture()) OnFirstFrame();
                    else if (Time.realtimeSinceStartup > deadline) Fail();
                    break;
            }
        }

        private void StartPlayer()
        {
            prepared = false;
            frameReady = false;
            errored = false;
            var go = gameObject;
            player = go.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.isLooping = mode == GuideVideoMode.Loop;
            player.skipOnDrop = true;
            player.waitForFirstFrame = true;
            player.source = VideoSource.Url;
            player.url = url;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.audioOutputMode = VideoAudioOutputMode.None;
            // 게임이 멈춰 있어도(timeScale 0) 가이드 영상은 돌아야 한다.
            player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            player.sendFrameReadyEvents = true;
            player.prepareCompleted += OnPrepareCompleted;
            player.frameReady += OnFrameReady;
            player.errorReceived += OnError;
            player.Prepare();
            State = Phase.Preparing;
            deadline = Time.realtimeSinceStartup + PrepareTimeoutSeconds;
        }

        private void OnPrepareCompleted(VideoPlayer source) => prepared = true;

        // 이 신호는 텍스처에 그림이 그려지기 전에 올 수 있다(채굴 영상은 매번). 실제로 그려졌는지는 HasPicture로 본다.
        private void OnFrameReady(VideoPlayer source, long frameIdx) => frameReady = true;

        private void OnError(VideoPlayer source, string message)
        {
            Debug.LogWarning("[SubTerra] Guide video error: " + message);
            errored = true;
        }

        private void OnPrepared()
        {
            var maxWidth = mode == GuideVideoMode.Thumbnail ? ThumbnailMaxWidth : LoopMaxWidth;
            var size = GuideVideoPolicy.TextureSize((int)player.width, (int)player.height, maxWidth);
            EnsureTexture(size.x, size.y);
            player.targetTexture = texture;
            var parentRect = transform.parent as RectTransform;
            var aspect = parentRect != null && parentRect.rect.height > 1f
                ? parentRect.rect.width / parentRect.rect.height
                : GuideVideoPolicy.StageAspect;
            image.uvRect = GuideVideoPolicy.CoverUvRect(player.width, player.height, aspect);
            player.Play();
            State = Phase.Starting;
            deadline = Time.realtimeSinceStartup + PrepareTimeoutSeconds;
        }

        private void OnFirstFrame()
        {
            image.texture = texture;
            image.enabled = true;
            player.sendFrameReadyEvents = false;
            if (mode == GuideVideoMode.Thumbnail)
            {
                // 첫 프레임을 텍스처에 남기고 디코더는 바로 놓는다.
                player.Pause();
                ReleasePlayer();
                ReleaseSlot();
                State = Phase.Poster;
                return;
            }

            if (autoPlay)
            {
                State = Phase.Playing;
            }
            else
            {
                player.Pause();
                State = Phase.Poster;
            }
        }

        /// <summary>렌더 텍스처에 그림이 실제로 들어왔는지(전부 검정이 아닌지) 작은 크기로 줄여 확인한다.</summary>
        private bool HasPicture()
        {
            if (texture == null) return false;

            var small = RenderTexture.GetTemporary(ProbeWidth, ProbeHeight, 0, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            var probe = new Texture2D(ProbeWidth, ProbeHeight, TextureFormat.RGB24, false);
            try
            {
                Graphics.Blit(texture, small);
                RenderTexture.active = small;
                probe.ReadPixels(new Rect(0f, 0f, ProbeWidth, ProbeHeight), 0, 0);
                return GuideVideoPolicy.HasPicture(probe.GetPixels32());
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(small);
                if (Application.isPlaying) Destroy(probe);
                else DestroyImmediate(probe);
            }
        }

        private void EnsureTexture(int width, int height)
        {
            if (texture != null && texture.width == width && texture.height == height)
            {
                ClearTexture();
                return;
            }

            DisposeTexture();
            texture = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32) { name = "GuideVideo" };
            texture.Create();
            // 새 텍스처를 검정으로 비워 둬야 '아직 안 그려짐'을 구분할 수 있다.
            ClearTexture();
        }

        private void ClearTexture()
        {
            var previous = RenderTexture.active;
            RenderTexture.active = texture;
            GL.Clear(false, true, Color.black);
            RenderTexture.active = previous;
        }

        private void Fail()
        {
            ReleaseAll(false);
            State = Phase.Failed;
            Failed?.Invoke();
        }

        private void ReleaseAll(bool keepTexture)
        {
            ReleasePlayer();
            ReleaseSlot();
            if (image != null)
            {
                image.enabled = false;
                image.texture = null;
            }

            if (!keepTexture) DisposeTexture();
        }

        private void ReleasePlayer()
        {
            if (player == null) return;

            player.prepareCompleted -= OnPrepareCompleted;
            player.frameReady -= OnFrameReady;
            player.errorReceived -= OnError;
            player.Stop();
            player.targetTexture = null;
            if (Application.isPlaying) Destroy(player);
            else DestroyImmediate(player);
            player = null;
        }

        private void ReleaseSlot()
        {
            if (!holdsSlot) return;
            holdsSlot = false;
            thumbnailSlotsInUse = Mathf.Max(0, thumbnailSlotsInUse - 1);
        }

        private void DisposeTexture()
        {
            if (texture == null) return;

            texture.Release();
            if (Application.isPlaying) Destroy(texture);
            else DestroyImmediate(texture);
            texture = null;
        }

        /// <summary>테스트·도메인 리로드 없는 Play 진입에서 남은 동시 준비 수를 비운다.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetStaticForTests()
        {
            thumbnailSlotsInUse = 0;
        }
    }
}
