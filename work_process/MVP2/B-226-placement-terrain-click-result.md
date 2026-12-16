# B-226 시설 배치 중 지형 클릭

- 검증 기준은 `main`의 `dc05eb22`이며 작업 브랜치는 `MVP2-fix169`다.
- `GameplayBuildingPlacementBridge.cs`에서 시설을 선택한 동안 월드 좌클릭을 배치 판정에 전달한다. 지형 클릭을 채굴에 넘기던 `PointerPressTargetsTerrain`, `IsTerrainBlockAt`과 누르기 상태 필드 두 개를 제거했다. 미리보기에서 사용하는 `GetTerrainTilemap`은 유지했다.
- 겹침은 기존 `TryPlaceAt` → `PlacementRejected` → `BuildingMenuPresenter` 경로에서 처리한다. 기존 한국어·영어 문구와 실패음을 재사용한다. 새 Inspector 연결은 필요 없다.
- `PromptB110BuildingMenuPlayModeTests.cs`의 `BuildingMode_ClickOnTerrainRejectsPlacementAndEmptyGroundPlaces`는 승강로 밖에서 실제 채굴 가능한 블록을 클릭한다. 배치 거절 1회, 한국어 상태 문구, 누르기와 떼기 동안 채굴 진행 없음, 블록과 선택·미리보기 및 구리·골드 유지, 빈 칸 설치, UI 위 클릭의 월드 입력 차단을 확인한다.
- #494와의 실제 병합 미검증. 이번 수정은 배치 입력 처리에 한정하며 기존 문구를 가져오는 코드는 그대로 사용한다.
- 입력 소유권 회귀를 `init/rules/lessons/2026-12-16-b226-placement-click-ownership.md`에 기록했다.

## 검증

| 항목 | 결과 |
| --- | --- |
| 컴파일 | Unity에서 변경한 런타임·테스트 어셈블리를 다시 컴파일하고 PlayMode 실행 |
| 기준선 EditMode 전체 | 3,146 통과, 45 실패, 1 건너뜀 |
| 변경 후 EditMode 전체 | 3,155 통과, 36 실패, 1 건너뜀. 실패 36건은 기준선에서도 실패했다. 새 실패 0건 |
| 변경한 PlayMode 테스트 | 1 통과 |
| 광산 Game View | 격리된 Integration 플레이에서 완충판 배치 중 지형 클릭 후 카드 하단에 한국어 겹침 안내가 표시되는 것을 확인 |

Unity Test Runner 결과는 프로젝트의 `Temp/b226-baseline-editmode`, `Temp/b226-final-editmode`, `Temp/b226-playmode-final`에 있다. 겹침 화면은 `Temp/b226-playmode-screen/terrain-overlap.png`에 있다. 전체 EditMode 실행이 다시 저장한 에셋과 설정 파일은 실행 전 내용으로 복구했다.

## 미검증

- [ ] 일반 새 게임 또는 이어하기로 광산에 들어가 같은 배치 흐름을 확인한다.
- [ ] 시설 선택을 우클릭 또는 B로 취소한 다음 채굴 가능한 블록을 좌클릭해 채굴이 시작되는지 확인한다.
- [ ] 설치된 이동 가능 시설을 우클릭한 뒤 블록과 겹치는 위치를 좌클릭해 이동 불가 안내와 채굴 차단을 확인한다.
- [ ] 설정에서 영어를 적용하고 겹침 안내가 `Overlaps terrain or another facility. Choose an empty space.`로 표시되는지 확인한다.
