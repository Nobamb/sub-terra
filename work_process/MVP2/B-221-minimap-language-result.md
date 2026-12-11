# B-221 결과: 영어일 때 미니맵 제목·힌트도 영어로 (#465)

## 기준·브랜치·커밋
- 기준 main: `4389bfaf0ac2b1d39ce12af4ccf69cac5052ebae` (`git fetch` 후 `origin/main`과 같음)
- 브랜치: `MVP2-fix165`. 이미 로컬과 원격에 있었고, 내용은 main 위 `60d4800b docs: B-221 프롬프트 작성` 하나뿐이었다. 그 위에서 작업했다(번호를 바꿀 이유 없음).
- 커밋: `2c68cec5` feat(코드·테스트·교훈). 이 보고서와 증거 그림은 뒤의 docs 커밋에 들어간다.
- push·PR: `MVP2-fix165`를 push했고, 사용자 요청으로 main 대상 PR #473을 열었다(문서의 'PR은 만들지 않는다'보다 사용자의 직접 요청을 따름). 브랜치 삭제·#465 수정은 하지 않았다.

## 바꾼 파일
| 파일 | 내용 |
|---|---|
| `Scripts/Shared/Localization/LocalizationService.cs` | 키 3개 추가(아래 표) |
| `Scripts/App/Integration/ExplorationMinimap.cs` | 제목·힌트를 키로 읽음, `LanguageChanged` 구독/해제, 언어가 바뀌면 힌트 칸 폭 다시 재고 푸터 재배치, 힌트 칸 최대 폭을 넘으면 힌트 글자 크기 축소(안전장치) |
| `Tests/EditMode/App/UI/PromptB221MinimapLanguageTests.cs` (+ `.meta`, 새 파일) | 새 EditMode 4개 |
| `Tests/EditMode/App/UI/PromptB94MinimapTests.cs` | SetUp에서 한국어 고정, TearDown에서 이전 언어로 복원 |
| `Tests/PlayMode/Integration/MineDemo/PromptB142MinimapPlayModeTests.cs` | 같은 이유로 한국어 고정·복원만 추가(129행 `CloseHintLabel` 비교) |
| `init/rules/lessons/2026-12-11-b221-script-edit-line-endings.md` | 작업 중 실수 교훈 |
| `work_process/MVP2/B-221-minimap-language/*.png` | 플레이 화면 증거 4장 |

프리팹·씬 YAML 손수정 없음. 새 SFX·`SfxId`·`SfxLibrary` 변경 없음. Gameplay 코드 변경 없음(미니맵은 `App/Integration`, 키는 `Shared`).

## 키와 영어 문구
| 키 | 한국어 | 영어 |
|---|---|---|
| `minimap.title` | 광산 관측 | Mine Survey |
| `minimap.hint.shrink` | [M] 축소 | [M] Shrink |
| `minimap.hint.close` | [M] 닫기 | [M] Close |

기존 상수 `TitleLabel`·`ShrinkHintLabel`·`CloseHintLabel`은 한국어 폴백·테스트용으로 남겼다. 화면 글자는 `LocalizationService.Get(키, 상수)`로 읽는다(`LocalizedTitle`·`LocalizedShrinkHint`·`LocalizedCloseHint`).

## 열린 채 언어 변경 처리
- `OnEnable`에서 `LocalizationService.LanguageChanged`를 구독하고 `OnDisable`·`OnDestroy`에서 해제한다. 꺼져 있는 동안 언어가 바뀌었을 수 있어 `OnEnable` 때도 한 번 다시 맞춘다.
- 핸들러 첫머리에서 `this == null`이면 스스로 구독을 끊는다(교훈 `2026-12-01-guide-popup-language-subscription-leak`).
- `RefreshLanguage()`: 제목을 넣고, `UpdateHint()`로 현재 단계의 힌트를 넣고, 현재 언어의 축소·닫기 두 힌트로 칸 폭을 다시 잰다. 폭이나 글자 크기가 바뀌면 `appliedFrameWidth`를 비우고 `ApplyFrameWidth`를 다시 불러 `LayoutFooter`가 돈다.
- `UpdateHint`는 이전처럼 정사각형이면 닫기, 가로형이면 축소를 넣는다. 닫힘 연출 중에는 직전 단계 안내를 그대로 둔다. 다만 글자 대신 "닫기를 보이던 중인가"(`hintShowsClose`)를 기억하므로, 닫힌 동안 언어가 바뀌어도 이전 언어의 글자가 남지 않는다.

## 힌트 너비·범례 겹침 (실제 폰트 `NotoSansKR-Regular_SDF`, 13pt)
| 언어·모드 | 프레임 | 힌트 글자 폭 | 힌트 칸 | 범례 오른쪽 끝 | 구분선(힌트 왼쪽) |
|---|---|---|---|---|---|
| 한국어 가로형 | 600 | 46.2 | 66.2 | 276.0 | 529.8 |
| 한국어 정사각형 | 300 | 46.2 | 66.2 | 221.8 | 229.8 |
| 영어 가로형 | 600 | 61.6 | 81.6 | 276.0 | 514.4 |
| 영어 정사각형 | 300 | 55.4 | 81.6 | 206.4 | 214.4 |

- 영어 힌트 칸은 긴 쪽(`[M] Shrink`)에 맞춰 81.6으로 늘어나고, 정사각형에서는 기존 방식대로 범례 아이콘 간격·크기가 줄어 겹치지 않는다.
- 힌트 칸은 프레임 오른쪽 아래 기준(`anchoredPosition.x = 0`)이라 테두리 밖으로 나가지 않는다.
- 글자 크기 줄이기는 **쓰이지 않았다**(13pt 유지). 안전장치로만 넣었다. 힌트 칸이 정사각형 폭의 절반(150)을 넘으면 0.5pt씩 최소 10pt까지 줄인다. 150이면 최소 배율(0.6)로 줄인 범례 8개가 항상 들어간다.
- 제목 `Mine Survey` 폭 89.1 < 제목 칸 220.
- 지도 비율(2:1, 1:1)과 범례가 아이콘만인 점은 바꾸지 않았다.

## 테스트

### Unity Test Runner
- 컴파일 오류 없음(에디터 새로고침 뒤 Console 오류 0).
- 관련 묶음 `PromptB221MinimapLanguageTests` + `PromptB94MinimapTests`: 25개 통과, 0 실패.
- 새 EditMode 4개:
  - `Korean_KeepsExistingTitleAndHints`
  - `English_ShowsEnglishTitleAndHints`
  - `LanguageChange_WhileOpen_UpdatesTitleAndHintImmediately`(구독·해제 포함)
  - `English_HintBlockGrows_AndLegendStaysLeftOfHint_InBothModes`(`LegendRightEdge <= HintLeftEdge`, 힌트 글자 ≤ 칸, 제목 ≤ 220)
- EditMode 전체(플레이 확인 뒤 스크립트 리로드 후): 통과 3,130 / 실패 33 / 건너뜀 1. B-218 기준선(`Builds/B218/editmode-final/EditMode-results.xml`, 실패 34)과 이름을 비교했다. **새 실패 0개.** 기준선에만 있던 `PromptB150MainMenuTests.DeleteButton_Hover_FadesInWhiteTrashIcon` 1개는 이번 실행에서 통과했다(B-220 보고서의 순서 흔들림 항목).
- 전체 실행이 다시 저장한 범위 밖 파일(폰트 SDF, UI 프리팹 3개, `Mine_Demo_Integration.unity`, `ProjectSettings` 2개, 그림 3개)은 `git restore`로 되돌렸다.
- PlayMode `PromptB142MinimapPlayModeTests`: **미검증**. 플래그 실행기는 이름을 무시하고 PlayMode 전체를 돌리고(교훈 `2026-11-25-b211-playmode-flag-runs-whole-suite`), MCP에서 `TestRunnerApi.Execute`는 "User interactions are not supported"로 막혔다. 고친 내용은 SetUp/TearDown의 한국어 고정·복원 두 줄뿐이다. Test Runner 창에서 이 fixture만 돌려야 한다.

### 플레이어 시점
Bootstrap에서 Play → 슬롯 3 새 게임 → 탐사 시작 → 브리핑 닫기. M은 `ExplorationMinimap.PressMapKey()`(Update의 M 입력과 같은 진입점)로 눌렀다. 언어는 설정 **적용**이 부르는 `LocalizationService.SetLanguageCode`(`SettingsRuntimeApplier` 257행)를 직접 불렀다. 설정 창의 드롭다운·적용 버튼을 실제로 누르지는 않았다(그 경로는 **미검증**).

1. 한국어, M 한 번: 가로형, 제목 `광산 관측`, 힌트 `[M] 축소` — **통과** (`B-221-minimap-language/ko-wide.png`)
2. 한국어, M 한 번 더: 정사각형, `[M] 닫기`. 한 번 더 누르면 닫힘 — **통과**
3. English 적용 후 M: 제목 `Mine Survey`, 힌트 `[M] Shrink` — **통과** (닫힌 상태에서 영어로 바꾼 뒤 다시 열어도 같음)
4. 정사각형 `[M] Close`. 범례 8개와 힌트가 안 겹치고 힌트·제목이 테두리 안. 가로형도 같음 — **통과** (`en-square.png`, `en-wide.png`)
5. 연 채로 언어 변경: 가로형에서 한국어→영어(`en-wide.png`), 정사각형에서 영어→한국어(`ko-square.png`). 닫았다 열지 않아도 제목·힌트가 바로 바뀌고 구분선 위치도 다시 잡힘 — **통과**
6. 끝에 한국어로 되돌림 — **통과**. 저장된 설정 값은 바꾸지 않았다.

Console 오류·예외 0. 플레이 전 세이브 슬롯 3 파일을 백업했고, 끝난 뒤 원본으로 되돌려 바이트 비교로 같음을 확인했다.

## 완료 체크리스트
- [x] `MVP2-fix165` push
- [x] 커밋 해시 `2c68cec5`
- [x] 컴파일 오류 없음
- [x] EditMode 전체, 새 실패 없음 (33 실패, 모두 B-218 기준선에 있음)
- [ ] 고친 PlayMode만 — `PromptB142MinimapPlayModeTests` **미검증**(위 이유)
- [x] 영어에서 제목 `Mine Survey`
- [x] 가로형 힌트 `[M] Shrink`
- [x] 정사각형 힌트 `[M] Close`
- [x] 연 채로 언어를 바꿔도 바로 바뀜 (설정 창 버튼 대신 같은 적용 함수 호출)
- [x] 한국어 문구 그대로
- [x] 영어에서 범례·힌트·제목 안 겹침, 테두리 안
- [x] 문구는 LocalizationService 키
- [x] 새 SFX 없음
- [x] 프리팹·씬 YAML 손수정 없음
- [x] Gameplay→App 참조 없음
- [x] main 직접 커밋 없음
- [ ] PR 안 만듦 — 사용자 요청으로 PR #473을 열었다
- [x] 브랜치 삭제 안 함
- [x] #465 미수정
