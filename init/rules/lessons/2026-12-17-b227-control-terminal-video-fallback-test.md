# 조작 단말 시연 프레임 검사는 코드 시연을 선택한다

- 날짜: 2026-12-17
- 태그: b227, guide-video, control-terminal, editmode
- 실수: 실제 영상을 연결한 뒤 코드 시연의 드릴 회수 프레임을 검사하는 일곱 케이스에서 이미지 레이어를 찾지 못했다.
- 원인: 시연 무대가 실제 파일이 있을 때 영상 경로를 선택해 코드 시연 레이어를 만들지 않는다.
- 다음부터 할 일: 코드 시연 자체를 검사하는 테스트에서만 바인딩 동안 `GuideVideoPolicy.Enabled`를 끄고 `finally`에서 원래 값으로 복원한다. 영상 파일을 넣은 상태에서 전체 실패 목록을 기준선과 대조한다.
- 관련: #499, `ControlTerminalTests.DemoMining_LiftsImmediatelyWhenBlockDisappears_AndFinishesAtSixtyFps`
