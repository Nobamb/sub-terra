# B-218 낡은 테스트 기대값 수정 (게임 동작은 정상)

## 목표
QA가 main `11905aa1`에서 본 실패는 **게임 버그가 아니라 테스트가 예전 값·예전 언어를 기대해서** 난 것이다. 테스트만 고친다. 플레이 규칙, UI 문구, 프리팹, 피해 공식은 바꾸지 않는다. 새 SFX 없음.

## 브랜치
1. `git fetch` 후 최신 `origin/main`에서 새 브랜치 **`MVP2-fix162`**를 만든다. fix159는 B-215, fix160은 B-216, fix161은 B-217이 쓴다. 이 문서를 쓸 때 main은 `11905aa163d4f53d5d8a1357f8d04a2111ce83e6`(QA 기준과 동일, 그 뒤로 안 움직였다)이다.
2. 원격에 같은 이름이 있으면 비어 있는 다음 번호를 쓰고, 그 이유를 보고서에 적는다. 브랜치는 지우지 않는다.

## 절대 규칙 (git-commit.md 11)
1. `main`에는 직접 커밋하거나 push하지 않는다. 변경은 `MVP2-fix162`(또는 실제로 쓴 번호)에서만 한다.
2. 브랜치는 push만 한다. **PR은 만들지 않는다.** PM이 PR을 열고 확인한 뒤 병합한다. 브랜치는 지우지 않는다.
3. GitHub 이슈의 체크박스, 댓글, 닫기는 건드리지 않는다.
4. 새 음원, 새 `SfxId`, `SfxLibrary` 변경은 없다. 프리팹·씬 YAML을 손으로 고치지 않는다. Gameplay 코드가 App을 참조하지 않게 한다.
5. 테스트 외 제품 코드(낙하 피해, 정산기 이름, 초기화 문구, 위치)를 되돌리거나 맞추지 않는다.

## 현재 상태 (main `11905aa1`)
- 지상 기지 초기화 버튼: `SurfaceBasePanel.prefab`의 `ResetMineButton` `anchoredPosition.y`는 **-415**(크기 530×112). 메시지는 그대로 y=-375. 테스트만 -282를 기대한다(지상 인벤토리 fd117035 이후). `PromptB117SurfaceBaseTests`의 y-88.5 > -540 조건은 -415에서도 통과하므로 손대지 않는다.
- 초기화 설명: `LocalizationService` 키 `mine_reset.confirm.reset.desc`와 가이드는 **"채굴한 타일 · 지하 시설 · 가스"**. a32cca3c에서 ‘붕괴’가 빠졌다.
- 판매·가이드·실패 팝업 문구는 `LocalizationService.Text`/`SetLanguage`를 따른다. 기본값은 한국어지만, #127 이후 에디터·세션이 영어면 화면은 `Sell · +645G`, `Unit price 10G`, `Gas Poisoning`인데 테스트는 한국어를 비교한다. EditMode는 `SetLanguage` 후 `finally`/`TearDown`에서 복원하는 관례가 많다. PlayMode에는 아직 이 고정이 없다.
- 시설명은 `ItemDisplayNames.SettlementName` = **"자원 정산기"**. `SettlementSellBackend.HintText`/`BulkNotice`도 이 이름을 쓴다. `ProgressionServiceTests.FacilityDisplayNames_...`는 이미 새 이름을 기대한다.
- 완충판: `#349` / `CushionLandingDamageRatio` 기본 0.1. `PlayerFallDamageRules.ScaleDamage`는 화물 배율 후 10%를 적용하고 `MidpointRounding.AwayFromZero`로 **정수**를 반환한다. `PhaseFSupportStaticTests.Issue349_PlatformLandingIsAboutTenPercentOfNormalDamage`(128행)는 15의 10%(1.5)를 2로 기대하고, `PromptB199CushionPadTests.Landing_CushionDamageIsTenPercentOfNormalAndGroundUnchanged`는 같은 반올림을 쓴다. 둘 다 코드와 맞다.

## 할 일 (테스트만)
아래 표의 파일:행을 고친다. 손으로 고쳐도 같은 내용이면 된다.

| 항목 | 파일 | 테스트 | 행 | 수정 |
|---|---|---|---|---|
| 초기화 버튼 y | `sub-terra/Assets/_Project/Tests/EditMode/App/UI/MineResetSurfaceBaseTests.cs` | `SurfaceBasePrefab_HasResetButtonAndInactiveLayeredPopup` | 34 | `-282f` → `-415f` (허용 0.5 유지) |
| 초기화 설명 | 같은 파일 | `Confirmation_KoreanTextsMatchConceptAndResetRules` | 238 | `"채굴한 타일 · 지하 시설 · 가스"` (붕괴 삭제) |
| 판매 성공 문구 | `.../PlayMode/Integration/Economy/PromptB136ResourceSellPlayModeTests.cs` | `Surface_RealClicks_AccumulateClampAndSellMatchesServices` 145, `Surface_LiveInventoryChange_ClampsSelection_AndDoubleSubmitSellsOnce` 233, `Console_SameSellUi_RareBlocked_BatchSettles_AndStaysOpen` 399 | 145, 233, 399 | 아래 언어 고정. 한국어면 기존 `"판매 · +…G"` 유지 |
| 희귀 최대선택 안내 | 같은 파일 | `Surface_SelectAllExcludesFuel_ResetKeepsGold_AndEmptyState` | 183 | 언어 고정. `Contains("희귀")`는 한국어에서 유지 |
| 정산기 이름 | 같은 파일 | `Console_SameSellUi_RareBlocked_BatchSettles_AndStaysOpen` | 387, 394 | `Contains("정산 콘솔")` → `Contains("자원 정산기")` (`ItemDisplayNames.SettlementName`이어도 됨). 주석만의 ‘정산 콘솔’은 필수는 아님 |
| 구리 개당 판매가 | `.../PlayMode/Integration/Bootstrap/PromptB140GameGuidePlayModeTests.cs` | `Guide_ContentUsesRealCatalogData` | 484 | 언어 고정. 같은 테스트 485–506행의 다른 한국어(`개당 무게`, `업그레이드 재료`, `전력이 필요 없는 시설` 등)도 같이 보호 |
| 가스 중독 제목 | `.../PlayMode/Integration/RunFailure/RunFailureRuntimePlayModeTests.cs` | `L_F04_F05_RuntimeCheckpointRescue_LocksInputAndCommitsOnce` | 212 | 언어 고정. `"가스 중독"` 유지 |
| 가스 제목(EditMode) | `.../EditMode/App/Run/RunFailureServiceTests.cs` | `PromptB148_RevealTimeline_SelectsGreenForGasAndRedForOthers` 305, `PromptB148_PanelView_RendersEmptyOrScrollableCargoAndHandlesSkipThenConfirm` 392 | 305, 392 | 같은 클래스의 다른 한국어(`체력 소진`, `잃은 자원 없음` 등)까지 영어 세션에서 깨지지 않게 언어 고정. 전부 EditMode를 돌리므로 포함 |
| 판매 문구(EditMode) | `.../EditMode/App/UI/PromptB136ResourceSellTests.cs` | (팝업 라벨 비교, 541행 `"판매 · +130G"`) | 541 | 언어 고정 |
| 완충판 피해 | `.../PlayMode/Gameplay/PlayerCushionPadPlayModeTests.cs` | `Landing_OnPadIsAboutTenPercentOfSameFallOnGround` | 100–102 | 아래 판정대로 **테스트만** 맞춤 |

**언어 고정 관례:** 해당 테스트 클래스 `SetUp`에서 `var previous = LocalizationService.Current;` 후 `LocalizationService.SetLanguage(GameLanguage.Korean);`, `TearDown`(또는 `finally`)에서 반드시 `SetLanguage(previous)`로 되돌린다. `MineResetSurfaceBaseTests`와 같은 방식이다. `LocalizationService.Text`/`Get`으로 비교해도 되지만, 이미 한국어 리터럴이 있는 테스트는 언어를 고정하는 쪽이 이 저장소 관례에 가깝다. 한 클래스에 고정하면 그 안의 다른 한국어 단어도 같이 산다.

**완충판 판정 (코드가 맞고, 테스트를 고친다):** 설계는 같은 낙하·같은 짐의 일반 피해의 10%다. 구현은 정수 피해라 4.25 같은 소수 피해는 나올 수 없다. 예: 일반 피해 42 또는 43의 10%는 반올림되어 **4**. 4.25는 `일반피해 × 0.1`을 소수로 둔 기대값이다. `ScaleDamage`나 `PromptB199`와 같은 `AwayFromZero` 정수 비교로 바꾼다. 이미 `Mathf.Round(...).Within(1f)`인데도 실패하면 기대값을 정수 결과(실측 4.0)에 맞춘다. **비율 0.1과 `ScaleDamage`는 바꾸지 않는다.** `PhaseF`·`PromptB199`는 이미 맞으면 건드리지 않는다. `FacilityNameTagTests` 181·192행은 `SetLabel`에 임의 문자열을 넣는 검사여서, QA 실패 원인이 아니면 바꾸지 않는다.

## 테스트 (Unity Test Runner)
플레이 확인은 필요 없다. 테스트만 돌린다.

1. Unity에서 이 브랜치를 연다. `Window > General > Test Runner`(없으면 `Window > Test Runner`).
2. **EditMode** 탭에서 **Run All**. 전부 초록이어야 한다. 특히 `MineResetSurfaceBaseTests`의 위 두 테스트, `RunFailureServiceTests`의 위 두 테스트, `PromptB136ResourceSellTests`(541행을 고쳤다면)가 통과해야 한다. 새로 빨간 테스트가 생기면 같은 종류의 낡은 한국어·옛 이름 기대값이 남았는지 보고, 제품 코드를 바꾸지 말고 테스트만 고친다.
3. **PlayMode** 탭에서는 **고친 테스트만** 선택해 **Run Selected** 한다. 다른 PlayMode는 돌리지 않는다.
   - `PromptB136ResourceSellPlayModeTests` 중 `Surface_RealClicks_AccumulateClampAndSellMatchesServices`, `Surface_SelectAllExcludesFuel_ResetKeepsGold_AndEmptyState`, `Surface_LiveInventoryChange_ClampsSelection_AndDoubleSubmitSellsOnce`, `Console_SameSellUi_RareBlocked_BatchSettles_AndStaysOpen`
   - `PromptB140GameGuidePlayModeTests.Guide_ContentUsesRealCatalogData`
   - `RunFailureRuntimePlayModeTests.L_F04_F05_RuntimeCheckpointRescue_LocksInputAndCommitsOnce`
   - `PlayerCushionPadPlayModeTests.Landing_OnPadIsAboutTenPercentOfSameFallOnGround`
4. 초록의 모습: 선택한 항목이 모두 Passed(초록), Failed/Inconclusive 0. Console에 이번 변경으로 생긴 빨간 오류가 없다. 판매 라벨은 한국어 세션에서 `판매 · +645G`처럼 보이고, 정산 안내는 `자원 정산기`를 포함하며, 가이드 구리 상세는 `개당 판매가 10G`, 실패 제목은 `가스 중독`, 완충판 피해는 정수(예: 4)로 같다.
5. (권장) 한 번 영어로 연 뒤에도, 위 테스트가 `SetUp`에서 한국어로 되돌리므로 같은 테스트가 다시 초록인지 본다. 확인 후 에디터 언어를 원래대로 둔다.

## 완료 후
- 한국어 conventional 커밋(예: `test: 낡은 테스트 기대값 수정 (프롬프트 B-218)`)을 `MVP2-fix162`에 일반 push한다. PR이나 브랜치 삭제는 하지 않는다.
- 실수를 고쳤다면 `init/rules/lessons/YYYY-MM-DD-b218-주제.md` 하나로 기록한다. `init/rules/lessons.md`에는 줄을 추가하지 않는다.
- GitHub 이슈는 고치지 않는다. 체크, 댓글, 닫기는 PM이 한다.
- 결과 보고서 `work_process/MVP2/B-218-stale-test-expectations-result.md`
  - 기준 main 커밋, 만든 브랜치, 커밋 해시, 바꾼 파일과 행
  - 언어를 SetLanguage로 고정했는지, Text/Get 비교인지
  - 완충판: 실측 값, 테스트가 기대하는 값, 코드는 안 바꿨다는 확인
  - Test Runner 결과(EditMode 전체, PlayMode는 고친 것만). 직접 확인하지 못한 항목은 "미검증"
- **완료 체크리스트**: [ ] `MVP2-fix162` push 확인 [ ] 커밋 해시 기재 [ ] Unity 컴파일 오류 없음 [ ] EditMode 전체 초록 [ ] 고친 PlayMode만 돌려 초록 [ ] 초기화 버튼 y=-415 [ ] 초기화 설명에 붕괴 없음 [ ] 판매·가이드·가스 테스트가 한국어로 고정되거나 로컬라이즈 문자열과 비교 [ ] 정산 안내가 자원 정산기 [ ] 완충판은 테스트만 수정, ScaleDamage 불변 [ ] 새 SFX 없음 [ ] 프리팹·씬 YAML 손수정 없음 [ ] 제품 코드 되돌림 없음 [ ] Gameplay→App 참조 없음 [ ] main 직접 커밋 없음 [ ] PR 안 만듦 [ ] 브랜치 삭제 안 함 [ ] GitHub 이슈 미수정
