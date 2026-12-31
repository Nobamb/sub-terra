# 광산 이어하기 때 체력도 복원한다
- 날짜: 2026-12-31
- 태그: #544, save, health, continue
- 실수: 광산에서 감소한 체력이 게임을 다시 열면 최대치로 바뀌었다.
- 원인: 저장 DTO와 씬 복원 절차에 현재 체력이 없어 생존 컨트롤러 초기값이 유지됐다.
- 다음부터 할 일: 소수점 피해와 최대치 양쪽을 파일로 왕복하고 파생값 적용 후 HUD와 상태를 비교한다. 체력 필드가 없는 이전 저장도 확인한다.
- 관련: SaveDataMapper, ContinueService, SaveRuntimeController, PlayerSurvivalController
