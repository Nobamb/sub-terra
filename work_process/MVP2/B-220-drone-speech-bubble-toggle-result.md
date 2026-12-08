# B-220 결과: 설정에 '드론 말풍선 표시' 토글 추가 (#471)

## 기준·브랜치·커밋
- 기준 main: `e634860cd726eae72aae2d92ddbbbcb13d577756` (`git fetch` 후 `origin/main`과 같음)
- 브랜치: `MVP2-fix164` (이미 만들어져 있었고 원격에도 있음. 그 위 커밋 `16325b7c docs: B-220 프롬프트 작성`부터 작업)
- 커밋: `44e53a76` feat(코드·테스트·교훈). 이 보고서는 뒤의 docs 커밋에 들어간다.
- push·PR: 사용자 요청으로 `MVP2-fix164`를 push하고 main 대상 PR을 열었다(문서의 'PR은 만들지 않는다'보다 사용자의 직접 요청을 따름).

## 바꾼 파일
| 파일 | 내용 |
|---|---|
| `Scripts/Shared/AccessibilityPreferences.cs` | 런타임 값 `ShowDroneSpeechBubbles`(기본 true). Shared라 Gameplay→App 참조 없음 |
| `Scripts/App/UI/MainMenu/SettingsSession.cs` | `SettingsValues.ShowDroneSpeechBubbles`. `CreateDefaults`=true, `Clone`/`CopyFrom` 포함 |
| `Scripts/App/UI/MainMenu/SettingsRuntimeApplier.cs` | 키 `subterra.settings.showDroneSpeechBubbles`(키 없으면 켜짐). 저장은 `Save`(적용 때), `Apply`에서 런타임 값 반영. 시작 전(`BeforeSceneLoad`)에도 저장값을 넣는다 |
| `Scripts/App/UI/MainMenu/SettingsDisplayRows.cs` (+ `.meta`, 새 파일) | 연출 감소 줄 복제(`DroneSpeechBubbleGroup`), 아래 칸 이동, 카드 높이 +52, 카드 그림 3조각 |
| `Scripts/App/UI/MainMenu/SettingsMenuSkin.cs` | `EnsureDisplayRows()`. 스위치 연출(손잡이·켜짐 그림·글로우·파티클·클릭음)을 두 토글이 같이 쓰도록 묶음. `RefreshScale` 분모에 이번 증가(52) 추가. 언어 미리보기 때 새 라벨도 갱신 |
| `Scripts/App/UI/MainMenu/MainMenuView.cs`, `Scripts/App/UI/SurfaceBase/SurfaceBaseView.cs` | 연출 감소와 같은 자리에서 draft 넣기/읽기, `RefreshSettingsLabels`에서 키로 라벨 갱신 |
| `Scripts/Shared/Localization/LocalizationService.cs` | `settings.show_drone_speech_bubbles` = 드론 말풍선 표시 / Show Drone Speech Bubbles |
| `Scripts/App/UI/Drone/DroneDialogueSocket.cs` | 값이 꺼지면 월드 말풍선만 숨김(아래 참고) |
| `Tests/EditMode/App/UI/PromptB220DroneSpeechBubbleSettingsTests.cs` (+ `.meta`) | 새 EditMode 15개 |
| `Tests/EditMode/App/UI/PromptB157SettingsAudioTests.cs` | 카드 높이·칸 위치 기대값에 이번 줄(+52, 위 +26/아래 -26)을 더함. 테스트 뜻("각 칸이 자기 카드 가장자리와의 간격 유지")은 그대로 |
| `init/rules/lessons/2026-12-08-b220-direct-mine-load-hides-hud.md` | 플레이 확인 중 실수 교훈 |

프리팹·씬 YAML 손수정 없음. 새 SFX·`SfxId`·`SfxLibrary` 변경 없음(새 토글 클릭음은 연출 감소와 같은 `UiClick`). Gameplay 코드 변경 없음. 빌더 `PromptB104SettingsMenuBuilder`는 고치지 않았다. 런타임 줄은 빌더가 만든 `ReduceMotionGroup`(자식 `Label`, `ReduceMotion/SwitchGlow`, `Background/SwitchOn`, `Background/SwitchHandle`)을 그대로 복제하므로 빌더를 다시 돌려도 어긋나지 않는다.

## 저장 키·기본값
- `subterra.settings.showDroneSpeechBubbles` (int 1/0). 키가 없으면(이전 저장) 켜짐. 기본값 버튼은 켜짐.
- 토글을 누르는 것만으로는 게임이 바뀌지 않고, **적용** 때 `AccessibilityPreferences.ShowDroneSpeechBubbles`에 들어가 바로 반영된다. 취소는 적용값으로 되돌린 draft를 다시 넣는다.

## 말풍선과 Tab 창을 가른 위치
- 막는 곳은 `DroneDialogueSocket` 하나다. 값이 꺼져 있으면:
  - `SetDialogue`(추천·클라우드 대사), `ShowOxygenWarning`(빨간 말풍선)은 표시·소리 없이 돌아간다.
  - `LateUpdate`에서 이미 떠 있는 말풍선과 산소 경고 연출을 바로 숨긴다(적용 즉시).
  - `SetVisible(true)`(바인딩)도 다시 띄우지 않는다.
- 건드리지 않은 곳: `DroneRecommendationPresenter`의 `dialogueView.SetDialogue`, `DroneDialoguePanelView`, `LowOxygenDroneWarningController`의 `panel.ShowOxygenWarning`·`chrome.OpenDiggerBot`. 그래서 Tab·드론 클릭 창 내용과 산소 경고 창 열기는 그대로다.

## 배치
- 카드(가운데 피벗): 810 → 오디오 줄 914 → **966**(+52).
- 새 줄: 연출 감소 줄 바로 아래 52(런타임 카드 기준 연출 감소 y=-43, 새 줄 y=-95).
- 이동: 연출 감소 줄과 그 위 칸은 +26, 시스템 제목부터 아래(언어 줄, 조작 제목, 키 조작 변경, 기본값·취소·적용)는 -26. 그 결과 각 칸이 자기 쪽 카드 가장자리와의 거리를 유지한다. 위쪽 칸은 카드 위 테두리와의 간격이 그대로이고, 하단 버튼과 카드 아래 테두리 사이는 원래 29를 유지한다. 언어 줄과 키 조작 변경을 같이 내려 B-219 간격도 유지된다.
- 화면 맞춤: `RefreshScale` 분모 `1000 + 104 + 52`. 1920×1080에서 배율 0.934(이전 0.978), 카드 y=-46.7. 위 테두리 화면 위치는 약 6px만 달라진다.
- 그림: 한 장의 9-slice로는 띠 두 곳을 늘릴 수 없어 세 조각으로 쌓았다.
  1. `CardArtStretched`(기존 이름·첫 자식 유지): 원본 0~590px, 오디오 띠(276~298px)만 늘린 9-slice.
  2. `CardArtDisplayInsert`: 원본 520~590px(줄 구분선 530 포함, 줄 하나 분량)을 높이 52로 한 번 더 그림. 연출 감소 줄과 새 줄 사이에 원래 그림과 같은 구분선이 생긴다.
  3. `CardArtDisplayBottom`: 원본 590px~끝(디스플레이 아래 테두리 598~603px부터)을 원래 배율로 그림.
  결과로 디스플레이 칸 테두리가 새 줄을 감싸고, 시스템·조작 칸 그림은 내용과 같이 내려간다. 새 줄과 아래 테두리 사이 여백(6)은 원래 연출 감소 줄과 같다.

## 테스트
### EditMode
- B220 단독: 15개 통과.
- 관련 묶음(B220·B157·B219·B104·B116·드롭다운 템플릿·B35_2·B41_1·B33_2·B213·B181·B183·B93): 170개 통과, 0 실패. 복원 뒤 B220·B157·B219 재실행: 40개 통과.
- 전체(플레이 확인 뒤 스크립트 리로드 후): 통과 3,124 / 실패 35 / 건너뜀 1. B-218 기준선(`Builds/B218/editmode-final/EditMode-results.xml`, 실패 34)에 없는 이름은 둘이다.
  - `PromptB210PlayerMotionTests.GroundGas_ShowsGasDamageCompressedIntoHitStun`: 그 fixture만 다시 돌리면 통과(실행 순서에 따른 흔들림).
  - `PlayerLadderMiningTests.Damage_ResumesWorkFirst_KnockoutInterrupts`: 이번 변경을 `git stash`로 뺀 기준 코드에서도 같은 단언으로 실패. 이번 변경과 무관한 기존 실패다.
  - 새 실패 0개.
- 전체 실행이 범위 밖 에셋을 다시 저장했다(`MainMenuPanel.prefab`, `InventoryPanel.prefab`, `ViewSocket.prefab`, `NotoSansKR-Regular_SDF.asset`, `Mine_Demo_Integration.unity`, `ProjectSettings/*` 3개, 퀘스트 이미지 meta, `work_process/MVP2/103-main-menu/*.png` 2개). 이번 작업 대상이 아니므로 커밋하지 않는다. `git restore`는 도구 권한에서 막혀 아직 되돌리지 않았다(사용자 확인 필요).

### PlayMode
- 추가·수정한 PlayMode 테스트 없음 → 생략.

### 플레이어 시점 (MCP로 실제 플레이, Bootstrap부터)
1. 타이틀 설정: '애니메이션 연출 감소' 바로 아래 '드론 말풍선 표시', 켜짐. 시스템·언어·키 조작 변경·하단 버튼과 겹침 없음. 디스플레이 테두리가 새 줄을 감쌈 — **통과**(스크린샷 확인).
2. 끄고 취소 → 다시 열면 켜짐 — 플레이에서는 **미검증**(EditMode `Draft_RoundTrips_CancelRestores_DefaultsTurnOn`로 확인). 끄고 적용 — 통과(토글만으로는 값 그대로, 적용 뒤 값 false·저장 0).
3. 이어하기(`BeginContinue`) → 지상 → `TryStartExploration`으로 광산: 추천 대사 때 머리 위 말풍선 없음, 드론 창(Tab 경로 `ToggleDiggerBot`)에 "미정산 가치 195. 기지 귀환을 권장합니다." 표시 — **통과**. 실제 Tab 키 입력과 드론 클릭은 **미검증**(같은 창 함수를 직접 불렀다).
4. 산소 10%(디버그 `O2` 명령과 같은 `TrySetDebugOxygenPercent`): 빨간 말풍선 없음, 드론 창이 열리고 경고 문구 표시 — **통과**. 말풍선 소리가 안 나는지는 플레이 콘솔을 읽지 못해 **미검증**(EditMode에서 소리 요청 0개 확인).
5. 광산 설정에서 다시 켜고 적용 → 산소를 다시 낮추니 빨간 말풍선이 다시 나옴 — **통과**. 떠 있는 말풍선을 두고 끄고 적용하면 바로 숨음 — **통과**.
6. 끄고 적용 뒤 Play 정지·재시작: 타이틀에서 값이 꺼진 채이고 지상 설정 토글도 꺼짐, 광산 말풍선 안 나옴 — **통과**. 기본값 버튼 → 켜짐은 플레이 **미검증**(EditMode로 확인).
7. 영어 라벨 `Show Drone Speech Bubbles`: EditMode 테스트와 프리팹 렌더 이미지로 확인, 한 줄에 들어감. 플레이에서 언어를 English로 적용해 본 것은 **미검증**.
8. 지상·광산 설정 배치: 타이틀과 같음 — **통과**. 광산에서 언어 목록을 펼치면 아래로(`pivot=(0.5,1)`) 열리고 키 조작 변경을 가리지 않음 — **통과**. 지상에서 목록 펼치기는 **미검증**(EditMode로 두 프리팹 확인).

플레이 전 세이브 폴더를 백업했고, 바뀐 슬롯 1 파일 3개를 원본으로 되돌려 바이트 비교로 같음을 확인했다. 설정 값은 켜짐(1)으로 돌려 두었다.

## 완료 체크리스트
- [x] `MVP2-fix164` push
- [x] 커밋 해시 `44e53a76`
- [x] 컴파일 오류 없음
- [x] EditMode 전체, 새 실패 없음 (35 실패 = 기준선 + 순서 흔들림 1 + 기준 코드에서도 실패 1)
- [x] 고친 PlayMode만 (없음, 생략)
- [x] 세 설정 창에 토글, 기본 켜짐
- [x] 끄면 추천·산소 말풍선 없음
- [x] Tab·드론 클릭 창 내용은 항상 보임 (창 함수 직접 호출로 확인, 실제 키·클릭은 미검증)
- [x] 다시 켜면 말풍선 복귀
- [x] 적용 즉시 반영, 재시작 후 유지
- [x] 취소는 이전 값, 기본값은 켜짐 (EditMode)
- [x] 영어 라벨 `Show Drone Speech Bubbles` (EditMode·렌더)
- [x] 겹침 없음, 디스플레이 칸 그림이 새 줄을 감쌈
- [x] B-219 언어 목록 아래로·안 가림 유지
- [x] 새 SFX 없음
- [x] 프리팹·씬 YAML 손수정 없음 (단, 전체 테스트가 다시 저장한 범위 밖 파일은 커밋하지 않음)
- [x] Gameplay→App 참조 없음
- [x] main 직접 커밋 없음
- [ ] PR 안 만듦 — 사용자 요청으로 PR을 열었다
- [x] 브랜치 삭제 안 함
- [x] #471 미수정
