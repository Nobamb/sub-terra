# B-223 자원 정산기 앞 HUD 안내 `상호작용: 광물 정산` 빼기 (#466)

## 목표
자원 정산기 앞에 서거나 E로 정산 창을 열어도, 왼쪽 위 HUD 프레임 오른쪽에 `상호작용: 광물 정산`(영어 `Interact: Settle minerals`)이 나오지 않는다. 정산기에서 벗어나도 그 자리가 비어 있고 빈 줄이나 틈이 생기지 않는다. 다른 시설의 머리 위 이름표, 정산 창 안 문구, 다른 위험 표시(가스·산소·전력)는 그대로다. 관련: #466, #411.

## 브랜치
1. `git fetch` 후 최신 `origin/main`에서 새 브랜치 **`MVP2-fix167`**를 만든다. 이 문서를 쓸 때 main은 `4389bfaf`(PR #472, MVP2-fix164 병합)이다. 원격에 `MVP2-fix165`(B-221 미니맵)·`MVP2-fix166`(B-222 보건소 이름표)·`MVP2-fix167`은 없다(2026-12-09 확인).
2. B-221·B-222는 아직 main에 없을 수 있다. 이번 작업은 그 두 브랜치를 기준으로 하거나 합치지 않는다.
3. 원격에 같은 이름이 있으면 비어 있는 다음 번호를 쓰고, 그 이유를 보고서에 적는다. 브랜치는 지우지 않는다.

## 절대 규칙 (git-commit.md 11)
1. `main`에는 직접 커밋하거나 push하지 않는다. 변경은 `MVP2-fix167`(또는 실제로 쓴 번호)에서만 한다.
2. 브랜치는 push만 한다. **PR은 만들지 않는다.** PM이 PR을 열고 확인한 뒤 병합한다. 브랜치는 지우지 않는다.
3. GitHub 이슈(#466 포함)의 체크박스, 댓글, 닫기는 건드리지 않는다.
4. 새 음원, 새 `SfxId`, `SfxLibrary` 변경은 없다. 프리팹·씬 YAML을 손으로 고치지 않는다. Gameplay 코드가 App을 참조하지 않게 한다.
5. 이슈가 말한 정산 안내 문구 말고는 빼지 않는다. 특히 `InteractionPromptText`는 드론 구조 완료 안내도 쓰므로 오브젝트 자체를 지우거나 끄지 않는다.

## 현재 상태 (main `4389bfaf`)
모두 `sub-terra/Assets/_Project/Scripts/App/Integration/GameplayHazardStatusBridge.cs`.
- 39행 `SettlementPromptKorean = "상호작용: 광물 정산"`, 40행 `SettlementPromptEnglish = "Interact: Settle minerals"`. 코드 상수이며 `LocalizationService` 키는 아니다(`Text(한국어, 영어)`로 직접 고름).
- **표시 경로 1:** `ApplyOutpostStatus`(145-163행)가 161행에서 `gameState.SetInteractionPrompt(BuildInteractionPrompt(status))`. `BuildInteractionPrompt`(414-437행)는 상호작용 거리 안(`isInInteractionRange`)이고 현재 상호작용 시설이 정산기(`SettlementBasic`, 429행)이며 활성(431행)이면 432행에서 위 문구를 돌려준다. 그 밖에는 빈 문자열이다.
- **표시 경로 2:** `RefreshFacilityLanguage`(341-351행, `LanguageChanged` 구독 64-65행)가 현재 문구가 정산 안내이면 새 언어로 다시 넣는다(346-349행).
- 전달: `GameState.SetInteractionPrompt`(547행) → `HudPresenter.OnInteractionPromptChanged`(157-159행) → `BasicHudView.SetInteractionPrompt`(225행) → `InteractionPromptText`. 이 글자 칸은 프리팹 `BasicHUD.prefab`(227행)에 있고, 빌더 `PromptB106HudBuilder.cs` 86행이 위치 x=450, y=12, 크기 404×22로 둔다. 글자가 없으면 아무것도 그려지지 않아 빈 칸은 남지 않는다(레이아웃 그룹 없음).
- **다른 문구도 같은 칸을 쓴다:** `DemoObjectiveDirector.cs` 144-151행이 드론 구조 완료 뒤 `드론 구조 완료: …` 안내를 `SetInteractionPrompt`로 넣는다. 그래서 칸 자체를 없애면 안 된다.
- 정산 창(판매 팝업) 안 문구, 시설 이름표는 이 경로와 무관하다.
- 테스트: 이 문구를 기대하는 테스트는 없다. `PromptB51PowerInteractionTests.InteractionPrompt_UsesOnlyCurrentFacility_AndHidesPassiveFailure`(163-209행)는 보관함·충전기에서 문구가 비어 있음만 본다.

## 할 일
1. `BuildInteractionPrompt`(414-437행)에서 정산기일 때 안내 문구를 돌려주는 부분을 없애고 빈 문자열을 돌려준다. 가장 작은 변경은 429-435행의 정산기 분기 삭제(그러면 437행 `return string.Empty`로 떨어진다).
2. 상수 39-40행과 언어 갱신 346-349행(`RefreshFacilityLanguage` 안의 정산 안내 재설정)을 지운다. `RefreshFacilityLanguage`의 전력 상태 갱신(343-344행)과 `LanguageChanged` 구독은 그대로 둔다.
3. `GameState`, `HudPresenter`, `BasicHudView`, 프리팹, 드론 구조 안내는 고치지 않는다.
4. 다른 곳에 이 문구가 또 있으면(머리 위 이름표 등) 보고서에는 적되, 이슈가 말한 HUD 오른쪽 문구가 아니면 지우지 않는다.
5. **테스트.** EditMode에 추가: 정산기가 상호작용 거리 안이고 활성이어도 `InteractionPrompt`가 빈 문자열(한국어·영어 각각). 드론 구조 완료 안내는 여전히 `InteractionPrompt`에 들어감. `PromptB51PowerInteractionTests`는 그대로 통과해야 한다.

## 테스트

### Unity Test Runner
1. Unity에서 이 브랜치를 연다. `Window > General > Test Runner`.
2. **EditMode** → **Run All**. 새 테스트와 기존 테스트가 초록이고 새 실패가 없어야 한다. 기존에 남아 있던 실패는 기준선과 비교해 보고서에 적는다.
3. **PlayMode**는 **추가하거나 고친 테스트만** 실행한다. 고친 것이 없으면 생략한다.

### 플레이어 시점
1. Play → 새 게임(또는 이어하기) → 광산에 들어간다. 설치된 자원 정산기(없으면 건설 창 B에서 설치) 앞에 선다. 왼쪽 위 HUD 프레임 오른쪽 자리에 `상호작용: 광물 정산`이 없어야 한다. 보이면 실패다.
2. E로 정산 창을 연다. 같은 자리에 안내 글자가 없어야 한다. 정산 창 안의 글자(자원 이름, 수량, 판매 버튼)는 전과 같아야 한다.
3. 정산 창을 닫고 정산기에서 멀리 떨어진다. 그 자리는 비어 있고, 빈 줄·틈·이상한 간격이 없어야 한다. 깊이·골드·화물 숫자는 그대로여야 한다.
4. 정산기 옆에 있는 상태에서 설정(ESC) → 언어 **English** → **적용**. 정산기 앞과 정산 창을 연 상태 모두 `Interact: Settle minerals`가 없어야 한다. 끝나면 언어를 한국어로 되돌린다.
5. 가스가 있는 곳에 들어가거나 산소를 낮춘다. 가스 경고, 산소 위험 표시, 전력 상태 표시가 전과 같이 나오는지 본다. 안 나오면 실패다.
6. 다른 시설(보관함, 충전기, 보건소) 앞에 선다. 머리 위 이름표와 상호작용 표시가 전과 같아야 한다. 정산기의 머리 위 이름표도 전과 같아야 한다.

## 완료 후
- 한국어 conventional 커밋(예: `fix: 자원 정산기 HUD 상호작용 안내 제거 (프롬프트 B-223)`)을 `MVP2-fix167`에 일반 push한다. PR이나 브랜치 삭제는 하지 않는다.
- 실수를 고쳤다면 `init/rules/lessons/YYYY-MM-DD-b223-주제.md` 하나로 기록한다. `init/rules/lessons.md`에는 줄을 추가하지 않는다.
- GitHub 이슈는 고치지 않는다.
- 결과 보고서 `work_process/MVP2/B-223-settlement-hud-prompt-result.md`: 기준 main, 브랜치, 커밋, 바꾼 파일과 지운 줄, 다른 곳의 같은 문구 유무, 드론 구조 안내 유지 확인, Test Runner와 위 1~6. 직접 못 본 항목은 "미검증".
- **완료 체크리스트**: [ ] `MVP2-fix167` push [ ] 커밋 해시 [ ] 컴파일 오류 없음 [ ] EditMode 전체, 새 실패 없음 [ ] 고친 PlayMode만(없으면 생략) [ ] 한국어에서 정산기 앞 HUD에 정산 안내 없음 [ ] 영어에서도 없음 [ ] 정산 창을 열어도 없음 [ ] 벗어나도 빈 틈 없음 [ ] 드론 구조 완료 안내 그대로 [ ] 가스·산소·전력 표시 그대로 [ ] 시설 이름표·정산 창 문구 그대로 [ ] 프리팹·씬 YAML 손수정 없음 [ ] 새 SFX 없음 [ ] main 직접 커밋 없음 [ ] PR 안 만듦 [ ] 브랜치 삭제 안 함 [ ] #466 미수정
