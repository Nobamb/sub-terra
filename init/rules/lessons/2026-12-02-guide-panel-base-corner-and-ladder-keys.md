# 가이드 창 뒤 검은 네모와 시설 키 표기를 실제 캡처로 확인한다

- 날짜: 2026-12-02
- 태그: ui, guide, panel, keys
- 실수: 가이드 창 모서리 밖으로 사각 바탕(PanelBase)이 삐져나와 검은 네모로 보였고, 시설 목록 카드에 키캡이 중복 표시됐다.
- 원인: 공용 BuildPanelLayers의 PanelBase는 스프라이트 없는 사각형이라 비스듬히 깎인 프레임 모서리 밖으로 보였다. 사다리 키는 조작 방식과 무관한 고정 문자열이었다.
- 다음부터 할 일: 배경색을 눈에 띄게 바꾼 오프스크린 캡처로 창 가장자리를 확대 확인하고, 키 표기는 ControlPreferences.Scheme 기준으로 상세 패널에서만 계산한다. 캡처 하네스가 만든 팝업은 HideImmediate 후 스크립트 리로드로 정리한다.
- 관련: GuideKeyLayout, GameGuideArt.PanelBase

## 추가: 설정에서 언어를 바꿀 때 가이드 창 오류

- 실수: 설정 적용 시 `LocalizationService.SetLanguage`가 파괴된 가이드 창의 `RefreshLanguage`를 호출해 MissingReferenceException이 났다.
- 원인: 창이 정적 이벤트 `LanguageChanged`에 구독된 채 파괴될 수 있는데(에디터 테스트·캡처 잔재 포함), 핸들러가 파괴 여부를 확인하지 않았다.
- 다음부터 할 일: 정적 이벤트 핸들러는 첫 줄에서 `this == null`과 핵심 자식의 파괴 여부를 확인해 구독을 끊고 반환한다. 코드 수정 후에는 스크립트 리로드가 끝난 뒤 테스트를 돌려 이전 어셈블리 결과인지 확인한다.
