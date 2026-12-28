namespace SubTerra.App.Tutorial
{
    /// <summary>
    /// 튜토리얼 안내와 긴급(구조·가스) UI의 표시 우선순위.
    /// 위험 경고 sort order가 항상 일반 안내보다 커야 한다.
    /// </summary>
    public static class UiLayerPriority
    {
        public const int TutorialGuidance = 100;
        /// <summary>
        /// 새 게임 시작 시 먼저 확인해야 하는 시작 브리핑 모달.
        /// 팝업 창 정렬(32_100~)보다 위, 설정창(32_760)보다 아래에 둔다.
        /// </summary>
        public const int IntroductionGuidance = 32_700;
        public const int SettingsModal = 800;
        /// <summary>장비 업그레이드·인벤토리 등 플레이어 호출 모달. 일반 HUD/튜토리얼 위.</summary>
        public const int ModalPanel = 1_000;
        public const int Hud = 600;
        public const int DroneBubble = 700;
        /// <summary>B-228 스포트라이트. HUD·퀘스트 카드·드론 말풍선 위, 건설창(30_100) 아래.</summary>
        public const int TutorialSpotlight = 29_900;
        /// <summary>B-228 건설창 안의 시설 버튼을 비출 때만 쓴다. 건설창(30_100) 위, 퀘스트 팝업 아래.</summary>
        public const int TutorialSpotlightInBuildingMenu = 30_200;
        /// <summary>드론 말풍선보다 앞, 긴급 구출보다 뒤에 두는 퀘스트 목록/클리어 팝업.</summary>
        public const int QuestPopup = 30_500;
        /// <summary>말풍선보다 앞, 구조 실행 모달보다 뒤에 표시하는 머리 위 구조요청 안내.</summary>
        public const int EmergencyRescueIndicator = 30_900;
        /// <summary>드론 말풍선을 포함한 모든 게임 HUD보다 앞에 표시하는 긴급 구출 모달.</summary>
        public const int EmergencyRescueModal = 31_000;
        /// <summary>탐사 실패 창. 긴급 구출 모달 위, 팝업 창(32_100~) 아래.</summary>
        public const int RunFailureModal = 31_500;

        /// <summary>긴급 경고가 일반 튜토리얼 안내보다 위에 와야 하는지.</summary>
        public static bool HazardBeatsTutorial(int hazardSortOrder, int tutorialSortOrder)
        {
            return hazardSortOrder > tutorialSortOrder;
        }

        /// <summary>위험 중 튜토리얼 패널이 입력을 가로채지 않도록 해야 하는지.</summary>
        public static bool ShouldYieldTutorialInput(bool hazardActive)
        {
            return hazardActive;
        }
    }
}
