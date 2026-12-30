using UnityEngine;

namespace SubTerra.Gameplay.Hazards
{
    /// <summary>
    /// 유독가스 생성/접근 연출과 조명 시야 구멍의 공통 수치.
    /// 월드 단위는 Grid cellSize 1을 1칸으로 본다.
    /// </summary>
    public static class GasVisualRules
    {
        public const float SpawnDurationSeconds = 1f;
        public const float ApproachFadeSeconds = 1f;
        public const float GasRadiusBlocks = 5f;
        public const float GasVisualOpacity = 0.70f;
        public const float InitialApproachOpacity = 0.35f;
        public const float FullApproachOpacity = 0.95f;
        public const float LightClearRadiusBlocks = 5f;
        public const float LightClearRedOpacity = 0.05f;

        public const string GasCloudChildName = "GasCloud";
        public const string LightClearanceChildName = "GasClearance";

        // 채도를 낮춘 가스 녹색·조명 붉은색. 색 정체성(녹/적)은 유지한다.
        public static readonly Color GasTint = new(0.30f, 0.66f, 0.38f, 1f);
        public static readonly Color LightClearTint = new(0.92f, 0.30f, 0.24f, 1f);
        public static readonly Color VeilDarkColor = new(0.04f, 0.05f, 0.05f, 1f);
        public static readonly Color HazeDarkColor = new(0.07f, 0.18f, 0.10f, 1f);

        // 조명 구멍은 이 비율(반지름 대비)까지 완전히 뚫리고, 그 바깥 경계까지 부드럽게 사라진다.
        public const float LightHoleInnerFraction = 0.35f;

        // B-196-1: 켜진 조명이 주변을 분명히 밝힌다. 전부 시각 수치이며 판정 반지름(5칸)보다 커지지 않는다.
        /// <summary>가스 베일·암전 조명 구멍 중심 알파(권장 0.25~0.45). 예전 5%(LightClearRedOpacity)는 GasClearance 스프라이트 틴트로만 남는다.</summary>
        public const float LightHoleCenterOpacity = 0.40f;
        public const float LightHaloOpacity = 0.65f;
        /// <summary>B-231: 광부가 조명 밖에 있을 때와 안에 있을 때의 빛 세기 비율.</summary>
        public const float LightAwayLevel = 0.3f;
        public const float LightOccupiedLevel = 0.6f;
        /// <summary>광부가 조명을 드나들 때 두 밝기 사이를 잇는 시간.</summary>
        public const float LightOccupancyFadeSeconds = 0.4f;
        /// <summary>조명 밖에서 광부 주변 시야 원을 비추는 빛. 반지름은 깊은 곳 시야 원(약 1.5칸)을 덮는다.</summary>
        public const float MinerLightLevel = 0.3f;
        public const float MinerLightRadius = 2f;
        public const string MinerLightChildName = "MinerNormalLight";
        public const float LightHaloFlickerStrength = 0.06f;
        public const float LightHaloFadeSeconds = 0.15f;
        public const int MaxVisibleLightHalos = 32;
        public static readonly Color LightHaloTint = new(1f, 0.74f, 0.34f, 1f);
        public const string LightHaloChildName = "LightHalo";
        public const string LightHaloShaderName = "SubTerra/LightHalo";
        public const string LightHaloShaderResourceName = "LightHalo";

        // B-231: 노멀맵용 광원. 후광과 같은 밝기 비율을 받아 입체감만 더한다.
        /// <summary>암벽 원본이 매우 어두워 곱하는 빛은 이 정도로 세야 면 차이가 보인다.</summary>
        public const float LightNormalIntensity = 14f;
        /// <summary>광원이 벽면에서 떠 있는 가상 거리. 낮을수록 옆에서 비춰 밝은 면·어두운 면 차이가 커진다.</summary>
        public const float LightNormalDistance = 0.25f;
        public const float LightNormalFalloff = 0.3f;
        /// <summary>램프 바로 앞에서는 광부·램프가 하얗게 뜨지 않게 이 비율로 낮춘다. 반지름 비율 Inner~Outer 사이에서 원래 세기로 돌아온다.</summary>
        public const float LightNormalCenterScale = 0.2f;
        public const float LightNormalCenterInner = 0.08f;
        public const float LightNormalCenterOuter = 0.4f;
        public const int MaxVisibleNormalLights = 16;
        public static readonly Color LightNormalTint = new(1f, 0.86f, 0.62f, 1f);
        public const string LightNormalChildName = "LightNormal";
        /// <summary>노멀맵 광원이 켜진 조명의 후광 배율. 낮추면 바위 결이 또렷해지고, 높이면 광부가 드나들 때 차이가 커진다.</summary>
        public const float LightHaloScaleWithNormalLight = 0.6f;

        // 깊은 곳 암전에 조명마다 뚫는 구멍. 중심에서 암전을 이 비율만큼 걷고(1이면 완전히), 바깥으로 부드럽게 사라진다.
        public const float DarknessHoleStrength = 0.88f;
        public const float DarknessHoleInnerFraction = 0.20f;

        public const string CloudShaderName = "SubTerra/GasCloud";
        public const string SoftSpriteName = "gas-soft-radial";
    }
}
