# B-218 낡은 테스트 기대값 수정 결과

- 기준 main 커밋 `11905aa163d4f53d5d8a1357f8d04a2111ce83e6`
- 작업 브랜치 `MVP2-fix162`. 기준 main 위에 B-218 문서 커밋 `f508a9a4`가 이미 있어 같은 브랜치를 사용했다.
- 테스트 수정 커밋 `8a3ccec0f1d8b6eb8f485ca0e14297b1ee75b092`
- 원격 대상 `origin/MVP2-fix162`

## 바꾼 테스트

경로는 `sub-terra/Assets/_Project/Tests/` 기준이다.

| 파일 | 수정 위치 | 변경 |
| --- | --- | --- |
| `EditMode/App/UI/MineResetSurfaceBaseTests.cs` | 34, 238행 | 초기화 버튼 y를 `-415 ± 0.5`로, 초기화 설명을 `채굴한 타일 · 지하 시설 · 가스`로 갱신 |
| `EditMode/App/UI/PromptB136ResourceSellTests.cs` | 27–39, 551행 | 판매 팝업의 `판매 · +130G` 검사를 한국어로 실행 |
| `EditMode/App/Run/RunFailureServiceTests.cs` | 18–29행 | 가스 중독·체력 소진·빈 화물 표시 검사를 한국어로 실행 |
| `EditMode/App/Debug/PromptB193DebugCommandTests.cs` | 237–238행 | 설정한 비율을 적용한 뒤 정수로 반올림해 비교 |
| `EditMode/App/Progression/ProgressionServiceTests.cs` | 372–385행 | 한국어에서 정산기 설명을 현재 카탈로그 문구로 검사 |
| `EditMode/App/UI/GameGuidePanelTests.cs` | 60–81행 | 한국어에서 산소 카드와 착지 위험 카드 제목을 각각 검사 |
| `PlayMode/Integration/Economy/PromptB136ResourceSellPlayModeTests.cs` | 45–58, 392, 399, 536–537행 | 판매·희귀품 안내 검사의 언어 고정. 정산 안내는 `자원 정산기`를 검사 |
| `PlayMode/Integration/Bootstrap/PromptB140GameGuidePlayModeTests.cs` | 31–43행 | 구리 가격·무게·시설 전력 문구를 한국어로 검사 |
| `PlayMode/Integration/RunFailure/RunFailureRuntimePlayModeTests.cs` | 21–32행 | 가스 중독 팝업 제목을 한국어로 검사 |
| `PlayMode/Gameplay/PlayerCushionPadPlayModeTests.cs` | 102–105행 | 10% 피해를 `MidpointRounding.AwayFromZero`로 반올림해 정확한 정수로 비교 |

한국어 문구 검사는 `LocalizationService.SetLanguage(GameLanguage.Korean)`을 사용한다. 이전 언어는 `TearDown` 또는 `finally`에서 복원한다. 지상 기지 씬은 저장된 언어를 다시 적용하므로 판매 테스트는 씬 로드 직후 한국어를 다시 설정한다.

착지 PlayMode에서 실측한 일반 피해는 **14**, 완충판 피해는 **1**이다. 테스트 기대값도 **1**이었다. QA 기록의 **4.25 → 4**는 10m 낙하에 화물 배율 1.7과 완충판 비율 0.25를 적용한 B-193 EditMode 사례다. 해당 검사도 실측과 일치하는 정수 **4**를 기대한다. 제품의 기본 비율 0.1과 `ScaleDamage`는 그대로다.

## Unity 6000.5.4f1 검증

| 실행 | 통과 | 실패 | 건너뜀 | 판정 불가 |
| --- | ---: | ---: | ---: | ---: |
| EditMode 전체, 첫 실행 | 3,102 | 35 | 1 | 0 |
| EditMode 전체, 최종 실행 | 3,103 | 34 | 1 | 0 |
| B-218 지정 PlayMode 7개 | 7 | 0 | 0 | 0 |
| 메인 메뉴 호버 검사 단독 재실행 | 1 | 0 | 0 | 0 |

- B-218 수정 대상과 기존 PhaseF·B-199 완충판 검사가 모두 통과했다. 수정한 테스트 어셈블리가 다시 컴파일됐고 C# 컴파일 오류는 없었다.
- EditMode 전체는 실패 34개가 남았다. 이 중 33개가 첫 실행에서도 실패했다. 예로 디버그 터미널의 후보 순서, 통합 씬 검사, 글꼴 글리프와 건설·HUD 레이아웃이 있다. 나머지 1개는 `PromptB150MainMenuTests.DeleteButton_Hover_FadesInWhiteTrashIcon`이며 단독 재실행에서 통과했다.
- 결과 XML과 Editor 검증 출력은 로컬 `sub-terra/Builds/B218/`에 있다. 최종 전체 결과는 `editmode-final/EditMode-results.xml`, 선택 실행 결과는 `playmode/PlayMode-results.xml`이다.
- 전체 실행이 자동으로 바꾼 프리팹·씬·폰트·프로젝트 설정·증거 이미지는 실행 전 상태로 복원했다. 테스트와 교훈 외 제품 변경은 커밋에 없다. 새 SFX나 Gameplay → App 참조는 없다.
- 교훈 기록은 `init/rules/lessons/2026-12-05-b218-stale-test-expectations.md`다.

## 미검증

- 영어로 설정한 세션에서 별도로 실행하는 검증은 남아 있다. 영어 설정을 적용한 뒤 Test Runner에서 지정 PlayMode 7개를 선택 실행하고, 판매·가이드·가스 제목 검사가 통과하는지 확인한 다음 이전 언어를 복원하면 된다.
- 수동 플레이와 화면 확인은 B-218의 검증 범위에서 제외했다.
