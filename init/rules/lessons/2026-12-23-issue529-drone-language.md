# 드론 언어 변경 시 이미 표시한 대사와 대기 중인 경고도 갱신한다

- 날짜: 2026-12-23
- 태그: localization, drone, dialogue
- 실수: 언어를 적용해도 이미 분석한 드론 대사가 이전 언어로 남았다.
- 원인: 분석 시점에 추천 행동과 안전 안내를 문자열로 고정하고 말풍선과 터미널에서 그 결과를 계속 사용했다.
- 다음부터 할 일: 측정값은 유지하고 표시 언어에 맞춰 문구를 다시 만든다. 대사 표시 도중과 산소 경고 종료 후 양방향 전환을 확인한다.
- 관련: #529, DroneDialogueSocket, DroneDialoguePanelView, TemplateDialogueGenerator
