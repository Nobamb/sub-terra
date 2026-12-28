# 안내가 비추는 대상은 그 키가 실제로 작동하는 대상이어야 한다
- 날짜: 2026-12-22
- 태그: tutorial, hint, mining, input
- 실수: 안내가 밝힌 블록과 Enter로 캐지는 블록이 달랐고, 포탈에 다 들어가기 전에 E를 표시했고, 보관함·판매 창에서 아직 못 누르는 버튼을 비췄다.
- 원인: "닿는다"를 거리만으로 판단했다. 실제 입력은 조준 칸(`TryResolveReticleCell`), 포탈 안쪽 판정(`IsPortalTarget`), 버튼의 `interactable`을 쓴다.
- 다음부터 할 일: 키를 표시하기 전에 실제 입력 코드와 같은 함수로 대상을 정한다. 아직 안 되면 앞 단계(이동, 자원 줄 고르기)를 보인다. Play에서 표시된 키만 눌러 퀘스트가 끝나는지 본다.
- 관련: `TutorialHintRuntimeController.IsInReach`, `IsFacilityInRange`, `TutorialHintCatalog`, B-228
