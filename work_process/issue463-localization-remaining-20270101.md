# #463 언어 파일 전환 잔여 범위

2027-01-01 · 검토 기준 `origin/main` `479b8045`. 범위를 확인했고 게임 코드·번역 파일은 변경하지 않았다.

## 이미 반영된 항목

| 이슈의 요청 | 현재 동작 |
| --- | --- |
| 언어별 파일과 키 조회 | [LocalizationFileLoader](../sub-terra/Assets/_Project/Scripts/App/UI/LocalizationFileLoader.cs)가 Resources의 언어 파일을 읽는다. `ko.json`·`en.json`의 키 1,280개가 일치한다. |
| 설정에서 고정 인덱스 제거 | 타이틀·지상 설정은 [SettingsPanelBindings](../sub-terra/Assets/_Project/Scripts/App/UI/MainMenu/SettingsPanelBindings.cs)와 [LanguageOptionLabels](../sub-terra/Assets/_Project/Scripts/App/UI/MainMenu/SettingsSession.cs)를 공유한다. `language.name`이 있는 파일이 언어 목록에 추가되고 선택을 언어 코드로 저장한다. |
| 영어 폴백 | [LocalizationService.Get](../sub-terra/Assets/_Project/Scripts/Shared/Localization/LocalizationService.cs)은 선택 언어에서 찾을 수 없으면 영어를 조회한다. 키가 한 언어 파일에 등록돼 있고 영어에도 값이 없으면 키를 표시한다. 파일에 없는 키에는 호출자가 준 기본값이 남아 있다. |
| 퀘스트 본문 키 | [DemoObjectiveDefinition](../sub-terra/Assets/_Project/Scripts/App/Tutorial/DemoObjectiveDefinition.cs)이 목표별 제목·설명·힌트를 키로 조회한다. 소스 검사에 이 세 키가 포함된다. |
| 기존 데모 번역 | #411은 닫혔다. 지상 출발 실패 이유와 건설 이동 실패 등 기존 예시는 현재 키 조회 경로가 있다. [#411](https://github.com/Nobamb/sub-terra/issues/411) · [탐사 흐름](../sub-terra/Assets/_Project/Scripts/App/Save/RunLifecycleService.cs) · [시설 배치 안내](../sub-terra/Assets/_Project/Scripts/App/Integration/GameplayBuildingPlacementBridge.cs) |

## 남은 작업

| 우선순위 | 범위 | 확인된 근거와 완료 기준 |
| --- | --- | --- |
| 1 | 언어 코드로 화면 갱신 여부 판정 | `LocalizationService.Current`는 한국어 외 코드를 모두 `GameLanguage.English`로 반환한다. [MainMenuBinder](../sub-terra/Assets/_Project/Scripts/App/UI/MainMenu/MainMenuBinder.cs)는 설정 적용 전후를 이 열거형으로 비교하고, [가이드 팝업](../sub-terra/Assets/_Project/Scripts/App/UI/Guide/GameGuidePopupView.cs)과 [상세 갱신](../sub-terra/Assets/_Project/Scripts/App/UI/Guide/GameGuidePopupView.Detail.cs)도 같은 열거형으로 렌더 언어를 기억한다. 추가 언어와 영어 사이에서 코드가 바뀔 때도 메뉴와 가이드 카드가 갱신되도록 변경하고, 창을 닫는 중 다시 여는 경우까지 회귀 검사한다. |
| 2 | 아이템·시설 이름과 남은 이진 언어 분기 | [ItemDisplayNames](../sub-terra/Assets/_Project/Scripts/App/Core/Data/ItemDisplayNames.cs)의 `Text` 호환 경로와 한국어 카탈로그 이름, [GuideData](../sub-terra/Assets/_Project/Scripts/App/UI/Guide/GuideData.cs)의 시설 표시명, [BuildingMenuModels](../sub-terra/Assets/_Project/Scripts/App/UI/Building/BuildingMenuModels.cs)의 영어 비교를 우선 조사한다. 안정적인 ID로 키를 조회하고 번역을 찾지 못할 때의 동작을 유지한다. 같은 패턴의 HUD·구출·경고 문구는 화면별로 나눠 확인한다. |
| 3 | 화면에 직접 들어간 문구 점검 | 소스 기본값, 프리팹·씬 라벨, 지연 갱신을 실제 창별로 살핀다. 판매창의 일부 한글 경고는 오브젝트 이름이고 표시 문구는 이미 키를 사용한다. 품질 점검용 문구와 표시 문구를 분류하고, 플레이어에게 보이는 문구만 교체하거나 키 바인딩을 보완한다. |

새 언어 리소스나 일본어·중국어 폰트 추가는 이번 확인 범위와 별개다.

## 검증

- `node tools/check-localization.mjs` 한·영 키 1,280개 일치.
- `dotnet run --project tools/LocalizationSource` 경고 205건. 모두 기존 인라인 한글 후보이고 키 누락 보고는 0건이다. 보고 모드는 주석, 일부 개발 경로, 동적 키 및 프리팹 코드를 모두 검사하지 않는다. [도구 범위](../tools/LocalizationSource/README.md)
- 필수 UI 키 45개 오류 0건. 번역 소스 검사기 회귀 테스트 통과.
- Unity EditMode 50/50 통과. 설정 언어 미리보기 12건, LocalizationService 3건, 가이드 영상 정책 35건이다.
- 임시 추가 언어 확인 1/1 통과. 테스트용 언어가 목록에 등록되고 영어 폴백이 작동했다. 영어와 테스트용 언어는 `CurrentCode`가 달라도 `Current`에서 같은 값이었다. 실제 추가 언어 파일은 커밋하지 않았다.
- Windows 실제 화면 미검증. 후속 수정 시 한→영→한 재적용, 테스트 언어→영어 전환, 설정 닫고 다시 열기, 가이드 카드·툴팁의 즉시 갱신, 판매·지상·광산 HUD 표시를 순서대로 확인한다.

## 메뉴·가이드 갱신 후속 수정

메인 메뉴 설정을 적용할 때 언어 코드를 비교해 버튼과 슬롯 표시를 갱신한다. 가이드는 마지막으로 카드에 그린 언어 코드를 저장하고, 열려 있는 동안 언어를 바꾸거나 닫는 중 다시 열 때의 표시 언어를 대조한다. 위 표 1번의 해당 두 화면을 수정했다.

- Unity EditMode 83/83 통과. 임시 추가 언어 메뉴 버튼·슬롯 갱신, 가이드가 열린 상태에서의 전환과 닫는 중 영어로 다시 열기를 각각 검사했다.
- 에디터 캡처에서 가이드의 첫 카드와 상세 제목이 임시 언어에서 Fixture move, 영어로 다시 열 때 Move로 바뀌었다. 새 Windows 플레이어의 실제 설정 화면은 미검증이다.
- 번역 키 1,280개 일치, 필수 UI 키 45개 오류 0건, C# 소스 대조 신규 경고 0건.

## 표시명과 Windows 전환 후속 확인

- 건설창·가이드 시설명은 시설 ID에 해당하는 언어 파일 키를 사용한다. 광물 라벨은 인벤토리·판매·보관함·가이드 비용에서 ID로 번역을 찾는다. 업그레이드 이름도 한국어 카탈로그 우선 분기를 없애 같은 방식으로 키를 조회한다. 대응 키를 찾지 못하면 카탈로그 또는 기존 기본 이름을 사용한다. 가이드의 건설 재료 관계는 저장된 표시명이 달라도 아이템 ID가 같으면 유지된다.
- 임시 언어의 메뉴 버튼·슬롯, 시설·광물·업그레이드 이름, 영어 폴백과 가이드 재열기를 EditMode에서 확인했다. 넓게 실행한 159건 중 156건 통과. 건설창의 배치 경고 문구, 구형 뷰 상태 문구, 프리팹 폭 검사 3건은 수정 직전 커밋에서도 같은 결과로 실패했다.
- DLL을 제외한 Windows 내부용 Release에서 실제 마우스로 메인 메뉴 설정 한국어→English 적용, QA 슬롯 2 Continue, 가이드 Resources & Facilities, 광산 설정 English→한국어 적용, 게임 가이드 자원·시설을 확인했다. 메인 메뉴 버튼·슬롯, 가이드의 Copper/구리 카드·상세, Charger/충전기와 보관함/Storage Chest가 전환됐다. 이 실행은 저장 경로와 설정 저장만 검사용으로 격리했다.
- 배포 ZIP 자체의 설정 저장 후 재실행, 실제 업그레이드 창, 전체 가이드 영상, 다른 메뉴의 본문과 기존 UI 검사 3건은 별도 확인 대상이다.
