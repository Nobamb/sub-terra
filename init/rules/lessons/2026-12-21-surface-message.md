# 지상 버튼 행과 하단 안내를 함께 검사한다
- 날짜: 2026-12-21
- 태그: surface, layout, regression
- 실수: 버튼이 두 행으로 바뀐 뒤 기존 안내 좌표와 같은 행을 가정한 검사가 남았다.
- 원인: 초기화 버튼 위치와 메시지 배치를 서로 다른 곳에서 관리했다.
- 다음부터 할 일: 빌더에서 버튼과 안내 위치를 함께 적용하고 각 행의 정렬, 최소 간격, 화면 아래 여백을 검사한다.
- 관련: PromptB117SurfaceBaseBuilder, PromptBSellPanelLayoutTests
