# UI에서 읽는 디버그 일시정지 키는 모든 빌드에서 선언한다
- 날짜: 2026-12-01
- 태그: Windows, QA, 조건부 컴파일, 디버그 터미널
- 실수: 공통 UI의 단축키 차단 코드가 에디터·개발 빌드에만 선언된 상수를 참조해 Windows QA 플레이어 컴파일이 CS0117로 실패했다.
- 원인: 에디터에서는 UNITY_EDITOR가 상수와 참조를 모두 노출해 누락을 드러내지 않았다.
- 다음부터 할 일: 공통 코드에서 읽는 식별자를 모든 빌드에서 선언하고, 디버그 명령의 구현은 기존 조건부 컴파일 범위에 둔다. 확인할 때는 SUBTERRA_BUILD_QA로 실제 플레이어를 컴파일한다.
- 관련: f580b23d, SaveRuntimeController.DebugTerminalPauseOwner, UiPauseGate.IsDebugTerminalOpen
