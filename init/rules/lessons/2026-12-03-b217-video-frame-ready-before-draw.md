# VideoPlayer frameReady는 텍스처에 그림이 그려지기 전에 올 수 있다
- 날짜: 2026-12-03
- 태그: b217, video, render-texture, guide, thumbnail
- 실수: 가이드 채굴 카드 썸네일만 검게 나왔다. 상태는 `Poster`·이미지 켜짐이라 상태 값만 보고 정상으로 보고했다.
- 원인: `frameReady`에서 바로 Pause·해제했는데, 채굴 영상은 첫 신호(idx 2) 때 RenderTexture가 아직 비어 있었고 다음 신호에서야 그려졌다.
- 다음부터 할 일: 첫 장면을 담아 둘 때는 텍스처를 검정으로 비운 뒤 실제 픽셀이 들어왔는지 확인하고 플레이어를 놓는다. 썸네일 검증은 상태가 아니라 카드 11장의 픽셀(평균 밝기)이나 화면 그림으로 모두 본다.
- 관련: prompt-B 217, `GuideVideoSurface.HasPicture`.
