using SubTerra.App.UI.EmergencyRescue;
using UnityEngine;

namespace SubTerra.App.UI.Tutorial
{
    /// <summary>안내용 테두리·바탕·늘어나는 키캡 그림. 모두 코드로 한 번만 만든다.</summary>
    internal static class TutorialHintArt
    {
        private const int FrameSize = 64;
        private const float FrameInset = 14f;
        private const float Corner = 10f;
        /// <summary>테두리 그림에서 선 바깥으로 번지는 빛의 폭(UI 단위).</summary>
        public const float FrameGlow = FrameInset;

        private static Sprite frame;
        private static Sprite panel;
        private static Sprite keycap;

        public static Sprite Frame()
        {
            if (frame == null)
            {
                frame = Build("TutorialFrame", d =>
                {
                    var line = Mathf.Clamp01(2f - Mathf.Abs(d));
                    var glow = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(d) / FrameInset), 2f) * 0.55f;
                    return Mathf.Max(line, glow);
                });
            }

            return frame;
        }

        public static Sprite Panel()
        {
            if (panel == null) panel = Build("TutorialPanel", d => Mathf.Clamp01(0.5f - d));
            return panel;
        }

        /// <summary>긴급 구출과 같은 홀로그램 키캡을 글자 폭에 맞춰 늘릴 수 있게 자른 그림.</summary>
        public static Sprite Keycap()
        {
            if (keycap == null)
            {
                var texture = EmergencyRescueArt.HologramKeycap().texture;
                keycap = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(12f, 15f, 12f, 12f));
                keycap.name = "TutorialKeycap";
                keycap.hideFlags = HideFlags.HideAndDontSave;
            }

            return keycap;
        }

        private static Sprite Build(string name, System.Func<float, float> alpha)
        {
            var texture = new Texture2D(FrameSize, FrameSize, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[FrameSize * FrameSize];
            var half = FrameSize * 0.5f;
            for (var y = 0; y < FrameSize; y++)
            {
                for (var x = 0; x < FrameSize; x++)
                {
                    var d = RoundedDistance(x + 0.5f - half, y + 0.5f - half, half - FrameInset, half - FrameInset, Corner);
                    pixels[y * FrameSize + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(alpha(d))));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            const float border = 28f;
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, FrameSize, FrameSize), new Vector2(0.5f, 0.5f),
                100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        /// <summary>둥근 사각형까지의 부호 거리. 안쪽이 음수.</summary>
        public static float RoundedDistance(float x, float y, float halfWidth, float halfHeight, float radius)
        {
            radius = Mathf.Min(radius, Mathf.Min(halfWidth, halfHeight));
            var qx = Mathf.Abs(x) - halfWidth + radius;
            var qy = Mathf.Abs(y) - halfHeight + radius;
            var ox = Mathf.Max(qx, 0f);
            var oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
        }
    }
}
