using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SubTerra.Gameplay.Hazards
{
    /// <summary>
    /// B-231: 조명 시설 자리에 두는 노멀맵용 Point Light2D. 암벽·광석·시설의 노멀맵이 이 빛의 방향으로 밝고 어두워진다.
    /// 밝기·반지름은 LightHaloVisual이 후광에 쓴 값을 그대로 받아 광부 위치·퍼짐·깜빡임이 후광과 따로 놀지 않는다.
    /// 시각 전용이며 가스 시야·전력 판정은 이 컴포넌트를 읽지 않는다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LightNormalLight2D : MonoBehaviour
    {
        private static int budgetFrame = -1;
        private static int budgetUsed;
        private static Sprite centerCookie;
        private static Sprite darkCenterCookie;

        private Light2D light2D;

        public Light2D Light => light2D;

        /// <summary>조명 소스 옆에 광원이 없으면 만든다. 시설의 자식이라 철거·초기화 때 함께 사라진다.</summary>
        public static LightNormalLight2D EnsureFor(GasVisionClearanceSource owner)
        {
            if (owner == null)
            {
                return null;
            }

            var root = owner.transform.parent != null ? owner.transform.parent : owner.transform;
            var existing = root.GetComponentInChildren<LightNormalLight2D>(true);
            if (existing != null)
            {
                return existing;
            }

            var go = new GameObject(GasVisualRules.LightNormalChildName);
            go.SetActive(false);
            go.transform.SetParent(root, false);
            go.transform.position = owner.transform.position;
            var result = go.AddComponent<LightNormalLight2D>();
            result.light2D = go.AddComponent<Light2D>();
            Configure(result.light2D);
            result.light2D.lightCookieSprite = GetCookie(ref centerCookie, GasVisualRules.LightNormalCenterScale);
            go.SetActive(true);
            return result;
        }

        public static void ResetBudgetForTests()
        {
            budgetFrame = -1;
            budgetUsed = 0;
        }

        /// <summary>
        /// 이번 프레임 밝기 비율과 반지름을 적용하고 광원이 켜졌는지 돌려준다.
        /// 꺼졌거나 프레임 상한(MaxVisibleNormalLights)을 넘으면 끈다.
        /// </summary>
        public bool Apply(float glow, float radius, int frame)
        {
            if (light2D == null)
            {
                return false;
            }

            var lit = glow > 0.002f && radius > 0.01f && TryTakeBudget(frame);
            if (lit)
            {
                light2D.intensity = GasVisualRules.LightNormalIntensity * glow;
                light2D.pointLightOuterRadius = radius;
            }

            if (light2D.enabled != lit)
            {
                light2D.enabled = lit;
            }

            return lit;
        }

        private static bool TryTakeBudget(int frame)
        {
            if (budgetFrame != frame)
            {
                budgetFrame = frame;
                budgetUsed = 0;
            }

            if (budgetUsed >= GasVisualRules.MaxVisibleNormalLights)
            {
                return false;
            }

            budgetUsed++;
            return true;
        }

        // 가운데만 어두운 방사형 마스크. 같은 세기의 광원끼리 하나를 함께 쓴다.
        private static Sprite GetCookie(ref Sprite cache, float centerScale)
        {
            if (cache != null)
            {
                return cache;
            }

            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
            {
                name = "LightNormalCenterCookie",
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var distance = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f).magnitude;
                    var t = Mathf.InverseLerp(GasVisualRules.LightNormalCenterInner, GasVisualRules.LightNormalCenterOuter, distance);
                    var value = Mathf.Lerp(centerScale, 1f, Mathf.SmoothStep(0f, 1f, t));
                    var level = (byte)Mathf.RoundToInt(value * 255f);
                    pixels[y * size + x] = new Color32(level, level, level, 255);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            cache = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            cache.hideFlags = HideFlags.HideAndDontSave;
            return cache;
        }

        /// <summary>광부 자신은 밝아지지 않도록 가운데가 완전히 어두운 마스크.</summary>
        internal static Sprite DarkCenterCookie => GetCookie(ref darkCenterCookie, 0f);

        internal static void Configure(Light2D light)
        {
            // URP 17은 노멀맵 품질·거리에 공개 setter가 없어 직렬화 필드로 넣는다.
            // 버전 값이 없으면 역직렬화 뒤 구버전 업그레이드가 노멀맵을 다시 끈다.
            JsonUtility.FromJsonOverwrite(
                "{\"m_ComponentVersion\":4,\"m_UseNormalMap\":true,\"m_NormalMapQuality\":"
                + (int)Light2D.NormalMapQuality.Fast
                + ",\"m_NormalMapDistance\":"
                + GasVisualRules.LightNormalDistance.ToString(CultureInfo.InvariantCulture)
                + "}",
                light);
            light.lightType = Light2D.LightType.Point;
            light.blendStyleIndex = 0; // Renderer2D의 Multiply
            light.color = GasVisualRules.LightNormalTint;
            light.falloffIntensity = GasVisualRules.LightNormalFalloff;
            light.pointLightInnerRadius = 0f;
            light.shadowsEnabled = false;
            light.volumetricEnabled = false;
            light.intensity = 0f;

            var layers = SortingLayer.layers;
            var ids = new int[layers.Length];
            for (var i = 0; i < layers.Length; i++)
            {
                ids[i] = layers[i].id;
            }

            light.targetSortingLayers = ids;
        }
    }
}
