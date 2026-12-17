# B-227 조작 방식 창 키 미리보기를 실제 게임 영상으로 (#499, Secure OBS MCP 녹화)

## 목표
설정 → '키 조작 변경'으로 여는 조작 방식 창에서, 키에 마우스를 올리면 오른쪽 미리보기 칸(320×180, 16:9)에 그 키 기능의 **실제 플레이 영상**이 소리 없이 반복 재생된다.
- 마우스를 떼거나 다른 키로 옮기면 이전 영상은 지금처럼 멈춘다.
- 여자 광부면 여자 영상, 여자 파일이 없으면 남자 영상을 쓴다.
- 영상이 없거나 재생에 실패하면 지금 코드 시연이 나온다.
- 키보드 그림, 조작 방식 선택·저장, 미리보기 아래 기능 이름, 게임 가이드 영상은 그대로다.

관련: #499, #424, #482/PR #496(B-225 녹화 방식), #484. 이슈 댓글(Nobamb): "영상 녹화 작업이라 Nobamb가 직접 합니다."

## 브랜치
1. `git fetch` 후 최신 `origin/main`에서 새 브랜치 **`MVP2-fix170`**을 만든다.
   - 이 문서를 쓸 때 main은 `229774b2`(PR #494 병합)이다.
   - 원격 `MVP2-fix` 마지막 번호는 169다(2026-12-17 확인).
2. 원격에 같은 이름이 있으면 비어 있는 다음 번호를 쓰고, 그 이유를 보고서에 적는다. 브랜치는 지우지 않는다.

## 절대 규칙 (git-commit.md 11)
1. `main`에는 직접 커밋하거나 push하지 않는다(11-2). `MVP2-fix170`에만 커밋하고, 브랜치만 push한다.
2. **PR은 만들지 않는다.** PM이 PR을 열고 병합한다. 브랜치는 지우지 않는다.
3. GitHub 이슈 #499의 체크박스, 댓글, 닫기는 건드리지 않는다.
4. 새 음원, 새 `SfxId`, `SfxLibrary` 변경은 없다. 영상은 소리 없이 만든다. 키 호버음(`ControlTerminalView.cs` 41-42행)은 그대로다.
5. 프리팹·씬 YAML을 손으로 고치지 않는다. Gameplay 코드가 App을 참조하지 않게 한다.
6. 새 화면 문구는 넣지 않는다. 기능 이름은 기존 언어 키 `controls.action.*`(`ControlTerminalBindings.cs` 147-157행)를 그대로 쓴다(`init/rules/code.md` 3-7).
7. OBS MCP:
   - 대상 등록·비밀번호·OBS 설정은 에이전트가 바꾸지 않는다(사용자가 로컬에서 한다).
   - **대상 선택과 녹화 시작마다** 뜨는 Windows 승인창은 사용자가 승인한다.
   - 정책 파일과 캡처 원본 절대 경로는 커밋하거나 이슈에 올리지 않는다.

## 현재 상태 (main `229774b2`)
- 조작 방식 창은 메인 메뉴·지상 기지·광산 설정이 같은 `ControlSchemePanel`을 쓴다.
  - `sub-terra/Assets/_Project/Scripts/App/UI/MainMenu/ControlSchemePanel.cs` 144-146행 `LockGuideGender`: 미리보기 무대의 성별을 고정한다.
  - **메인 메뉴만** `MainMenuView.cs` 712행에서 `LockGuideGender(Male)`을 부른다. 그래서 메인 메뉴 미리보기는 지금 코드 시연도 항상 남자다.
- `sub-terra/Assets/_Project/Scripts/App/UI/ControlTerminal/ControlTerminalView.cs`
  - 미리보기: 341행 `BuildScreen`, 343행 크기 `ControlTerminalLayout.ScreenSize`(320×180, `ControlTerminalLayout.cs` 51행), 위치 `ScreenCenter`(50행).
  - 364-367행: `StageFrame` 안에 `GameGuideStageView.Create(..., 320, 180)`. **`EnableVideo`를 부르지 않아** 영상이 나오지 않는다.
  - 387-392행: 미리보기 아래 기능 이름 `FunctionCaption`(칸 아래 -10, 높이 30).
  - 호버: 635-642행에서 키가 바뀌면 `ControlTerminalDemoClips.Get(function)` → `stage.Bind(clip, false)` → `stage.Play()`, 기능 이름 갱신. 644행은 `hover.VideoPlaying`일 때만 `stage.Tick`.
  - 마우스를 떼면 627-630행에서 `ClearStage()`(618-623행)가 `stage.Clear()`를 부른다. 영상도 이 경로에서 멈춘다.
- `ControlTerminalDemoClips.cs`: 코드 키프레임 시연(7-10행). 59행 장면 id = `"terminal." + 기능`. 기능 11개(37-52행):
  `MoveLeft`, `MoveRight`, `MoveUp`, `MoveDown`, `Jump`, `MineLeft`, `MineRight`, `MineUp`, `MineDown`, `MineFacing`, `MineMouse`(`ControlTerminalBindings.cs` 8-22행).
  - 조작 방식별 키는 `FunctionOf`(82-97행)가 정한다. 1번 WASD·방향키 이동, 2번 WASD 이동·방향키 채굴, 3번 방향키 이동·WASD 채굴. Space·Enter·마우스는 셋 다 같다.
- 가이드 영상 재생(B-217·B-225):
  - `sub-terra/Assets/_Project/Scripts/App/UI/Guide/GuideVideoPolicy.cs`
    - 접두어 `Video/guide-ctrl-`·`guide-mech-`·`guide-first-`·`guide-fac-`(28행), 여자 `-female`, `.mp4`.
    - `Stem`(73-81행)은 `terminal.*`를 모른다(null).
    - `Resolve`: 여자 → 남자 → null(코드 시연). `PathFor`는 `Application.streamingAssetsPath` 기준.
  - `GuideVideoSurface.cs`
    - `VideoPlayer` URL 재생(216-217행), `RenderTexture`(218행), 소리 없음(219행), `Loop`면 반복(213행), 멈춘 게임에서도 재생(221행).
    - 248-252행: **칸(부모 RectTransform) 비율**에 맞춰 가운데를 잘라 채운다. 16:9 칸에 8:3 영상을 넣으면 좌우가 잘린다.
    - 준비 8초 초과나 오류면 실패(`PrepareTimeoutSeconds` 16행) → `GameGuideStageView.OnVideoFailed`(211행~)가 그 칸만 코드 시연으로 돌린다.
  - `GameGuideStageView.cs`: `EnableVideo`(97-108행), `Bind`(164행~)가 영상을 먼저 찾고 없으면 코드 시연. 성별이 바뀌면 영상을 다시 고른다(`RefreshGender`).
  - 기존 파일: `StreamingAssets/Video/guide-*.mp4` 72개(남·여). 실측 H.264 High, yuv420p, 960×360, 30fps, 소리 트랙 없음. Windows 빌드도 같은 MP4를 쓴다.
- 열린 PR: #495(#464 설정 공용화)는 `MainMenuView`·설정 패널 연결을 건드린다. main보다 뒤처져 있다. 병합 뒤 712행 남자 고정이 남는지 확인한다. #501, #502는 이 파일들을 건드리지 않는다.

## 할 일
### A. 코드
1. `GuideVideoPolicy`에 다음을 추가한다.
   - `TerminalPrefix = "Video/controls-"`
   - 기능 → 파일 이름 표 하나: `terminal.MoveLeft`→`move-left`, `MoveRight`→`move-right`, `MoveUp`→`ladder-up`, `MoveDown`→`ladder-down`, `Jump`→`jump`, `MineLeft`→`mine-left`, `MineRight`→`mine-right`, `MineUp`→`mine-up`, `MineDown`→`mine-down`, `MineFacing`→`mine-facing`, `MineMouse`→`mine-mouse`
   - `Stem`에 이 표를 넣는다. 기존 접두어와 규칙은 그대로다.
2. `ControlTerminalView.BuildScreen` 367행 뒤에서 `stage.EnableVideo(GuideVideoMode.Loop)`를 부른다. 장면 id가 `terminal.<기능>`이라 따로 id를 줄 필요는 없다.
   - 호버·정리 흐름(627-644, 618-623행)은 바꾸지 않는다. 영상이 준비되는 동안 검은 칸이 보이면 보고서에 적는다.
3. 성별: 지상 기지·광산은 `PlayerGenderPresentation.Current`를 따른다. 메인 메뉴 남자 고정(712행)은 이번 범위에서 바꾸지 않는다(아래 결정 필요 참고).
4. EditMode `GuideVideoPolicyTests.cs`에 추가한다.
   - 11개 `terminal.*` → `Video/controls-<이름>.mp4` / `-female.mp4`
   - 11개 남자·여자 파일이 StreamingAssets에 있음
   - 기존 가이드 id 경로 불변
   - 조작 방식 창 테스트(`ControlTerminalTests`, `ControlTerminalPlayModeTests`)가 코드 시연을 보다가 깨지면, B-217처럼 그 테스트에서만 `GuideVideoPolicy.Enabled = false`로 두고 끝나면 되돌린다.

### B. 녹화 준비 (사용자와 같이)
1. Unity: 이 브랜치를 열고 `Scenes/Bootstrap/Bootstrap.unity`부터 Play한다. Game 탭을 에디터 밖 독립 창으로 띄운다. 1920×1080(16:9), Scale 1x. `Low Resolution Aspect Ratios`·Stats·Gizmos는 끈다.
2. OBS(사용자): 전용 프로필 'AI Capture'에 Unity Game 창 캡처 1개(WGC, 오디오 끔)를 둔다. MCP 대상 등록 확인.
3. 에이전트: `obs_status`(`connected`·`policy_ready` true) → `obs_list_targets` → `obs_select_target(target_id)`(**승인 필요**) → `obs_screenshot`으로 Game 창만 찍히는지 확인한다.
4. 화면 정리: 디버그 터미널은 명령 뒤 닫는다. 설정·가이드 창은 닫는다. HUD는 숨길 방법이 없어 그대로 둔다. 16:9로 남기되 광부와 대상 블록이 가운데 오게 한다.

### C. 기능마다 찍기 (3~4초, 광부가 보이므로 남·여 각각)
| 기능 | 파일 `controls-` | 찍을 장면 |
|---|---|---|
| MoveLeft / MoveRight | `move-left` / `move-right` | 광산 갱도에서 왼쪽으로 / 오른쪽으로 걷기 |
| MoveUp / MoveDown | `ladder-up` / `ladder-down` | 사다리 오르기 / 내려오기 |
| Jump | `jump` | 제자리 점프 후 착지 |
| MineLeft / MineRight | `mine-left` / `mine-right` | 왼쪽 / 오른쪽 옆 블록 캐기 |
| MineUp / MineDown | `mine-up` / `mine-down` | 머리 위 / 발밑 블록 캐기 |
| MineFacing | `mine-facing` | 바라보는 쪽 블록을 Enter로 캐기 |
| MineMouse | `mine-mouse` | 마우스로 블록을 골라 클릭해 캐기(게임 커서 보이게) |

- 모두 22개(11 × 남·여)다.
1. 상태(디버그 터미널 Ctrl+`): `gender male`(먼저), 필요하면 `spawn rock` 등으로 캘 블록을 만든다. 사다리는 설치된 사다리 앞에서 찍는다.
2. 녹화: `obs_record_start(target_id, duration_seconds=8)` → 사용자 승인 → 표의 동작을 한다. 끝나면 `obs_record_stop(session_id)` → `obs_record_status(session_id)`가 `FINISHED`이고 `relative_path`가 올 때까지 기다린다.
3. 변환(ffmpeg, 소리 제거, 16:9 유지, 640×360, 30fps, H.264):
   `ffmpeg -y -ss <시작초> -t 4 -i "<storage.root>\<relative_path>" -vf "scale=640:360:flags=lanczos,fps=30" -an -c:v libx264 -pix_fmt yuv420p -crf 20 -movflags +faststart sub-terra\Assets\StreamingAssets\Video\controls-<이름>.mp4`
   - 원본이 16:9가 아니면 먼저 `crop=ih*16/9:ih:<x>:0`처럼 가운데 16:9로 자른다. HUD가 크게 들어오면 `<x>`로 광부를 가운데 둔다.
   - 루프 이음매가 튀지 않게 시작·끝 자세가 비슷한 구간을 고른다.
4. `gender female`로 1~3을 반복해 `-female.mp4`로 저장한다.
5. Unity가 만든 `.mp4.meta`도 같이 커밋한다. MKV 원본은 커밋하지 않는다.
6. 확인: `ffprobe`로 640×360, 30fps, 소리 트랙 없음, 3~4초인지 본다.

## 테스트

### Unity Test Runner
1. `Window > General > Test Runner` → **EditMode** → **Run All**. 새 실패가 없어야 한다. 기존 실패는 기준선과 비교해 보고서에 적는다.
2. **PlayMode**는 추가하거나 고친 테스트만 실행한다. 없으면 생략한다.

### 플레이어 시점
1. Play → 메인 메뉴 → **설정** → **키 조작 변경**. 조작 방식이 1번인지 본다. A, D, W, S, Space, Enter, 마우스 클릭 그림에 차례로 마우스를 올린다.
   - 오른쪽 미리보기 칸에 실제 게임 영상이 소리 없이 반복 재생되면 통과다.
   - 예전 코드 그림이 나오거나, 검은 칸이거나, 좌우·위아래가 잘리거나 늘어나면 실패다. 미리보기 아래 기능 이름이 가려져도 실패다.
2. 오른쪽 화살표로 2번, 3번으로 바꾼다. WASD와 방향키에 마우스를 올린다. 이동 키는 걷기·사다리 영상, 채굴 키는 그 방향 채굴 영상이면 통과다.
3. 키에서 마우스를 떼고, 바로 다른 키로 옮긴다. 이전 영상이 남지 않고 새 키의 영상으로 바뀌면 통과다. **선택 후 돌아가기**로 창을 닫으면 재생이 멈춰야 한다.
4. 새 게임(또는 이어하기)에서 **여자 광부**로 시작한다. 지상 기지 설정 → 키 조작 변경에서 1~3을 다시 한다. 여자 광부 영상이 나오면 통과다. 남자 광부가 나오면 실패다.
5. 광산에서 **ESC** → 설정 → 키 조작 변경에서 1~3을 다시 한다.
6. 설정에서 언어 **English** → **적용** 후 1~2를 다시 한다. 영상은 같고, 아래 기능 이름이 영어로 나오며 영상과 겹치지 않으면 통과다. 끝나면 한국어로 되돌린다.
7. 메인 메뉴 설정에서는 여자 광부를 골랐어도 남자 영상이 나온다(지금 남자 고정). 보고서에 적는다.
8. 광산에서 **G** → 게임 가이드의 기본 조작·자원·시설 탭 영상이 전과 같아야 한다.
9. 문제로 볼 것: 디버그 터미널·OBS·바탕화면이 영상에 보임, 소리 남, 첫 장면이 검거나 흐림, 키 호버음이 사라짐.

## 결정 필요 (PM)
- 메인 메뉴 설정의 조작 방식 창은 미리보기를 남자로 고정한다(`MainMenuView.cs` 712행). 이슈 확인 항목은 메인 메뉴·지상·광산에서 "모두 같다"고 한다. 메인 메뉴에서도 마지막으로 고른 성별을 따를지 PM이 정한다. 정해지기 전에는 바꾸지 않는다.

## 완료 후
- 한국어 conventional 커밋(예: `feat: 조작 방식 창 미리보기에 실제 플레이 영상 연결 (프롬프트 B-227)`, `feat: 조작 방식 미리보기 영상 22개 추가 (프롬프트 B-227)`)을 `MVP2-fix170`에 일반 push한다. PR 생성, 병합, 브랜치 삭제는 하지 않는다.
- 실수를 고쳤다면 `init/rules/lessons/YYYY-MM-DD-b227-주제.md` 하나로 기록한다.
- GitHub 이슈는 고치지 않는다.
- 결과 보고서 `work_process/MVP2/B-227-control-terminal-preview-videos-result.md`: 기준 main, 브랜치, 커밋, 바꾼 코드, 파일 22개 이름·길이·크기(ffprobe), 기능마다 찍은 장면과 쓴 디버그 명령, OBS MCP 결과 코드(상대 경로만), 메인 메뉴 성별 고정 상태, Test Runner와 위 1~9. 직접 못 본 항목은 "미검증".
- **완료 체크리스트**: [ ] `MVP2-fix170` push [ ] 커밋 해시 [ ] 컴파일 오류 없음 [ ] EditMode 전체, 새 실패 없음 [ ] 고친 PlayMode만(없으면 생략) [ ] 기능 11개 미리보기가 실제 영상 [ ] 조작 방식 1·2·3 모두 맞는 영상 [ ] 여자 광부면 여자 영상 [ ] 16:9, 잘림·늘어남 없음 [ ] 마우스를 떼거나 창을 닫으면 멈춤 [ ] 영상 없거나 실패하면 코드 시연 [ ] 기능 이름·키보드 그림·조작 방식 저장 불변 [ ] 가이드 영상 불변 [ ] 640×360·30fps·무음 [ ] MKV·정책 파일 미커밋 [ ] 새 SFX 없음 [ ] 프리팹·씬 YAML 손수정 없음 [ ] main 직접 커밋 없음 [ ] PR 안 만듦 [ ] 브랜치 삭제 안 함 [ ] #499 미수정
