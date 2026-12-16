# B-226 시설 배치 중 블록과 겹친 곳을 클릭하면 채굴 대신 설치 불가 안내 (#497)

## 목표
시설을 골라 배치 미리보기가 떠 있을 때, 설치 범위가 지형 블록과 겹치는 곳을 좌클릭하면 채굴하지 않는다.
대신 **설치 시도로만 처리**한다.
- 지형 겹침 안내(`다른 시설이나 지형과 겹칩니다. 빈 공간을 선택하세요.` / `Overlaps terrain or another facility. Choose an empty space.`)를 띄운다.
- 시설 선택과 미리보기는 유지한다.
- 블록 상태·채굴 진행도·건설 자원은 바꾸지 않는다.

설치 가능한 빈 칸 클릭은 전과 같이 설치한다. 선택을 취소(우클릭·B 닫기)하면 평소처럼 블록을 클릭해 캘 수 있다. 시설 이동 모드와 UI 위 클릭은 바꾸지 않는다. 관련: #497, B-188.

## 브랜치
1. `git fetch` 후 최신 `origin/main`에서 새 브랜치 **`MVP2-fix169`**를 만든다.
   - 이 문서를 쓸 때 main은 `dc05eb22`(PR #496, B-225 `MVP2-fix168` 병합)이다.
   - 원격 `MVP2-fix` 마지막 번호는 168이다(2026-12-16 확인).
2. 원격에 같은 이름이 있으면 비어 있는 다음 번호를 쓰고, 그 이유를 보고서에 적는다. 브랜치는 지우지 않는다.

## 절대 규칙 (git-commit.md 11)
1. `main`에는 직접 커밋하거나 push하지 않는다. `MVP2-fix169`에만 커밋하고, 브랜치만 push한다.
2. **PR은 만들지 않는다.** PM이 PR을 열고 병합한다. 브랜치는 지우지 않는다.
3. GitHub 이슈 #497의 체크박스, 댓글, 닫기는 건드리지 않는다.
4. 새 음원, 새 `SfxId`, `SfxLibrary` 변경은 없다. 설치 실패 때 이미 나는 기존 실패음은 그대로 둔다.
5. 프리팹·씬 YAML을 손으로 고치지 않는다. Gameplay 코드가 App을 참조하지 않게 한다.
6. 안내 문구는 기존 문구를 그대로 쓴다. 새 문구를 코드에 넣지 않는다(`init/rules/code.md` 3-7).

## 현재 상태 (main `dc05eb22`)
- **원인: B-188의 클릭 우선순위.** 건설 대상이 있어도 지형 블록 위에서 시작한 좌클릭은 채굴로 넘긴다.
  - `sub-terra/Assets/_Project/Scripts/App/Integration/GameplayBuildingPlacementBridge.cs`
    - 75행 주석, 76-78행 `OwnsPointerInput`: 선택이 있어도 `PointerPressTargetsTerrain()`이면 false.
    - 342행 주석과 343-348행: 좌클릭 설치 조건에 `(placementSystem.IsMoving || !PointerPressTargetsTerrain())`이 들어 있다.
    - `PointerPressTargetsTerrain()` 375-385행: 누른 프레임에 커서 칸에 지형 타일이 있는지(`IsTerrainBlockAt` 387-397행) 한 번 정하고, 뗄 때까지 유지한다.
  - 채굴 쪽:
    - `IntegrationRuntimeBinder.cs` 1624행이 `PlacementOwnsPointerInput`(1677-1680행)을 `PlayerMiningController`의 포인터 채굴 차단기로 연결한다.
    - `PlayerMiningController.cs` 152-153행: 차단기가 true면 `pointerClaimedByPlacement = true`. 192-197행과 530행에서 그 누르기는 채굴에 쓰지 않는다.
    - 그래서 브리지의 `OwnsPointerInput`만 바꾸면 채굴이 그 클릭을 가져가지 않는다.
- **설치 실패 안내 경로(이미 있음):**
  - `BuildingPlacementSystem.TryPlaceAt`(309행)은 설치할 수 없으면 `Reject`(869-873행)로 `PlacementRejected`만 낸다. 선택을 지우지 않고(성공 때만 351행 `ClearSelection`), 비용도 빼지 않는다.
  - 브리지 `OnPlacementRejected`(601-626행)는 설치 모드에서 `Failed`를 알린다. 사유는 `ToReasonId` 752행~이고, 겹침은 `occupied`.
  - `BuildingMenuPresenter.cs` 264-271행이 상태 칸 문구와 경고 `building.placement-failed`를 띄우고 기존 실패음을 낸다. 문구는 314행 `occupied`.
- **이동 모드:** 345행 `placementSystem.IsMoving`이면 이미 지형 위 클릭도 이동 확정 시도로 간다. 옮길 시설 고르기(`pickingMoveTarget`, 249-265행)도 바꾸지 않는다.
- **테스트·단독 씬용** `BuildingPlacementInput.cs` 78행은 설치 가능할 때만 설치한다. 통합 씬은 브리지가 맡는다(8-9행 주석). 이 파일은 고치지 않는다.
- **기존 PlayMode 테스트:**
  - `sub-terra/Assets/_Project/Tests/PlayMode/Integration/Bootstrap/PromptB110BuildingMenuPlayModeTests.cs` `BuildingMode_ClickOnTerrainMinesAndEmptyGroundPlaces`(291-436행).
  - 394행: 지형 위 누르기에서 `OwnsPointerInput`이 false이길 기대한다.
  - 395-399행: 채굴이 시작되고, 설치 실패가 0이길 기대한다.
  - 405-413행: 빈 땅 클릭은 설치된다.
  - 415-422행: 시설 카드·큰 창 버튼·검색칸·목록 줄 위 클릭은 채굴·설치·설치 시도 모두 없어야 한다. 이 부분은 유지한다.
- **열린 PR:** #494(#463 언어 파일)는 브리지와 `BuildingMenuPresenter`의 문구를 키(`building.menu.placement.occupied`)로 옮기지만, 클릭 우선순위는 바꾸지 않는다. #495는 이 파일들을 건드리지 않는다. 배치 관련 옛 브랜치들은 main에 이미 들어간 것이거나 오래됐다. #497 작업 브랜치는 없다.

## 할 일
1. `GameplayBuildingPlacementBridge.cs`에서 B-188 예외를 없앤다.
   - `OwnsPointerInput`(76-78행): 선택이 있으면 지형 위 누르기여도 true가 되게 한다. 예: `IsMoveMode || (placementSystem != null && placementSystem.Selection != null) || lastPointerPlacementFrame == Time.frameCount`.
   - 좌클릭 설치 조건(343-346행): `(placementSystem.IsMoving || !PointerPressTargetsTerrain())`을 뺀다. UI 위 클릭은 `IsPointerOverGameObject` 검사로 계속 막힌다.
   - 75행, 342행 주석을 새 규칙(배치 모드의 좌클릭은 모두 설치 시도, UI 위는 UI)으로 고친다.
   - `PointerPressTargetsTerrain`, `pointerPressFrame`, `pointerPressOnTerrain`, `IsTerrainBlockAt`이 다른 곳에서 안 쓰이면 지운다. 쓰면 남기고 이유를 보고서에 적는다.
2. 설치 시도는 기존 `TryPlaceAt(origin)` 경로를 그대로 쓴다. 지형과 겹치면 `occupied`로 거절되고, 기존 안내·경고·실패음이 나온다.
3. 바꾸지 않는 것: 이동 모드, 옮길 시설 고르기, C 단축키(270-286행), 우클릭 취소, 빈 칸 설치, 선택 취소 뒤 평소 채굴, 채굴 조준 표시(`BuildingPlacementActivity.IsActive`로 숨김, `PlayerMiningController.cs` 312행).
4. PlayMode 테스트 291-436행을 새 규칙에 맞춘다. 이름은 예를 들어 `BuildingMode_ClickOnTerrainRejectsPlacementAndEmptyGroundPlaces`.
   - 지형 블록 클릭: `OwnsPointerInput`은 true, `rejected == 1`, 채굴 진행 0, 블록 그대로, `placement.Selection` 유지, 건설 자원 그대로.
   - 가능하면 건설창 상태 문구에 겹침 안내가 뜨는지 본다. 언어는 한국어로 고정한다.
   - 버튼을 떼면 채굴이 시작되지 않는지도 본다.
   - 빈 땅 설치와 UI 위 클릭 검사(405-422행)는 유지한다.
   - 다른 테스트가 B-188 지형 채굴을 기대하는지 `rg 'OwnsPointerInput|terrain click'`로 확인하고, 있으면 같이 고친다. 그 고친 테스트만 PlayMode로 돌린다.

## 테스트

### Unity Test Runner
1. Unity에서 이 브랜치를 연다. `Window > General > Test Runner`.
2. **EditMode** → **Run All**. 새 실패가 없어야 한다. 기존 실패는 기준선과 비교해 보고서에 적는다.
3. **PlayMode**에서는 고친 `PromptB110BuildingMenuPlayModeTests`의 테스트(그리고 같이 고친 테스트)만 실행한다.

### 플레이어 시점
1. Play → 이어하기(또는 새 게임)로 **광산**에 들어간다. **B**로 건설창을 열고 시설(예: 완충판 또는 조명) 하나를 고른다. 마우스 미리보기가 따라오는지 본다.
2. 미리보기를 벽이나 바닥 **블록과 겹치는 곳**(미리보기가 빨갛게 보이는 곳)에 두고 **좌클릭**한다.
   - 통과: 블록이 캐지지 않고 드릴 동작·채굴 진행 표시가 없다. 건설창 상태 칸이나 경고에 `다른 시설이나 지형과 겹칩니다. 빈 공간을 선택하세요.`가 뜬다. 시설 선택과 미리보기는 그대로 남고, 골드·재료 숫자는 줄지 않는다.
   - 실패: 블록이 깨지거나 금이 감, 캐는 동작이 나옴, 안내가 안 뜸, 선택이 풀림, 자원이 줄어듦.
3. 같은 시설을 **설치 가능한 빈 칸**에 두고 좌클릭한다. 설치되면 통과다.
4. 다시 B로 시설을 고르고, 건설창의 시설 카드나 버튼 위를 클릭한다. 그 클릭으로 설치나 채굴이 되면 실패다.
5. 시설을 고른 채 **우클릭**(또는 B)으로 선택을 취소한다. 그다음 블록을 좌클릭해 평소처럼 캐지면 통과, 안 캐지면 실패다.
6. 설치된 시설(조명·충전기 등) 위에서 **우클릭**해 이동을 시작하고, 블록과 겹치는 곳을 좌클릭한다. 전과 같이 이동 불가 안내가 뜨고 채굴되지 않으면 통과다.
7. 설정에서 언어 **English** → **적용**하고 2를 다시 한다. 안내가 `Overlaps terrain or another facility. Choose an empty space.`로 나오면 통과다. 끝나면 한국어로 되돌린다.

## 완료 후
- 한국어 conventional 커밋(예: `fix: 시설 배치 중 지형 클릭을 설치 시도로 처리 (프롬프트 B-226)`)을 `MVP2-fix169`에 일반 push한다. PR이나 브랜치 삭제는 하지 않는다.
- 실수를 고쳤다면 `init/rules/lessons/YYYY-MM-DD-b226-주제.md` 하나로 기록한다.
- GitHub 이슈는 고치지 않는다.
- 결과 보고서 `work_process/MVP2/B-226-placement-terrain-click-result.md`: 기준 main, 브랜치, 커밋, 바꾼 줄, 지운(또는 남긴) 도우미, 고친 테스트, PR #494와의 충돌 여부, Test Runner와 위 1~7. 직접 못 본 항목은 "미검증".
- **완료 체크리스트**: [ ] `MVP2-fix169` push [ ] 커밋 해시 [ ] 컴파일 오류 없음 [ ] EditMode 전체, 새 실패 없음 [ ] 고친 PlayMode만 [ ] 배치 중 블록 클릭 시 겹침 안내 [ ] 채굴 안 됨, 블록 그대로 [ ] 선택·미리보기 유지, 자원 그대로 [ ] 빈 칸 설치 그대로 [ ] 선택 취소 뒤 채굴 그대로 [ ] UI 위 클릭 그대로 [ ] 이동 모드 그대로 [ ] 문구는 기존 언어 문구 [ ] 새 SFX 없음 [ ] 프리팹·씬 YAML 손수정 없음 [ ] main 직접 커밋 없음 [ ] PR 안 만듦 [ ] 브랜치 삭제 안 함 [ ] #497 미수정
