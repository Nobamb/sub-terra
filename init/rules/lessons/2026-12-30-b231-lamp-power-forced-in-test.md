# 조명 전력을 코드로 켜서 확인해, 실제 게임에서 항상 꺼진 상태인 것을 놓쳤다

- 날짜: 2026-12-30
- 태그: power, light, playmode, verification, b231
- 실수: 조명의 켬/끔 비교를 `SetSupplyRangePowered(true)`로 만든 화면으로 하고 무전력 밝기를 60%에서 30%로 낮췄다. 실제 게임의 조명은 늘 무전력 값이라 모든 조명이 어두워질 뻔했다. 있지도 않은 케이블 연결을 확인해 달라고도 안내했다.
- 원인: 케이블 설치 기능은 게임에 없고(`PowerCable`은 테스트 씬과 복원 코드에만 있다), `GameplayEventBridge`는 조명에 `IsInVisualSupplyRange`만 채운다. B-214 교훈에 같은 내용이 있었는데 상태를 강제로 넣는 촬영으로 대신했다.
- 다음부터 할 일: 전력에 따라 달라지는 표시는 상태 값을 직접 넣지 말고 코어와 시설을 실제로 설치·이동해 `LightLevel` 같은 최종 값을 읽는다. 켬 상태가 실제로 생기는 경로를 코드에서 먼저 찾는다.
- 관련: #542, PR #552, B-231, `GasVisionClearanceSource.LightLevel`, `2026-11-26-b214-light-storage-no-supply-range-flag.md`
