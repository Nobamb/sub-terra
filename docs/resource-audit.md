# Unity 리소스 정적 검사

Node.js 22 이상과 Git을 사용한다. 저장소 루트에서 실행하며 Unity, 패키지 설치, 에셋 재생성은 필요 없다.

```sh
node --test tools/check-resources.test.mjs
node tools/check-resources.mjs
node tools/check-resources.mjs --base ../sub-terra-main
```

- 첫 명령은 메모리와 임시 Git 폴더에서 정상 입력과 고의 누락을 검사한다. 원본 에셋을 수정하지 않는다.
- 두 번째는 현재 작업 폴더 전체 검사다. 문제가 하나라도 있으면 종료 코드 1이다.
- 세 번째는 별도로 체크아웃한 기준 커밋의 저장소 루트를 받는다. PR에서는 GitHub가 만든 병합 결과와 해당 PR의 기준 SHA를 비교한다. 기준에 있던 문제는 경고, 새 문제는 실패다. 종류·경로·상세 정보가 같은 항목은 줄이 이동해도 동일하게 취급하며 같은 오류가 늘면 늘어난 건수만 실패한다.
- Git의 추적 파일과 무시되지 않은 새 파일을 읽는다. 부분 체크아웃에서는 바이너리 존재 여부를 Git 목록으로 판단한다. 검사할 텍스트의 실제 파일이 없으면 중단하므로 `.github/workflows/resources.yml`의 선택 범위를 포함해야 한다.

## 검사 범위

1. `tools/required-resources.json`은 `sub-terra/Assets/_Project/` 기준 필수 경로를 확장자별로 관리한다. 새 항목은 확장자를 뺀 상대 경로를 해당 배열에 넣는다. 같은 경로의 확장자가 바뀌면 실제 파일도 로그에 나온다.
2. `Assets`의 파일과 폴더에 대응하는 메타 파일을 확인한다. `Assets`와 저장소 내 `Packages`의 메타 파일에서 32자리 GUID와 중복 소유자를 확인한다. 대상이 사라진 일반 파일의 메타는 참조를 충족하지 않는다. Git은 빈 폴더를 저장하지 않으므로 `folderAsset: yes`인 빈 폴더 메타는 허용한다.
3. `Assets`의 씬과 프리팹, `_Project`의 asset·mat·anim·controller에서 Unity YAML 외부 참조의 GUID를 확인한다. 로그의 파일 경로와 줄, GUID, fileID로 원본을 찾는다. 기존 GUID를 보존한 원본과 메타를 복구하거나 Unity에서 올바른 대상을 다시 연결한다.
4. `_Project/Scripts`에서 한 줄에 작성된 문자열 리터럴 `Resources.Load`와 이름이 `ResourcePath`로 끝나는 문자열 상수를 검사한다. 경로는 Resources 폴더 기준이며 확장자를 쓰지 않는다. 동적 조합, 변수 추적, LoadAll, 타입·하위 에셋 fileID 검증은 포함하지 않는다.

## 예외와 관리

- 의도적인 빈 참조(fileID 0), 같은 파일 내부 참조, Unity 내장 GUID(0 16자리 뒤 e 또는 f, 0 15자리)는 외부 파일을 요구하지 않는다.
- 저장소 내 패키지는 실제 메타를 조회한다. 저장소 밖 패키지는 `tools/resource-packages.json`에 명시한 GUID만 인정한다. Unity 6000.5.4f1 내장 패키지 메타와 프로젝트의 Input System UI 모듈·기본 입력 액션 참조를 기준으로 작성했다.
- 새 외부 패키지 참조가 보고되면 사용 중인 패키지 버전과 원본 메타를 대조한다. GUID와 패키지명·파일 경로를 대응표에 추가하고 PR에 근거를 남긴다. 로컬 삭제 오류를 해당 목록으로 우회하지 않는다.
- 필수 항목을 제거하거나 대체할 때는 호출부와 변경 사유를 같이 검토한다. 기존 기준에 설정 파일이 없으면 현재 정책을 양쪽에 적용한다.

## 필수 UI 문구

저장소 루트에서 .NET 10 SDK로 `dotnet run --project tools/LocalizationSource -- --required-ui`를 실행한다. GitHub Actions에서는 기존 Localization 작업에서 같은 명령을 실행한다.

`tools/LocalizationSource/RequiredUi.cs`에서 지정한 대상과 번역 키가 실제 C# 호출에서 일치하고 한·영 파일 양쪽에 값이 있어야 한다.

| 화면 | 검사 대상 |
| --- | --- |
| 메인 메뉴 | 새 게임·설정·종료, 빈 슬롯 탐사 시작과 저장 슬롯 이어하기, 덮어쓰기·삭제 확인창 |
| 공용 설정 | 적용·취소·기본값, 연출 감소·프레임·배경음 안내 |
| 지상 기지 | 제목, 설정·탐사·종료·업그레이드·인벤토리·퀘스트·판매 버튼 |
| 광산 HUD | 전력·체력·산소 라벨, 골드·깊이·화물·인벤토리·미정산 표시 함수의 키, 가스 단계별 안내 |
| 퀘스트 | 임무·브리핑·달성 상태, 보상 제목·보상 없음·수령 안내 |

슬롯 설명, 현재 볼륨, 퀘스트별 보상 수치 등 동적 값은 비어 있어도 허용한다. 수치를 포함한 표시 함수는 번역 키를 확인하며 실제 수치 계산은 검사하지 않는다.

호출 방식이나 키를 변경하면 RequiredUi.cs의 기대값과 tools/LocalizationSource/test.mjs의 오류 재현 사례를 함께 검토한다. 실제 프리팹 연결과 화면 표시는 별도 확인이 필요하다.

## 효과음 연결

`node tools/check-resources.mjs`는 SfxId의 명시적 숫자 ID, SfxLibraryDefaults의 SfxEntry와 파일명, Resources/SfxLibrary.asset의 슬롯을 대조한다. None(0)은 무음이며 UiBack(3)은 폐기된 예약 번호라서 연결을 요구하지 않는다. 선언되지 않은 번호는 채우지 않는다. 여러 ID가 같은 클립을 공유할 수 있다.

신규 효과음은 세 곳에 같은 ID로 등록하고 ClipRoot 아래 UI·World·Alert 폴더에 원본과 .meta를 함께 추가한다. 빌더 순서대로 .wav → .ogg → .mp3를 찾고 라이브러리의 AudioClip 파일 ID와 GUID가 해당 경로를 가리키는지 검사한다. 오류가 나면 출력된 ID와 경로를 확인하고 필요한 경우 기존 빌더로 다시 생성한다. 선언 형식이나 폴더 규칙을 바꾸면 tools/check-resources-sfx.mjs와 테스트도 함께 갱신한다.

## 한·영 폰트 글리프

- `node --test tools/check-resources-font.test.mjs`로 끊긴 글리프·아틀라스 연결, 대체 폰트, 기존 경고와 신규 실패를 재현한다.
- `node tools/check-resources-font.mjs`는 한·영 언어 파일 전체를 검사하고 누락이 하나라도 있으면 실패한다. PR에서는 `--base ../baseline`으로 양쪽의 언어 파일, 번역 키, 문자, 기본 사용 폰트가 같은 누락만 경고한다.
- 출력에서 언어 파일, 번역 키, 누락 글자와 유니코드, 폰트 경로를 확인한다. 번역 문구와 폰트는 자동 수정하지 않는다.

TMP Settings의 기본 폰트를 기준으로 한국어 생존자 브리핑 세 문구는 StartBriefingNotoSansKR, 골드 추가 획득 문구는 SeoulAlrimTTF-Heavy를 먼저 검사한다. 각 폰트의 연결된 대체 폰트와 TMP 전역 대체·기본 폰트도 확인한다. 폰트는 _Project/Fonts의 .asset과 .meta로 식별한다. 화면별 전용 폰트가 바뀌면 검사기의 키 매핑도 갱신한다.

문자표의 유니코드가 저장된 글리프를 가리키고 해당 아틀라스 인덱스에 같은 에셋 안의 Texture2D가 있어야 한다. 공백·제어 문자, 지원하는 TMP 태그, 서식 인자는 제외한다. 실제 치환되는 동적 값, 텍스처의 픽셀 내용, 실행 중 생성되는 글리프와 화면 출력은 검사하지 않는다.

## 가이드 영상

Node.js 22 이상과 FFmpeg, FFprobe를 PATH에 준비한다. 임시 테스트 영상 생성에는 libx264와 lavfi가 필요하다. 부분 체크아웃에서는 StreamingAssets/Video의 guide-*.mp4와 controls-*.mp4 실파일도 받는다.

- `node --test tools/check-resources-video.test.mjs`로 정상·누락·손상·규격 오류를 재현한다.
- `node tools/check-resources-video.mjs`로 전체를 검사한다. PR에서는 `--base ../baseline`을 붙여 기준 브랜치에도 있던 문제만 경고한다.

각 브랜치의 GuideVideoPolicy.cs에 등록된 기본 조작·메커니즘·첫 탐사·시설은 960×360, 조작 단말은 640×360이다. structure는 oxygen으로 매핑한다. 기본 파일과 -female 파일 모두 필수다. 재생 시 대체 기능은 누락 예외로 쓰지 않는다. 정책에 없는 코드 시연과 인트로는 제외한다.

영상 트랙 1개, H.264 yuv420p BT.709, 30fps, 오디오 트랙 없음이 기준이다. 기존 High와 Baseline 영상을 모두 허용한다. 전체 프레임을 디코딩해 오류 및 파일에 기록된 프레임 수와의 차이를 확인한다. 영상 내용이나 원본 대비 편집 길이는 판정하지 않는다.

## 필수 Inspector 참조

Unity EditMode의 `Mvp2IntegrationAuditTests`에서 광산 통합 씬과 인메모리 누락 사례를 확인한다. 감사 결과는 씬 경로, 오브젝트 계층, 컴포넌트, 직렬화 필드를 표시한다.

통합 바인더의 필수 연결은 건설 배치, HUD, 건설 UI, 월드 스냅샷 제공자다. 스냅샷 제공자는 `IWorldSnapshotProvider`를 구현해야 한다. 드론은 직접 센서나 센서가 연결된 어댑터 중 하나면 된다. 깊이 표시와 인벤토리 패널처럼 런타임에 찾는 선택 연결은 비어 있어도 허용한다.

## Unity EditMode 집중 검사

Windows PowerShell에서 전체 체크아웃의 저장소 루트를 연다. Unity 6000.5.4f1과 활성 라이선스를 준비하고, 같은 프로젝트를 열어 둔 에디터가 있으면 닫는다. 시작 전과 종료 후 `git status --short`로 로컬 변경 상태를 확인한다.

Inspector의 신규 참조 누락 사례까지 검수할 때는 PR #548의 변경을 포함한 커밋에서 실행한다.

| 영역 | 실행 범위 |
| --- | --- |
| Inspector | `Mvp2IntegrationAuditTests`의 통합 씬 구조, Missing Script, 필수 참조와 시설 프리팹 감사 |
| 효과음 | B156의 기본 슬롯·ID 유일성·오디오 클립 로딩, B163의 실제 라이브러리 등록·클립 연결 표본 |
| 가이드 영상 | `GuideVideoPolicyTests`의 남녀 파일 존재와 대체 재생 경로 |
| 폰트 | `GameGuideFontGlyphTests`의 한·영 가이드 저장 글리프 |

아래 블록은 Unity를 한 번 실행한다. 설치 경로가 다르면 `$unityExe`를 해당 Unity.exe 경로로 바꾼다. 필터 목록은 한 인자로 전달하며 NUnit XML과 에디터 로그는 매 실행마다 새 폴더에 저장한다. [Unity Test Framework 명령행 옵션](https://docs.unity3d.com/Packages/com.unity.test-framework@1.4/manual/reference-command-line.html)

```powershell
$projectDir = (Resolve-Path -LiteralPath './sub-terra').Path
$versionLine = Get-Content -LiteralPath (Join-Path $projectDir 'ProjectSettings/ProjectVersion.txt') |
    Select-String '^m_EditorVersion: (\S+)$'
$editorVersion = $versionLine.Matches[0].Groups[1].Value
$unityExe = Join-Path $env:ProgramFiles "Unity/Hub/Editor/$editorVersion/Editor/Unity.exe"
if (!(Test-Path -LiteralPath $unityExe -PathType Leaf)) {
    throw "Unity 실행 파일을 찾을 수 없습니다. $unityExe"
}

$testFilters = @(
    'SubTerra.App.Tests.Readiness.Mvp2IntegrationAuditTests'
    'SubTerra.App.Tests.Audio.PromptB156SfxTests.Defaults_HaveAllSlotsWithUniqueIds'
    'SubTerra.App.Tests.Audio.PromptB156SfxTests.Defaults_PlayOnlyFrontPartOfClipsLongerThanTwoSeconds'
    'SubTerra.App.Tests.Audio.PromptB163SfxBRestTests.Defaults_RestSlotsNumberedFrom45_AllUiBus'
    'SubTerra.App.Tests.UI.GuideVideoPolicyTests'
    'SubTerra.App.Tests.UI.GameGuideFontGlyphTests'
)
$outputDir = Join-Path $projectDir ('Logs/qa531-' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
New-Item -ItemType Directory -Path $outputDir -ErrorAction Stop | Out-Null
$resultPath = Join-Path $outputDir 'editmode.xml'
$logPath = Join-Path $outputDir 'Editor.log'
$editorArgs = @(
    '-batchmode', '-nographics', '-runTests', '-testPlatform', 'EditMode'
    '-projectPath', ('"{0}"' -f $projectDir)
    '-testFilter', ('"{0}"' -f ($testFilters -join ';'))
    '-testResults', ('"{0}"' -f $resultPath)
    '-logFile', ('"{0}"' -f $logPath)
)

$commit = git rev-parse HEAD
$editor = Start-Process -FilePath $unityExe -ArgumentList $editorArgs -Wait -PassThru
Write-Output "commit=$commit unity=$editorVersion exit=$($editor.ExitCode) logs=$outputDir"
if (!(Test-Path -LiteralPath $resultPath -PathType Leaf)) {
    throw "결과 XML이 생성되지 않았습니다. $logPath"
}

[xml]$report = Get-Content -LiteralPath $resultPath -Raw
$run = $report.'test-run'
$cases = @($report.SelectNodes('//test-case'))
$missingFilters = @($testFilters | Where-Object {
    $filter = $_
    !($cases | Where-Object {
        $_.classname -eq $filter -or $_.fullname -eq $filter -or
        $_.fullname.StartsWith("$filter(")
    })
})
Write-Output "result=$($run.result) total=$($run.total) passed=$($run.passed) failed=$($run.failed) skipped=$($run.skipped) inconclusive=$($run.inconclusive)"
$cases | Where-Object { $_.result -ne 'Passed' } |
    Select-Object fullname, result, @{Name='message'; Expression={$_.failure.message}}
if ($missingFilters.Count) { Write-Warning "XML에 없는 필터 $($missingFilters -join ', ')" }
if ($editor.ExitCode -ne 0 -or $run.result -ne 'Passed' -or $missingFilters.Count -gt 0) {
    throw "EditMode 검사 결과를 확인하세요. $outputDir"
}
```

PR에는 실행 커밋, Unity 버전, XML의 전체·통과·실패·건너뜀·판정 불가 개수와 실패한 테스트명을 기록한다. `editmode.xml`과 `Editor.log`는 검수 자료로 첨부한다. XML이 없으면 미검증으로 표시하고 로그에서 라이선스·프로젝트 잠금·컴파일 오류를 확인한다. 건너뛴 테스트와 XML에 없는 필터도 미검증으로 적는다.

실제 플레이에서는 Inspector 연결, 효과음 체감, 영상 재생과 줄바꿈을 별도로 확인한다. PR의 Node 리소스 검사 결과와 Unity EditMode 결과를 각각 기록한다.

## 실행과 한계

GitHub Actions의 Resource audit은 Assets·Packages·검사기·검사 설정·워크플로 변경 PR에서 실행된다. 기본 브랜치 반영 후 Actions에서 수동 실행하면 선택한 브랜치 전체를 엄격하게 검사한다. 번역 키와 형식 검사는 기존 Localization이 담당한다.

오디오 파일 손상, Unity 임포트·Missing Script·실제 폰트 로딩, 화면 잘림과 실제 게임 재생은 별도 검사 항목이다. 검사기는 발견한 문제를 자동 수정하지 않는다.
