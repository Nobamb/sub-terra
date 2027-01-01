# 카탈로그의 표시 이름과 시설 관계를 ID로 판정한다

- 날짜: 2027-01-01
- 태그: #463, localization, guide, building
- 실수: 한국어 카탈로그 이름과 언어 분기를 거쳐 같은 시설 이름이 화면마다 다른 경로로 표시됐고, 가이드의 시설 사용처는 광물 표시 문자열을 비교했다.
- 원인: 카탈로그의 표시 이름을 번역 선택 조건과 아이템 관계 판단에 사용했다.
- 다음부터 할 일: 표시명은 ID의 언어 파일 키로 조회하고, 번역이 없을 때만 기존 이름을 사용한다. 시설의 재료 관계는 표시 문자열 변경에 영향을 받지 않도록 아이템 ID로 비교한다.
- 관련: ItemDisplayNames, GuideData, GuideDetailBuilder, BuildingMenuItemReadModel
