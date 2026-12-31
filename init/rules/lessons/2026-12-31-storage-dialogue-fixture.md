# 광산 UI 검사에서 현재 퀘스트 대화 상태를 준비한다
- 날짜: 2026-12-31
- 태그: storage, tutorial, PlayMode
- 실수: 진행 중인 세션을 만들어도 보관함 클릭 검사 전에 멈춤 해제 대기가 만료됐다.
- 원인: 구리 채취 퀘스트 대화가 읽지 않은 상태라 브리핑 후에도 대화가 입력을 점유했다.
- 다음부터 할 일: 패널 검사에서는 해당 퀘스트 대화를 읽은 상태로 준비하고 실제 입력 잠금 검사는 유지한다.
- 관련: UiPlayModeTestSupport, TutorialDialogueSchedule, PromptB138StoragePopupPlayModeTests
