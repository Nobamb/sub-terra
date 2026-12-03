# TMP Ellipsis 칸이 줄 높이보다 낮으면 글자가 통째로 사라진다
- 날짜: 2026-12-03
- 태그: b217, tmp, ellipsis, guide, ui
- 실수: 가이드 카드 이름이 화면에 하나도 안 나왔는데, 글자 값이 들어 있어 테스트와 캡처 확인에서 놓쳤다.
- 원인: NotoSansKR 24pt 줄 높이는 34.76인데 칸 높이가 32였다. Ellipsis는 세로로 안 들어가면 줄 전체를 지운다(`characterCount=0`, `isTextTruncated=true`).
- 다음부터 할 일: Ellipsis 글자 칸 높이는 글자 크기 × 1.45 이상으로 잡는다. 테스트는 `text`가 아니라 `ForceMeshUpdate` 뒤 `isTextTruncated`와 `characterCount`를 한국어·영어로 본다.
- 관련: prompt-B 217, `ControlCards_ShowLocalizedNameAboveThumbnailWithoutTruncation`.
