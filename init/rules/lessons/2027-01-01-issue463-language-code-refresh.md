# 화면 갱신에 실제 언어 코드를 비교한다

- 날짜: 2027-01-01
- 태그: #463, localization, main-menu, guide
- 실수: 영어에서 다른 언어 파일로 전환해도 메뉴와 가이드 카드가 이전 내용을 유지할 수 있었다.
- 원인: 화면 갱신 여부를 비교한 GameLanguage 열거형은 한국어 외 언어를 모두 English로 나타냈다.
- 다음부터 할 일: 렌더링하거나 적용한 실제 언어 코드를 캐시하고, 추가 언어 전환과 가이드 닫힘 도중 다시 열기를 회귀 검사한다.
- 관련: MainMenuBinder, GameGuidePopupView, Issue463LanguageRefreshTests
