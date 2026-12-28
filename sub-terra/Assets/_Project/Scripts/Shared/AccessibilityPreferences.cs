namespace SubTerra.Shared
{
    /// <summary>
    /// Scene 전환에도 유지되는 접근성 선택.
    /// ReduceMotion(화면 진동 억제)이 true이면 구조 위험·붕괴 화면 흔들림을 끈다.
    /// </summary>
    public static class AccessibilityPreferences
    {
        /// <summary>true면 화면 진동(카메라 쉐이크)을 억제한다.</summary>
        public static bool ReduceMotion { get; set; }

        /// <summary>B-220 false면 드론이 스스로 띄우는 머리 위 말풍선만 숨긴다. Tab 드론 창은 그대로 보인다.</summary>
        public static bool ShowDroneSpeechBubbles { get; set; } = true;

        /// <summary>B-228 false면 튜토리얼 스포트라이트·조작키 표시·건설 버튼 강조를 모두 숨긴다.</summary>
        public static bool ShowTutorialHints { get; set; } = true;
    }
}
