# EditMode 테스트에서 언어를 바꿀 때 SetLanguage 대신 PreviewLanguage를 쓴다

- 날짜: 2026-11-30
- 태그: localization, editmode, test-isolation
- 실수: 영어 설명 문구를 확인하려고 `LocalizationService.SetLanguage(English)`를 썼다가, 다른 테스트가 남긴 `GameGuidePopupView` 구독자가 `LanguageChanged`에서 예외를 내 테스트가 실패하고 언어가 영어로 남아 뒤 테스트 수십 개가 연쇄로 깨졌다.
- 원인: `SetLanguage`는 `current`를 바꾼 뒤 이벤트를 호출한다. 파괴된 뷰가 구독 중이면 예외가 나서 `finally`의 복구도 끝까지 못 간다.
- 다음부터 할 일: 번역 문구만 확인하면 이벤트를 내지 않는 `LocalizationService.PreviewLanguage("en", () => ...)`를 쓴다. 언어를 실제로 바꿔야 하면 스크립트 리로드 뒤 전체 EditMode를 다시 돌려 기준(38개 실패)과 비교한다.
- 관련: B-215
