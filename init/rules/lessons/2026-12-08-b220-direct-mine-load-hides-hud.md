# 플레이 확인에서 메인 메뉴에서 광산 씬을 바로 불러오면 HUD가 꺼진 채라 Tab 창을 확인할 수 없다

- 날짜: 2026-12-08
- 태그: b220, playmode, mcp, hud, drone, testing
- 실수: 드론 말풍선 숨김을 확인하려고 메인 메뉴에서 `GameBootstrapper.Instance.Scenes.Load("Mine_Demo_Integration")`로 광산에 바로 들어갔다. 드론 창(`ToggleDiggerBot`)은 열렸다고 나왔지만 화면에는 HUD도 Tab 창도 보이지 않았다.
- 원인: 직접 씬 로드는 세이브 복원 경로를 거치지 않아 `HUDCanvas`의 CanvasGroup alpha가 0으로 남는다(복원 완료 전 HUD 게이트). 창 상태 값만 보면 열린 것처럼 보인다.
- 다음부터 할 일: 광산 HUD·드론 창을 볼 때는 `SaveRuntimeController.BeginContinue(slot, ...)`로 지상에 들어간 뒤 `TryStartExploration(out reason)`으로 내려가고, `IsUiReady`가 true인지 먼저 찍는다. 창 확인은 상태 값과 함께 스크린샷으로 본다. 플레이 전 세이브 폴더를 백업하고 끝나면 바이트 비교로 되돌린다.
- 관련: `work_process/MVP2/prompt-B-220.md`, `2026-11-22-issue266-play-smoke-begincontinue.md`, #471
