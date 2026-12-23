using System;
using System.Collections.Generic;
using System.IO;
using SubTerra.App.UI.Intro;
using SubTerra.Shared;
using UnityEngine;

namespace SubTerra.App.UI.Guide
{
    /// <summary>B-217: 가이드 영상 칸이 쓰는 방식. 카드는 첫 프레임 정지 그림, 자세히 보기는 무음 루프.</summary>
    public enum GuideVideoMode
    {
        None = 0,
        Thumbnail = 1,
        Loop = 2
    }

    /// <summary>
    /// B-217: 기본 조작 11장·핵심 메커니즘 10장·첫 탐사 5단계, B-225: 시설 카드 10장의 실제 플레이 영상 파일 규칙.
    /// 인트로와 같은 StreamingAssets/Video 폴더를 쓴다. 파일 이름은 <c>guide-ctrl-</c>, <c>guide-mech-</c>,
    /// <c>guide-first-</c>, <c>guide-fac-</c>, <c>controls-</c> 뒤에 장면 이름을 붙이고, 여자 파일은 끝에 <c>-female</c>을 더한다.
    /// 여자 파일이 없으면 남자 파일로, 남자 파일도 없으면 null(그 카드만 코드 시연)로 넘어간다.
    /// </summary>
    public static class GuideVideoPolicy
    {
        public const string Prefix = "Video/guide-ctrl-";
        public const string MechanicPrefix = "Video/guide-mech-";
        public const string FirstPrefix = "Video/guide-first-";
        public const string FacilityPrefix = "Video/guide-fac-";
        public const string TerminalPrefix = "Video/controls-";
        public const string FemaleSuffix = "-female";
        public const string Extension = ".mp4";
        /// <summary>카드·자세히 보기 칸 비율(가로:세로 = 8:3).</summary>
        public const float StageAspect = 8f / 3f;

        /// <summary>
        /// false면 영상 파일이 있어도 찾지 않아 모든 카드가 코드 시연을 쓴다.
        /// 코드 시연의 시계·키캡을 검사하는 테스트가 StreamingAssets 영상 유무에 흔들리지 않게 끈다.
        /// </summary>
        public static bool Enabled { get; set; } = true;

        /// <summary>영상 대상 데모 id(조작 카드 11장).</summary>
        public static readonly string[] DemoIds =
        {
            "move", "ladder", "elevator", "interact", "mine", "build",
            "inventory", "drone", "minimap", "clock", "guide"
        };

        /// <summary>핵심 메커니즘 카드 10장의 데모 id. 산소 카드의 데모 id는 예전 이름인 structure다.</summary>
        public static readonly string[] MechanicIds =
        {
            "base", "health", "power", "cargo", "grid", "core", "structure", "landing", "gas", "reset"
        };

        /// <summary>'처음이라면, 이 순서로 탐사하세요' 다섯 단계의 데모 id.</summary>
        public static readonly string[] FirstStepIds =
        {
            "first.enter", "first.mine", "first.status", "first.return", "first.sell"
        };

        /// <summary>B-225: 자원·시설 탭 시설 카드 11장의 데모 id(카드 id와 같다). 자원 카드 res.*는 넣지 않는다.</summary>
        public static readonly string[] FacilityIds =
        {
            "fac.storage", "fac.charger", "fac.clinic", "fac.oxygen_refiller", "fac.settlement", "fac.core",
            "fac.ladder", "fac.support", "fac.light", "fac.portal", "fac.elevator"
        };

        private static readonly Dictionary<string, string> TerminalFileNames = new Dictionary<string, string>
        {
            { "terminal.MoveLeft", "move-left" },
            { "terminal.MoveRight", "move-right" },
            { "terminal.MoveUp", "ladder-up" },
            { "terminal.MoveDown", "ladder-down" },
            { "terminal.Jump", "jump" },
            { "terminal.MineLeft", "mine-left" },
            { "terminal.MineRight", "mine-right" },
            { "terminal.MineUp", "mine-up" },
            { "terminal.MineDown", "mine-down" },
            { "terminal.MineFacing", "mine-facing" },
            { "terminal.MineMouse", "mine-mouse" }
        };

        public static bool IsVideoDemo(string demoId) => Stem(demoId) != null;

        public static string MaleRelativePath(string demoId) => Stem(demoId) + Extension;

        public static string FemaleRelativePath(string demoId) => Stem(demoId) + FemaleSuffix + Extension;

        // 확장자를 뺀 상대 경로. 영상 대상이 아니면 null.
        private static string Stem(string demoId)
        {
            if (string.IsNullOrEmpty(demoId)) return null;
            if (Array.IndexOf(DemoIds, demoId) >= 0) return Prefix + demoId;
            if (Array.IndexOf(FirstStepIds, demoId) >= 0) return FirstPrefix + demoId.Substring("first.".Length);
            if (Array.IndexOf(FacilityIds, demoId) >= 0) return FacilityPrefix + demoId.Substring("fac.".Length);
            if (Array.IndexOf(MechanicIds, demoId) >= 0) return MechanicPrefix + (demoId == "structure" ? "oxygen" : demoId);
            if (TerminalFileNames.TryGetValue(demoId, out var name)) return TerminalPrefix + name;
            return null;
        }

        /// <summary>
        /// 고른 성별로 재생할 상대 경로. 영상 대상이 아니거나 파일이 하나도 없으면 null.
        /// fileExists는 상대 경로를 받아 실제 파일이 있는지 알려 준다(테스트에서 바꿔 끼운다).
        /// </summary>
        public static string Resolve(string demoId, PlayerGender gender, Func<string, bool> fileExists, out bool fellBack)
        {
            fellBack = false;
            if (!IsVideoDemo(demoId)) return null;
            return NewGameIntroPolicy.ResolveVideoRelativePath(
                gender, MaleRelativePath(demoId), FemaleRelativePath(demoId), fileExists, out fellBack);
        }

        public static string Resolve(string demoId, PlayerGender gender, out bool fellBack)
        {
            if (!Enabled)
            {
                fellBack = false;
                return null;
            }

            return Resolve(demoId, gender, ExistsInStreamingAssets, out fellBack);
        }

        public static string PathFor(string relativePath)
        {
            return Path.Combine(Application.streamingAssetsPath, relativePath);
        }

        public static bool ExistsInStreamingAssets(string relativePath)
        {
            try
            {
                return File.Exists(PathFor(relativePath));
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// 영상이 칸 비율과 다르면 늘리지 않고 가운데 기준으로 칸을 채우게 자르는 uvRect(레터박스 없음).
        /// </summary>
        public static Rect CoverUvRect(float videoWidth, float videoHeight, float targetAspect)
        {
            if (videoWidth <= 0f || videoHeight <= 0f || targetAspect <= 0f) return new Rect(0f, 0f, 1f, 1f);

            var videoAspect = videoWidth / videoHeight;
            if (Mathf.Approximately(videoAspect, targetAspect)) return new Rect(0f, 0f, 1f, 1f);

            if (videoAspect > targetAspect)
            {
                var width = targetAspect / videoAspect;
                return new Rect((1f - width) * 0.5f, 0f, width, 1f);
            }

            var height = videoAspect / targetAspect;
            return new Rect(0f, (1f - height) * 0.5f, 1f, height);
        }

        /// <summary>줄인 그림에 검정이 아닌 점이 하나라도 있으면 true. 영상이 아직 안 그려진 검은 칸을 가려낸다.</summary>
        public static bool HasPicture(Color32[] pixels)
        {
            if (pixels == null) return false;
            for (var i = 0; i < pixels.Length; i++)
            {
                if (pixels[i].r > 2 || pixels[i].g > 2 || pixels[i].b > 2) return true;
            }

            return false;
        }

        /// <summary>렌더 텍스처 크기. 영상 비율은 그대로, 가로가 maxWidth를 넘으면 줄인다.</summary>
        public static Vector2Int TextureSize(int videoWidth, int videoHeight, int maxWidth)
        {
            if (videoWidth <= 0 || videoHeight <= 0) return new Vector2Int(Mathf.Max(2, maxWidth), Mathf.Max(2, maxWidth * 3 / 8));
            var width = Mathf.Min(videoWidth, Mathf.Max(2, maxWidth));
            var height = Mathf.Max(2, Mathf.RoundToInt(width * (float)videoHeight / videoWidth));
            return new Vector2Int(width, height);
        }
    }
}
