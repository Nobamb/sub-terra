using SubTerra.Shared;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SubTerra.Gameplay.Hazards
{
    /// <summary>
    /// B-231: 조명 밖에 있는 광부 주변 시야 원을 약하게 비추는 노멀맵 광원.
    /// 조명 안에 들어가면 조명 빛만 남도록 꺼진다. 시각 전용이며 깊이 어둠·가스 판정은 읽지 않는다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MinerNormalLight : MonoBehaviour
    {
        private Light2D light2D;
        private float level;

        public Light2D Light => light2D;

        /// <summary>현재 밝기 비율(0~MinerLightLevel).</summary>
        public float Level => level;

        public static MinerNormalLight EnsureFor(Transform miner)
        {
            if (miner == null)
            {
                return null;
            }

            var existing = miner.GetComponentInChildren<MinerNormalLight>(true);
            if (existing != null)
            {
                return existing;
            }

            var go = new GameObject(GasVisualRules.MinerLightChildName);
            go.SetActive(false);
            go.transform.SetParent(miner, false);
            var result = go.AddComponent<MinerNormalLight>();
            result.light2D = go.AddComponent<Light2D>();
            LightNormalLight2D.Configure(result.light2D);
            result.light2D.lightCookieSprite = LightNormalLight2D.DarkCenterCookie;
            result.light2D.pointLightOuterRadius = GasVisualRules.MinerLightRadius;
            go.SetActive(true);
            return result;
        }

        private void LateUpdate()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>한 프레임 갱신. 테스트에서 시간을 직접 넣을 수 있다.</summary>
        public void Tick(float deltaTime)
        {
            if (light2D == null)
            {
                return;
            }

            var target = GasVisionClearanceSource.IsCleared(transform.position) ? 0f : GasVisualRules.MinerLightLevel;
            level = AccessibilityPreferences.ReduceMotion
                ? target
                : Mathf.MoveTowards(level, target, Mathf.Max(0f, deltaTime)
                    / GasVisualRules.LightOccupancyFadeSeconds * GasVisualRules.MinerLightLevel);
            light2D.intensity = GasVisualRules.LightNormalIntensity * level;
            light2D.enabled = level > 0.0001f;
        }
    }
}
