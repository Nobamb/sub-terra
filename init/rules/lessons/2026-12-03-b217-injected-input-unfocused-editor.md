# MCP로 넣은 키 입력은 Unity 창이 뒤에 있으면 다음 프레임에 장치째 꺼진다
- 날짜: 2026-12-03
- 태그: b217, playmode, mcp, input-system, recording, guide-video
- 실수: 가이드 조작 영상을 에디터 Play에서 키 주입(`InputSystem.QueueStateEvent`)으로 찍었는데, 첫 시험만 움직이고 이후 녹화는 플레이어가 전혀 움직이지 않은 프레임만 남았다. 같은 녹화에서 창을 닫으려고 Esc를 두 번 보내 설정 창이 열려 게임이 멈춘 채 찍히기도 했다.
- 원인: 프로젝트 입력 설정이 `ResetAndDisableNonBackgroundDevices` + `PointersAndKeyboardsRespectGameViewFocus`라서, Unity가 앞 창이 아니면 Keyboard 장치가 다음 프레임에 꺼진다(`kb.enabled=false`). 주입 직후엔 켜져 있어 로그만 보면 정상으로 보였다. Esc는 보관함 창을 닫은 뒤 다음 Esc가 설정 창을 연다.
- 다음부터 할 일: 녹화 동안만 메모리 속 `InputSystem.settings`(자산 경로 없음)를 `IgnoreFocus`/`AllDeviceInputAlwaysGoesToGameView`로 바꾸고, 매 프레임 `EnableDevice` 후 현재 키 상태를 다시 넣는다. 끝나면 원래 값으로 되돌린다. 창 닫기는 Esc 대신 그 창의 닫기 버튼(`CloseButton`, `ClaimCloseButton`)을 누른다. 녹화는 `Time.captureDeltaTime=1/30` + `Application.onBeforeRender`에서 `ScreenCapture`로 프레임을 남기고, 프레임마다 상태 로그를 같이 남겨 움직임을 숫자로 먼저 확인한다. PNG→H.264 인코딩은 `-color_primaries`가 빠질 수 있으니 `h264_metadata` bsf로 bt709 태그를 넣고 ffprobe로 확인한다.
- 관련: prompt-B 217, `2026-11-02-issue158-mcp-input-gameview-focus.md`, `work_process/MVP2/B-217-guide-ctrl-video-result.md`.
