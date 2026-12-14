# B-224 가이드 골드 썸네일에 황금 블록 + 엔진 연료 블록을 '엔진스톤'으로 (#460, #483)

## 목표
1. **골드(#460):** 가이드(G) → 자원·시설 → 골드 카드의 시연·썸네일에 금이 박힌 블록(금맥 칸)과 **황금 블록**이 함께 나오고, 한눈에 구분된다.
2. **엔진스톤(#483):** 엔진 연료 카드의 블록 그림이 광산에서 엔진 연료를 주는 실제 블록(회색 문양 돌)으로 바뀐다. 블록 이름만 '희귀 신호' → **'엔진스톤' / 'Engine Stone'**. Digger-Bot의 '희귀 신호' 알림은 그대로 둔다.
3. **문양 연출(#483):** 광산의 엔진스톤 블록에 약 10초마다 청록 문양이 한 번 새겨졌다 사라진다. 가이드 썸네일·자세히 보기에도 같은 블록과 같은 문양이 보인다. 코드로 만들고 새 그림이나 새 SFX는 넣지 않는다.

## 브랜치 (PR #476에 이어서)
1. 새 브랜치를 만들지 않는다. mink의 열린 **PR #476**(`codex/issue-460-gold-guide`, "골드 가이드에 황금 블록 채굴 추가 (#460)") 브랜치에서 작업한다.
   `git fetch origin` → `git switch codex/issue-460-gold-guide` → `git pull`
2. 이 문서를 쓸 때 상태(2026-12-14 15:00 KST 확인):
   - 브랜치 끝 `a59c6924`. 커밋 1개로 `GameGuideCatalog.cs` 367-369행 골드 얻는 방법에 황금 블록을 KO/EN으로 넣었고, `init/rules/lessons/2026-12-14-issue460-gold-guide.md`를 추가했다.
   - main `bed32dae`보다 6커밋 뒤처져 있다. 충돌 없이 합쳐진다(PR mergeable clean).
3. 시작 전에 `git merge origin/main`으로 브랜치를 최신으로 맞춘다. main을 브랜치에 합치는 것이고, main에 합치는 것이 아니다.
4. **PR #481**(#463 언어 파일, 열림)이 main에 먼저 들어가 있으면 아래 "문구" 항목의 대체 방법을 따른다.

## 절대 규칙 (git-commit.md 11)
1. `main`에는 직접 커밋하거나 push하지 않는다. `codex/issue-460-gold-guide`에만 커밋하고 그 브랜치로만 push한다. push하면 PR #476이 갱신된다. 강제 push는 하지 않는다.
2. PR을 새로 만들거나 병합하지 않는다(PM이 병합). 브랜치는 지우지 않는다.
3. GitHub 이슈(#460, #483)와 PR #476의 체크박스, 댓글, 닫기는 건드리지 않는다.
4. 새 음원, 새 `SfxId`, `SfxLibrary` 변경은 없다. 프리팹·씬·`.asset` YAML을 손으로 고치지 않는다. 스킨 에셋은 빌더 메뉴로만 다시 만든다. Gameplay 코드가 App을 참조하지 않게 한다.
5. 화면 글자는 `LocalizationService` 키로 넣는다. `init/rules/code.md` 3-7(main `4092a9bc`)에 따라 새 문구를 `Text("한글","English")`나 `L(...)`로 인라인 작성하지 않는다. 같은 타이밍·그림 키를 화면마다 복제하지 않는다.

## 현재 상태 (PR 브랜치 `a59c6924`)
**골드**
- `sub-terra/Assets/_Project/Scripts/App/UI/Guide/GuideDemoLibrary.cs` 69행 `ResourceScene("res.gold", "tile.gold", "icon.gold", ...)`. 블록이 하나뿐이다.
- `ResourceScene` 682-696행: 블록 1칸(x=-70) → 화살표 → 아이콘. 3초 루프, 썸네일 시점 0.6초. 캡션은 블록 아래 x=-70.
- 스킨 키는 `sub-terra/Assets/_Project/Editor/DataValidation/PromptB140GameGuideSkinBuilder.cs` 52행 `tile.gold` → `Tiles/Ground/ground_normal_gold_01.png`. 에셋은 `Resources/UI/GameGuideSkin.asset` 406행. 메뉴 `SubTerra/UI/Build Prompt-B 140 Game Guide Skin`(17행)으로 다시 만든다.
- 황금 블록 그림 `Art/Tiles/Ground/ground_pure_gold_01.png`(guid `d7364e79…`). 게임 타일 `Resources/PureGoldMineTile.asset`이 같은 그림을 쓴다. id는 `tile.pure-gold`(`MineLayerTilemapGenerator.cs` 12행). 스킨 키는 아직 없다.

**엔진 연료**
- 실제 블록은 `tile.locked.signal`이다. 타일 `Tilemaps/DemoWorld/LockedSignal.asset`, 그림 `Art/Tiles/SealedGlyph/sealed_glyph_stone_01.png`(256px, PPU 256). 광산 배치는 `MineLayerTilemapGenerator.cs` 291행, 채굴하면 `item.rare.engine_fuel`.
- 가이드 `GuideDemoLibrary.cs` 68행이 `tile.hard`(빌더 50행 `ground_hard_01.png`, 실제 블록 아님)를 쓴다. 캡션은 `LocalizationService.Text("희귀 신호", "Rare Signal")`.
  - `tile.hard`는 같은 파일 144·219·642·662·663행과 `ControlTerminalDemoClips.cs` 100·139행에서도 쓰므로 키는 그대로 둔다.
- 얻는 방법: `GuideDetailBuilder.cs` 119행 `Text("광산의 희귀 신호 칸을 채굴하면 얻습니다. Digger-Bot이 '희귀 신호'로 알려 줍니다.", "Mine rare signal tiles. Digger-Bot announces them as Rare Signals.")`.
- 유지할 것: `DroneAnalysisService.cs` 168행 `희귀 신호 / 엔진 연료 후보`. 이 두 곳 말고 블록을 '희귀 신호'라고 부르는 코드는 없다(`rg` 확인).
- 문양:
  - `sub-terra/Assets/_Project/Scripts/Gameplay/Drone/SealedGlyphScanVisual.cs`(157행)는 Digger-Bot 스캔 펄스가 그 칸을 비출 때만 `sealed_glyph_awakened_01.png`(청록 문양)를 오버레이로 올리고, 끝나면 숨긴다(36-45, 108-137행).
  - 씬 `Scenes/App/Mine_Demo_Integration.unity`에 이미 붙어 있다(타일맵·리졸버·센서·`glyphSprite`·`sortingOrder 2` 연결됨).
  - 평소의 주기 연출은 없다.
- 테스트:
  - `Tests/EditMode/App/UI/PromptB140GameGuideTests.cs` 584행 `Demo_AllClipsUseSpritesThatExistInTheSkin`(새 키가 스킨에 있어야 통과), 315-318행 연료 상세 문구.
  - `Tests/EditMode/Gameplay/Drone/SealedGlyphScanTests.cs`(스캔 문양).
- 참고:
  - App 어셈블리는 `SubTerra.Shared`만 참조한다(`SubTerra.App.asmdef`). 가이드와 광산이 같이 쓰는 값은 Shared에 둔다.
  - 디버그 터미널(Ctrl+`)의 `spawn engine_fuel`은 눈앞 칸을 엔진스톤으로 바꾼다(`DeveloperDebugSpawnCommands.cs` 309-313행).

## 할 일
1. **스킨 키 3개.** 빌더 48-58행 근처에 추가한다. 그 뒤 메뉴로 `GameGuideSkin.asset`을 다시 만든다. 경로를 코드에 직접 쓰지 않는다.
   - `tile.pure-gold` → `Tiles/Ground/ground_pure_gold_01.png`
   - `tile.sealed.glyph` → `Tiles/SealedGlyph/sealed_glyph_stone_01.png`
   - `fx.sealed.glyph` → `Tiles/SealedGlyph/sealed_glyph_awakened_01.png`
2. **골드 시연.** `res.gold`를 블록 두 칸으로 바꾼다. 금맥 칸(`tile.gold`)과 황금 블록(`tile.pure-gold`)을 나란히 두고 → 화살표 → 골드 아이콘으로 이어지게 한다.
   - 각 블록 아래 작은 이름표를 키로 넣는다: `guide.demo.gold_vein` 금맥 칸 / Gold Vein, `guide.demo.pure_gold` 황금 블록 / Pure Gold Block.
   - 썸네일 시점에 두 블록이 모두 보이고, 겹치거나 무대 밖으로 나가지 않아야 한다.
   - `ResourceScene`은 다른 자원도 쓰므로 블록 목록을 받는 도우미로 일반화하거나 골드 전용 장면을 만든다. 구리·철·리튬 시연은 그대로다.
3. **엔진스톤 이름.** 키를 추가하고(`LocalizationService` 사전, 236행 근처 관례) 아래 두 곳을 키로 바꾼다.
   - `guide.fuel.block` = 엔진스톤 / Engine Stone. 68행 캡션.
   - `guide.fuel.obtain` = 광산의 엔진스톤을 채굴하면 얻습니다. Digger-Bot이 '희귀 신호'로 알려 줍니다. / Mine Engine Stone. Digger-Bot announces it as a Rare Signal. 119행.
   - 키 이름은 PR #481과 같게 맞췄다. DroneAnalysisService 168행은 건드리지 않는다.
   - **PR #481이 먼저 main에 들어간 경우:** 얻는 방법은 `Resources/Localization/ko.json`·`en.json`의 `guide.fuel.obtain`을 고친다. 새 키(`guide.fuel.block`, 골드 이름표)도 그 두 파일에 넣는다. #481의 `guide.gold.obtain`이 이 PR의 황금 블록 문구로 맞는지도 확인하고, 다르면 보고서에 적는다.
4. **엔진 연료 시연.** `res.fuel`의 블록 키를 `tile.sealed.glyph`로 바꾼다. 그 위에 같은 위치·크기로 `fx.sealed.glyph` 레이어를 겹친다. 투명도와 살짝 커짐은 5번 공용 곡선을 샘플링한 트랙으로 준다.
   - 3초 루프 안에서 한 번 새겨지게 한다. 가이드는 10초를 기다릴 수 없으니 같은 모양을 압축해 보여 준다.
   - `ThumbTime`은 문양이 가장 진한 순간으로 맞춰 썸네일 정지 그림에도 문양이 보이게 한다.
5. **공용 문양 곡선.** `sub-terra/Assets/_Project/Scripts/Shared/`에 순수 정적 클래스(예: `EngineStoneGlyphPulse`)를 만든다.
   - 값: `PeriodSeconds` 10, `EngraveSeconds` 약 1.6.
   - `Alpha(t)` = 0 → 최대 약 0.8 → 0, 부드럽게. `Scale(t)` = 0.94 → 1.
   - 칸마다 시작을 어긋나게 하는 `Offset(x, y)` 해시도 넣는다. 광산과 가이드가 같이 쓴다.
   - 은은한 SF 느낌으로 한다. 번쩍임·흔들림·파티클 폭발은 넣지 않는다.
6. **광산 연출.** Gameplay에 새 컴포넌트(예: `Gameplay/Drone/EngineStoneGlyphPulse` 뷰)를 만든다. 씬을 고치지 않도록, `SealedGlyphScanVisual`이 켜질 때 같은 오브젝트에 붙이고 타일맵·리졸버·문양 그림을 넘긴다.
   - 대상: 카메라 화면 안의 `tile.locked.signal` 칸만. 칸 목록은 짧은 간격(예: 1초)으로 갱신해 채굴·초기화·디버그 생성을 따라간다. 오버레이 SpriteRenderer는 풀로 다시 쓴다.
   - 칸마다 `Period + Offset`으로 약 10초에 한 번 공용 곡선대로 문양을 보여 준다. 정렬은 스캔 오버레이와 같은 순서(2)로 한다.
   - **스캔과 같이 나올 때:** 그 칸이 스캔 문양을 보이는 동안 주기 문양은 숨기고 스캔 문양만 둔다. 스캔이 끝나면 다음 주기부터 다시 나온다. 같은 칸에 문양이 두 장 겹치면 안 된다.
   - 칸이 캐져 다른 타일이 되면 즉시 숨긴다. 지상 기지와 광산 밖에서는 아무것도 하지 않는다.
7. **테스트(EditMode).**
   - 공용 곡선: 주기 10초, 새김 구간 밖에서 0, 최대 ≤ 0.85.
   - 골드 시연 `UsedSpriteKeys`에 `tile.gold`와 `tile.pure-gold`가 둘 다 있다.
   - 연료 시연은 `tile.sealed.glyph`·`fx.sealed.glyph`를 쓰고 `tile.hard`는 쓰지 않는다.
   - 한/영 연료 캡션이 `엔진스톤`/`Engine Stone`이다. 얻는 방법에 `엔진스톤`과 `'희귀 신호'`가 함께 있고, 영어는 `Engine Stone`과 `Rare Signal`이 있다.
   - DroneAnalysisService 문구는 여전히 `희귀 신호`다.
   - 주기 뷰: 스캔 중인 칸에는 주기 오버레이가 없다. 칸이 바위로 바뀌면 숨는다.
   - 기존 584행 테스트와 `SealedGlyphScanTests`는 통과해야 한다. 한국어를 기대하는 테스트는 한국어를 고정하고 끝나면 되돌린다.

## 테스트

### Unity Test Runner
1. 이 브랜치를 Unity로 열고 메뉴 `SubTerra/UI/Build Prompt-B 140 Game Guide Skin`을 한 번 실행한다(스킨 갱신).
2. `Window > General > Test Runner` → **EditMode** → **Run All**. 새 실패가 없어야 한다. 기존 실패는 기준선과 비교해 보고서에 적는다.
3. **PlayMode**는 추가하거나 고친 테스트만 실행한다. 없으면 생략한다.

### 플레이어 시점
1. Play → 이어하기(또는 새 게임) → 지상 기지에서 **G** → **자원·시설** 탭 → **골드** 카드를 본다.
   - 썸네일에 금빛 줄 박힌 어두운 돌과 노란 황금 블록이 나란히 있고, 이름표 `금맥 칸`·`황금 블록`이 보여야 한다.
   - 카드를 눌러 자세히 보기에서도 둘 다 보여야 한다.
   - 블록이 하나뿐이거나, 두 블록이 같아 보이거나, 겹치거나 잘리면 실패다.
   - 얻는 방법에는 자원 판매·금맥 칸·황금 블록이 모두 있어야 한다.
2. **엔진 연료** 카드를 본다.
   - 블록이 광산의 회색 금 간 돌과 같은 그림이어야 한다. 금빛 줄 바위면 실패다.
   - 아래 이름표가 `엔진스톤`, 몇 초에 한 번 청록 문양이 은은하게 떠올랐다 사라져야 한다. 썸네일 정지 그림에도 문양이 보여야 한다.
   - 자세히 보기의 얻는 방법이 "광산의 엔진스톤을 채굴하면 얻습니다. Digger-Bot이 '희귀 신호'로 알려 줍니다."여야 한다.
3. ESC → 설정 → 언어 **English** → **적용** → 1~2를 다시 본다.
   - 이름표는 `Gold Vein`·`Pure Gold Block`·`Engine Stone`이어야 한다.
   - 얻는 방법은 블록이 Engine Stone이고, Rare Signal은 Digger-Bot 부분에만 있어야 한다. 한국어가 남거나 글자가 칸 밖으로 나가면 실패다.
   - 끝나면 한국어로 되돌린다.
4. 광산에 들어가 엔진스톤(회색 금 간 돌)을 찾는다. 못 찾으면 Ctrl+` 디버그 터미널에 `spawn engine_fuel`을 입력해 눈앞 칸을 바꾼다.
   - 그 앞에서 30초간 본다. 약 10초마다 한 번, 1~2초 동안 청록 문양이 새겨졌다 사라지면 통과.
   - 안 나오거나, 계속 켜져 있거나, 깜빡이듯 너무 자주 나오거나, 블록 밖으로 어긋나면 실패다.
   - 블록이 여러 개면 동시에 똑같이 깜빡이지 않고 조금씩 어긋나야 한다.
5. 엔진스톤 근처에서 Digger-Bot 스캔이 그 칸을 비추게 한다.
   - 스캔 문양이 전처럼 나오고, 그동안 문양이 두 장 겹쳐 진해지지 않아야 한다.
   - Digger-Bot 분석 문구가 여전히 `희귀 신호 / 엔진 연료 후보`여야 한다.
6. 엔진스톤을 캔다. 엔진 연료가 들어오고 그 자리 문양이 바로 사라져야 한다. 소리는 전과 같고 새 소리가 없어야 한다.
7. 다른 가이드 시연(기본 조작의 채굴·건설, 조작 단말 시연)의 어두운 바위(`tile.hard`) 그림과 구리·철·리튬 카드가 전과 같아야 한다.

## 완료 후
- 한국어 conventional 커밋(예: `feat: 골드 가이드 황금 블록 썸네일·엔진스톤 블록과 문양 연출 (프롬프트 B-224)`)을 `codex/issue-460-gold-guide`에 일반 push한다. 새 PR, 병합, 브랜치 삭제는 하지 않는다.
- 실수를 고쳤다면 `init/rules/lessons/YYYY-MM-DD-b224-주제.md` 하나로 기록한다.
- GitHub 이슈와 PR 본문은 고치지 않는다.
- 결과 보고서 `work_process/MVP2/B-224-gold-engine-stone-guide-result.md`에 다음을 적는다. 직접 못 본 항목은 "미검증".
  - 브랜치, main 합친 커밋, 내 커밋
  - 새 스킨 키·문구 키
  - 공용 곡선 값
  - 스캔과 같이 나올 때 처리
  - PR #481과의 관계
  - Test Runner와 위 1~7
- **완료 체크리스트**:
  - [ ] PR #476 브랜치에만 push
  - [ ] 커밋 해시
  - [ ] 컴파일 오류 없음
  - [ ] EditMode 전체, 새 실패 없음
  - [ ] 고친 PlayMode만(없으면 생략)
  - [ ] 골드 시연에 두 블록, 구분됨
  - [ ] 엔진 연료 블록 = 실제 블록
  - [ ] `엔진스톤`/`Engine Stone`
  - [ ] Digger-Bot `희귀 신호` 유지
  - [ ] 광산 약 10초 문양
  - [ ] 가이드에도 같은 문양
  - [ ] 스캔과 안 겹침
  - [ ] `tile.hard` 다른 시연 불변
  - [ ] 문구는 키
  - [ ] 스킨은 빌더로 생성
  - [ ] 새 그림·SFX 없음
  - [ ] 프리팹·씬 YAML 손수정 없음
  - [ ] main 직접 커밋 없음
  - [ ] 새 PR·병합·브랜치 삭제 없음
  - [ ] #460·#483 미수정
