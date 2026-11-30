# 가이드 문구를 추가·수정하면 폰트 에셋에 글자가 저장됐는지 확인한다

- 날짜: 2026-11-30
- 태그: guide, font, tmp, glyph
- 실수: 가이드의 산소·착지 위험·완충판 설명에서 짐, 약, 될 같은 글자가 빈칸으로 보였다.
- 원인: 가이드 폰트는 동적 폰트라 저장되지 않은 글자를 실행 중에 만든다. 에디터 메모리 조회표에만 있는 글자는 빌드나 재시작 뒤 빈칸이 된다. 기존 테스트는 원본 TTF에 글자가 있는지만 봐서 이를 잡지 못했다.
- 다음부터 할 일: 가이드 문구를 바꾸면 `SubTerra/UI/Save Game Guide Font Glyphs`를 실행해 글자를 폰트 에셋에 저장하고, `GameGuideFontGlyphTests`가 통과하는지 본다. 가이드에 코드로 적는 새 글자는 `GameGuideFontGlyphBuilder.FixedTexts`에도 넣는다.
- 관련: B-153 `EnsureCharactersSaved`
