# B-216 업그레이드 창 여자 광부 아이콘 결과 (#415)

## 상태
- 작업 브랜치: `MVP2-fix160` (`origin/main` be7ffc21에서 생성). 사용자 동의를 받아 커밋하고 push했다. PR은 만들지 않았다.
- 커밋: 기능 `8eb7ab83`, 광산 씬 `e87a97d3`, 문서는 그다음 커밋.
- 기준 main 커밋: `be7ffc21`

## 바뀐 것
- 여자 아이콘 5장 (`Assets/_Project/Art/UI/Upgrade/Icons/Female/`, 남자와 같은 파일 이름, Sprite·PPU 100·alphaIsTransparency)
  - `upgrade-icon-gas.png` 300×300
  - `upgrade-icon-miner-breath-01~04.png` 각 512×512
  - 주먹(`upgrade-icon-gas-hand.png`)과 다른 아이콘은 그대로.
- 그림(2차, 사용자 피드백 반영): 1차의 단발머리 그림은 버렸다. 실제 여자 플레이어 프레임(`Female/Frames/Idle/player_idle_01.png`)을 확대해 밑그림으로 쓰고 다시 그렸다. 남자 그림은 선 굵기와 호흡 자세 참고로만 썼다.
  - 실제 캐릭터에 맞춘 것: 포니테일과 긴 옆머리, 옅은 눈썹, 회색 리벳, 높은 목깃과 매끈한 상의, 가는 어깨·팔, 주황 테 버클, 배낭의 주황 네모, 벨트.
  - 작업 문서에는 "갈색 단발"이라고 적혀 있지만 실제 캐릭터는 포니테일이라 실제를 따랐다.
  - 호흡 4장은 벨트·배낭 위치와 헤드램프 높이를 맞췄다. 높이 비율은 1.001 / 1.042 / 1.108 / 1.023으로 `MinerFrameRise`(1 / 1.041 / 1.107 / 1.022)와 같아 코드 값을 바꾸지 않았다.
  - 가스 아이콘은 남자 그림의 안개에서 남자를 지우고 여자 1번 그림을 합성했다.
- 미리보기: `work_process/images/upgrade-icons-female-20261127/` — `ingame-vs-icon`(실제 캐릭터와 비교), `breath-male-female`, `gas-male-female-and-72px`, `upgrade-window-female-male-hover`(실제 창 프리팹 캡처, 위가 여자. 맨 아래 자주색 잔여를 지우기 직전 캡처).
- 코드 (App 전용, Gameplay 참조 없음)
  - `UpgradeGenderIcons` (새): 성별 선택·폴백 순수 로직. 여자 칸이 비면 남자, 호흡 프레임은 네 장이 다 차야 여자.
  - `UpgradeTreeNodeView`: `femaleIcon` 칸, `ApplyGenderIcon()` (OnEnable에서 호출)
  - `UpgradeTreeView`: `SyncGenderIcons()`가 `PlayerGenderPresentation.Version` 변화를 LateUpdate에서 감지해 노드·상세 아이콘을 다시 붙임
  - `UpgradeNodeHoverFx`: `femaleFrameSprites` 칸, `ActiveFrameSprites`가 매 프레임 성별로 고름(호버 중 성별이 바뀌어도 즉시 따라감). 가스 주먹 오버레이는 변경 없음.
  - 빌더(`PromptB118UpgradeTreeBuilder`, `PromptB1181UpgradeWindowBuilder`)가 여자 경로를 읽어 직렬화 칸을 채움. 파일이 없으면 null/빈 배열 → 런타임 폴백.
- 프리팹·씬은 기존 메뉴(`Build Prompt-B 118 Upgrade Tree` Surface Base / Mine Integration)를 다시 돌려 갱신했다. YAML 손수정 없음. `Mine_Demo_Integration.unity` 변경은 규칙대로 기능 커밋과 분리했다.
- 테스트: `Tests/EditMode/App/Progression/PromptB216UpgradeFemaleIconTests.cs` (파일·크기, 선택·폴백, 직렬화 칸, 노드·상세·호버 성별 전환, 주먹 불변) — 통과.

## 테스트 결과
- EditMode 전체(2차 그림 반영 후): Pass 3075 / Fail 39 / Skip 1. B-216 테스트는 모두 통과했다.
- 실패 39건은 모두 프리팹·씬을 HEAD로 되돌린 비교 실행에서도 실패한 것이다. 새 실패는 없다. (이 비교 실행에는 이번 C# 변경이 들어 있었다.)
- 1차 실행에서만 실패한 `PlayerLadderMiningTests`·`PlayerRedrawnActionTests` 두 건은 이번에는 통과했다.
- 프리팹·씬 변경 내용을 fileID를 빼고 비교했다. 늘어난 것은 `femaleIcon`·`femaleFrameSprites` 칸뿐이고 없어진 값은 없다. `IntegrationRuntimeBinder` 참조 29개는 HEAD와 같다.
- 에디터에서 실제 업그레이드 창 프리팹을 띄워 여자·남자의 목록·상세·호버 호흡을 캡처해 확인했다(Play 아님).
- 테스트 실행이 폰트 SDF·MainMenuPanel·InventoryPanel·ViewSocket 등을 건드려서 `git restore`로 되돌렸다.
- **미검증**: 실제 Play에서의 확인(새 게임, 이어하기 유지, 디버그 `gender` 전환, 광산 쪽 업그레이드 창).

## 사용자 테스트 가이드
1. Bootstrap에서 Play → 새 게임 → 광부 **여자** 선택.
2. U로 업그레이드 창을 열어 가스 저항·산소 소모 감소의 목록·상세 아이콘이 여자인지 확인.
3. 산소 소모 감소에 마우스를 올려 호흡 네 장이 여자로 재생되는지, 가스 저항 호버의 주먹은 기존 그림인지 확인.
4. 저장 → 타이틀 → 이어하기 → U: 여자 유지.
5. 새 게임 **남자**: 기존 남자 그림이어야 하며 다른 업그레이드 아이콘은 그대로.
6. 창을 연 채 디버그 `gender male` / `gender female`: 아이콘이 바로 바뀌는지.
