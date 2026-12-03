# B-217 가이드 조작법 탭에 실제 플레이 영상 재생 경로 (#424 코드)

## 목표
게임 가이드(G) **기본 조작** 탭 11장 카드의 썸네일과 자세히 보기 시연을, OBS로 찍은 MP4를 재생하는 경로로 바꾼다. 녹화는 PM이 나중에 하고, 이번 작업은 **파일을 정해진 자리에 넣으면 바로 나오게** 코드를 만든다. 파일이 아직 없으면 지금 코드 시연을 그대로 보여, 녹화 전에도 가이드가 깨지지 않게 한다.
핵심 메커니즘·자원·시설 탭은 이번 범위가 아니다. 조작 단말(`ControlTerminalView`)의 코드 시연도 그대로 둔다.
관련: #424(이 작업), #408(코드 시연 성별, 이미 main), #266(성별 선택). 인트로 영상(`NewGameIntroPlayer`, StreamingAssets + 여자 폴백)을 참고한다.

## 브랜치
1. `git fetch` 후 최신 `origin/main`에서 새 브랜치 **`MVP2-fix161`**를 만든다. fix159는 B-215, fix160은 B-216이 쓴다. 이 문서를 쓸 때 main은 `c22a9023bc7e5d5bf8bb5eced8f2f2a131ef733f`이다.
2. 원격에 같은 이름이 있으면 비어 있는 다음 번호를 쓰고, 그 이유를 보고서에 적는다. 브랜치는 지우지 않는다.
3. B-215(건설 창 완충판)·B-216(업그레이드 여자 아이콘)과 겹치는 파일은 없다. 같이 진행 중이어도 rebase는 필요 없다.

## 절대 규칙 (git-commit.md 11)
1. `main`에는 직접 커밋하거나 push하지 않는다. 변경은 `MVP2-fix161`(또는 실제로 쓴 번호)에서만 한다.
2. 브랜치는 push만 한다. **PR은 만들지 않는다.** PM이 PR을 열고 확인한 뒤 병합한다. 브랜치는 지우지 않는다.
3. GitHub 이슈의 체크박스, 댓글, 닫기는 건드리지 않는다(#424 포함).
4. 새 음원, 새 `SfxId`, `SfxLibrary` 변경은 없다. 가이드 영상은 **소리 없이** 재생한다(`VideoAudioOutputMode.None`).
5. 프리팹·씬 YAML을 손으로 고치지 않는다. 인트로처럼 코드로 VideoPlayer와 화면을 붙인다. Gameplay 코드가 App을 참조하지 않게 한다.
6. `GuideDemoLibrary` 장면 데이터, 메커니즘·자원 탭, 조작 단말 시연은 바꾸지 않는다. 저장소에 큰 임시 MP4를 커밋하지 않는다.

## 현재 상태 (main `c22a902`)
- 가이드 창은 `GameGuidePopupView`가 코드로 만든다. 카드는 `GameGuideCardView`가 `GameGuideStageView`에 `GuideDemoLibrary` 클립을 붙이고 `ShowThumb()`으로 한 장면을 정지 그림으로 보여 준다. 자세히 보기는 `detailStage.Play()`로 같은 시연을 재생하고 키캡이 같이 뜬다. 닫기·탭 변경·OnDisable에서 `StopDemo()`를 부른다. Tick은 `unscaledDeltaTime`이다.
- 카드 11장(`GameGuideCatalog` id / `GuideDemoLibrary` 데모 id): `ctrl.move`/`move`, `ctrl.ladder`/`ladder`, `ctrl.elevator`/`elevator`, `ctrl.interact`/`interact`, `ctrl.mine`/`mine`, `ctrl.build`/`build`, `ctrl.inventory`/`inventory`, `ctrl.drone`/`drone`, `ctrl.minimap`/`minimap`, `ctrl.clock`/`clock`, `ctrl.guide`/`guide`. 점프 전용 카드는 없고, 점프는 좌우 이동 설명에 들어 있다.
- 썸네일 비율은 가로:세로 = 8:3. 카드 칸은 약 366×137, 자세히 보기는 약 498×187(논리 픽셀, `stageWidth * 0.375`).
- 여자 광부는 `PlayerGenderPresentation.Current`와 `GuidePlayerArt.ForGender`로 코드 시연 스프라이트만 바꾼다. 영상으로 바꾸면 이 경로는 자동으로 성별을 바꾸지 못한다.
- 인트로: `Assets/StreamingAssets/Video/sub-terra-intro.mp4`, `sub-terra-intro-female.mp4`. `NewGameIntroPlayer`가 `VideoSource.Url` + `Application.streamingAssetsPath`로 재생하고, `NewGameIntroPolicy.ResolveVideoRelativePath`가 여자 파일 없으면 남자로 폴백한다. 인트로는 화면 전체라 줄인 움직임에서 생략하지만, 가이드 카드 영상은 화면 전체 움직임이 아니다.

## 할 일
1. 파일 이름·위치(인트로와 같은 폴더). 상대 경로 `Video/guide-ctrl-<데모 id>.mp4`, 여자는 `Video/guide-ctrl-<데모 id>-female.mp4`. 예: `guide-ctrl-move.mp4`, `guide-ctrl-move-female.mp4`. 나머지 id는 `ladder`, `elevator`, `interact`, `mine`, `build`, `inventory`, `drone`, `minimap`, `clock`, `guide`.
2. 고르기: `PlayerGenderPresentation.Current`가 여자이면 여자 파일을 쓰고, 없으면 남자 파일로 넘어간다(인트로와 같은 식, `ResolveVideoRelativePath`를 재사용하거나 같은 규칙의 작은 함수). 남자 파일도 없으면 **그 카드만** 지금 코드 시연(`ShowThumb` / `Play`)을 쓴다. 한 장이 없어도 다른 카드·탭은 그대로다. 창이 열린 채 성별이 바뀌면(`Changed`/`Version`, 디버그 `gender`) 보이는 썸네일·자세히 보기를 다시 고른다.
3. **카드 썸네일**은 첫 프레임 정지 그림으로 보여 준다. 조작법 탭에 카드가 11장이나 있어, 동시에 루프 재생하면 디코더와 RenderTexture 부담이 크기 때문이다. 첫 프레임을 작은 텍스처에 담은 뒤 그 카드의 VideoPlayer는 바로 놓아 준다. 준비 전에는 빈 칸이 깜빡이지 않게 하고, 실패하면 코드 시연으로 넘어간다.
4. **자세히 보기**는 소리를 끈 채 루프 재생한다. VideoPlayer는 가이드가 쓰는 `unscaledDeltaTime`과 맞게 게임이 멈춰 있어도 돌아가야 한다. 코드 시연용 키캡은 영상 위에 올리지 않는다(자세히 보기 제목 옆 키 안내는 그대로).
5. 비율: 칸은 8:3을 유지한다. 영상이 8:3이 아니면 늘리지 말고, 가운데를 기준으로 칸을 채우게 잘라 보여 준다(레터박스 없음).
6. 줄인 움직임에서도 영상을 그대로 둔다(화면 전체가 움직이는 연출이 아님). 지금처럼 자세히 보기를 닫거나, 탭을 바꾸거나, 가이드를 닫으면 재생을 멈춘다.
7. VideoPlayer와 RenderTexture는 재사용하고, 닫기·파괴·탭 변경 때 Stop/Release 해서 새지 않게 한다. 자세히 보기용 플레이어는 하나면 된다. 빌드에서도 재생되게, 인트로와 같은 `VideoSource.Url` + StreamingAssets 경로(필요하면 `file://`)를 쓴다. 에디터 Play와 독립 빌드 모두에서 확인한다.
8. 영상 파일이 있는 카드는 코드 시연을 그리지 않아 두 겹으로 보이지 않게 한다.

## 영상 넣는 법 (PM·테스트용)
1. 파일을 `sub-terra/Assets/StreamingAssets/Video/`에 둔다. Unity가 복사하므로 이 경로가 맞다.
2. 이름: `guide-ctrl-move.mp4`, `guide-ctrl-ladder.mp4`, `guide-ctrl-elevator.mp4`, `guide-ctrl-interact.mp4`, `guide-ctrl-mine.mp4`, `guide-ctrl-build.mp4`, `guide-ctrl-inventory.mp4`, `guide-ctrl-drone.mp4`, `guide-ctrl-minimap.mp4`, `guide-ctrl-clock.mp4`, `guide-ctrl-guide.mp4`. 여자 버전은 같은 이름 뒤에 `-female` (예: `guide-ctrl-move-female.mp4`).
3. 권장: H.264 MP4, 8:3(예: 1280×480), 한 동작 2~4초, 소리 없어도 된다. 게임 창만 담고, 해당 조작에 필요한 UI만 보이게 찍는다. 좌우 이동에는 걷기와 짧은 점프를 넣는다.
4. 코드만 먼저 확인할 때: 짧은 MP4 하나를 `guide-ctrl-move.mp4`로 복사해 Play한다. 새 게임 → G → 기본 조작 탭에서 좌우 이동 카드 썸네일이 그 영상의 첫 장면이고, 카드를 열면 루프로 재생되면 된다. 다른 10장은 파일 없이 코드 시연이 그대로여야 한다. 이 임시 파일은 커밋하지 않는다.
5. 여자 폴백 확인: 남자 파일만 두고 여자로 새 게임을 시작하면 남자 영상이 나와야 한다. `-female`을 넣으면 여자 영상이 나온다.

## 테스트 (플레이어 시점)
1. 영상 파일 없이 Play한다. **새 게임**을 시작하고 G로 가이드를 연다. 기본 조작 11장과 메커니즘·자원 탭, 자세히 보기 시연이 지금과 같은 코드 연출인지 본다. Console에 빨간 오류가 없으면 된다.
2. `guide-ctrl-move.mp4`만 넣고 Play한다. 기본 조작 탭에서 좌우 이동 카드 썸네일이 영상 첫 장면(정지)인지, 그 카드를 열면 자세히 보기에서 소리가 없이 루프인지 본다. 다른 카드는 코드 시연 그대로다.
3. 자세히 보기를 닫거나, 메커니즘 탭으로 바꾸거나, G로 가이드를 닫아도 영상이 뒤에서 계속 들리지 않는지(소리 없음)와, 다시 열면 정상인지 본다.
4. 설정에서 줄인 움직임을 켜고 2를 다시 한다. 카드 정지 그림과 자세히 보기 루프가 그대로 나와야 한다.
5. 언어를 영어로 바꿔도 영상 칸만 같고 문구만 영어인지 본다.
6. (여자 파일이 있을 때) 여자로 새 게임 → 광부가 보이는 카드가 여자 영상인지, 남자 새 게임은 남자 영상인지, 여자 이어하기에서도 유지되는지 본다. 여자 파일만 빼고 여자로 시작하면 남자 영상으로 넘어가는지 본다.
7. 독립 빌드에서도 2가 되는지를 확인한다. Unity Console에 새 빨간 오류가 없고, EditMode에 새 실패가 없는지 본다. 경로 고르기(여자 없음→남자, 둘 다 없음→없음)는 EditMode 테스트로 남긴다.

## 완료 후
- 한국어 conventional 커밋(예: `feat: 가이드 조작법 탭에 플레이 영상 재생 경로 추가 (프롬프트 B-217)`)을 `MVP2-fix161`에 일반 push한다. PR이나 브랜치 삭제는 하지 않는다. 테스트용 임시 MP4는 커밋하지 않는다.
- 실수를 고쳤다면 `init/rules/lessons/YYYY-MM-DD-b217-주제.md` 하나로 기록한다. `init/rules/lessons.md`에는 줄을 추가하지 않는다.
- GitHub 이슈는 고치지 않는다. 체크, 댓글, 닫기는 PM이 한다.
- 결과 보고서 `work_process/MVP2/B-217-guide-ctrl-video-result.md`
  - 기준 main 커밋, 만든 브랜치, 커밋 해시, 바꾼 파일
  - 파일 이름 규칙, 카드=첫 프레임 정지 / 자세히=무음 루프, 비율·자르기, 폴백, RenderTexture 재사용, 빌드 URL 방식
  - 테스트 결과(직접 확인하지 못한 항목은 "미검증"), 위 사용자 테스트 가이드와 영상 넣는 법
- **완료 체크리스트**: [ ] `MVP2-fix161` push 확인 [ ] 커밋 해시 기재 [ ] Unity 컴파일 오류 없음 [ ] EditMode 새 실패 없음 [ ] 파일 없으면 코드 시연 유지 [ ] 넣은 카드만 영상, 다른 카드 불변 [ ] 카드 썸네일은 첫 프레임 정지 [ ] 자세히 보기는 무음 루프 [ ] 8:3 맞춤(레터박스 없음) [ ] 여자 파일 없으면 남자 폴백 [ ] 성별 전환 시 갱신 [ ] 닫기·탭 변경 시 재생 정지 [ ] RenderTexture 누수 없음 [ ] 에디터·빌드 StreamingAssets 재생 [ ] 줄인 움직임에서도 재생 [ ] 메커니즘·자원·조작 단말 불변 [ ] 키캡이 영상 위에 안 겹침 [ ] 새 SFX 없음 [ ] 임시 MP4 미커밋 [ ] Gameplay→App 참조 없음 [ ] 프리팹·씬 YAML 손수정 없음 [ ] main 직접 커밋 없음 [ ] PR 안 만듦 [ ] 브랜치 삭제 안 함 [ ] #424 미수정
