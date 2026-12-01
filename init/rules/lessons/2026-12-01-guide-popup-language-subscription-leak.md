# 에디터 테스트에서 지워진 가이드 뷰가 언어 변경 이벤트에 남는다

- 날짜: 2026-12-01
- 태그: localization, guide, editmode-test, event-leak
- 실수: `LocalizationService.SetLanguage`를 부르는 EditMode 테스트가 "GameGuideCardView has been destroyed" 예외로 실패했다(전체 실행에서 16개).
- 원인: 다른 테스트가 `DestroyImmediate`로 가이드 창을 지우면 EditMode에서는 `OnDestroy`가 불리지 않아, `Show()`에서 정적 `LanguageChanged`에 건 `RefreshLanguage`가 남았다.
- 다음부터 할 일: 정적 이벤트를 구독하는 뷰는 핸들러 첫머리에서 `this == null`이면 스스로 구독을 해제한다. 다른 정적 이벤트 구독에도 같은 점검을 한다.
- 관련: PR #410 (이슈 #127) 충돌 정리 중 발견
