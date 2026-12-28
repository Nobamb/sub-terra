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

        /// <summary>방향 표식의 겹 수. 0번이 꼬리, 마지막이 머리다.</summary>
        public const int ArrowLayers = 3;
        private const int ArrowWidth = 128;
        private const int ArrowLength = 160;
        private const int ArrowScale = 2;
        private const float ArrowGlow = 7f;
        private static readonly Sprite[] arrows = new Sprite[ArrowLayers];

        /// <summary>위를 향한 SF 겹화살표의 한 겹. 모든 겹은 크기가 같아 그대로 포개면 된다.</summary>
        public static Sprite Arrow(int layer)
        {
            if (arrows[layer] != null) return arrows[layer];
            int width = ArrowWidth * ArrowScale, height = ArrowLength * ArrowScale;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var shapes = layer == 0
                ? new[] { Chevron(58f, 32f, 4f), Chevron(76f, 42f, 5f) }
                : layer == 1 ? new[] { Chevron(108f, 48f, 20f) } : new[] { Chevron(150f, 52f, 30f) };
            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var point = new Vector2((x + 0.5f) / ArrowScale - ArrowWidth * 0.5f, (y + 0.5f) / ArrowScale);
                    var alpha = 0f;
                    foreach (var shape in shapes)
                    {
                        var d = PolygonDistance(point, shape);
                        // 가운데 겹만 속이 빈 테두리로 그린다.
                        if (layer == 1) d = Mathf.Abs(d + 1.5f) - 1.5f;
                        var body = Mathf.Clamp01(0.5f - d * ArrowScale);
                        var glow = Mathf.Pow(Mathf.Clamp01(1f - d / ArrowGlow), 2f) * 0.45f;
                        alpha = Mathf.Max(alpha, Mathf.Max(body, glow));
                    }

                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)(255f * alpha));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = "TutorialArrow" + layer;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            arrows[layer] = sprite;
            return sprite;
        }

        // 끝이 tip에 있고 45도로 뻗어 날개 끝이 평평하게 잘린 꺾쇠.
        private static Vector2[] Chevron(float tip, float half, float thickness) => new[]
        {
            new Vector2(0f, tip), new Vector2(half, tip - half), new Vector2(half, tip - half - thickness),
            new Vector2(0f, tip - thickness), new Vector2(-half, tip - half - thickness), new Vector2(-half, tip - half)
        };

        private static float PolygonDistance(Vector2 point, Vector2[] polygon)
        {
            var best = float.MaxValue;
            var inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                Vector2 a = polygon[j], b = polygon[i], edge = b - a, toPoint = point - a;
                var t = Mathf.Clamp01(Vector2.Dot(toPoint, edge) / edge.sqrMagnitude);
                best = Mathf.Min(best, (toPoint - edge * t).sqrMagnitude);
                if (a.y > point.y != b.y > point.y && point.x < a.x + edge.x * (point.y - a.y) / edge.y) inside = !inside;
            }

            return inside ? -Mathf.Sqrt(best) : Mathf.Sqrt(best);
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
