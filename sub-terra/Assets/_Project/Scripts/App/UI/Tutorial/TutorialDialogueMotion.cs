using SubTerra.App.UI.Sell;
using UnityEngine;

namespace SubTerra.App.UI.Tutorial
{
    /// <summary>
    /// 대화창 TV 켜짐(순수 계산). 밝은 가로선이 좌우로 뻗고 위아래로 열린다.
    /// 드론 말풍선(DroneBubbleMotion)과 같은 순서이고 전체 0.2초로 짧다.
    /// </summary>
    public static class TutorialDialogueMotion
    {
        public const float Duration = 0.2f;
        public const float LineDuration = 0.07f;
        /// <summary>가로선 단계의 세로 비율.</summary>
        public const float LineHeight = 0.015f;
        public const float FlashPeak = 0.85f;

        public static float Width(float elapsed) =>
            Mathf.Max(0.001f, ResourceSellTimeline.EaseOutCubic(elapsed / LineDuration));

        public static float Height(float elapsed) =>
            Mathf.Lerp(LineHeight, 1f, ResourceSellTimeline.EaseOutCubic(OpenProgress(elapsed)));

        /// <summary>창을 덮는 섬광. 가로선일 때 밝고 열리면서 빠진다.</summary>
        public static float Flash(float elapsed) => FlashPeak * (1f - OpenProgress(elapsed));

        private static float OpenProgress(float elapsed) =>
            Mathf.Clamp01((elapsed - LineDuration) / (Duration - LineDuration));
    }
}
