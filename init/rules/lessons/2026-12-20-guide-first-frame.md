# 가이드 영상의 첫 프레임과 디코더 경고를 구분한다
- 날짜: 2026-12-20
- 태그: guide, video, windows, timestamp
- 실수: 기존 타임스탬프 경고 목록만 검사해 첫 프레임 경고가 발생하는 영상 4개가 남았다.
- 원인: 파일의 시작 시각은 0이지만 Windows에서 High 프로필 영상의 첫 프레임을 2로 보고했다.
- 다음부터 할 일: Baseline으로 변환하고 모든 프레임의 표시 시각을 대조한다. Windows 로그에서 First video frame not zero와 Unexpected timestamp를 각각 검색한다.
- 관련: #511, #512, Windows QA 20261220-124507
