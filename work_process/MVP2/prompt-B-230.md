# B-230 튜토리얼 대화창·초상·확정 대본 넣기 (#540, 대본 원본 #492)

## 목표
튜토리얼(데모 퀘스트 1~19) 흐름에 맞춰 **드론과 광부가 번갈아 말하는 대화창**을 넣는다. 말하는 쪽 초상·이름을 보이고, 광부 초상은 고른 성별(남자/여자)을 따른다.
넣을 대본은 #492 확정 대본 27개 시퀀스: 프롤로그, Q1~Q19, 튜토리얼 완료 대화, 최초 특수 상호작용 E1~E6.

**요구·대본 원본: GitHub 이슈 #540 본문과, #492 본문의 「확정 대본 (2026-12-22 업데이트)」「최초 특수 상호작용 대본」.** 이 문서에는 대사를 옮기지 않는다. 퀘스트와 대본 연결표·완료 확인·확인 절차는 #540을 따른다. 작업 시작 때 `gh issue view 540 --comments`, `gh issue view 492 --comments`(또는 GitHub 웹)로 최신 본문을 읽는다.
관련: #540, #492/B-228(스포트라이트·키 표시·건설 버튼 강조·튜토리얼 안내 표시 설정), #530/B-229(산소보충기·'전진기지에서의 호흡' = 14번, 대본 Q14), #487, #471/#472, #539.

## 브랜치
1. `git fetch` 후 최신 `origin/main`에서 새 브랜치 **`MVP2-fix173`**을 만든다.
   - 이 문서를 쓸 때 main은 `640f8bfd`(PR #521 병합)이다.
   - 원격 `MVP2-fix` 마지막 번호는 172이다(B-229, PR #538로 병합). 172보다 앞선 작업 브랜치는 없다(2026-12-24 확인).
2. 원격에 같은 이름이 있으면 비어 있는 다음 번호를 쓰고, 그 이유를 보고서에 적는다. 브랜치는 지우지 않는다.

## 절대 규칙 (git-commit.md 11)
1. `main`에는 직접 커밋하거나 push하지 않는다(11-2). `MVP2-fix173`에만 커밋하고, 브랜치만 push한다.
2. **PR은 만들지 않고 병합하지 않는다.** PM/사용자 승인 뒤에 PM이 진행한다. 브랜치는 지우지 않는다.
3. GitHub 이슈 #540·#492의 체크박스, 본문, 댓글, 닫기는 건드리지 않는다.
4. 새 음원, 새 `SfxId`, `SfxLibrary` 변경은 없다. 대화 넘김·등장 소리도 넣지 않는다.
5. 프리팹·씬 YAML을 손으로 고치지 않는다. 새 대화창은 런타임 코드로 만든다. Gameplay 코드가 App을 참조하지 않게 한다(공용 값은 Shared에 둔다).
6. 대사·이름·버튼 문구는 모두 `init/rules/code.md` 3-7과 `docs/LOCALIZATION.md`에 따라 번역 키로 `Resources/Localization/ko.json` / `en.json`에 넣는다. 코드에 한국어·영어 문구를 직접 쓰지 않는다. 대화창이 떠 있는 동안 언어를 바꿔도 바로 바뀌게 한다(`LocalizationService.LanguageChanged` 또는 `LocalizedUiText.Bind`).
7. 한·영 키 자동 검사(`node tools/check-localization.mjs`)가 통과해야 한다. 새 키는 ko/en 양쪽에 넣고, 영어 값에 한글이 남지 않게 한다.
8. 하위 작업(초상 자르기·생성, 코드 조사, 영어 번역 초안 등)을 다른 에이전트에 맡겨 진행해도 된다.

## 현재 상태 (main `640f8bfd`)
- 퀘스트 19개 순서·id: `Scripts/App/Tutorial/DemoObjectiveIds.cs` 13번째 `HealNearOutpost` → 14번째 `OxygenNearOutpost`(`demo.quest.oxygen_near_outpost`, 전진기지에서의 호흡) → 15번째 `UnlockDeepZone`, `RequiredCount = 19`.
- 진행 알림: `DemoObjectiveDirector.ProgressChanged`, `CurrentObjectiveId`, `CompletedCount`, `IsDemoComplete`, `HasDismissedStartBriefing`. 표시는 `UI/Tutorial/DemoObjectivePresenter.cs`, 둘을 묶는 곳은 `TutorialDirectorBinder.cs`.
- 생존자 브리핑: 1번 퀘스트에만 붙는 닫기형 안내(`DemoObjectivePresenter.cs` 548-556행). 닫으면 `TutorialDirectorBinder.cs` 196-202행이 저장을 요청한다. 키 `quest.briefing_*`. 브리핑 본문 글꼴 `Fonts/StartBriefingNotoSansKR_SDF.asset`은 브리핑 글자만 가진 고정 글꼴이라 대화에 쓰지 않는다.
- 퀘스트 완료 창: `QuestClearPopupMotion.cs`, 닫기는 `QuestClearCloseHover.cs` 쪽.
- 튜토리얼 안내(B-228): `Integration/TutorialHintRuntimeController.cs`가 `AccessibilityPreferences.ShowTutorialHints`(설정 키 `subterra.settings.showTutorialHints`, 기본 켜짐)를 보고 `UI/Tutorial/TutorialHintOverlay.cs`를 켜고 끈다. 시작 브리핑·완료 창·설정 등이 떠 있으면 안내를 숨긴다(`TutorialHintRuntimeController.cs` 180행 부근). 정렬은 `UiLayerPriority.TutorialSpotlight` = 29,900.
- 멈춤·입력 잠금: `UI/UiPauseGate.cs`의 `Acquire/Release`(멈춤), `AcquireInput/ReleaseInput`(입력만 잠금), `IsInputBlocked`.
- 성별: `Shared/PlayerGender.cs`, 지금 게임 성별은 `State/PlayerGenderPresentation.Current`/`Changed`. 저장 `PlayerSaveData.gender`.
- 초상 후보 그림: `Art/Characters/Drone/digger_bot_idle.png`, `Art/Characters/Player/Frames/Idle/player_idle_01.png`, `Art/Characters/Player/Female/Frames/Idle/player_idle_01.png`. 대화용 초상은 따로 없다.
- 저장: `ProgressSaveData`에 `completedObjectives`, `hasDismissedStartBriefing`, `currentObjectiveId`, `isDemoComplete`. 저장 버전은 B-229에서 7. 대화 기록 항목은 없다.
- 드론 말풍선: `Prefabs/UI/DroneDialoguePanel.prefab`, 설정 `subterra.settings.showDroneSpeechBubbles`. 이번 대화창과는 별개다.
- 글꼴: `Fonts/NotoSansKR-Regular_SDF.asset`은 동적 글꼴이라 저장 안 된 한글이 빈칸으로 보일 수 있다(`init/rules/lessons/2026-12-23-b229-new-text-font-glyph.md`).

## 할 일
### A. 대화 데이터
1. 순수 C# 대화 목록을 만든다(예: `Scripts/App/Tutorial/TutorialDialogueCatalog.cs`). 시퀀스 id(prologue, q01~q19, complete, e1~e6) → 줄 목록(말하는 쪽 drone/miner, 대사 키).
2. 퀘스트 id → 시퀀스는 #540 연결표를 따른다. 14번 `oxygen_near_outpost` = Q14(확정 대본에 이미 있음).
3. 키 제안: `tutorial.dialogue.<시퀀스>.<줄번호>`, 이름 `tutorial.dialogue.speaker.drone` / `.miner`, 버튼 `tutorial.dialogue.skip`, `tutorial.dialogue.next`.
4. 한국어 대사는 #492 확정 대본을 글자 그대로 넣는다. 영어는 뜻을 살려 번역한다(드론 존댓말·광부 반말 느낌 유지). E5·E6의 '엔진 연료' 표현은 대본 그대로 둔다.

### B. 대화창 UI
1. 화면 아래쪽 대화창을 런타임 코드로 만든다(예: `UI/Tutorial/TutorialDialogueView.cs`). 초상, 이름, 대사, 다음 표시, 건너뛰기 버튼.
2. 초상: 위 후보 그림을 머리·상반신 중심으로 잘라 쓴다. 분위기가 안 맞으면 게임 그림체를 따른 초상을 새로 만들어도 된다(다른 에이전트에 맡겨도 됨). 바탕·테두리는 코드로 만들어도 된다. 출처와 가공은 보고서에 적는다.
3. 광부 초상은 `PlayerGenderPresentation.Current`를 따르고, 대화 중 바뀌면 다시 그린다. 말하지 않는 쪽은 어둡게 하거나 숨긴다.
4. 대사는 한 글자씩 나오고, 나오는 중 넘기면 바로 전부 보인다. 글자 표시는 멈춤 중에도 돌게 unscaled 시간으로 한다.
5. 정렬은 튜토리얼 안내·건설창·완료 창보다 위, 설정·긴급 구출 창보다는 아래(값은 확인해 정하고 보고서에 적는다).

### C. 나오는 때와 순서
1. 프롤로그: 새 게임에서 생존자 브리핑을 닫은 뒤 → 프롤로그 → Q1 → 1번 안내.
2. Q1~Q19: 그 퀘스트가 시작될 때. 앞 퀘스트 완료 창이 떠 있으면 닫힌 뒤. 5번은 지상 기지에서 진행되므로 Q5도 지상 기지에서 나온다(`SurfaceTutorialHint.cs`가 지상 화면을 다루는 방식 참고).
3. 완료 대화: 19번 완료 창을 닫은 뒤.
4. E1~E6: #492의 처음 조건이 생겼을 때 한 번. 산소·전력 부족은 긴급 구출 창이 닫힌 뒤. E3은 지하에서 지상으로 강제 귀환한 경우만.
   - 실제 신호(산소 0, 전력 0, 초기화 귀환, 체력 복구, 스캔 문양, 엔진 연료 획득)를 코드에서 찾아 연결하고, 연결한 곳을 보고서에 적는다. 신호를 못 찾은 항목은 보고서에 "미연결"로 적고 억지로 새 조건을 만들지 않는다.
5. 여러 대화가 겹치면 한 번에 하나씩, 퀘스트 대화 → 완료 대화 → 특수 대화 순서로 줄 세운다.

### D. 넘기기·건너뛰기·멈춤
1. 다음 대사: Enter, Space, 마우스 클릭, 대화창 클릭.
2. 건너뛰기: 건너뛰기 버튼 또는 Esc. 지금 시퀀스를 끝내고 본 것으로 기록한다.
3. 대화 중 `UiPauseGate`로 게임을 멈추고 입력을 대화창만 받게 한다. 대화 중 Enter가 채굴로, E가 상호작용으로 들어가면 안 된다.
4. 끝나면 멈춤·입력 잠금을 반드시 푼다(예외·씬 전환 때도). 대화 중에는 튜토리얼 안내(스포트라이트·키 표시·건설 버튼 강조)를 숨기고, 끝나면 다시 보이게 한다.

### E. 설정·저장
1. 설정의 **튜토리얼 안내 표시**가 꺼져 있으면 튜토리얼 대화도 띄우지 않는다(제안). 드론 말풍선 표시 설정은 따르지 않는다. 꺼져 있어 건너뛴 대화도 본 것으로 기록한다.
2. 본 시퀀스 기록을 저장에 추가한다(예: `ProgressSaveData.seenTutorialDialogues`). 이어하기·광산 초기화·재실행 뒤에도 다시 나오지 않게 한다. 저장 버전을 올릴지는 영향 범위를 보고 정한다.
3. 대화 기록이 없는 예전 세이브: 프롤로그와 이미 끝낸 퀘스트의 대화는 본 것으로 보고, 지금 진행 중인 퀘스트의 대화만 보인다. 데모를 끝낸 세이브는 완료 대화도 본 것으로 본다. 특수 대화 E1~E6 처리 방법은 보고서에 적는다.

### F. 글꼴
- 새 한국어 대사를 넣은 뒤 `GameGuideFontGlyphBuilder.FindMissingStoredGlyphs`로 빠진 글자를 찾고 `KoreanFontAssetUtility.EnsureCharactersSaved`로 `NotoSansKR-Regular_SDF`에 저장한다. 광산·지상 기지 대화창 모두 빈칸이 없는지 본다.

### G. 바꾸지 않을 것
- 퀘스트 순서·끝나는 조건·보상, 생존자 브리핑 내용과 닫기, 퀘스트 창, 드론 말풍선과 그 설정, 튜토리얼 안내 동작, 키 배치. 새 SFX 없음.

### H. 테스트 코드
- EditMode: 27개 시퀀스가 있고 퀘스트 id → 대본 연결이 #540 표와 같음, 모든 대사·이름·버튼 키가 ko/en 둘 다 있음, 성별에 따른 광부 초상, 넘기기·건너뛰기 뒤 기록, 설정 꺼짐일 때 안 나오고 기록됨, 예전 세이브 복원(진행 중·데모 완료), 대화 큐 순서, 대화 종료 뒤 멈춤·입력 잠금 해제, 새 한글 글꼴 저장.

## 테스트
### Unity Test Runner
1. `Window > General > Test Runner` → **EditMode** → **Run All**. 새 실패가 없어야 한다. 기존 실패(기준선 약 44개)는 비교해 보고서에 적는다.
2. **PlayMode**는 추가하거나 고친 테스트만 실행한다. 없으면 생략한다.
3. `node tools/check-localization.mjs` 통과.

### 플레이어 시점
1. Play → 빈 슬롯 새 게임 → 남자 광부 → 생존자 브리핑 닫기. 프롤로그 대화창이 아래에 뜨고 첫 줄이 드론 초상·이름과 함께 나오면 통과다.
2. Enter로 넘긴다. 줄마다 말하는 쪽 초상·이름이 바뀌고, 남자 광부 초상이 게임 속 남자 광부와 같으면 통과다. 대사가 #492와 다르면 실패다.
3. 프롤로그가 끝나면 Q1 대화, 그 뒤 1번 스포트라이트·키 표시가 다시 보이면 통과다.
4. 대화 중 WASD·방향키로 움직이고 Enter·클릭으로 캐 본다. 광부가 움직이거나 블록이 캐지면 실패다.
5. Q2 대화에서 Space, 클릭으로 넘어가는지 본다. 글자가 나오는 중 누르면 대사가 전부 보이면 통과다. 건너뛰기 버튼으로 끝내면 대화창이 사라진다.
6. 퀘스트를 진행하며 완료 창을 닫은 뒤 다음 퀘스트 대화가 나오는지 본다. 5번 퀘스트 중 지상 기지에서 Q5 대화가 나오면 통과다.
7. 대화 중 Esc. 대화가 끝나면 통과다.
8. 10번쯤에서 저장 → 메인 메뉴 → 이어하기. 이미 본 대화가 다시 나오면 실패다.
9. 설정 → 튜토리얼 안내 표시 끄고 적용 → 다음 퀘스트. 대화가 없으면 통과다. 다시 켜도 꺼져 있을 때 지나간 대화가 나오면 실패다.
10. 산소를 처음 다 쓴다. 긴급 구출 창을 닫은 뒤 E1 대화가 나오면 통과다. 다시 산소가 떨어져도 E1이 또 나오면 실패다. E2~E6도 처음 한 번만 나오는지 본다.
11. 19번을 끝내고 완료 창을 닫으면 완료 대화가 나오면 통과다.
12. 대화창을 띄운 채 설정 → English → 적용. 대사·이름·건너뛰기 문구가 영어로 바뀌고, 빈칸이나 `tutorial.dialogue...` 같은 키가 보이면 실패다. 끝나면 한국어로 돌린다.
13. 여자 광부로 새 게임을 시작한다. 광부 초상이 여자면 통과다.
14. 대화 기록이 없는 예전 세이브로 이어하기. 끝낸 퀘스트 대화 없이 지금 퀘스트 대화만 나오면 통과다.
15. 문제로 볼 것: 대화가 끝난 뒤 조작이 안 됨, 대화창이 다른 창에 가려짐, 새 소리 남.

## 참고 (PM 확인)
- 제안값: 대화 중 게임 멈춤 + 입력 잠금, 넘기기 Enter/Space/클릭, 건너뛰기 버튼·Esc, 튜토리얼 안내 표시 끄면 대화도 숨김(꺼진 동안 대화는 본 것으로 기록), 프롤로그는 생존자 브리핑을 닫은 뒤, 퀘스트 대화는 퀘스트 시작 때(완료 창 닫은 뒤), 초상은 기존 전신 그림 잘라 쓰기.
- Q14는 #492 확정 대본에 이미 있어 새 대사를 쓰지 않았다.
- E1~E6의 실제 신호 연결은 코드 확인 뒤 정한다. 못 찾으면 보고서에 남긴다.

## 완료 후
- 한국어 conventional 커밋(예: `feat: 튜토리얼 대화창과 초상 추가 (프롬프트 B-230)`, `feat: 튜토리얼 확정 대본과 영어 번역 추가 (프롬프트 B-230)`, `feat: 튜토리얼 대화 기록 저장과 설정 연결 (프롬프트 B-230)`)을 `MVP2-fix173`에 일반 push한다. PR 생성, 병합, 브랜치 삭제는 하지 않는다.
- 실수를 고쳤다면 `init/rules/lessons/YYYY-MM-DD-b230-주제.md` 하나로 기록한다.
- GitHub 이슈는 고치지 않는다.
- 결과 보고서 `work_process/MVP2/B-230-tutorial-dialogue-result.md`: 기준 main, 브랜치, 커밋, 바꾼 파일, 대화창 구성·정렬 값, 초상 출처와 가공, 시퀀스별 나오는 때, E1~E6 연결 신호, 멈춤·입력 처리, 설정 연결, 저장 항목·버전·예전 세이브 처리, 추가한 언어 키, 글꼴 저장 글자, Test Runner·언어 검사와 위 1~15. 직접 못 본 항목은 "미검증".
- **완료 체크리스트**: [ ] `MVP2-fix173` push [ ] 커밋 해시 [ ] 컴파일 오류 없음 [ ] EditMode 전체, 새 실패 없음 [ ] 고친 PlayMode만(없으면 생략) [ ] 언어 검사 통과 [ ] 프롤로그·Q1~Q19·완료 대화 [ ] E1~E6 처음 한 번 [ ] 성별별 광부 초상 [ ] 넘기기·건너뛰기 [ ] 대화 중 멈춤·입력 잠금, 끝나면 해제 [ ] 대화 중 튜토리얼 안내 숨김 [ ] 설정 끄면 대화 없음 [ ] 이어하기·예전 세이브 [ ] 한·영 전환 즉시 반영, 문구는 모두 언어 키 [ ] 한글 빈칸 없음 [ ] 새 SFX 없음 [ ] 프리팹·씬 YAML 손수정 없음 [ ] main 직접 커밋 없음 [ ] PR 안 만듦 [ ] 브랜치 삭제 안 함 [ ] #540·#492 미수정
