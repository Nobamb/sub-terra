# B-221 영어일 때 미니맵 제목·힌트도 영어로 (#465)

## 목표
설정에서 English를 적용한 뒤 광산에서 M으로 미니맵을 열면, 제목 `광산 관측`과 아래 힌트(`[M] 축소`, `[M] 닫기`)가 영어로 나온다. 미니맵을 연 채로 언어를 바꿔도 제목·힌트가 바로 바뀐다. 영어 힌트가 더 길어도 하단 범례 아이콘과 겹치거나 테두리 밖으로 나가지 않는다. 문구는 `LocalizationService`의 한국어/영어 키로만 넣는다. 관련: #465.

## 브랜치
1. `git fetch` 후 최신 `origin/main`에서 새 브랜치 **`MVP2-fix165`**를 만든다. B-220(`MVP2-fix164`)은 PR #472로 main에 들어가 있다. 이 문서를 쓸 때 main은 `4389bfaf0ac2b1d39ce12af4ccf69cac5052ebae`이다. 원격에 `MVP2-fix165`는 없다.
2. 원격에 같은 이름이 있으면 비어 있는 다음 번호를 쓰고, 그 이유를 보고서에 적는다. 브랜치는 지우지 않는다.

## 절대 규칙 (git-commit.md 11)
1. `main`에는 직접 커밋하거나 push하지 않는다. 변경은 `MVP2-fix165`(또는 실제로 쓴 번호)에서만 한다.
2. 브랜치는 push만 한다. **PR은 만들지 않는다.** PM이 PR을 열고 확인한 뒤 병합한다. 브랜치는 지우지 않는다.
3. GitHub 이슈(#465 포함)의 체크박스, 댓글, 닫기는 건드리지 않는다.
4. 새 음원, 새 `SfxId`, `SfxLibrary` 변경은 없다. 프리팹·씬 YAML을 손으로 고치지 않는다. Gameplay 코드가 App을 참조하지 않게 한다.
5. 화면에 보이는 글자를 코드에 직접 쓰지 않는다. `LocalizationService`에 키를 넣고 `Get`으로 읽는다.

## 현재 상태 (main `4389bfaf`)
- `sub-terra/Assets/_Project/Scripts/App/Integration/ExplorationMinimap.cs`
  - 27행 `TitleLabel = "광산 관측"`, 28행 `ShrinkHintLabel = "[M] 축소"`, 29행 `CloseHintLabel = "[M] 닫기"`. 한국어 상수다.
  - 제목 생성 835행. 제목 칸은 836-841행: 왼쪽 위, 위치 x=30, 크기 220×`HeaderHeight`(28).
  - 힌트 생성 858행은 축소 문구로 시작한다. `UpdateHint` 530-538행: 정사각형이면 `CloseHintLabel`, 가로형이면 `ShrinkHintLabel`.
  - 힌트 칸 너비는 만들 때 한 번만 잰다(863행): 한국어 축소·닫기 중 긴 쪽 + `HintPadding`(10) × 2. 언어가 바뀌어도 다시 재지 않는다.
  - `LayoutFooter`(501-518행)는 그 너비로 구분선과 힌트 칸을 잡고, 남은 폭에 범례 아이콘 8개(34-38행)를 놓는다. 정사각형에서 넘치면 아이콘을 줄인다.
  - `ApplyFrameWidth`(491-494행)는 프레임 너비가 같으면 바로 돌아간다. 언어만 바뀌면 푸터를 다시 배치하지 않는다.
  - 글자는 줄바꿈 없음, `overflowMode = Overflow`(990행)라 칸보다 긴 글자는 칸 밖으로 그려진다.
  - `OnEnable`/`OnDisable`(300-310행)은 타일맵·설치만 구독한다. `LanguageChanged` 구독은 없다.
- M 순서: 닫힘 → 가로형(600×300) → 정사각형(300×300) → 닫힘 (`MinimapBoardTimeline.Next` 74-78행). 가로형 힌트는 축소, 정사각형 힌트는 닫기.
- 기존 관례: `LocalizedUiText`(`sub-terra/Assets/_Project/Scripts/App/UI/LocalizedUiText.cs`)는 `LanguageChanged` 때 글자를 다시 넣는다. 미니맵은 힌트 너비까지 다시 잡아야 해서, 같은 이벤트를 직접 구독하는 편이 맞다.
- 테스트가 한국어 상수를 기대한다. `PromptB94MinimapTests`(EditMode) 106행 축소, 116행 닫기, 117행 제목. `PromptB142MinimapPlayModeTests`(PlayMode) 129행 닫기. 범례는 아이콘만이고 시설 이름 글자는 없다(`Legend_ShowsIconsOnly_WithoutFacilityNames`).

## 할 일
1. **키.** `LocalizationService` 한국어/영어 사전에 추가한다. 키와 영어(이슈 예시):
   - `minimap.title` — 광산 관측 / Mine Survey
   - `minimap.hint.shrink` — [M] 축소 / [M] Shrink
   - `minimap.hint.close` — [M] 닫기 / [M] Close
   기존 상수 27-29행은 테스트·폴백용 한국어로 남겨도 되지만, 화면 글자는 `LocalizationService.Get(키, 상수)`로 읽는다.
2. **표시.** 제목(835행)과 `UpdateHint`(530-538행)가 현재 언어의 키를 쓴다. 가로형·정사각형 구분은 그대로다.
3. **열린 채 언어 변경.** 미니맵이 켜져 있을 때 `LocalizationService.LanguageChanged`를 구독하고, 꺼질 때 해제한다(`OnEnable` 300, `OnDisable` 306). 바뀌면 제목·힌트를 다시 넣고, 힌트 칸 너비를 다시 잰다(863행과 같은 식, 현재 언어의 두 힌트). `appliedFrameWidth`가 같으면 `ApplyFrameWidth`가 건너뛰므로(493행), 힌트 너비가 바뀌면 캐시를 비우고 `LayoutFooter`를 다시 부른다. 설정에서 적용한 언어만 이벤트가 난다. 미리보기는 설정 창 안이라 미니맵과 겹치지 않는다.
4. **넘침.** 영어 힌트가 칸보다 길면 칸을 글자 폭에 맞춘다. 정사각형(폭 300)에서 범례 8개가 힌트와 겹치면 기존처럼 아이콘을 줄인다. 그래도 겹치거나 힌트가 오른쪽 테두리 밖으로 나가면, 힌트 글자 크기를 조금 줄이는 쪽을 쓰고 보고서에 적는다. 제목 칸 220 안에 `Mine Survey`가 들어가는지 본다. 지도 비율(가로 2:1, 정사각 1:1)과 범례가 아이콘만인 점은 바꾸지 않는다.
5. **테스트.** EditMode에 추가: 한국어에서 제목·두 힌트가 기존 문구, 영어로 바꾸면 `Mine Survey` / `[M] Shrink` / `[M] Close`. 열린 상태에서 언어를 바꿔도 바로 바뀜. 영어일 때 가로형·정사각형 모두 `LegendRightEdge <= HintLeftEdge`. 기존 `PromptB94MinimapTests` 106·116·117행이 영어 세션에서 깨지지 않게, 테스트에서 한국어를 고정하고 끝나면 되돌린다. PlayMode `PromptB142MinimapPlayModeTests` 129행도 같은 이유로 깨지면 한국어 고정만 하고, 새 PlayMode는 필요 없으면 추가하지 않는다.

## 테스트

### Unity Test Runner
1. Unity에서 이 브랜치를 연다. `Window > General > Test Runner`.
2. **EditMode** → **Run All**. 새 미니맵 언어 테스트와 `PromptB94MinimapTests`가 초록이고, 새 실패가 없어야 한다. 기존에 남아 있던 실패는 기준선과 비교해 보고서에 적는다.
3. **PlayMode**는 **추가하거나 고친 테스트만** 실행한다. 고친 것이 없으면 생략한다.

### 플레이어 시점
1. Play → 타이틀 **설정** → 언어 **한국어** → **적용**. 광산에 들어가 **M**을 한 번 누른다. 미니맵이 가로로 열리고, 왼쪽 위 제목 `광산 관측`, 오른쪽 아래 `[M] 축소`인지 본다.
2. **M**을 한 번 더 누른다. 정사각형이 되고 힌트가 `[M] 닫기`인지 본다. 한 번 더 누르면 닫힌다.
3. 설정에서 언어를 **English**로 바꾸고 **적용**한다. 광산에서 **M**. 제목이 `Mine Survey`, 힌트가 `[M] Shrink`인지 본다. 한국어가 남아 있으면 실패다.
4. **M**으로 정사각형. 힌트가 `[M] Close`인지 본다. 아래쪽 범례 아이콘 8개가 힌트 글자와 겹치거나, 힌트가 오른쪽 테두리 밖으로 나가거나, 제목이 위쪽 칸을 넘으면 실패다. 가로형에서도 같은 겹침을 본다.
5. 미니맵을 연 채로(가로형, 그리고 정사각형) 설정에서 언어를 한국어↔영어로 바꾸고 **적용**한다. 닫았다 열지 않아도 제목·힌트가 바로 바뀌면 통과. 그대로면 실패다.
6. 확인이 끝나면 언어를 한국어로 되돌려 적용한다.

## 완료 후
- 한국어 conventional 커밋(예: `feat: 미니맵 제목·힌트 영어 표시 (프롬프트 B-221)`)을 `MVP2-fix165`에 일반 push한다. PR이나 브랜치 삭제는 하지 않는다.
- 실수를 고쳤다면 `init/rules/lessons/YYYY-MM-DD-b221-주제.md` 하나로 기록한다. `init/rules/lessons.md`에는 줄을 추가하지 않는다.
- GitHub 이슈는 고치지 않는다.
- 결과 보고서 `work_process/MVP2/B-221-minimap-language-result.md`: 기준 main, 브랜치, 커밋, 바꾼 파일, 키와 영어 문구, 열린 채 언어 변경 처리, 힌트 너비·범례 겹침, Test Runner와 위 1~6. 직접 못 본 항목은 "미검증".
- **완료 체크리스트**: [ ] `MVP2-fix165` push [ ] 커밋 해시 [ ] 컴파일 오류 없음 [ ] EditMode 전체, 새 실패 없음 [ ] 고친 PlayMode만(없으면 생략) [ ] 영어에서 제목 `Mine Survey` [ ] 가로형 힌트 `[M] Shrink` [ ] 정사각형 힌트 `[M] Close` [ ] 연 채로 언어를 바꿔도 바로 바뀜 [ ] 한국어 문구 그대로 [ ] 영어에서 범례·힌트·제목 안 겹침, 테두리 안 [ ] 문구는 LocalizationService 키 [ ] 새 SFX 없음 [ ] 프리팹·씬 YAML 손수정 없음 [ ] Gameplay→App 참조 없음 [ ] main 직접 커밋 없음 [ ] PR 안 만듦 [ ] 브랜치 삭제 안 함 [ ] #465 미수정
