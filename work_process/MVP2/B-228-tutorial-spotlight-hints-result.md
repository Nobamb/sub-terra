# B-228 결과: 튜토리얼 스포트라이트·조작키 안내 (#492)

## 기준·브랜치·커밋
- 기준 main: `b2e516d4`. 작업 중 원격 main이 `d3beb436`까지 나갔다(#517, #518). 겹치는 파일은 없고, 이 브랜치에 합치지는 않았다.
- 브랜치: `MVP2-fix171`
- 커밋: `4e8a6ec3` (설정), `7a7d145a` (안내·강조·테스트). 이 보고서와 교훈은 뒤의 docs 커밋에 있다.
- PR·병합·브랜치 삭제 없음. #492 수정 없음.
- 범위: 요청에 있던 "대화창 표시"는 문서와 #492가 제외로 정해 두어 사용자에게 물었고, **제외**로 답을 받았다. 대화창·초상·대본은 넣지 않았다.

## 바꾼 파일 (`sub-terra/Assets/_Project/`)
| 파일 | 내용 |
|---|---|
| `Scripts/App/Tutorial/TutorialHintCatalog.cs` (새) | 퀘스트 id → 단계 표, 상태로 단계 고르기, 조작 방식별 키 |
| `Scripts/App/UI/Tutorial/TutorialHintOverlay.cs` (새) | 안내 Canvas: 어두운 막, 밝은 테두리, 키 표시, 화면 밖 화살표 |
| `Scripts/App/UI/Tutorial/TutorialHintArt.cs`, `TutorialButtonGlow.cs` (새) | 코드로 만든 그림, 건설 버튼 빛 |
| `Scripts/App/UI/SurfaceBase/SurfaceTutorialHint.cs` (새) | 지상 5번 안내 |
| `Scripts/App/Integration/TutorialHintRuntimeController.cs` (새) | 광산에서 상태를 읽고 대상을 찾음 |
| `IntegrationRuntimeBinder`, `GameplayBuildingPlacementBridge`, `DemoObjectiveDirector`, `UiLayerPriority`, `BuildingMenuView`, `EmergencyEscapePanelBinder/View`, `GameplaySideMenuController`, `UpgradeTreeView`, `SurfaceBaseBinder` | 연결, 대상 위치·상태를 읽는 함수, 정렬 값. 퀘스트 조건·보상은 그대로 |
| `AccessibilityPreferences`, `SettingsSession`, `SettingsRuntimeApplier`, `SettingsDisplayRows`, `SettingsMenuSkin`, `MainMenuView`, `SurfaceBaseView` | 설정 토글 |
| `Resources/Localization/ko.json`, `en.json` | 새 문구 8개 |
| `Tests/EditMode/App/Tutorial/PromptB228TutorialHintTests.cs` (새), `Tests/EditMode/App/UI/PromptB220DroneSpeechBubbleSettingsTests.cs` | 새 테스트 35개. B220은 줄이 하나 늘어난 배치 기대값만 조정 |

## 퀘스트별 단계와 강조 시설
단계는 저장하지 않는다. 매번 현재 상태를 읽어 아직 끝나지 않은 첫 단계를 보인다. 창을 닫으면 앞 단계로 돌아간다. 키는 기본 조작 방식 기준이다.

"건설 3단계" = 메뉴/건설 버튼 `B` → 시설 버튼 클릭 → 설치 자리 클릭/`C`.
"시설 사용" = 멀면 시설 + 이동 키 → 가까우면 `E`.

| # | 퀘스트 | 단계 | 강조 시설 |
|---|---|---|---|
| 1 | 블록 제거 | 앞 블록: 닿기 전 이동+채굴 → 닿으면 채굴(`Enter`/클릭) | - |
| 2, 6, 15 | 구리·철·리튬 | 가장 가까운 광물: 이동 → 채굴 | - |
| 3, 14 | 드릴 강화·심층 해금 | 업그레이드 버튼 `U` → 필요한 항목과 구매 버튼 클릭 | - |
| 4 | 지상 복귀 | 엘리베이터: 이동 → 안에서 `E` | - |
| 5 | 광산 복귀 | 지상 '지하 탐사 시작' 버튼 클릭 | - |
| 7 | 지지대 | 건설 3단계 | `building.support.basic` |
| 8 | 사다리 | 건설 3단계. 설치 단계에 오르내리기 키를 함께 표시 | `building.ladder.basic` |
| 9 | 조명 | 깊이 표시(10m 전까지) → 건설 3단계 | `building.light.basic` |
| 10 | 광물 보관 | 건설 3단계 → 시설 사용 → 자원 줄 → '선택 수량 보관' | `building.storage.basic` |
| 11 | 전진기지 | 건설 3단계 | `building.outpost_core.basic` |
| 12, 13 | 충전·치료 | 건설 3단계 → 시설 사용 | `building.charger.basic`, `building.clinic.basic` |
| 16 | 가스 정화 | 인정되는 전진기지가 없을 때만 건설 3단계 → 가스 블록 이동+채굴 → 채굴 → 정화 범위 | `building.outpost_core.basic` |
| 17 | 정산 | 건설 3단계 → 시설 사용 → '최대 선택' → '판매' | `building.settlement.basic` |
| 18 | 긴급 탈출 | 건설 3단계 → 시설 사용 → 목적지 `↑↓`, `Enter` | `building.escape_portal.emergency` |

표에 더한 것: 1번은 새 게임이 엘리베이터 안에서 시작해 블록이 닿지 않으므로 이동 키를 함께 보인다. 16번 가스 블록과 시설 사용도 같은 이유로 이동 단계를 더했다.

## 정렬 값과 숨김
- 보통: `UiLayerPriority.TutorialSpotlight` = 29,900 (HUD·퀘스트 카드·드론 말풍선 위, 건설창 30,100 아래)
- 건설창 안 시설 버튼: 30,200
- 업그레이드·보관·판매·탈출 창 안: 그 창의 정렬 + 1 (예: 32,101)
- 숨김: 시작 브리핑, 클리어·상세·적재량 창, 설정, 종료 확인, 긴급 구출·워프, 실패 처리, 엘리베이터 이동 중, 안내 대상이 아닌 팝업이 위에 있을 때
- 막과 키 표시는 `raycastTarget = false`이고 Canvas에 `GraphicRaycaster`가 없어 입력을 받지 않는다.

## 대상이 없을 때
- 화면 밖: 막을 치지 않고 화면 가장자리에 방향 화살표와 키만 보인다.
- 시설이 아직 없음: 건설 단계부터 보인다.
- 광물을 못 찾거나 심층이 잠겨 리튬을 못 캠: 안내를 숨긴다.
- 메뉴가 접혀 있음: 메뉴를 펴는 버튼을 비춘다.

## 설정
- 키 `subterra.settings.showTutorialHints` (int 1/0). 키가 없으면 켜짐, 기본값 버튼도 켜짐. 적용 때 저장하고 바로 반영한다. 게임 저장 항목은 늘리지 않았다.

## 언어 키
- 추가(ko/en): `settings.show_tutorial_hints`, `tutorial.hint.interact`, `open_build`, `place`, `open_upgrades`, `choose_destination`, `confirm`, `climb_after_placing`
- 재사용: `controls.move`, `controls.mine`, `controls.mouse`

## 그림
막·테두리·키 표시 바탕은 코드로 만들고, 키캡은 긴급 구출 창의 홀로그램 키캡을 늘려 쓴다. 따로 준비할 그림은 없다. 손 아이콘과 새 SFX도 없다.

## 테스트
- 컴파일 오류 0.
- EditMode 전체: 통과 3,203 / 실패 44 / 건너뜀 1. 작업 전 기준선은 통과 3,168 / 실패 44 / 건너뜀 1이고 **실패 목록이 같다**. 새 실패 0.
- PlayMode: 추가·수정한 테스트가 없어 생략.
- 전체 실행이 다시 저장한 에셋(폰트, 프리팹 3개, 광산 씬, TimeManager, 103 PNG 2개 등)은 되돌렸다.

## 플레이어 시점 확인
Editor Play에서 스크립트로 키 입력을 넣고 화면을 캡처해 확인했다. **사람이 처음부터 끝까지 이어서 한 플레이가 아니다.** 플레이어 순간이동, 자원 추가, 일부 퀘스트 강제 완료, 저장 파일로 특정 퀘스트에서 시작하기를 섞었다. 창 안의 버튼은 대부분 버튼 이벤트를 직접 불러 눌렀다.

| 항목 | 결과 |
|---|---|
| 1. 새 게임 | 통과. 브리핑 중 숨김, 닫으면 블록이 밝고 Enter로 완료 |
| 2. 1~18번 대상·키 | 18개 모두 안내를 봤다. 6·14번은 안내만 보고 완료는 강제로 넘겼다. 4번은 지상 도착 때 끝났고, 5번은 광산 도착 뒤 안내가 없었다 |
| 3. 건설 버튼 강조 | 확인한 퀘스트에서 통과. 설치하면 사라짐 |
| 4. 입력을 막지 않음 | 안내 중 이동·채굴·B·U·E·C 키가 먹었다. 강조된 건설 버튼은 클릭 판정이 버튼에 바로 닿았다 |
| 5. 조작 방식 2번 | 통과. 이동 WASD, 채굴 방향키로 바뀜. 1번으로 되돌림 |
| 6. 영어 | 통과. 적용 즉시 바뀜. 한국어로 되돌림 |
| 7. 이어하기 | 통과. 2·9·10·17번에서 현재 퀘스트 안내만 보임. 저장 파일을 불러오는 함수로 확인했고, 메인 메뉴 버튼을 거치는 순서는 미검증 |
| 8. 설정 끄기 | 스포트라이트·키 표시가 사라지고 이어하기 뒤에도 유지. 다시 켬 |
| 9. 문제 | 손 아이콘·새 소리·키 이름 노출 없음. 클리어·적재량·구출 창 위에 겹치지 않음. 타이틀·지상·광산 설정 창 배치 정상 |

### 미검증
- 처음부터 끝까지 이어서 하는 실제 플레이, 밝은 곳이 아닌 곳을 실제 마우스로 클릭하기
- 16번에서 가스 블록이 멀 때 나오는 이동+채굴 표시(마지막에 고친 단계, 단위 테스트만 통과)
- 8번 설치 단계의 오르내리기 문구(그때 적재량 창이 떠 있어 못 봄)
- 설정을 끈 채 건설창을 열었을 때 강조가 없는지(코드상 같은 조건으로 꺼짐)
- 게임을 완전히 껐다 켠 뒤의 설정 유지, 조작 방식 3번의 화면 표시(단위 테스트만), Windows 빌드

## 확인 중 발견한 기존 문제(고치지 않음)
- **17번이 끝나지 않는 경우**: 정산소를 바로 옆에 짓고 자리를 뜨지 않은 채 팔면 판매는 되지만 퀘스트가 남는다. 범위 밖으로 나갔다 돌아와 팔면 끝난다. `GameplayEventBridge.PublishOutpostStatusIfAvailable`이 시설 등록 전에 "전진기지 근처" 여부를 저장해 두고 다시 보내지 않는 것으로 추정한다(확정 아님). 완료 조건은 이번 범위 밖이라 두었다.
- 설정 창의 '키 조작 변경' 버튼이 '조작' 제목 줄에 살짝 걸친다. B-219의 간격 조정 때문이며 이번 변경과 무관하다.

## 완료 체크리스트
- [x] `MVP2-fix171` push, 커밋 해시, 컴파일 오류 없음
- [x] EditMode 전체, 새 실패 없음 / PlayMode 생략
- [x] 1~18번 스포트라이트, 키 표시가 표와 같음(더한 이동 단계는 위에 적음)
- [x] 조작 방식 따라 키 바뀜(2번 화면 확인, 3번은 단위 테스트)
- [x] 건설 버튼 강조, 설치 뒤 사라짐 / 16번은 새로 놓을 때만
- [x] 조작 막지 않음(실제 마우스 클릭은 미검증)
- [x] 설정 끄기 동작·이어하기 뒤 유지(강조 숨김과 재실행 뒤 유지는 미검증)
- [x] 이어하기에서 끝낸 안내 안 나옴 / 영어 즉시 반영 / 문구는 언어 키
- [x] 손 아이콘 없음, 대화창·초상 미구현, 새 SFX 없음, 프리팹·씬 YAML 손수정 없음
- [x] main 직접 커밋 없음, PR 안 만듦, 브랜치 삭제 안 함, #492 미수정
