# 꺼진 부모 아래에서 만든 TMP 글자의 폭은 믿을 수 없다

- 날짜: 2026-12-26
- 태그: tutorial, hint, tmp, layout, ui
- 실수: 9번(조명) 퀘스트에서 10m에 닿으면 '건설창 열기' 안내의 바탕이 글자보다 짧아, 글자가 상자 밖으로 나와 메뉴 버튼과 겹쳤다.
- 원인: 앞 단계(깊이 표시)는 키가 없어 `KeyPanel`이 꺼진다. 다음 단계 글자를 꺼진 패널 아래에 만든 뒤에 패널을 켰다. 꺼진 부모 아래의 `TextMeshProUGUI`는 `Awake` 전이라 `preferredWidth`가 짧게 나왔고(212 → 108), 그 폭을 계속 재사용했다. 키가 있는 단계에서 바로 넘어오면 정상이라 어떤 때만 보였다.
- 다음부터 할 일: `preferredWidth`로 크기를 정하는 UI는 부모를 먼저 켜고 글자를 만든다. 내용이 바뀌는 UI 테스트에는 '빈 내용 → 내용 있음' 순서를 넣고, 처음부터 만든 것과 크기를 비교한다.
- 관련: `TutorialHintOverlay.RefreshContent`, `PromptB228TutorialHintTests.KeyPanel_AfterStepWithoutKeys_StillWrapsItsText`, B-228
