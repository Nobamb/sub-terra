# B-220 설정에 ‘드론 말풍선 표시’ 토글 추가 (#471)

## 목표
타이틀·지상·광산 설정 창의 **디스플레이** 칸, ‘애니메이션 연출 감소’ 바로 아래에 **‘드론 말풍선 표시’**(영어 `Show Drone Speech Bubbles`) 토글을 넣는다. 끄면 드론이 알아서 띄우는 말풍선(추천 대사, 산소 부족 빨간 말풍선)은 나오지 않는다. Tab 또는 드론 클릭으로 여는 드론 창은 토글과 상관없이 항상 내용이 보인다. 기본값은 켜짐. 적용하면 다시 시작해도 유지되고, 적용 즉시(재시작 없이) 반영된다. 관련: #471. 이슈 댓글: 카드 배치와 배경 그림을 손봐야 해서 Nobamb이 진행한다.

## 브랜치
1. `git fetch` 후 최신 `origin/main`에서 새 브랜치 **`MVP2-fix164`**를 만든다. B-219(`MVP2-fix163`)는 PR #470으로 main에 들어가 있다. 이 문서를 쓸 때 main은 `e634860cd726eae72aae2d92ddbbbcb13d577756`이다. 원격에 `MVP2-fix164`는 없다.
2. 원격에 같은 이름이 있으면 비어 있는 다음 번호를 쓰고, 그 이유를 보고서에 적는다. 브랜치는 지우지 않는다.

## 절대 규칙 (git-commit.md 11)
1. `main`에는 직접 커밋하거나 push하지 않는다. 변경은 `MVP2-fix164`(또는 실제로 쓴 번호)에서만 한다.
2. 브랜치는 push만 한다. **PR은 만들지 않는다.** PM이 PR을 열고 확인한 뒤 병합한다. 브랜치는 지우지 않는다.
3. GitHub 이슈 #471의 체크박스, 댓글, 닫기는 건드리지 않는다.
4. 새 음원, 새 `SfxId`, `SfxLibrary` 변경은 없다. 토글 클릭음은 기존 연출 감소 토글과 같은 기존 소리를 쓴다. 프리팹·씬 YAML을 손으로 고치지 않는다. 줄 추가는 `SettingsMenuSkin`/`SettingsAudioRows`처럼 런타임 코드로 한다. Gameplay 코드가 App을 참조하지 않게 한다.

## 현재 상태 (main `e634860c`)
- 값: `SettingsValues.ReduceMotion` (`sub-terra/Assets/_Project/Scripts/App/UI/MainMenu/SettingsSession.cs:35`). 기본값 `CreateDefaults` 53행은 꺼짐. `Clone` 70, `CopyFrom` 90에도 복사한다. 새 값은 기본 **켜짐**.
- 저장: `SettingsRuntimeApplier` `PrefReduceMotion` = `subterra.settings.reduceMotion` (34). 불러오기 89-91(키가 없으면 기본값 유지), 저장 127, 적용 244에서 `AccessibilityPreferences.ReduceMotion`에 넣는다(`sub-terra/Assets/_Project/Scripts/Shared/AccessibilityPreferences.cs:10`). 시작 때 `MainMenuBinder` 51-52, `SurfaceBaseBinder` 113-114가 `LoadOrDefaults` 후 `Apply`한다.
- 타이틀 연결: `MainMenuView` `reduceMotionToggle`/`reduceMotionLabel` 70-71, `SetSettingsDraft` 776-778, `ReadSettingsDraft` 823-825, 문구 `RefreshSettingsLabels` 913-917. 지상·광산: `SurfaceBaseView` 198-199, 748-750, 790-792, 885-889. 광산 설정도 `SurfaceBaseView`다(`UndergroundMenuController` 24).
- 문구: `LocalizationService.cs:150` `settings.reduce_animation_effects`. 새 키 `settings.show_drone_speech_bubbles` = 드론 말풍선 표시 / Show Drone Speech Bubbles. 코드에 문구를 직접 쓰지 않는다.
- 자동 말풍선: `DroneRecommendationPresenter`가 `worldDialogueView.SetDialogue`를 부른다(132, 클라우드 `ShowIfCurrent` 225). 바인딩 때 `worldDialogueView.SetVisible(IsBound)`(74). 소켓은 `DroneUiBinder`의 `worldDialogueSocket`(`DroneDialogueSocket`, 16, 연결 161).
- 산소 부족: `LowOxygenDroneWarningController.ShowWarning`에서 `socket.ShowOxygenWarning`(161)이 말풍선, `panel.ShowOxygenWarning`(167)과 `chrome.OpenDiggerBot`(180)은 Tab 창이다. 토글을 꺼도 창은 열려도 된다. 말풍선이 안 뜨면 그 말풍선 소리도 내지 않는다.
- Tab 창: `HudPanelChromeController` Tab 229, `ToggleDiggerBot` 272, 드론 클릭 683. 내용은 `DroneDialoguePanelView`. Presenter는 같은 대사를 `dialogueView.SetDialogue`에도 넣는다(131, 224). 이 경로는 막지 않는다.
- 배치(프리팹 좌표, 두 프리팹 동일): `ReduceMotionGroup` y=-17, 높이 36(아래 변 -35). `SystemTitle` y=-86, 높이 38(윗변 -67). 사이 약 32px. 언어 줄 -144, 조작 제목 -212, `ChangeControls` -231. B-219 `EnsureLanguageListClearance`(`SettingsMenuSkin.cs:721`)가 키 조작 변경을 중심 -257.5까지 내려 언어 목록(아래로 열림)을 피한다. 하단 버튼 -348.
- 런타임 오디오 줄: `SettingsAudioRows`가 카드를 104 늘리고(`RowSpacing` 52 × 2, 15-17, 73) 마스터 아래 자식을 -52 옮긴다(141-151). 그림은 `StretchCardArt`(200-209)가 오디오 칸의 빈 가로 띠(원본 1448×1086의 위쪽 276~298px)만 9-slice로 늘린다. 9-slice는 가운데 한 띠만 늘어난다.
- 카드 그림 `setting-menu-asset.png`: 디스플레이 칸 아래 테두리 약 y=-59, 시스템 칸은 그 바로 아래. 디스플레이 본문 줄은 해상도·프레임·연출 감소 3개. 새 줄을 그대로 넣으면 시스템 제목·칸 테두리와 겹친다.
- 화면 맞춤: `SettingsMenuSkin.RefreshScale`(336-343) 분모 `1000f + SettingsAudioRows.CardHeightGrowth`. 카드는 가운데 피벗, 위치 y=-50.

## 할 일
1. **값·저장.** `SettingsValues`에 `ShowDroneSpeechBubbles`(기본 true)를 넣고 `Clone`/`CopyFrom`/`CreateDefaults`에 포함한다. `SettingsRuntimeApplier`에 `subterra.settings.showDroneSpeechBubbles`를 둔다. 키가 없으면 켜짐. 저장은 적용 때. 적용 때 런타임 홀더에 넣는다. 홀더는 `AccessibilityPreferences` 옆의 작은 정적 값(Shared 또는 App. Gameplay가 App을 참조하지 않게). 시작 로드 경로(타이틀·지상·광산)에서도 `Apply`가 이 값을 넣게 한다.
2. **토글 UI.** 타이틀 `MainMenuView`, 지상·광산 `SurfaceBaseView`에 연출 감소와 같은 방식으로 토글·라벨을 연결한다. 열 때 draft 반영, 읽을 때 draft 저장, `RefreshSettingsLabels`에서 키로 문구 갱신(언어 미리보기 포함). 취소는 적용 전 값으로, 기본값 버튼은 켜짐으로 돌아간다. 토글을 누르는 것만으로는 게임 말풍선이 바뀌지 않고, **적용**하면 바로 반영된다(연출 감소와 같음).
3. **말풍선만 숨김.** 홀더가 꺼져 있으면 `DroneDialogueSocket`의 월드 말풍선(`SetDialogue`, `ShowOxygenWarning`)을 보이지 않게 하고 그 말풍선 소리를 내지 않는다. 이미 떠 있는 말풍선도 적용 즉시 숨긴다. 다시 켜면 이후 자동 말풍선이 다시 나온다. `dialogueView`/`DroneDialoguePanelView`와 `OpenDiggerBot`은 건드리지 않는다.
4. **배치(겹침 해결).** 프리팹을 고치지 말고, 스킨이 켜질 때 런타임으로 `ReduceMotionGroup`을 복제해 `DroneSpeechBubbleGroup`을 연출 감소 한 줄 아래(간격 52)에 둔다. 두 번 열어도 줄이 늘지 않게 한다. **시스템 제목부터 아래**(언어 줄, 조작 제목, 키 조작 변경, 적용·취소·기본값)를 52 내린다. 언어와 키 조작을 같이 내려 B-219의 언어 목록 간격을 유지한다. 카드는 가운데 피벗이라 높이만 52 늘리면 아래 절반(26)만 내려가, 내린 하단 버튼과 카드 아래 테두리 사이가 약 29에서 약 3으로 줄어든다. 아래 여백을 지키려면 카드를 52보다 더(최대 한 줄의 두 배, 104) 늘리거나, 높이를 늘리면서 카드를 아래로 조금 옮겨 위쪽은 두고 아래만 늘린다. 화면(1080) 아래로 나가면 `RefreshScale` 분모에 이번 증가를 더해 카드 전체를 조금 줄인다. 위쪽 오디오·디스플레이 윗줄은 올리지 않는다.
5. **그림.** 디스플레이 칸 아래 테두리가 새 토글 줄을 감싸고, 시스템·조작 칸 그림은 내용과 같이 내려가야 한다. 오디오 늘림(`StretchCardArt`)과 한 장의 9-slice로는 띠를 두 곳 늘릴 수 없다. 오디오 띠와 디스플레이 본문(연출 감소 줄 아래, 디스플레이 아래 테두리 위)의 빈 가로 띠를 각각 늘리도록, 세로로 나눈 조각 Image를 쌓거나 같은 결과의 방법을 쓴다. 기존 오디오 칸 늘림은 유지한다. 빌더 `PromptB104SettingsMenuBuilder.cs`(336-342, `ReduceMotionGroup`)는 프리팹을 다시 만들 때 런타임 줄과 어긋나지 않게 확인만 하고, YAML을 손으로 고치지 않는다.
6. **테스트.** EditMode: 기본값 켜짐, 저장·불러오기(키 없음=켜짐), 적용 시 홀더 반영, 취소·기본값, 타이틀·지상 프리팹에 토글이 연출 감소 아래 있고 시스템 제목·언어·키 조작·하단 버튼과 안 겹침, 영어에서 라벨 `Show Drone Speech Bubbles`, 홀더 꺼짐이면 소켓 말풍선은 숨고 패널 대사는 유지. B-219 언어 목록 간격 테스트와 `PromptB157SettingsAudioTests`를 깨지 않는다.

## 테스트

### Unity Test Runner
1. `Window > General > Test Runner` → **EditMode** → **Run All**. 이번에 넣은 테스트가 초록이고, 새 실패가 없어야 한다(기존에 남아 있던 실패는 기준선과 비교해 보고서에 적는다).
2. **PlayMode**는 **추가하거나 고친 테스트만** 선택해 실행한다. 없으면 생략한다.

### 플레이어 시점
1. Play → 타이틀 **설정**. 디스플레이 칸에서 ‘애니메이션 연출 감소’ **바로 아래**에 ‘드론 말풍선 표시’가 있고 켜져 있는지 본다. 시스템·언어·키 조작 변경·적용/취소/기본값과 겹치거나, 디스플레이 칸 테두리가 새 줄을 자르거나, 시스템 칸 그림과 글자가 어긋나면 실패다.
2. 토글을 끄고 **취소**. 다시 열면 켜짐이어야 한다. 다시 끄고 **적용**.
3. 새 게임 또는 이어하기로 광산에 간다. 드론이 알아서 말풍선을 띄우는 상황(추천 대사)에서 머리 위 말풍선이 안 나오면 통과. **Tab**을 누르거나 드론을 클릭해 드론 창을 연다. 창 안에 대사가 보이면 통과. 창이 안 열리거나 비어 있으면 실패.
4. 산소가 부족해질 때까지 둔다(또는 디버그로 산소를 낮춘다). 빨간 말풍선은 안 나오고, 드론 창은 열려도 되고 그 안의 경고 문구는 보여야 한다.
5. 설정에서 토글을 다시 켜고 적용한다. 이후 자동 말풍선이 다시 나오면 통과.
6. 토글을 끄고 적용한 뒤 Play를 멈추고 다시 Play한다. 설정에서 꺼진 채이고 말풍선이 안 나오면 통과. **기본값**을 누르고 적용하면 다시 켜짐.
7. 설정 언어를 English로 적용한다. 라벨이 `Show Drone Speech Bubbles`인지 본다. 한국어로 남아 있으면 실패.
8. 지상 기지 설정, 광산 설정에서도 1의 배치를 본다. 세 창 모두 같아야 한다. 언어 드롭다운을 열어 아래로 열리고 키 조작 변경을 가리지 않는지(B-219) 본다.

## 완료 후
- 한국어 conventional 커밋(예: `feat: 설정에 드론 말풍선 표시 토글 추가 (프롬프트 B-220)`)을 `MVP2-fix164`에 일반 push한다. PR이나 브랜치 삭제는 하지 않는다.
- 실수를 고쳤다면 `init/rules/lessons/YYYY-MM-DD-b220-주제.md` 하나로 기록한다. `init/rules/lessons.md`에는 줄을 추가하지 않는다.
- GitHub 이슈는 고치지 않는다.
- 결과 보고서 `work_process/MVP2/B-220-drone-speech-bubble-toggle-result.md`: 기준 main, 브랜치, 커밋, 바꾼 파일, 저장 키·기본값, 말풍선과 Tab 창을 가른 위치, 배치(내린 거리, 카드 높이, 그림 늘림, 화면 맞춤), Test Runner와 위 1~8. 직접 못 본 항목은 "미검증".
- **완료 체크리스트**: [ ] `MVP2-fix164` push [ ] 커밋 해시 [ ] 컴파일 오류 없음 [ ] EditMode 전체, 새 실패 없음 [ ] 고친 PlayMode만(없으면 생략) [ ] 세 설정 창에 토글, 기본 켜짐 [ ] 끄면 추천·산소 말풍선 없음 [ ] Tab·드론 클릭 창 내용은 항상 보임 [ ] 다시 켜면 말풍선 복귀 [ ] 적용 즉시 반영, 재시작 후 유지 [ ] 취소는 이전 값, 기본값은 켜짐 [ ] 영어 라벨 `Show Drone Speech Bubbles` [ ] 겹침 없음, 디스플레이 칸 그림이 새 줄을 감쌈 [ ] B-219 언어 목록 아래로·안 가림 유지 [ ] 새 SFX 없음 [ ] 프리팹·씬 YAML 손수정 없음 [ ] Gameplay→App 참조 없음 [ ] main 직접 커밋 없음 [ ] PR 안 만듦 [ ] 브랜치 삭제 안 함 [ ] #471 미수정
