# Play 뒤에 EditMode 전체를 돌리면 글꼴 글자 검사가 통째로 실패할 수 있다

- 날짜: 2026-12-26
- 태그: test, editmode, font, tmp
- 실수: Play 확인 뒤 전체 테스트에서 글꼴 검사 6개가 "저장된 글자가 없다"로 실패해 글꼴 파일이 깨졌다고 의심했다. 파일은 798자 모두 정상이었다.
- 원인: Play·도메인 리로드 뒤 메모리의 `TMP_FontAsset`은 `characterTable[i].glyph`가 아직 null이다. `FindMissingStoredGlyphs`는 glyph가 null이면 없는 글자로 센다.
- 다음부터 할 일: 글자 검사는 `font.ReadFontAssetDefinition()`을 먼저 부른다. 전체 실행 전에 에디터에서 같은 호출을 한 번 하고, 실패하면 디스크의 `m_Unicode` 목록과 먼저 비교한다.
- 관련: B-230, `2026-12-23-b229-new-text-font-glyph.md`
