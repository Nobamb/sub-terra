# 판매 행의 직렬화된 아이콘 연결까지 검사한다
- 날짜: 2026-12-21
- 태그: prefab, uGUI, sell, icon
- 실수: 판매 행 프리팹의 필드 이름이 남아 있어도 실제 자식과 연결이 유실될 수 있었다.
- 원인: 자식 목록에 존재하지 않는 RectTransform이 있고 iconImage가 비어 있었다. 기존 텍스트 검사에서 놓쳤다.
- 다음부터 할 일: 빌더와 같은 구조로 복원하고 Unity가 로드한 뷰의 실제 Image 참조와 raycastTarget을 확인한다.
- 관련: EconomySellRow.prefab, SellPanelPrefabStructureTests, #513
