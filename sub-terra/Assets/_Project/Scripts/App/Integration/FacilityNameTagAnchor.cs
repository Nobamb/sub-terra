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
        // 팝업과 박동으로 커진 하트의 반높이를 기본 아이콘 크기의 65%로 잡는다.
        private const float ClinicHeartHalfHeightFactor = 0.65f;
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
                        var heartHalfHeight = bounds.size.x * FacilityIdleAnchors.IconWidth * ClinicHeartHalfHeightFactor;
                        y += FacilityIdleAnchors.IconLift + FacilityIdleAnchors.IconRise + heartHalfHeight;
                    }

                    return new Vector2(bounds.center.x, y);
                }

                var position = instance.transform.position;
                return new Vector2(position.x, position.y + FallbackHeight + Gap);
            }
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
