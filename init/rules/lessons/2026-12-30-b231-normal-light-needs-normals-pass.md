# 노멀맵 광원은 NormalsRendering 패스가 없는 셰이더를 전혀 비추지 않는다

- 날짜: 2026-12-30
- 태그: light2d, normal-map, shader, urp, tilemap, b231
- 실수: 둥근 모서리 셰이더(`MineRoundedCorners`)를 쓰는 전경 타일이 노멀맵을 켠 Light2D 옆에서도 밝기가 1.00배로 그대로였다. "입체감만 없고 빛은 받을 것"이라고 보기 쉬운 상태였다.
- 원인: URP 2D의 노멀 버퍼 초기값은 (0.5, 0.5, 0.5), 곧 법선 0이다. `NormalsRendering` 패스로 노멀을 쓰지 않은 픽셀은 빛 계산이 0이 되어 광원이 통째로 빠진다. 또 `Light2D.normalMapQuality`와 `normalMapDistance`는 공개 setter가 없어, `AddComponent`만 하면 노멀맵이 꺼진 광원이 된다.
- 다음부터 할 일: 2D 조명을 받는 사용자 셰이더에는 `Universal2D`와 `NormalsRendering` 패스를 함께 두고 같은 clip을 쓴다. 런타임 Light2D의 노멀맵 값은 `JsonUtility.FromJsonOverwrite`로 넣되 `m_ComponentVersion`도 같이 넣고(없으면 구버전 업그레이드가 다시 끈다), `normalMapQuality`를 테스트로 확인한다.
- 관련: #542, B-231, `MineRoundedCorners.shader`, `LightNormalLight2D`, `LightNormalLight2DTests`
