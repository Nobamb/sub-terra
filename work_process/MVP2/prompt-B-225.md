# B-225 가이드 자원·시설 탭 시설 카드 10장을 실제 게임 영상으로 (#482, Secure OBS MCP 녹화)

## 목표
게임 가이드(G) → 자원·시설 탭의 시설 카드 10장 썸네일·자세히 보기를 실제 플레이 영상으로 바꾼다. 녹화는 이 PC의 OBS를 **Secure OBS MCP**(Nobamb/secure-obs-mcp)로 조작해 에이전트가 직접 한다. 재생 코드는 B-217(#424)의 기본 조작 영상 경로를 그대로 쓰고, 시설 카드만 그 경로에 연결한다. 자원 카드(구리·철·리튬·엔진 연료·골드)와 다른 탭은 그대로다. 관련: #482, #424, B-217.

## 브랜치
1. `git fetch` 후 최신 `origin/main`에서 새 브랜치 **`MVP2-fix168`**을 만든다. 이 문서를 쓸 때 main은 `35b57678`(PR #446 병합)이고, 원격 `MVP2-fix` 마지막 번호는 167이다(2026-12-15 확인).
2. 원격에 같은 이름이 있으면 비어 있는 다음 번호를 쓰고, 그 이유를 보고서에 적는다. 브랜치는 지우지 않는다.

## 절대 규칙 (git-commit.md 11)
1. `main`에는 직접 커밋하거나 push하지 않는다. `MVP2-fix168`에만 커밋하고, 브랜치만 push한다.
2. **PR은 만들지 않는다.** PM이 PR을 열고 병합한다. 브랜치는 지우지 않는다.
3. GitHub 이슈(#482 포함)의 체크박스, 댓글, 닫기는 건드리지 않는다.
4. 새 음원, 새 `SfxId`, `SfxLibrary` 변경은 없다. 영상은 소리 없이 만든다.
5. 프리팹·씬 YAML을 손으로 고치지 않는다. Gameplay 코드가 App을 참조하지 않게 한다.
6. 화면 글자를 새로 넣으면 `init/rules/code.md` 3-7에 따라 번역 키로 넣는다. 이번 작업은 새 글자가 필요 없다.
7. OBS MCP: 대상 등록·비밀번호·OBS 설정은 에이전트가 바꾸지 않는다(사용자가 로컬에서 한다). 녹화마다 뜨는 Windows 승인창은 사용자가 승인한다. 정책 파일(`config.*.toml`)과 캡처 원본 절대 경로는 커밋하거나 이슈에 올리지 않는다.

## 현재 상태 (main `35b57678`)
**재생 코드**
- `sub-terra/Assets/_Project/Scripts/App/UI/Guide/GuideVideoPolicy.cs`
  - 25-29행: 접두어 `Video/guide-ctrl-`·`guide-mech-`·`guide-first-`, 여자 `-female`, `.mp4`.
  - 31행 `StageAspect` 8:3.
  - `Stem`(65-72행)은 조작 11·메커니즘 10·첫 탐사 5개 id만 알아서, `fac.*`이면 null을 돌려준다. 그래서 시설 카드는 영상 파일이 있어도 코드 시연만 나온다.
- `Resolve`(78-95행): 여자 → 남자 → 코드 시연. `CoverUvRect`(117-132행): 비율이 다르면 가운데 기준으로 잘라 채움. 카드는 첫 프레임 정지 그림, 자세히 보기는 무음 루프(`GuideVideoSurface.cs`).
- 시설 카드도 영상 칸은 이미 켜져 있다.
  카드 `GameGuideCardView.cs` 240행 `EnableVideo(Thumbnail)`, 자세히 보기 `GameGuidePopupView.Detail.cs` 49행 `EnableVideo(Loop)`. `GameGuideStageView.cs` 195행이 시연 id(= 카드 id `fac.storage` 등, `GameGuideCatalog.cs` 155-158행)로 `Resolve`를 부른다. **결론: `GuideVideoPolicy`에 시설 id만 추가하면 연결된다.**
- 기존 영상 형식(`guide-ctrl-build.mp4` 실측): 960×360, H.264, 30fps, 약 4.2초, 소리 없음.

**시설 카드 10장** (`GameGuideCatalog.cs`, 시연은 `GuideDemoLibrary.cs` 70-79행)

| 카드 id (행) | 파일 이름 | 광부 | 2~4초에 보일 장면 |
|---|---|---|---|
| `fac.storage` (373) | `guide-fac-storage` | 남·여 | 보관함으로 걸어가 E → 보관 창이 열리고 광물을 넣음 |
| `fac.charger` (382) | `guide-fac-charger` | 남·여 | 충전기 앞 E → 충전 연출, 전력 회복 |
| `fac.clinic` (389) | `guide-fac-clinic` | 남·여 | 보건소 앞 E → 하트가 떠오르며 체력 회복 |
| `fac.settlement` (396) | `guide-fac-settlement` | 남·여 | 자원 정산기 앞 E → 정산 창, 판매 |
| `fac.core` (403) | `guide-fac-core` | 남·여 | 전진기지 앞 E → 상호작용 창 또는 전력 연결 연출 |
| `fac.ladder` (409) | `guide-fac-ladder` | 남·여 | 설치된 사다리를 W로 오르고 S로 내려옴 |
| `fac.support` (414) | `guide-fac-support` | 남자만 | 완충판 설치(B) 장면, 또는 완충판 위로 떨어져 피해가 줄어드는 장면 |
| `fac.light` (419) | `guide-fac-light` | 남자만 | 어두운 갱도에서 조명 설치(B) → 주변이 밝아짐 |
| `fac.portal` (424) | `guide-fac-portal` | 남·여 | 긴급 탈출 포탈 앞 E → 포탈 창, 이동 |
| `fac.elevator` (432) | `guide-fac-elevator` | 남·여 | 엘리베이터에 타서 E → 문이 닫히고 이동 |

- 실제 파일은 `<이름>.mp4`, 여자는 `<이름>-female.mp4`. 모두 18개(남 10 + 여 8)다.
- 조명·완충판은 코드 시연에 광부가 없어서(`GuideDemoLibrary.cs` 75행 `withPlayer:false`, 79행) 남자 파일 하나만 둔다. 여자는 남자 파일로 넘어간다.

**디버그 터미널(Ctrl+`, 에디터·개발 빌드)** — main에 있는 명령
- `DeveloperDebugCommandRegistry.cs` 319-372행: `gold <n>`, `energy <n|full>`, `hp <n|full>`, `copper|iron|lithium|engine_fuel <n>`(화물), `questclear`, `help`.
- `DeveloperDebugAdvancedCommands.cs` 25-66행: `upgrade`, `deepunlock`, `initmine`, `timer`, `O2 <n>`, `minecost`, `minepayment`.
- `gender <male|female>`(`DeveloperDebugGenderCommands.cs` 23행), `idlefx now <light|charger|clinic|storage|settlement|outpost>`(`DeveloperDebugFacilityIdleCommands.cs` 18행), `falling <m> [cushion]`(`DeveloperDebugCollapseCommands.cs` 31행), `spawn <타일>`(`DeveloperDebugSpawnCommands.cs` 78행).
- 순간이동·HUD 숨김·무료 건설 명령은 없다. 건설 재료는 `gold`와 화물 명령으로 채운다.

**Secure OBS MCP** (github.com/Nobamb/secure-obs-mcp `c182ea8`, `docs/reference/API.md`)
- 도구: `obs_status`, `obs_list_targets`, `obs_select_target(target_id)`, `obs_screenshot(target_id, width?)`, `obs_record_start(target_id, duration_seconds?)`, `obs_record_status(session_id?)`, `obs_record_pause`, `obs_record_resume`, `obs_record_stop(session_id)`.
- 제약: 창 캡처 1개만, OBS 필터·자르기 불가(정책 위반). 출력은 **MKV**(전용 프로필, 무음), 저장 폴더는 정책 `storage.root\recordings` 고정, 결과는 `relative_path`로 받는다. 녹화 시작마다 Windows 승인창. 다른 클라이언트가 쓰는 중이면 `BUSY`.

## 할 일
### A. 코드 (작게)
1. `GuideVideoPolicy`에 다음을 추가한다:
   - `FacilityPrefix = "Video/guide-fac-"`
   - `FacilityIds`(위 10개)
   - `Stem`에서 `fac.<이름>` → `Video/guide-fac-<이름>`
   - 기존 세 목록과 규칙(여자 → 남자 → 코드 시연)은 그대로다. id 목록은 이 한 곳에만 둔다.
2. 다른 클래스는 고치지 않는다(영상 칸은 이미 켜져 있다). 자원 카드 `res.*`는 계속 null이어야 한다.
3. EditMode `GuideVideoPolicyTests.cs`에 추가한다:
   - `FacilityIds` 10개
   - `fac.storage` → `Video/guide-fac-storage.mp4` / `-female.mp4`
   - `res.copper`는 여전히 false(36행 유지)
   - 시설 남자 파일 10개가 StreamingAssets에 있음. 여자는 표의 8개만 검사한다.
   - 154-164행 기존 검사는 그대로 둔다.
4. 시설 카드의 코드 시연을 검사하던 테스트(예: PlayMode `PromptB140GameGuidePlayModeTests.cs` 498·504·644·649행)가 영상 때문에 깨지면, B-217처럼 그 테스트에서만 `GuideVideoPolicy.Enabled = false`로 두고 끝나면 되돌린다. 그 고친 테스트만 PlayMode로 돌린다.

### B. 녹화 준비 (사용자와 같이)
1. Unity: 이 브랜치를 열고 `Scenes/Bootstrap/Bootstrap.unity`부터 Play할 수 있게 둔다. Game 탭을 끌어 에디터 밖 독립 창으로 띄운다.
   - 해상도는 1920×1080(16:9), Scale 1x.
   - 시작 전 `Low Resolution Aspect Ratios`·Stats·Gizmos는 끈다.
2. OBS(사용자): 전용 프로필 'AI Capture'의 장면에 Unity Game 창 캡처 1개(WGC, 오디오 끔)를 둔다. MCP 대상 등록이 돼 있는지 확인한다.
3. 에이전트:
   - `obs_status` → `connected`·`policy_ready`가 true인지 본다.
   - `obs_list_targets`로 Unity Game 대상 id를 확인하고, `obs_select_target`으로 고른다(승인 필요).
   - `obs_screenshot`으로 Game 창만 찍히는지 한 번 확인한다.
4. 녹화 중 화면 정리:
   - 디버그 터미널은 명령을 친 뒤 반드시 닫는다.
   - 가이드·설정 창은 닫는다.
   - HUD는 숨길 방법이 없어 그대로 둔다. 8:3으로 자를 때 시설과 광부가 가운데 오도록 한다.

### C. 카드마다 찍기 (위 표 순서)
1. 상태 만들기(디버그 터미널): `gender male`(남자 먼저), 설치 재료 `gold 5000`·`copper 30`·`iron 30`·`lithium 10`, 충전기 `energy 10`, 보건소 `hp 30`, 정산기 `copper 10`, 완충판 `falling 6m cushion`, 주기 연출 `idlefx now <종류>`. 시설이 없으면 B 건설 창에서 설치한다.
2. 녹화: `obs_record_start(target_id, duration_seconds=8)` → 사용자가 승인 → 표의 장면을 실제로 플레이한다.
   - 썸네일은 첫 프레임이므로, 시작 순간에 시설과 광부가 이미 잘 보이게 선다.
   - 끝나면 `obs_record_stop(session_id)`을 부른다. `obs_record_status(session_id)`가 `FINISHED`이고 `relative_path`가 올 때까지 기다린다.
3. 변환(ffmpeg, 소리 제거, 8:3, 960×360, 30fps, 3~4초):
   `ffmpeg -y -ss <시작초> -t 4 -i "<storage.root>\<relative_path>" -vf "crop=iw:trunc(iw*3/16)*2:0:<y>,scale=960:360:flags=lanczos,fps=30" -an -c:v libx264 -pix_fmt yuv420p -crf 20 -movflags +faststart sub-terra\Assets\StreamingAssets\Video\guide-fac-<이름>.mp4`
   - `<y>`는 시설이 가운데 오는 세로 위치다(가운데면 `(ih-oh)/2`).
   - 루프 이음매가 튀지 않게 시작·끝 자세가 비슷한 구간을 고른다.
4. 남·여 카드는 `gender female`로 바꿔 1~3을 반복하고 `-female.mp4`로 저장한다.
5. Unity가 만든 `.meta`도 같이 커밋한다(B-217 영상과 같은 DefaultImporter). MKV 원본은 커밋하지 않는다.

## 테스트

### Unity Test Runner
1. `Window > General > Test Runner` → **EditMode** → **Run All**. 새 테스트 포함 새 실패가 없어야 한다. 기존 실패는 기준선과 비교해 보고서에 적는다.
2. **PlayMode**는 추가하거나 고친 테스트만 실행한다. 없으면 생략한다.

### 플레이어 시점
1. Play → 새 게임 → 남자 광부 → 지상 기지에서 **G** → **자원·시설** 탭으로 간다.
   - 시설 카드 10장의 썸네일이 코드 그림이 아니라 실제 게임 화면이어야 한다. 예전 코드 그림이 보이는 카드는 파일 이름이 틀린 것이다.
   - 영상이 늘어나 보이거나 위아래·양옆에 검은 띠가 있으면 실패다.
2. 각 카드를 눌러 자세히 보기를 연다.
   - 영상이 소리 없이 끊김 없이 반복되고, 그 시설을 쓰는 장면이어야 한다.
   - 다른 카드를 누르거나 탭을 바꾸거나 G로 닫으면 재생이 멈춰야 한다.
3. ESC로 나가 새 게임에서 여자 광부를 고르고 1~2를 다시 한다(또는 디버그 `gender female` 뒤 가이드를 다시 연다).
   - 표의 8장은 여자 광부, 조명·완충판은 남자 영상 그대로면 통과다.
4. 설정에서 언어 **English** → **적용** → 같은 탭을 연다. 영상 비율이 같고, 카드 글자가 영상 위에 겹치지 않아야 한다. 끝나면 한국어로 되돌린다.
5. 자원 카드 5장과 기본 조작·핵심 메커니즘 탭이 전과 같아야 한다.
6. 문제로 볼 것: 디버그 터미널·OBS·바탕화면이 영상에 보임, 소리가 남, 첫 장면이 검거나 흐림, 시설이 화면 밖으로 잘림.

## 완료 후
- 한국어 conventional 커밋(예: `feat: 가이드 시설 카드 영상 경로 연결 (프롬프트 B-225)`, `feat: 가이드 시설 영상 18개 추가 (프롬프트 B-225)`)을 `MVP2-fix168`에 일반 push한다. PR 생성, 병합, 브랜치 삭제는 하지 않는다.
- 실수를 고쳤다면 `init/rules/lessons/YYYY-MM-DD-b225-주제.md` 하나로 기록한다.
- GitHub 이슈는 고치지 않는다.
- 결과 보고서 `work_process/MVP2/B-225-guide-facility-videos-result.md`: 기준 main, 브랜치, 커밋, 파일 18개 이름·길이·크기(ffprobe), 카드마다 찍은 장면과 쓴 디버그 명령, OBS MCP 결과 코드(경로는 상대 경로만), 자른 위치(`<y>`), Test Runner와 위 1~6. 직접 못 본 항목은 "미검증".
- **완료 체크리스트**: [ ] `MVP2-fix168` push [ ] 커밋 해시 [ ] 컴파일 오류 없음 [ ] EditMode 전체, 새 실패 없음 [ ] 고친 PlayMode만(없으면 생략) [ ] `GuideVideoPolicy`만 고침 [ ] 시설 10장 썸네일·루프가 실제 영상 [ ] 여자 8장, 조명·완충판은 남자 영상 [ ] 960×360·30fps·무음·3~4초 [ ] 자원 카드·다른 탭 불변 [ ] MKV·정책 파일 미커밋 [ ] 새 SFX 없음 [ ] 프리팹·씬 YAML 손수정 없음 [ ] main 직접 커밋 없음 [ ] PR 안 만듦 [ ] 브랜치 삭제 안 함 [ ] #482 미수정
