# C# 번역 누락 검사

저장소 루트에서 .NET 10 SDK로 실행합니다. Unity는 실행하지 않습니다.

```sh
# 현재 상태를 경고로만 보고
dotnet run --project tools/LocalizationSource

# 두 번째 경로에 PR 대상 브랜치가 체크아웃되어 있을 때 신규 누락 차단
dotnet run --project tools/LocalizationSource -- . ../base

# 위 명령으로 빌드한 검사기의 회귀 사례 실행
node tools/LocalizationSource/test.mjs
```

두 경로 모두 `sub-terra/Assets/_Project` 아래의 `Scripts`와 `Resources/Localization`이 필요합니다.
GitHub Actions는 PR 대상 커밋과 병합 예상 결과를 비교합니다. 수동 실행은 현황만 보고합니다.
기존 JSON 검사(`node tools/check-localization.mjs`)는 독립적으로 실행하며 한쪽 파일의 키 누락 등 기존 오류 처리 규칙을 유지합니다.

- **inline Korean** — 일반 문자열, 보간 문자열의 고정 부분, 원시 문자열 등에 한글이 있으면 파일과 줄 번호를 표시합니다. 주석·특성·Debug.Log 계열·예외 생성자는 제외합니다. 카탈로그 기본값이나 내부 문자열도 후보에 포함되므로 실제 표시 용도를 판단해 주세요.
- **missing in ko.json and en.json** — `LocalizationService.Get`과 정적 가져오기, 별칭, `new ReasonText`의 키를 두 언어 파일 모두에서 찾지 못했습니다. 문자열 상수와 상수 결합을 해석하며 데모 퀘스트 ID의 title·description·hint도 검사합니다.
- 파일 경로·검사 종류·문자열별로 기존 발견 횟수까지만 경고합니다. 줄 이동은 허용하고 복사로 늘어난 횟수는 차단합니다. 파일명을 바꾸면 새 경로에서 발견된 항목으로 처리합니다.
- 실행 중 조합되는 임의의 키, Unity 전용 전처리 조건으로 비활성화된 코드, 프리팹과 씬 데이터는 검사 범위 밖입니다.

새 문구는 언어 파일 두 곳에 같은 키로 등록하고 C#에서는 키로 조회하세요. 종료 코드는 통과 0, 신규 누락 1, 실행 오류 2입니다.
