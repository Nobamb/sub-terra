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

## 효과음 연결

`node tools/check-resources.mjs`는 SfxId의 명시적 숫자 ID, SfxLibraryDefaults의 SfxEntry와 파일명, Resources/SfxLibrary.asset의 슬롯을 대조한다. None(0)은 무음이며 UiBack(3)은 폐기된 예약 번호라서 연결을 요구하지 않는다. 선언되지 않은 번호는 채우지 않는다. 여러 ID가 같은 클립을 공유할 수 있다.

신규 효과음은 세 곳에 같은 ID로 등록하고 ClipRoot 아래 UI·World·Alert 폴더에 원본과 .meta를 함께 추가한다. 빌더 순서대로 .wav → .ogg → .mp3를 찾고 라이브러리의 AudioClip 파일 ID와 GUID가 해당 경로를 가리키는지 검사한다. 오류가 나면 출력된 ID와 경로를 확인하고 필요한 경우 기존 빌더로 다시 생성한다. 선언 형식이나 폴더 규칙을 바꾸면 tools/check-resources-sfx.mjs와 테스트도 함께 갱신한다.

## 실행과 한계

GitHub Actions의 Resource audit은 Assets·Packages·검사기·검사 설정·워크플로 변경 PR에서 실행된다. 기본 브랜치 반영 후 Actions에서 수동 실행하면 선택한 브랜치 전체를 엄격하게 검사한다. 번역 키와 형식 검사는 기존 Localization이 담당한다.

이 검사는 파일과 참조 관계를 확인한다. 오디오 손상, 영상 규격, Unity 임포트·Missing Script·폰트 글리프, 화면 잘림과 실제 재생은 별도 검사 항목이다. 검사기는 발견한 문제를 자동 수정하지 않는다.
