# B-216 업그레이드 창 여자 광부 아이콘 (#415)

## 목표
새 게임에서 여자 광부를 고르면, 업그레이드 창(U)의 가스 저항·산소 소모 감소 아이콘이 목록·상세·호버 호흡에서 여자 광부로 나온다. 남자를 고르면 지금 그림 그대로다. 여자 세이브를 이어서 열어도 여자 그림이 유지된다.
관련: #415(이 작업), #408(퀘스트 썸네일, 별도 작업 B-215), #266(성별 선택), #394(인트로만, 이번 범위 아님).

## 브랜치
1. `git fetch` 후 최신 `origin/main`에서 새 브랜치 **`MVP2-fix160`**를 만든다. fix158은 B-214, fix159는 B-215가 쓴다. 이 문서를 쓸 때 main은 `78070cbb0df06a1721599afe63ce80aa538ceb6c`이다. B-215와 같은 프리팹(`SurfaceBasePanel.prefab`)을 건드릴 수 있으니, 한쪽이 먼저 병합되면 그 위에 rebase한 뒤 빌더를 다시 돌린다.
2. 원격에 같은 이름이 있으면 비어 있는 다음 번호를 쓰고, 그 이유를 보고서에 적는다. 브랜치는 지우지 않는다.

## 절대 규칙 (git-commit.md 11)
1. `main`에는 직접 커밋하거나 push하지 않는다. 변경은 `MVP2-fix160`(또는 실제로 쓴 번호)에서만 한다.
2. 브랜치는 push만 한다. **PR은 만들지 않는다.** PM이 PR을 열고 확인한 뒤 병합한다. 브랜치는 지우지 않는다.
3. GitHub 이슈의 체크박스, 댓글, 닫기는 건드리지 않는다(#415 포함).
4. 새 음원, 새 `SfxId`, `SfxLibrary` 변경은 없다.
5. 프리팹·씬 YAML을 손으로 고치지 않는다. 기존 빌더 메뉴(또는 참조만 갱신하는 작은 메뉴)로 넣는다. 창 전체를 다시 만드는 메뉴는, 다른 UI를 덮어쓰지 않는다는 것이 확실할 때만 쓴다. Gameplay 코드가 App을 참조하지 않게 한다.
6. 남자 아이콘 5장, `upgrade-icon-gas-hand.png`(장갑 주먹), 하트·리셋·O2 등 광부가 없는 아이콘은 바꾸지 않는다.

## 현재 상태 (main `78070cb`)
- 광부가 보이는 업그레이드 아이콘은 아래 두 종류뿐이다. 모두 `Assets/_Project/Art/UI/Upgrade/Icons/`에 있다.
  - 가스 저항(`upgrade.gas.resistance`, 빌더 키 `gas`): `upgrade-icon-gas.png` 300×300 RGBA. 초록 가스 속의 남자 광부 상반신. 호버 때 올라오는 `upgrade-icon-gas-hand.png`는 장갑 주먹이라 성별과 무관하니 그대로 둔다.
  - 산소 소모 감소(`upgrade.oxygen.efficiency`, 빌더 키 `miner`): `upgrade-icon-miner-breath-01.png` ~ `04.png` 네 장, 각 512×512 RGBA. 남자 광부가 숨을 쉬는 상반신(눈 감기, 입 벌리기). 목록·상세는 1장을 쓰고, 호버하면 네 장을 이어 재생한다.
- 카탈로그 `UpgradeData`에는 아이콘이 없다. 에디터 `PromptB118UpgradeTreeBuilder.LoadIcon`이 키로 위 경로를 트리 노드 `icon`에 넣는다. `PromptB1181UpgradeWindowBuilder.AddHoverFx`가 `UpgradeNodeHoverFx.frameSprites`에 호흡 프레임과 가스 주먹 오버레이를 붙인다. 런타임 `UpgradeTreeView`는 고른 노드의 `IconSprite`를 상세 칸 `detailIcon`에 복사한다. 성별 분기는 없다.
- 참조는 `Prefabs/UI/SurfaceBasePanel.prefab`과 `Scenes/App/Mine_Demo_Integration.unity`에 직렬화되어 있다.
- 메뉴: `SubTerra/UI/Build Prompt-B 118 Upgrade Tree (Surface Base|Mine Integration)`, `Build Prompt-B 118-1 Upgrade Window (...)`.
- Import는 남자와 같게(Sprite, PPU 100, filterMode 1, alphaIsTransparency).
- 성별: `PlayerGenderPresentation.Current`. 기본값은 남자. `Changed`와 `Version`이 있다. 디버그 `gender male|female`.
- 여자 플레이 프레임은 `Art/Characters/Player/Female/Frames/`(Idle, GasDamage 등)에 있다. 전신 256 스프라이트라 이 상반신 아이콘에 그대로 끼우면 구도와 크기가 맞지 않는다.

## 할 일
### 1. 여자 아이콘 5장
1. 경로: **`Assets/_Project/Art/UI/Upgrade/Icons/Female/{같은 파일 이름}.png`**. 예: `Female/upgrade-icon-gas.png`, `Female/upgrade-icon-miner-breath-01.png` … `04.png`. 퀘스트 썸네일(B-215)과 플레이어 프레임처럼 Female 폴더 아래 같은 이름을 쓴다. 주먹 파일은 만들지 않는다.
2. AI가 5장을 직접 그린다. 구도·크기·헬멧·배낭·가스 안개(가스 아이콘)·호흡 네 장의 진행은 남자 버전을 따르고, **광부만** 여자로 바꾼다.
3. 여자 광부 모습은 `Female/Frames/Idle`, `GasDamage` 등을 참고한다. 갈색 단발, 큰 눈, 노란 헬멧과 헤드램프, 주황·회색 작업복과 배낭.
4. 256×256 플레이 스프라이트를 아이콘 캔버스에 그대로 붙여 넣지 않는다. 아이콘은 상반신 치비 구도라 같은 톤으로 다시 그린다.
5. 가스는 300×300 RGBA, 호흡은 512×512 RGBA. 미리보기를 `work_process/images/upgrade-icons-female-20261127/`에 남긴다.

### 2. 성별에 따라 고르기
1. 노드 아이콘과 `UpgradeNodeHoverFx`의 호흡 `frameSprites`가 `PlayerGenderPresentation.Current`로 여자 그림을 고르게 한다. 남자는 기존 그림을 쓴다. 여자 칸이 비어 있으면 남자 그림으로 넘어간다.
2. 목록(트리 노드), 상세(`detailIcon`), 산소 소모 감소 호버 호흡이 모두 같은 성별을 쓴다. 가스 저항 호버의 주먹 오버레이는 남녀 모두 기존 `upgrade-icon-gas-hand.png`다.
3. 창이 열린 채로 성별이 바뀌면(`Changed` 또는 `Version`, 디버그 `gender` 포함) 노드·상세·호버 프레임을 바로 다시 붙인다.
4. 빌더가 여자 경로를 읽어 직렬화 칸을 채운다. 여자 파일이 없으면 칸을 비우고 폴백한다. 표면 프리팹과 Integration 씬까지 맞춘다. YAML을 손으로 고치지 않는다.
5. 하트, 리셋, O2, 플러그, 상자, 화살 등 다른 업그레이드 아이콘은 건드리지 않는다.

## 테스트 (플레이어 시점)
1. Unity에서 Play를 멈추고, 여자 아이콘 5장이 `Icons/Female/`에 있으며 남자와 같은 이름·크기인지 본다. `upgrade-icon-gas-hand.png`와 다른 아이콘은 그대로인지 본다.
2. 빌더(참조 갱신)를 실행한 뒤 Play를 켠다. **새 게임**을 시작하고 광부 선택에서 **여자**를 고른다.
3. 지상 또는 광산에서 **U**를 눌러 업그레이드 창을 연다. 트리에서 가스 저항과 산소 소모 감소를 고른다. 목록과 상세 아이콘이 여자 광부인지 본다.
4. 산소 소모 감소에 마우스를 올린다. 호흡 네 장이 여자 광부로 이어 재생되는지 본다. 가스 저항에 마우스를 올리면 주먹은 지금과 같고, 아래 광부만 여자여야 한다.
5. 이 세이브를 저장하고 타이틀로 나온 뒤 **이어하기**로 다시 연다. U를 눌러 같은 아이콘이 계속 여자인지 본다.
6. **새 게임**을 시작하고 **남자**를 고른다. U를 눌러 가스 저항·산소 소모 감소(목록, 상세, 호버 호흡)가 지금과 같은 남자 그림인지 본다. 여자 그림이 섞이면 실패다. 다른 업그레이드 아이콘은 변함없어야 한다.
7. 여자 세이브로 업그레이드 창을 연 채 디버그 `gender male`을 입력한다. 아이콘이 바로 남자로 바뀌는지 본다. `gender female`로 되돌리면 다시 여자가 된다.
8. Unity Console에 새 빨간 오류가 없고, EditMode에 새 실패가 없는지 본다. 여자 선택·남자 폴백·호버 프레임 성별은 EditMode 테스트로 남긴다.

## 완료 후
- 한국어 conventional 커밋(예: `feat: 업그레이드 창 여자 광부 아이콘 추가 (프롬프트 B-216)`)을 `MVP2-fix160`에 일반 push한다. PR이나 브랜치 삭제는 하지 않는다.
- 실수를 고쳤다면 `init/rules/lessons/YYYY-MM-DD-b216-주제.md` 하나로 기록한다. `init/rules/lessons.md`에는 줄을 추가하지 않는다.
- GitHub 이슈는 고치지 않는다. 체크, 댓글, 닫기는 PM이 한다.
- 결과 보고서 `work_process/MVP2/B-216-upgrade-female-icons-result.md`
  - 기준 main 커밋, 만든 브랜치, 커밋 해시, 바꾼 파일
  - 5장 경로와 크기, 폴백 여부, 호버 연결 방식
  - 테스트 결과(직접 확인하지 못한 항목은 "미검증"), 위 사용자 테스트 가이드
- **완료 체크리스트**: [ ] `MVP2-fix160` push 확인 [ ] 커밋 해시 기재 [ ] Unity 컴파일 오류 없음 [ ] EditMode 새 실패 없음 [ ] 여자 아이콘 5장(가스 300×300, 호흡 512×512) [ ] 여자 새 게임에서 목록·상세가 여자 광부 [ ] 호버 호흡도 여자 [ ] 가스 주먹은 기존 그림 [ ] 남자 새 게임에서 기존 남자 그림 [ ] 여자 이어하기 유지 [ ] 디버그 gender 전환 시 즉시 갱신 [ ] 빠진 여자 파일은 남자로 폴백 [ ] 다른 아이콘 미변경 [ ] 새 SFX 없음 [ ] Gameplay→App 참조 없음 [ ] 프리팹·씬 YAML 손수정 없음 [ ] main 직접 커밋 없음 [ ] PR 안 만듦 [ ] 브랜치 삭제 안 함 [ ] #415 미수정
