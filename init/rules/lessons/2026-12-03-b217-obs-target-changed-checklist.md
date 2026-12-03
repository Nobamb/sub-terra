# OBS MCP의 TARGET_CHANGED는 원인이 여러 개일 수 있다
- 날짜: 2026-12-03
- 태그: b217, obs, mcp, recording, guide, unity-title
- 실수: 장면 모음 하나만 원인으로 생각했다. 모음을 고쳐도 Unity 창 제목이 등록값과 달라 녹화가 막힌다. 또 팝업이 열리는 도중에 버튼 위치를 읽어 클릭이 빗나갔고, 가이드를 연 뒤 영상을 바꿔 옛 썸네일이 찍혔다.
- 원인: 프로필·모음·장면·소스 개수·창 제목이 달라도 모두 같은 오류 코드가 나온다. Unity 창 제목은 연 씬 이름에 따라 바뀐다. 가이드 썸네일은 한 번 읽은 영상을 다시 읽지 않는다.
- 다음부터 할 일: 녹화 전 `obs_status`의 `policy_ready`를 보고, 아니면 장면 모음 → 창 제목 → 소스 개수 순서로 확인한다. 팝업은 다 열린 뒤(약 1초) 누른다. 영상을 바꿨으면 게임을 새로 열고 찍는다. EditMode 전체 실행 뒤에는 `git status`를 보고 테스트가 바꾼 프리팹·씬·글꼴을 되돌린다.
- 관련: `work_process/MVP2/secure-obs-scene-collection-mismatch-analysis.md`, `B-217-2-guide-video-result.md`.
