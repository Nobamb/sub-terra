using System.Collections.Generic;
using SubTerra.Gameplay.Power;
using SubTerra.Shared;
using UnityEngine;

namespace SubTerra.Gameplay.Hazards
{
    /// <summary>
    /// 조명 등 가스 시야를 뚫는 원형 범위. 활성 상태에서만 등록된다.
    /// </summary>
    public sealed class GasVisionClearanceSource : MonoBehaviour
    {
        private static readonly List<GasVisionClearanceSource> Active = new();

        [SerializeField, Min(0.1f)] private float radius = GasVisualRules.LightClearRadiusBlocks;
        [SerializeField] private Sprite softSprite;

        private float revealProgress = 1f;
        private float revealDelay;
        private SpriteRenderer clearanceRenderer;

        /// <summary>가스 시야를 뚫는 판정 반지름. 켠 직후에도 항상 최종값이다.</summary>
        public float Radius => radius;

        /// <summary>
        /// B-204: 후광·암전 구멍·범위 스프라이트가 그리는 시각 반지름. 켠 직후 중심에서 Radius까지 빠르게 커진다.
        /// 판정(IsCleared·Contains·TryGetNearestLight)에는 쓰지 않는다.
        /// </summary>
        public float VisualRadius => radius * RangeSpreadMath.RadiusFraction(revealProgress);

        /// <summary>범위 표시 불투명도 비율(0~1). 켠 직후 점점 짙어진다.</summary>
        public float VisualOpacity => RangeSpreadMath.OpacityFraction(revealProgress);

        public bool IsRevealing => revealProgress < 1f;
        public Vector2 WorldPosition => transform.position;

        /// <summary>
        /// B-196-1: 후광·암전 구멍 같은 "빛 시각"을 보여 줄지(LightLevel > 0).
        /// 구멍 판정(IsCleared/TryGetNearestLight)에는 쓰이지 않는다.
        /// </summary>
        public bool IsLit => LightLevel > 0.0001f;

        /// <summary>빛 세기를 정하는 광부. GasHazardSystem이 자신의 플레이어로 맞춘다.</summary>
        public static Transform Viewer { get; set; }

        /// <summary>광부가 이 조명의 판정 반지름 안에 있는지. 깊이 어둠이 걷히는 기준과 같다.</summary>
        public bool IsViewerInside => Viewer != null && Contains(Viewer.position);

        /// <summary>
        /// B-231: 후광과 노멀맵 광원의 세기 비율. 조명은 전력과 무관하게 동작하므로 광부 위치만 본다.
        /// 광부가 조명 안에 있으면 LightOccupiedLevel, 밖이면 LightAwayLevel. 시야 구멍의 세기에는 쓰이지 않는다.
        /// </summary>
        public float LightLevel => IsViewerInside ? GasVisualRules.LightOccupiedLevel : GasVisualRules.LightAwayLevel;

        /// <summary>
        /// B-204: 방금 설치해 켠 조명의 시각 범위를 중심에서 빠르게 퍼뜨린다. 판정 반지름은 그대로 최종값이다.
        /// 복원·이미 켜진 조명은 부르지 않으며, 모션 감소면 연출 없이 최종 범위로 둔다.
        /// </summary>
        public void BeginReveal(float delaySeconds = 0f)
        {
            revealProgress = AccessibilityPreferences.ReduceMotion ? 1f : 0f;
            // B-206: 건설 연출이 끝난 뒤 퍼지도록 시작만 미룬다.
            revealDelay = revealProgress >= 1f ? 0f : Mathf.Max(0f, delaySeconds);
            ApplySoftVisual();
        }

        /// <summary>켠 직후 퍼짐을 deltaTime만큼 진행한다. Update가 부르며 테스트도 직접 부를 수 있다.</summary>
        public void AdvanceReveal(float deltaTime)
        {
            if (revealProgress >= 1f)
            {
                return;
            }

            if (revealDelay > 0f)
            {
                revealDelay -= Mathf.Max(0f, deltaTime);
                if (revealDelay > 0f)
                {
                    return;
                }

                deltaTime = -revealDelay;
                revealDelay = 0f;
            }

            revealProgress = AccessibilityPreferences.ReduceMotion
                ? 1f
                : RangeSpreadMath.Advance(revealProgress, deltaTime, RangeSpreadMath.LightSpreadSeconds);
            ApplySoftVisual();
        }

        private void Update()
        {
            AdvanceReveal(Time.deltaTime);
        }

        public static IReadOnlyList<GasVisionClearanceSource> ActiveSources => Active;

        public static IReadOnlyList<GasVisionClearanceSource> ResolveActive()
        {
            if (Active.Count > 0)
            {
                return Active;
            }

            return Object.FindObjectsByType<GasVisionClearanceSource>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);
        }

        private void OnEnable()
        {
            if (!Active.Contains(this))
            {
                Active.Add(this);
            }

            // 다시 켜지는 경우(비활성→활성)에는 퍼짐 없이 최종 범위로 바로 보인다.
            revealProgress = 1f;
            ApplySoftVisual();
            LightHaloVisual.EnsureFor(this);
        }

        /// <summary>
        /// 같은 오브젝트의 붉은 시야 스프라이트를 가장자리가 부드러운 스프라이트로 맞춘다.
        /// 지름은 시각 반지름(켠 직후 외에는 판정 반지름 그대로)이라 시각이 판정 범위보다 커지지 않는다.
        /// </summary>
        public void ApplySoftVisual()
        {
            if (clearanceRenderer == null)
            {
                clearanceRenderer = GetComponent<SpriteRenderer>();
            }

            var renderer = clearanceRenderer;
            if (renderer == null)
            {
                return;
            }

            var sprite = renderer.sprite;
            if (sprite == null || sprite.name == "Knob")
            {
                renderer.sprite = softSprite != null ? softSprite : GasSoftSprites.Radial;
            }

            var tint = GasVisualRules.LightClearTint;
            tint.a = GasVisualRules.LightClearRedOpacity * VisualOpacity;
            renderer.color = tint;
            GasZoneVisual.FitSpriteToWorldDiameter(renderer, VisualRadius * 2f);
        }

        private void OnDisable()
        {
            Active.Remove(this);
        }

        public bool Contains(Vector2 worldPosition)
        {
            return isActiveAndEnabled
                && Vector2.Distance(WorldPosition, worldPosition) <= radius;
        }

        public static bool IsCleared(Vector2 worldPosition)
        {
            return GasVisionHoleEvaluator.TryGetNearestLight(worldPosition, out _, out _);
        }

        public void SetRadius(float nextRadius)
        {
            radius = Mathf.Max(0.1f, nextRadius);
            if (isActiveAndEnabled)
            {
                ApplySoftVisual();
            }
        }
    }
}
