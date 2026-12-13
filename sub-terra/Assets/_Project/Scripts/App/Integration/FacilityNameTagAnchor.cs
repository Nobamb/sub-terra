using SubTerra.App.Core.Data;
using SubTerra.Gameplay.Building;
using Unity.Profiling;
using UnityEngine;

namespace SubTerra.App.Integration
{
    /// <summary>시설 그림의 윗면 중앙을 기준으로 이름표 위치를 계산한다.</summary>
    public static class FacilityNameTagAnchor
    {
        public const float Gap = 0.1f;
        public const float FallbackHeight = 0.5f;
        // 하트 그림은 160px 셀 위쪽 17px이 투명해서 실제 꼭대기는 중심에서 셀 높이의 약 0.394 위다.
        private const float ClinicHeartTopFactor = 0.394f;
        // 완료 순간 튀어 오름(약 1.16배)과 박동(1.08배)을 함께 받은 최대 크기.
        private const float ClinicHeartMaxScale = 1.25f;
        // 가장 높이 뜬 하트 꼭대기와 이름표 아래 변 사이 간격(칸).
        private const float ClinicHeartClearance = 0.08f;
        private static readonly ProfilerMarker ComputeMarker = new ProfilerMarker("SubTerra.FacilityLabels.Anchor");

        public static Vector2 Compute(BuildingInstance instance, bool reserveClinicHeartSpace = false)
        {
            using (ComputeMarker.Auto())
            {
                var renderer = FindPrimary(instance.transform);
                if (renderer != null)
                {
                    var bounds = renderer.bounds;
                    var y = bounds.max.y + Gap;
                    if (reserveClinicHeartSpace && instance.BuildingId == DataIds.Buildings.ClinicBasic)
                    {
                        y = ClinicHeartClearanceY(renderer);
                    }

                    return new Vector2(bounds.center.x, y);
                }

                var position = instance.transform.position;
                return new Vector2(position.x, position.y + FallbackHeight + Gap);
            }
        }

        // 하트 연출(FacilityIdleAnimation)과 같은 보이는 그림 사각형에서 하트가 가장 높이 뜬 꼭대기를 구한다.
        private static float ClinicHeartClearanceY(SpriteRenderer renderer)
        {
            var visible = renderer.drawMode == SpriteDrawMode.Simple
                ? FacilityGroundedVisual.GetVisibleBounds(renderer.sprite)
                : new Bounds(Vector3.zero, renderer.size);
            var a = renderer.transform.TransformPoint(visible.min);
            var b = renderer.transform.TransformPoint(visible.max);
            var bottom = Mathf.Min(a.y, b.y);
            var height = Mathf.Abs(b.y - a.y);
            var width = Mathf.Abs(b.x - a.x);

            var heartCenter = bottom + height * FacilityIdleAnchors.ClinicTower.y
                + FacilityIdleAnchors.IconLift + FacilityIdleAnchors.IconRise;
            var heartTop = FacilityIdleAnchors.IconWidth * width * ClinicHeartTopFactor * ClinicHeartMaxScale;
            return heartCenter + heartTop + ClinicHeartClearance;
        }

        // VisualRoot의 첫 그림을 시설 본체로 본다. 없으면 자식 중 첫 그림.
        private static SpriteRenderer FindPrimary(Transform root)
        {
            var visualRoot = root.Find("VisualRoot");
            var scope = visualRoot != null ? visualRoot : root;
            var renderers = scope.GetComponentsInChildren<SpriteRenderer>(false);
            for (var i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null && renderers[i].enabled && renderers[i].sprite != null)
                {
                    return renderers[i];
                }
            }

            return null;
        }
    }
}
