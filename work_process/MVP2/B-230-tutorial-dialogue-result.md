# B-230 튜토리얼 대화창·초상·확정 대본 결과 (#540, 대본 #492)

- 기준 main: `640f8bfd` (PR #521 병합)
- 브랜치: `MVP2-fix173` (PR·병합 없음, #540·#492 미수정)

## 바꾼 내용

| 파일 | 내용 |
|---|---|
| `Scripts/App/Tutorial/TutorialDialogueCatalog.cs` | 27개 시퀀스(116줄)의 말하는 순서. 문장은 언어 파일 |
| `Scripts/App/Tutorial/TutorialDialogueSchedule.cs` | 지금 보여 줄 대화 선택, 설정 꺼짐 처리, 예전 세이브 기록 |
| `Scripts/App/State/TutorialDialogueRecord.cs`, `GameState.cs` | 본 대화·대기 중 특수 대화 |
| `Scripts/App/UI/Tutorial/TutorialDialogueView.cs` | 런타임 대화창 |
| `Scripts/App/UI/Tutorial/TutorialDialogueController.cs` | 여는 조건, 넘기기·건너뛰기, 멈춤·해제 |
| `Scripts/App/Integration/TutorialDialogueRuntimeController.cs` | 광산 연결과 E1·E2·E5·E6 감지 |
| `IntegrationRuntimeBinder.cs`, `SurfaceBaseBinder.cs` | 광산·지상 기지에 연결 |
| `TutorialHintRuntimeController.cs`, `OutpostPanelBinder.cs` | 대화 중 안내 숨김, E 차단 |
| `SaveRuntimeController.cs`, `RunFailureRuntimeController.cs` | E3·E4 기록, 초기화 진행 여부 공개 |
| `GameSaveData.cs`, `SaveDataMapper.cs`, `AutoSaveCoordinator.cs` | 대화 기록 저장 |
| `Resources/Localization/ko.json`·`en.json` | 키 120개씩 |
| `Resources/TutorialDialogue/portrait_*.png` | 초상 3장 |
| `Fonts/NotoSansKR-Regular_SDF.asset` | 새 한글 글리프 저장 |
| `Tests/EditMode/App/PromptB230TutorialDialogueTests.cs` | EditMode 테스트 |

프리팹·씬 YAML 손수정 없음. 새 SFX 없음.

## 대화창 구성·정렬

- 화면 전체를 살짝 어둡게 하고 아래에 창(1920×1080 기준 1640×290). 드론 초상 왼쪽, 광부 초상 오른쪽, 말하지 않는 쪽은 어둡게, 이름표는 말하는 쪽만.
- 건너뛰기 버튼(창 오른쪽 위), `다음 Enter` 표시. 글자는 초당 45자, unscaled 시간.
- 정렬 `30,800`: 튜토리얼 안내 29,900·건설창 30,100·퀘스트 안내 30,500·재사용 대기 30,600 위, 긴급 구출 31,000·설정 32,760 아래.
- **지시와 다른 점**: 퀘스트 완료 창은 팝업 정렬(32,100~)이라 긴급 구출(31,000)보다 위다. "완료 창보다 위, 구출 창보다 아래"는 한 값으로 만족할 수 없어, 완료 창이 닫힌 뒤에만 열어 겹치지 않게 했다.

## 초상

기존 그림을 잘라 썼다(새 생성 없음).

- 남자: `Art/Characters/Player/Frames/Idle/player_idle_01.png`의 (56,10)-(200,154)를 288×288로.
- 여자: `Art/Characters/Player/Female/Frames/Idle/player_idle_01.png`의 (56,14)-(200,158)를 288×288로.
- 드론: `Art/Characters/Drone/digger_bot_idle.png`의 (100,60)-(1440,940)를 정사각형 여백 후 384×384로.
- 광부 초상은 화면에서 좌우를 뒤집어 드론을 마주 본다.

## 나오는 때

| 시퀀스 | 때 |
|---|---|
| prologue | 생존자 브리핑을 닫은 뒤, 1번 진행 중 |
| q01~q19 | 그 퀘스트가 현재 목표일 때. 다른 창이 떠 있으면 닫힌 뒤. q05는 지상 기지 |
| complete | 데모 완료 뒤 |
| e1 | 광산에서 산소가 0이 되는 순간 (`PlayerSurvivalController.OxygenChanged`) |
| e2 | 광산에서 전력 0 (`GameState.Player.Energy <= 0`, 구출 가능 조건과 같은 값) |
| e3 | 시간 만료 초기화가 광산에 있을 때 일어남 (`ExecuteTimedMineReset`의 `wasInMine`) |
| e4 | 실패 복구 저장 확정 (`RunFailureRuntimeController.TryCommitAndSave`) |
| e5 | 스캔 펄스가 `tile.locked.signal` 문양을 0.6초 비춤 |
| e6 | `MiningSystem.TileMined`의 광물이 `item.rare.engine_fuel` |

- 순서는 프롤로그·퀘스트 → 완료 → 특수. 지난 퀘스트 대화는 쌓지 않는다.
- 구출 창·실패 처리·탈출 워프·엘리베이터 이동·초기화 알림·완료 창·설정·종료 확인이 있으면 기다린다.
- **긴급 구출 창**: 현재 게임은 산소·전력 0에서 창이 자동으로 뜨지 않고 R 버튼 표시만 나온다. 그래서 E1·E2는 0이 되는 즉시 나오며, 구출 창을 이미 연 상태면 닫힌 뒤에 나온다.
- 신호를 못 찾아 미연결인 항목은 없다.

## 멈춤·입력

- `UiPauseGate` 소유자 `tutorial-dialogue`. 이동·채굴·건설·엘리베이터·포탈은 `PauseInputSuspender`가 끈다. 시설 E와 지상 기지 Esc·I·U·O는 따로 막았다.
- 넘기기에 쓴 Enter·Space·Esc·왼쪽 버튼을 뗀 뒤에 멈춤을 푼다.
- 씬 전환·비활성화·예외 때도 푼다.

## 설정·저장

- "튜토리얼 안내 표시"가 꺼져 있으면 열지 않고 본 것으로 기록한다. 드론 말풍선 설정은 따르지 않는다.
- `ProgressSaveData`에 `hasTutorialDialogueRecord`, `seenTutorialDialogues`, `pendingTutorialDialogues` 추가. 저장 버전은 올리지 않았다(7 유지).
- 기록이 없는 예전 세이브: 프롤로그와 끝낸 퀘스트는 본 것, 데모 완료면 완료 대화까지 본 것. **E1~E6은 안 본 것으로 두어** 업데이트 뒤 처음 생길 때 한 번 나온다.
- 이 버전 전 빌드로 저장하면 기록 항목이 사라지고, 다시 열면 예전 세이브 규칙이 적용된다.

## 언어·글꼴

- 키: `tutorial.dialogue.<시퀀스>.<줄>`(116), `tutorial.dialogue.speaker.drone`·`.miner`, `.skip`, `.next`. 한국어는 #492 본문에서 그대로 추출했다.
- 글꼴에 새로 저장한 글자: 님뭐넌왔네깐람갔깝혼규죽께덕답훨씬던탓써먹앞킬믿럽슨봐떻난뭘뇨곁잖죠테괜섬뜩좋줘띄좀셨쉬늦헷익숙런편롭닐극꽤략걱됐쉽낫엇쿨꼭셔숨쩐즐돈훌륭겨럼윽쉴침럴땐찮빌뀌벌늬흥떠 (이후 테스트 실행이 글자 1개를 더 저장해 에셋의 글자 수는 798)

## 검증

### 자동

- `node tools/check-localization.mjs`: 통과 (1246 키).
- EditMode 전체 마지막 실행: 통과 3275, 실패 42, 건너뜀 1. B-230 테스트 실패 0.
  - 첫 실행(Play 전)은 실패 40. 늘어난 2개(`PlayerLadderMiningTests.Damage_ResumesWorkFirst_KnockoutInterrupts`, `PromptB210PlayerMotionTests.GroundGas_...`)는 바꾸지 않은 Gameplay의 경과 시간 검사다. 앞쪽은 단독 실행에서도 실패했고 뒤쪽은 단독에서 통과했다.
  - 작업 전 main에서 같은 조건으로 돌린 기준선은 없다. 기존 기록(B-229: 43)과 개수만 비교했고, 실패 이름을 하나씩 대조하지는 못했다. `PromptB125DebugApiTests`가 보는 `DebugTerminalPauseOwner` 위치 조건은 main에서도 같은 결과임을 확인했다.
- 전체 실행은 작업과 무관한 씬·프리팹·ProjectSettings·`work_process` PNG를 다시 저장한다. 매번 되돌렸고 커밋에 없다.
- PlayMode 테스트: 추가·수정 없음, 실행하지 않음.

### 실제 Play (에디터, 스크립트로 조작)

새 게임은 메뉴를 거치지 않고 `StartNewGame`으로 시작했고, 퀘스트 진행은 `DebugForceAdvance`, 고갈·사망·초기화는 해당 API로 만들었다. 3번 슬롯은 백업 후 원본으로 되돌렸다.

| # | 항목 | 결과 |
|---|---|---|
| 1 | 브리핑 닫기 → 프롤로그, 첫 줄 드론 | 통과 (화면 확인) |
| 2 | Enter, 초상·이름 전환, 남자 초상 | 통과 |
| 3 | 프롤로그 → Q1 → 스포트라이트·키 표시 | 통과 |
| 4 | 대화 중 조작 차단 | 통과 (D키에도 위치 그대로, 채굴 입력 꺼짐). 블록을 겨눈 실제 채굴 시도는 미검증 |
| 5 | Space, 클릭, 글자 나오는 중 넘기기 | Space·클릭 통과. 건너뛰기 **버튼** 클릭은 미검증(Esc와 `Skip()`은 확인) |
| 6 | 완료 창 뒤 다음 대화, 지상 Q5 | 통과. 1→19 전체 진행은 미검증(Q1·Q2·Q4·Q5·Q6만 화면 흐름 확인) |
| 7 | Esc로 종료, 설정창 안 열림 | 통과 |
| 8 | 이어하기 뒤 본 대화 반복 없음 | 통과 (메인 메뉴에서 `BeginContinue`) |
| 9 | 안내 끄기 → 안 나오고 기록, 켜도 몰아서 안 나옴 | 통과 (설정값을 코드로 바꿈, 설정창 조작은 미검증) |
| 10 | E1~E6 한 번씩 | E1·E3·E4 통과. E1 재발생 때 반복 없음. **E2·E5·E6 실제 발생은 미검증** |
| 11 | 19번 뒤 완료 대화 | 미검증 (EditMode만) |
| 12 | 대화 중 언어 전환 | 영어 즉시 반영 통과(코드로 전환). **대화 중에는 설정창을 열 수 없다**(Esc는 건너뛰기, 클릭은 넘기기) |
| 13 | 여자 광부 초상 | 통과 |
| 14 | 예전 세이브 이어하기 | 미검증 (EditMode 왕복 테스트만) |
| 15 | 끝난 뒤 조작 가능, 가림, 새 소리 | 조작 복구·가림 통과. 소리는 새 재생 코드 없음(청취 미검증) |

Windows 빌드는 만들지 않았다(미검증).

## 교훈

- `init/rules/lessons/2026-12-26-b230-pause-release-before-popup.md`
- `init/rules/lessons/2026-12-26-b230-font-glyph-check-after-play.md`

## 추가 변경 (2026-12-26): 대화창 모양·TV 켜짐·AUTO·글자 속도

위의 "대화창 구성·정렬"과 "멈춤·입력"은 아래 내용으로 바뀌었다. 정렬 30,800과 여는 조건은 그대로다.

- **창**: 자원 판매 창의 금속 모서리·청록 선·육각 무늬를 따르되 모서리가 직각인 가로 직사각형(1500×270).
  프레임 `Resources/TutorialDialogue/dialogue_frame.png`는 `mine-reset-frame.png`를 참조로 Codex(`gpt-6-luna`)가 만든 3장 중 하나이고, 자홍 배경을 빼고 잘라 9-slice(경계 132px)로 쓴다. 바탕·육각 무늬는 판매 창 코드(`ResourceSellArt`)를 다시 쓴다.
- **창 안**: 이름(드론/광부), 대사, 아래쪽 조작 줄(`다음 Enter`, `건너뛰기 Esc`, AUTO 버튼).
- **캐릭터**: 창 위에 선다. 드론 왼쪽, 광부 오른쪽. 말하는 쪽만 보인다.
- **TV 켜짐**: 대화가 열릴 때와 말하는 쪽이 바뀔 때 0.2초(`TutorialDialogueMotion`). 켜진 뒤 글자가 나온다. 같은 쪽이 이어 말하면 글자만 새로 나온다. '애니메이션 연출 감소'가 켜져 있으면 생략한다. 소리는 없다.
- **AUTO**: 기본 켜짐. 문장이 다 나온 뒤 5초에 다음 대사로 가고, 마지막 대사면 닫힌다. 버튼으로 켜고 끄며 바로 저장한다(`subterra.settings.dialogueAutoAdvance`).
- **대사 표시 속도**: 설정 > 디스플레이에 즉시·빠름·보통·느림 버튼 줄. 한 글자당 0 / 0.02 / 0.05 / 0.08초, 기본 빠름. '적용'을 눌러야 저장된다(`subterra.settings.dialogueTextSpeed`). 설정 카드는 한 줄(52)만큼 길어졌다.
- 캡처: `B-230-dialogue-ui/`

광산 실제 실행(저장 슬롯 없음)에서 잰 값: 켜짐 0.20초, 23자 0.46초, 문장이 끝난 뒤 5.0초에 다음 대사.

검증: 전체 EditMode 통과 3288 / 실패 42 / 건너뜀 1(조작 줄을 창 안으로 옮기기 전 실행). 옮긴 뒤 대화·설정·판매 관련 175개 통과. 한·영 대사 전체가 최대 글자 크기 31로 넘침 없이 들어간다. 광산 실행에서 AUTO·건너뛰기·창 클릭과 창을 연 채 한·영 전환 확인. 지상 기지 대화창, 광산·지상 설정창, 빠름 외 속도의 화면, Windows 빌드는 미검증.
