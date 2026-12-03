# B-217 가이드 조작법 탭 플레이 영상 — 결과

- 기준 main: `2f720e6d` (문서의 `c22a902` 이후 최신 origin/main)
- 브랜치: `MVP2-fix161` (원격에 같은 이름 없음)
- 커밋·push: 사용자 승인 후 `MVP2-fix161`에 진행 (PR 없음)

## 한 일
1. 코드 경로(이전 세션): 조작 카드 11장이 `StreamingAssets/Video/guide-ctrl-<id>[-female].mp4`를 쓰고, 없으면 그 카드만 코드 시연.
2. **실제 플레이 영상 22개 녹화·삽입**(이번 세션): 남자 11 + 여자 11, `sub-terra/Assets/StreamingAssets/Video/`.
3. 테스트 정리: `GuideVideoPolicy.Enabled` 스위치 추가, 영상 유무에 흔들리던 B140 테스트 1개 수정, 정책 테스트 2개 추가.

## 바꾼 파일
- 신규 `Scripts/App/UI/Guide/GuideVideoPolicy.cs` — 파일 이름 규칙, 성별 선택·폴백(인트로 `NewGameIntroPolicy.ResolveVideoRelativePath` 재사용), 8:3 가운데 자르기 uvRect, 텍스처 크기, `Enabled` 스위치(기본 true).
- 신규 `Scripts/App/UI/Guide/GuideVideoSurface.cs` — 무대 위 영상 면. VideoPlayer·RenderTexture 수명 관리.
- 수정 `GameGuideStageView.cs` — `EnableVideo(mode)`, 영상이 있으면 코드 시연 층·키캡을 만들지 않음, 실패하면 그 카드만 코드 시연.
- 수정 `GameGuideCardView.cs`(썸네일 모드), `GameGuidePopupView.Detail.cs`(루프 모드) — 각 1줄.
- 신규 `Tests/EditMode/App/UI/GuideVideoPolicyTests.cs` — 16개(파일명, 폴백, 자르기, 텍스처 크기, 22개 파일 존재, 스위치).
- 수정 `Tests/EditMode/App/UI/PromptB140GameGuideTests.cs` — `Popup_DemoStopsWhenCardChangesAndRestartsForNewClip`가 코드 시연 시계를 보므로 이 테스트 안에서만 영상을 끈다.
- 신규 영상 22개 + `.meta` 22개: `StreamingAssets/Video/guide-ctrl-{move,ladder,elevator,interact,mine,build,inventory,drone,minimap,clock,guide}[-female].mp4` (합계 약 6.3MB)
- 신규 교훈 `init/rules/lessons/2026-12-03-b217-injected-input-unfocused-editor.md`
- 미리보기 `work_process/MVP2/B-217-guide-ctrl-video-preview/` (썸네일 모음 남/여, 게임 안 가이드 화면 남/여)
- 프리팹·씬 YAML, `GuideDemoLibrary`, 메커니즘·자원 탭, `ControlTerminalView`, SFX, ProjectSettings는 건드리지 않음.

## 영상 사양·내용
- 960×360(8:3), 30fps, H.264 High yuv420p, CRF 22, **무음 트랙 없음**, bt709 태그(h264_metadata로 기록, ffprobe 확인). 길이 3.3~4.7초.
- 언어는 기본값인 **한국어**로 찍었다(영어로 바꿔도 영상 속 글자는 한국어). 카드 썸네일 = 영상 첫 프레임.

| id | 장면 | 썸네일(첫 프레임) |
|---|---|---|
| move | 오른쪽 달리기 → 달리며 점프 → 왼쪽으로 돌아옴(루프 이음) | 달리는 중 |
| ladder | 사다리로 걸어가 W로 끝까지 오르고 S로 내려와 왼쪽으로 빠짐(카메라가 플레이어를 따라감) | 사다리 앞 |
| elevator | 엘리베이터로 들어가 "E키를 눌러 귀환" 표시 → E → 문 닫히고 상승 | 엘리베이터 옆 |
| interact | 보관함으로 걸어가 이름 말풍선 → E → 보관함 창(창이 열리면 화면을 넓혀 보여 줌) | 보관함 + 말풍선 |
| mine | Enter로 앞 아래 블록 채굴(진행 %·구리 +1) → 마우스(드릴 커서)로 왼쪽 아래 블록 채굴 | 채굴 57% |
| build | (재녹화) 초록 미리보기 → C로 그 칸에 설치 → 레일 닫힘 → 레일 열림 → 보관함 선택 → 미리보기 이동(루프 이음) | 초록 미리보기 + 설치 가능 카드 |
| inventory | I 창 열림 → 닫힘 → 다시 열림 | 창 열림 |
| drone | Tab Digger-Bot 창 열림 → 닫힘 → 다시 열림 | 창 열림 |
| minimap | M 가로형 → 작은 정사각형 → 닫힘 → 가로형 | 가로형 |
| clock | 상단 시계 보임 → T 숨김 → T 다시 보임 | 시계 보임 |
| guide | (재녹화) 조작 이름·플레이 영상이 보이는 새 가이드 열림 → G 닫힘(책 연출) → G 다시 열림 | 새 가이드 화면 |

## 녹화 방법 (OBS 대신)
- OBS는 켜져 있었지만 등록 대상이 `TARGET_CHANGED`(장면·소스가 등록 때와 다름)라 `secure-obs`로 시작할 수 없었다. 그래서 **에디터 Play 안에서 직접 찍었다.**
- 새 게임(슬롯 3, 남/여) → 광산 → 키·마우스를 Input System에 주입해 실제로 조작 → `Time.captureDeltaTime = 1/30`에서 매 프레임 `ScreenCapture`(1920×1080 PNG) → 카드마다 8:3으로 잘라(필요하면 프레임별 이동·확대) ffmpeg로 인코딩.
- 시설(보관함·사다리)도 게임 안에서 B → 클릭 → C로 실제 설치했다. 재료만 인벤토리에 넣었고, 여자 편은 채굴 퀘스트 완료 팝업이 끼지 않게 디버그로 퀘스트 2단계를 넘겼다.
- 녹화 중에만 Digger-Bot 말풍선 캔버스를 끄고(영상에 겹침), 입력 포커스 설정(메모리 값)을 잠시 바꿨다가 되돌렸다.
- 슬롯 3 세이브는 시작 전에 백업하고 끝난 뒤 원본으로 되돌렸다(바이트 일치 확인). 슬롯 1·2는 건드리지 않았다.

## 확인한 것 (에디터 Play, 실제 영상 22개)
- 기본 조작 탭 11장 모두 `Poster`(첫 프레임 정지), 카드 VideoPlayer는 모두 해제(`player=False`), 첫 탐사 카드·메커니즘은 코드 시연 그대로.
- 자세히 보기(좌우 이동): `guide-ctrl-move.mp4` 재생, 루프(시간 3.37 → 1.13으로 되감김), `audio=None`, `UnscaledGameTime`, `timeScale=0`에서도 재생. 씬 전체 VideoPlayer 1개.
- 8:3 영상이라 uvRect = (0,0,1,1), 늘림·레터박스 없음. 키캡은 영상 위에 없고 카드 아래·제목 옆 키 표시만 있음.
- 가이드가 열린 채 성별을 Female로 바꾸면 11장 썸네일과 자세히 보기가 모두 `-female.mp4`로 바뀜.
- Console 빨간 오류 0건. (bt709 태그를 넣기 전엔 "Color primaries 0 is unknown" 경고가 있었고, 태그를 넣은 파일로 교체함 — 교체 후 재생 경고 재확인은 **미검증**)

## EditMode
- 전체 3129개: **3092 통과 / 36 실패 / 1 건너뜀**.
- 같은 코드에서 영상을 끈(`Enabled=false`) 기준선은 38 실패이고, 최종 36개는 모두 그 기준선 안에 있다(새 실패 0). 기준선 실패는 디버그 터미널·건설 패널·HUD 레이아웃·폰트 글리프 등 B-217과 무관한 기존 실패다.
- Play 직후(스크립트 리로드 전) 돌린 회차에서는 폰트 글리프 테스트 3개가 추가로 실패했으나 리로드 뒤 회차에서는 통과(메모의 "Play 후 정적 상태 오염"과 같은 현상).
- PlayMode 스위트: **미검증**.

## 미검증
1. **독립 빌드(Windows)에서 재생** — 빌드를 만들어 돌려 보지 않았다. 인트로와 같은 `VideoSource.Url` + `Application.streamingAssetsPath` 경로라 같은 방식으로 복사·재생될 것으로 보지만 확인 필요.
2. 설정 창에서 "줄인 움직임" 실제 토글 후 재생(코드상 영상 쪽은 ReduceMotion을 보지 않음).
3. 여자 이어하기 흐름, 영어 설정에서의 실제 화면.
4. bt709 태그 교체 후 Console 경고가 사라졌는지.
5. PlayMode 테스트.

## 사용자 테스트 가이드
1. Bootstrap에서 Play → **새 게임**(남자) → 광산 → G.
2. 기본 조작 탭: 11장 썸네일이 실제 게임 화면(정지)인지, 카드를 누르면 오른쪽 자세히 보기가 소리 없이 반복 재생되는지.
3. 자세히 보기를 다른 카드로 바꾸기 / 핵심 메커니즘 탭으로 바꾸기 / G로 닫기 → 다시 열면 정상인지.
4. 여자로 새 게임 → 같은 화면에서 여자 광부 영상인지.
5. 독립 빌드에서 2번 반복.

## 영상 교체·추가 방법
- 파일을 `sub-terra/Assets/StreamingAssets/Video/`에 같은 이름으로 덮어쓴다. 권장 960×360 이상 8:3, H.264, 무음, 3~4초, bt709 태그.
- 여자 파일만 지우면 남자 영상으로, 둘 다 지우면 그 카드만 코드 시연으로 돌아간다.

---

# 추가 수정 (같은 날, 사용자 피드백)

| 요청 | 원인 | 고친 내용 |
|---|---|---|
| 채굴 썸네일이 안 나옴 | `frameReady` 신호가 텍스처에 그림이 그려지기 전에 올 수 있는데, 그때 바로 VideoPlayer를 놓아 검은 그림이 남음(채굴 영상은 12/12회) | `GuideVideoSurface`: 텍스처에 그림이 실제로 들어온 뒤(`HasPicture`) 정지·해제. 영상 파일은 그대로 |
| 시설이 다른 위치에 설치됨 | C가 미리보기를 무시하고 플레이어와 가장 가까운 칸(발밑)에 설치(B-71 규칙) | `GameplayBuildingPlacementBridge`: 설치 가능한(초록) 미리보기 칸이 있으면 그 칸에 설치. 초록 미리보기가 없거나 커서가 UI 위면 B-71대로 가까운 칸 |
| 카드에 조작 이름이 없음 | 이름 칸 높이 32 < 24pt 줄 높이 34.76 → TMP Ellipsis가 글자를 통째로 지움 | `GameGuideCardView`: 이름 칸 y 8·높이 36. 한국어·영어 이름 모두 표시(핵심 메커니즘 탭 카드 이름도 같이 돌아옴) |
| 가이드 열기 영상이 옛 썸네일 | 영상 녹화 전 화면이 찍힘 | 위 수정이 끝난 뒤 남녀 다시 녹화 |

- 가이드 '시설 건설 > 설치' 설명 문구를 새 C 동작에 맞게 한국어·영어로 고침(`GameGuideCatalog`).
- 다시 녹화한 영상 4개: `guide-ctrl-build[-female].mp4`, `guide-ctrl-guide[-female].mp4`. 가이드 영상 안의 자세히 보기 재생 속도는 녹화 속도에 맞춰 1배로 맞춤.

## 확인한 것
- 썸네일: 11종 × 13회(남녀 번갈아) 다시 불러와 검은 그림 **0/143**, 실패 0 (수정 전 채굴 12/12 검정).
- 건설(실제 키 입력): 미리보기 칸 (2.5, -0.5) → 설치 (2.5, -0.5), 남녀 모두. 커서가 블록 위(설치 불가)일 때 C → 플레이어 칸 (-1.5, -0.5).
- 조작 이름: 게임 안에서 한국어·영어 화면 확인, 영어 11개 모두 잘림 없음. `ingame-guide-fix-ko-en.png`
- Console: 수정 후 Play에서 빨간 오류 0건, 영상 색 경고 0건(앞 미검증 4번 해소).
- EditMode: 3095 통과 / 36 실패 / 1 건너뜀. 실패 36개는 수정 전과 같은 목록(새 실패 0). 새 테스트 3개 통과.
- 세이브: 슬롯 1~3 모두 시작 전과 바이트 일치.

## 미검증
- PlayMode 스위트(전체 17분 이상, 증거 그림을 다시 씀). 새 테스트 `PromptB217_CPlacesAtVisiblePreviewCellInsteadOfPlayerCell`은 컴파일만 확인.
- 독립 빌드 재생, 여자 이어하기, 설정 창의 줄인 움직임.
