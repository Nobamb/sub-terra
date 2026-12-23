# B-228 튜토리얼(데모 퀘스트 1~18) 스포트라이트·조작키 안내·건설 버튼 강조 (#492)

## 목표
데모 퀘스트 1~18을 진행할 때, 퀘스트마다 해야 할 대상을 **스포트라이트**(나머지는 어둡게, 대상 주변만 밝게)로 비추고, 그 단계에서 누를 **방향키·조작키**를 키 모양으로 표시한다.
시설을 지으라는 퀘스트에서 건설창을 열면 그 **시설 버튼을 빛·테두리로 강조**한다. 설정에 **튜토리얼 안내 끄기**를 둔다.
- 가리키는 손 아이콘은 쓰지 않는다.
- 스포트라이트와 키 표시는 조작을 막지 않는다.
- **대화창 UI·초상·대본 넣기는 이번 범위가 아니다.** 이슈의 「확정 대본」「최초 특수 상호작용 대본」은 나중에 Nobamb가 대화창을 만들 때 쓸 기록이다.

**문구·표 원본: GitHub 이슈 #492 본문과 댓글 2개.** 퀘스트별 스포트라이트 대상·키·강조 시설은 본문 「퀘스트별 제안」 표를, 완료 기준은 「완료 확인」「확인 절차」를 그대로 따른다. 이 문서에는 표를 옮기지 않는다. 작업 시작 때 `gh issue view 492 --comments`(또는 GitHub 웹)로 최신 본문을 읽는다.

관련: #492, #488(엘리베이터 퀘스트 완료 시점, 반영됨), #491, #487, #471/#472(설정 토글 선례 B-220). 이슈 댓글(Nobamb): "튜토리얼 연출·UI 작업이라 Nobamb가 직접 합니다."

## 브랜치
1. `git fetch` 후 최신 `origin/main`에서 새 브랜치 **`MVP2-fix171`**을 만든다.
   - 이 문서를 쓸 때 main은 `b2e516d4`(PR #513 병합)이다.
   - 원격 `MVP2-fix` 마지막 번호는 170이다(B-227, PR #503으로 병합, 2026-12-22 확인). 열린 PR은 없다.
2. 원격에 같은 이름이 있으면 비어 있는 다음 번호를 쓰고, 그 이유를 보고서에 적는다. 브랜치는 지우지 않는다.

## 절대 규칙 (git-commit.md 11)
1. `main`에는 직접 커밋하거나 push하지 않는다(11-2). `MVP2-fix171`에만 커밋하고, 브랜치만 push한다.
2. **PR은 만들지 않고 병합하지 않는다.** PM/사용자 승인 뒤에 PM이 진행한다. 브랜치는 지우지 않는다.
3. GitHub 이슈 #492의 체크박스, 본문, 댓글, 닫기는 건드리지 않는다.
4. 새 음원, 새 `SfxId`, `SfxLibrary` 변경은 없다(#492: 새 효과음 없음).
5. 프리팹·씬 YAML을 손으로 고치지 않는다. 새 UI는 런타임 코드로 만든다. Gameplay 코드가 App을 참조하지 않게 한다(공용 값은 Shared에 둔다).
6. 새 화면 문구는 모두 `init/rules/code.md` 3-7에 따라 번역 키로 `Resources/Localization/ko.json` / `en.json`에 넣는다. 코드에 한국어·영어 문구를 직접 쓰지 않는다. 언어를 바꾸면 떠 있는 안내도 바로 바뀌게 한다(`LocalizationService.LanguageChanged` 또는 `LocalizedUiText.Bind`).
7. 하위 작업(그림 생성, 코드 조사 등)을 다른 에이전트에 맡겨 진행해도 된다.

## 현재 상태 (main `b2e516d4`)
- 퀘스트 18개 순서·id: `Scripts/App/Tutorial/DemoObjectiveCatalog.cs` 20-50행, `DemoObjectiveIds.cs` 6-23행(`demo.quest.mine_block` … `demo.quest.emergency_escape_return`). 제목·설명·힌트 키 `demo.quest.<id>.title/.description/.hint`.
- 진행 알림: `DemoObjectiveDirector.ProgressChanged`(43행), `CurrentObjectiveId`·`CompletedCount`·`IsDemoComplete`(34-36행), `HasDismissedStartBriefing`(38행). `DemoObjectivePresenter`가 구독한다(56행). `TutorialDirectorBinder`가 둘을 묶는다.
- #488 반영됨: `SaveRuntimeController.cs` 1336-1345행이 엘리베이터 도착 때 지상이면 `SurfaceReachedByElevator`, 광산이면 `MineReachedByElevator`로 진행한다. 그래서 5번 `return_to_mine`은 광산에 도착하자마자 끝나고, 5번이 진행 중인 동안은 **지상 기지**에 있다.
- 시작 생존자 브리핑은 1번에만 붙는다(`DemoObjectivePresenter.cs` 542-554행, `DemoObjectiveView.cs` 253행 정렬 32_700).
- 저장: `GameSaveData.cs` `ProgressSaveData.completedObjectives`·`currentObjectiveId`. 끝낸 퀘스트 판단은 이 값으로 충분하다.
- 조작 방식: `Shared/ControlPreferences.cs` `Scheme`(`Classic`=WASD·방향키 이동, `WasdMove`=WASD 이동·방향키 채굴, `ArrowsMove`=방향키 이동·WASD 채굴). 저장된 값은 `SettingsRuntimeApplier.ApplyPersistedControlScheme`이 시작 때 넣는다. 키 배치 읽기는 `Gameplay/Player/PlayerKeyboardControls.cs`.
- 건설창: `Prefabs/UI/BuildingMenu.prefab`, 전용 Canvas 정렬 30_100(`BuildingMenuView.cs` 22행). 왼쪽 레일 `BuildingMenuEntryVisual[] entries`(38행)와 목록 줄 `BuildingMenuCatalogRowView[] catalogRows`(63행)는 미리 만든 배열이고, 각자 `BuildingId`와 선택 강조용 `selectedHighlight`가 있다(`BuildingMenuEntryVisual.cs` 21·64-75·111-116행, `BuildingMenuCatalogRowView.cs` 19·24·100-105행).
- 시설 id(`App/Core/Data/DataIds.cs` 33-41행): 완충판 `building.support.basic`, 사다리 `building.ladder.basic`, 조명 `building.light.basic`, 충전기 `building.charger.basic`, 보건소 `building.clinic.basic`, 보관함 `building.storage.basic`, 정산기 `building.settlement.basic`, 전진기지 `building.outpost_core.basic`, 긴급 탈출 포탈 `building.escape_portal.emergency`.
- 설정: 드론 말풍선 표시 토글(B-220)이 선례다. 값 `SettingsSession.cs` `ShowDroneSpeechBubbles`, 저장 `SettingsRuntimeApplier.cs` 35행 `subterra.settings.showDroneSpeechBubbles`, 런타임 값 `Shared/AccessibilityPreferences.cs`, 줄은 프리팹을 고치지 않고 런타임으로 복제해 넣었다. 타이틀은 `MainMenuView`, 지상·광산은 `SurfaceBaseView`.
- 튜토리얼용 스포트라이트, 키 표시, 안내 설정은 아직 없다. 키보드 채굴 대상 과녁 `Gameplay/Mining/MiningTargetReticle.cs`는 있다.
- 정렬 기준 `Scripts/App/Tutorial/UiLayerPriority.cs`: 튜토리얼 안내 100, HUD 600, 퀘스트 팝업 30_500, 건설창 30_100, 긴급 구출 31_000, 시작 브리핑 32_700.

## 할 일
### A. 안내 데이터
1. 퀘스트 id → 안내 단계 목록 표를 한 곳(예: `Scripts/App/Tutorial/TutorialHintCatalog.cs`)에 둔다. 단계마다: 스포트라이트 대상 종류(월드 블록·시설·엘리베이터, HUD 버튼, 창 안 항목), 표시할 키 종류(이동, 채굴, 상호작용, 건설창, 설치, 업그레이드 창, 선택 이동, 확인), 선택 안내 글자 키, 다음 단계로 넘어가는 조건.
2. 내용은 #492 「퀘스트별 제안」 표를 그대로 따른다. 한 퀘스트에 단계가 여러 개면 순서대로 다음 대상을 비춘다.
3. 5번 `return_to_mine`: 지상 화면의 **'지하 탐사 시작' 버튼**만 스포트라이트 + 클릭 안내한다. 지상에서는 이 버튼만 눌러도 광산에 진입하고, #488 뒤로 광산 도착 즉시 5번이 끝나므로 표의 "광산 도착 뒤 이동 키"와 지상 엘리베이터 `E` 안내는 넣지 않는다(확정).
4. 16번 `purify_gas_with_outpost`: 전진기지를 새로 놓아야 할 때만 건설창 버튼 단계와 전진기지 버튼 강조를 쓴다.

### B. 스포트라이트·키 표시
1. 런타임에 안내 전용 Canvas를 만든다. 어두운 막은 대상 주변만 뚫리게 하고(마스크·셰이더·코드 생성 텍스처 등), 대상이 움직이거나 카메라가 움직여도 따라간다. 월드 대상은 화면 좌표로 바꿔 비춘다.
2. 키 표시는 스포트라이트 옆에 키 모양(코드로 만든 키캡 그림 가능)으로 둔다. `E`, `B`, `U`, `C`, `Enter`, `Space`, 방향키 화살표, `WASD` 글자는 그대로 두고, "이동"·"채굴" 같은 설명만 번역 키로 넣는다. 기존 키 `controls.move`, `controls.mine`, `controls.mouse` 등을 쓸 수 있으면 다시 쓴다.
3. 이동·채굴 키는 `ControlPreferences.Scheme`을 따른다. 기본은 이동 `WASD / 방향키`, 2번은 이동 `WASD`·채굴 방향키, 3번은 이동 방향키·채굴 `WASD`.
4. 입력 막지 않기: 어두운 막과 키 표시는 `raycastTarget = false`로 두고, 입력 잠금·시간 정지·클릭 가로채기를 하지 않는다.
5. 정렬: HUD와 퀘스트 카드 위, 건설창·업그레이드 창·퀘스트 팝업·긴급 구출·시작 브리핑 아래에 둔다. 시작 브리핑, 퀘스트 클리어 창, 설정 창이 떠 있는 동안과 위험(긴급 구출) 중에는 안내를 숨기고, 닫히면 다시 보인다. 건설창·업그레이드 창 안의 대상(시설 줄, 업그레이드 항목)은 그 창 위에 보여야 하므로, 이 경우의 정렬을 정하고 보고서에 적는다.
6. 대상이 화면에 없거나(멀리 있는 광물 등) 아직 설치되지 않았으면(10·12·13·17·18번의 시설), 그 시설을 짓는 단계(건설창 버튼 + `B`)를 먼저 보인다. 처리 방식을 보고서에 적는다.

### C. 건설 버튼 강조
1. 7·8·9·10·11·12·13·16·17·18번에서 건설창이 열려 있으면, 표의 시설 id에 해당하는 레일 버튼과 목록 줄에 빛·테두리를 코드로 덧그린다. 기존 `selectedHighlight`(선택 표시)는 건드리지 않는다.
2. 그 시설을 설치했거나 퀘스트가 끝나면 강조를 끈다. 건설창을 닫았다 다시 열어도 퀘스트가 진행 중이면 다시 강조한다.

### D. 진행·저장·설정
1. 퀘스트가 바뀌면(`ProgressChanged`) 새 퀘스트의 첫 단계부터 보인다. 18번까지 끝나 데모가 완료되면 안내를 끈다.
2. 이어하기: 저장된 `currentObjectiveId`의 안내만 보인다. 끝낸 퀘스트 안내는 다시 나오지 않는다. 저장 항목은 새로 늘리지 않는다.
3. 설정 토글: 디스플레이 칸의 '드론 말풍선 표시' 아래에 **튜토리얼 안내 표시**(영어 예: `Show Tutorial Hints`) 토글을 B-220 방식으로 런타임에 넣는다. 기본 켜짐, 저장 키 예: `subterra.settings.showTutorialHints`(없으면 켜짐), 런타임 값은 Shared에 둔다. 적용하면 바로 반영되고 다시 시작해도 유지된다. 취소는 이전 값, 기본값은 켜짐. 끄면 스포트라이트·키 표시·건설 버튼 강조가 모두 숨는다. 세 설정 창(타이틀·지상·광산)의 배치가 겹치지 않게 한다.
4. 언어 키 예: `settings.show_tutorial_hints`, `tutorial.hint.move`, `tutorial.hint.mine` 등 필요한 만큼만 추가하고, ko/en 둘 다 넣는다. 기존 키를 다시 쓴 것도 보고서에 적는다.

### E. 바꾸지 않을 것
- 퀘스트 순서, 끝나는 조건, 보상. 시작 생존자 브리핑, 퀘스트 창, 방법 보기, 드론 말풍선과 그 설정. 키 배치와 조작 방식.
- 대화창·초상·대본 데이터는 넣지 않는다.

### F. 테스트 코드
- EditMode: 18개 퀘스트 id가 모두 안내 표에 있음, 단계별 대상·키·강조 시설이 #492 표와 같음(5번은 A-3대로), 조작 방식 3가지별 이동·채굴 키, 강조 시설 id가 실제 시설 id와 같음, 새 언어 키가 ko/en 둘 다 있음, 설정 기본값 켜짐·저장·불러오기(키 없음=켜짐)·취소·기본값, 설정 꺼짐이면 안내 숨김, 데모 완료면 안내 없음.

## 테스트

### Unity Test Runner
1. `Window > General > Test Runner` → **EditMode** → **Run All**. 새 실패가 없어야 한다. 기존 실패는 기준선과 비교해 보고서에 적는다.
2. **PlayMode**는 추가하거나 고친 테스트만 실행한다. 없으면 생략한다.

### 플레이어 시점 (#492 확인 절차 기준)
1. Play → 빈 슬롯으로 새 게임. 생존자 브리핑이 떠 있는 동안은 안내가 안 보이고, 닫으면 1번 블록 제거에서 앞의 블록이 밝게 남고 나머지가 어두워지며 `Enter` / 클릭 표시가 나오면 통과다. Enter로 블록을 캐 끝낸다.
2. 2번부터 18번까지 순서대로 진행한다. 퀘스트마다 밝은 곳과 키 표시를 #492 표와 비교해 보고서에 적는다. 4번은 지상 도착 때, 5번은 지상 '지하 탐사 시작' 버튼으로 광산에 도착하면 끝나고 광산 도착 뒤에는 5번 안내가 없어야 한다.
3. 7·8·9·10·11·12·13·16·17·18번에서 **B**로 건설창을 연다. 표의 시설 버튼에 빛·테두리가 보이고, 설치하거나 퀘스트가 끝나면 사라지면 통과다. 16번은 전진기지가 이미 있으면 강조하지 않는다.
4. 안내가 떠 있을 때 밝은 곳이 아닌 곳을 클릭하고 다른 키를 누른다. 평소처럼 움직이고 캐지면 통과, 클릭이나 키가 안 먹으면 실패다.
5. 설정 → 키 조작 변경에서 2번(WASD 이동·방향키 채굴)으로 바꾸고 채굴 퀘스트를 진행한다. 키 표시가 그 방식의 키로 바뀌면 통과다. 끝나면 1번으로 돌린다.
6. 안내가 떠 있는 동안 설정 → 언어 **English** → 적용. 키 설명이 영어로 바뀌면 통과다. 한국어로 되돌린다.
7. 10번쯤에서 저장하고 메인 메뉴 → 이어하기. 끝낸 퀘스트 안내는 안 나오고 진행 중인 퀘스트 안내만 나오면 통과다.
8. 설정에서 튜토리얼 안내 표시를 끄고 적용한 뒤 다음 퀘스트로 넘어간다. 스포트라이트·키 표시·건설 버튼 강조가 모두 안 나오면 통과다. 다시 켠다.
9. 문제로 볼 것: 손 아이콘이 나옴, 새 소리 남, 어두운 막이 건설창·업그레이드 창 안 대상을 가림, 브리핑·클리어 창·긴급 구출 창 위에 안내가 겹침, 밝은 곳이 대상에서 벗어남, 번역 키가 그대로 보임(`tutorial.hint...`).

## 참고
- 5번 안내는 지상 '지하 탐사 시작' 버튼 클릭만으로, 설정 토글은 디스플레이 칸의 드론 말풍선 표시 아래 '튜토리얼 안내 표시'로 확정했다.
- 키 표시 모양과 안내 글자 바탕 그림은 이슈상 준비할 그림이다. 코드로 만들어도 분위기가 맞으면 되고, 따로 그림이 필요하면 보고서에 적는다.

## 완료 후
- 한국어 conventional 커밋(예: `feat: 튜토리얼 퀘스트 스포트라이트·조작키 안내 추가 (프롬프트 B-228)`, `feat: 튜토리얼 건설 버튼 강조와 안내 설정 추가 (프롬프트 B-228)`)을 `MVP2-fix171`에 일반 push한다. PR 생성, 병합, 브랜치 삭제는 하지 않는다.
- 실수를 고쳤다면 `init/rules/lessons/YYYY-MM-DD-b228-주제.md` 하나로 기록한다.
- GitHub 이슈는 고치지 않는다.
- 결과 보고서 `work_process/MVP2/B-228-tutorial-spotlight-hints-result.md`: 기준 main, 브랜치, 커밋, 바꾼 파일, 퀘스트별 안내 단계와 강조 시설, 정렬 값, 대상이 없을 때 처리, 설정 키·기본값, 추가·재사용한 언어 키, 그림 처리, Test Runner와 위 1~9. 직접 못 본 항목은 "미검증".
- **완료 체크리스트**: [ ] `MVP2-fix171` push [ ] 커밋 해시 [ ] 컴파일 오류 없음 [ ] EditMode 전체, 새 실패 없음 [ ] 고친 PlayMode만(없으면 생략) [ ] 1~18번 스포트라이트 [ ] 단계별 키 표시가 표와 같음 [ ] 조작 방식 따라 키 표시 바뀜 [ ] 건설 버튼 강조, 설치·완료 뒤 사라짐 [ ] 16번은 새로 놓을 때만 [ ] 조작 막지 않음 [ ] 설정 끄기 동작·유지 [ ] 이어하기에서 끝낸 안내 안 나옴 [ ] 영어 전환 즉시 반영 [ ] 문구는 모두 언어 키 [ ] 손 아이콘 없음 [ ] 대화창·초상 미구현 [ ] 새 SFX 없음 [ ] 프리팹·씬 YAML 손수정 없음 [ ] main 직접 커밋 없음 [ ] PR 안 만듦 [ ] 브랜치 삭제 안 함 [ ] #492 미수정
