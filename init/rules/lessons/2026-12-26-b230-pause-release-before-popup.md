# 광산 초기화 워프는 알림창이 뜨기 전에 멈춤을 푼다

- 날짜: 2026-12-26
- 태그: ui, popup, pause, mine-reset, dialogue
- 실수: "다른 멈춤·팝업이 없으면 연다"로만 판정해, 시간 만료 초기화 뒤 E3 대화창이 초기화 알림창보다 먼저 열리고 알림창 아래에 깔렸다.
- 원인: `ExecuteTimedMineReset`은 지상이 열리면 `TimedResetWarpPauseOwner`를 먼저 풀고, 켜짐 연출이 끝난 뒤에야 알림창을 띄운다. 그 사이에는 멈춤도 팝업도 없다.
- 다음부터 할 일: 연출 뒤에 창이 뜨는 흐름 다음에 무언가를 띄울 때는 팝업 유무 말고 흐름의 진행 플래그(`IsTimedMineResetRunning`)를 본다. Play에서 실제 순서를 확인한다.
- 관련: B-230, #540
