# 새 한국어 문구를 넣으면 글꼴 에셋에 글자가 저장됐는지 확인한다

- 날짜: 2026-12-23
- 태그: font, tmp, glyph, quest, localization
- 실수: 새 퀘스트 제목 '전진기지에서의 호흡'이 상세 창에서 '전진기지에서의 호'로 보였다. 앞선 확인에서는 광산 HUD만 보고 지상 기지 상세 창은 보지 않았다.
- 원인: `NotoSansKR-Regular_SDF`는 동적 글꼴이라 저장되지 않은 글자(`흡`, `았`)가 플레이 상태에 따라 나오기도 하고 빈칸이 되기도 한다. 가이드 문구만 글자 저장 검사 대상이고 퀘스트 문구는 빠져 있었다.
- 다음부터 할 일: 언어 파일에 문구를 넣으면 `GameGuideFontGlyphBuilder.FindMissingStoredGlyphs`로 빠진 글자를 찾고 `KoreanFontAssetUtility.EnsureCharactersSaved`로 그 글자만 저장한다. 글꼴 에셋은 저장 전에 디스크 상태로 다시 불러와 다른 변경이 섞이지 않게 한다.
- 관련: B-229, `2026-11-30-guide-font-stored-glyphs.md`
