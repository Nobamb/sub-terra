# 다국어 문구 관리

게임 문구는 [한국어 파일](../sub-terra/Assets/_Project/Resources/Localization/ko.json)과 [영어 파일](../sub-terra/Assets/_Project/Resources/Localization/en.json)의 `entries` 배열에서 관리한다. 경로와 명령은 Git 저장소 루트 기준이다.

## 번역 키 추가

1. 기존 키부터 검색한다. 같은 동작과 의미라면 기존 키를 사용한다. 새 키는 `elevator.prompt.board`처럼 기능과 용도를 구분하고, 문구만 바뀔 때는 키를 유지한다.
2. 두 파일의 `entries`에 같은 키로 항목을 하나씩 넣는다. 키 앞뒤의 공백, 빈 값, 중복 키를 피한다. 아래는 이미 등록된 예시다.

| 파일 | 배열 안의 항목 |
| --- | --- |
| `ko.json` | `{"key":"elevator.prompt.board","value":"E키를 눌러 탑승"}` |
| `en.json` | `{"key":"elevator.prompt.board","value":"Press E to Board"}` |

3. 표시 시점에 키로 조회한다. 일반 TMP 라벨은 초기화할 때 한 번 바인딩한다.

```csharp
LocalizedUiText.Bind(label, () => LocalizationService.Get("elevator.prompt.board"));
```

수량이 바뀌는 화면은 데이터가 바뀔 때와 `LocalizationService.LanguageChanged`가 발생할 때 모두 다시 그린다. 화면을 해제할 때 구독도 해제한다. 목록에는 ID 또는 키를 보관한다. 설정의 적용 전 미리보기는 `LocalizationService.PreviewLanguage(code, render)`의 콜백 안에서 조회한다. 나중에 실행되는 마우스 오버나 지연 콜백도 해당 언어로 다시 감싼다.

### 수치와 형식 인자

`quest.cargo_discard.summary`는 현재 화물, 최대 적재량, 보상 중량 순으로 값을 받는다.

```csharp
var summary = string.Format(
    LocalizationService.Get("quest.cargo_discard.summary"),
    currentWeight.ToString("0.#"),
    maxCapacity.ToString("0.#"),
    rewardWeight.ToString("0.#"));
```

번역에서 순서를 바꿔도 각 값의 번호와 서식, 사용 횟수를 유지한다. 예를 들어 `{0:N0}`의 숫자 서식도 인자의 일부다. 드론 안내의 `{action}` 같은 이름은 해당 치환 코드와 일치시킨다. `string.Format`에 문자 그대로의 중괄호를 넣을 때는 `{{`, `}}`로 쓴다.

## 영어 폴백

[LocalizationService.Get](../sub-terra/Assets/_Project/Scripts/Shared/Localization/LocalizationService.cs)은 현재 선택한 언어에서 먼저 찾는다. 미리보기 중에는 미리보기 언어가 우선이다.

| 조건 | 표시 결과 |
| --- | --- |
| 선택 언어에 값이 있음 | 해당 번역 |
| 선택 언어에 키가 없거나 값이 빈 문자열이고 영어 값이 있음 | 영어 번역 |
| 두 곳 모두 값이 없지만 로드된 언어 중 하나에 키가 등록됨 | 키 자체 |
| 어느 파일에도 키가 없음 | 호출자가 지정한 `fallback` 또는 키 자체 |

예를 들어 영어 설정에서 한국어 파일에만 있는 키는 화면에 키 그대로 나타난다. 이때 영어 파일에 같은 키와 번역을 추가한다. 공백뿐인 값은 자동 검사에서 오류로 처리한다.

## Unity 없이 검사하기

[PR #519](https://github.com/Nobamb/sub-terra/pull/519)에서 추가한 도구다. 병합 전에는 해당 PR의 `codex/issue-463-language-check` 브랜치에서, 병합 후에는 변경할 작업 브랜치에서 실행한다. Node.js가 필요하며 추가 패키지 설치는 필요 없다.

```sh
node tools/check-localization.mjs
```

성공하면 `Localization OK`와 일치한 키 수가 출력된다. 실패하면 종료 코드가 1이다. 메시지의 파일명과 키 또는 `entries` 인덱스를 찾아 수정한 뒤 같은 명령을 다시 실행한다.

| 메시지 | 수정할 곳 |
| --- | --- |
| `missing key` | 표시된 언어 파일에 누락된 항목을 추가하거나 오타를 수정한다. |
| `duplicate key` / `invalid key` | 한 파일의 중복 항목을 합치거나 빈 키와 앞뒤 공백을 정리한다. |
| `empty translation` | 해당 언어의 값을 채운다. |
| `argument mismatch` | 한·영 인자 번호, 이름, 서식, 반복 횟수를 호출부와 대조한다. |
| `malformed or unsupported placeholder` | 중괄호와 서식을 확인한다. 새 서식이 필요하면 검사기의 `signature`도 갱신한다. |

언어별로 서로 다른 인자를 쓰는 기존 문구는 `distinctArguments`에 등록된 조합과 비교한다. 예외를 변경할 때는 양쪽의 실제 호출 인자를 먼저 확인한다. 양쪽에서 동시에 삭제한 키, C#의 인자 개수, 화면 잘림은 이 검사로 찾을 수 없다.

언어 JSON, 검사 스크립트 또는 워크플로가 바뀐 PR에서는 GitHub **Checks → Localization**에서 결과를 확인한다.

## 새 언어 추가

1. Unity 프로젝트의 `Assets/_Project/Resources/Localization/`에 영어 JSON을 복사한다. 예를 들어 일본어 파일명은 `ja.json`으로 정한다. 기존 파일의 `.meta`는 복사하지 않고 Unity가 새로 생성한 `.meta`를 함께 커밋한다.
2. `language.name` 값을 `日本語`처럼 언어 자체 이름으로 바꾸고 나머지 값을 번역한다. [로더](../sub-terra/Assets/_Project/Scripts/App/UI/LocalizationFileLoader.cs)는 확장자를 뺀 파일명을 소문자로 정규화한다. 같은 언어 코드를 중복 사용하지 않는다. `language.name`이 없거나 공백이면 파일이 등록되지 않는다.
3. [설정 언어 목록](../sub-terra/Assets/_Project/Scripts/App/UI/MainMenu/SettingsSession.cs)은 한국어·영어 다음에 추가 언어를 코드 순으로 표시한다. 저장과 복원에는 언어 코드 문자열을 사용한다. `LocalizationService.Current`는 한국어 외의 코드를 영어로 분류하므로 새 언어를 구분할 때는 `CurrentCode`를 사용한다.
4. 자동 검사는 현재 `ko.json`과 `en.json`을 대조한다. 새 파일도 검사하려면 검사 스크립트의 로드 대상과 영어 기준 비교를 추가하고 언어별 인자 차이를 검토한다.
5. 해당 문자에 필요한 TMP 폰트와 대체 폰트를 확인한다. 타이틀·지상·광산에서 미리보기 → 취소, 적용 → 재시작 후 선택 유지, 번역 누락 시 영어 표시를 확인한다.

## PR에 남길 화면 확인 항목

- [ ] 한국어 → 영어 → 한국어 전환 후 해당 화면을 다시 열었을 때 제목·버튼·목록이 갱신된다.
- [ ] 가능한 경우 창을 연 채 언어를 변경해 안내, 툴팁, 수량·골드·무게 단위와 줄바꿈을 확인한다.
