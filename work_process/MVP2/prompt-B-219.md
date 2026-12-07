# B-219 설정 언어 미리보기 새로고침(#468)과 언어 드롭다운 아래 열림(#469)

## 목표
타이틀·지상·광산 설정에서 언어를 고르면 **미리보기만으로** 창 안의 모든 글자(맨 위 제목 ‘설정’/`Settings`, ‘키 조작 변경’/`Change Controls`, 해상도·프레임 라벨과 ‘자동(기본값)’/`Auto (Default)`, ‘제한없음’/`Unlimited`, 적용·취소·기본값, 섹션 제목 디스플레이/`Display` 등)가 바로 바뀐다. 취소하면 적용 전 언어로 돌아가고, 적용하면 유지되며, 닫았다 다시 열어도 맞는 언어다. 언어 드롭다운은 해상도·프레임처럼 **아래로** 열리고, ‘키 조작 변경’·하단 버튼을 가리거나 화면 밖으로 잘리지 않으며, TMP가 다시 위로 뒤집지 않는다. 관련: #468, #469.

## 브랜치
1. `git fetch` 후 최신 `origin/main`에서 새 브랜치 **`MVP2-fix163`**를 만든다. B-218(`MVP2-fix162`)은 PR #461로 main에 들어가 있다. 이 문서를 쓸 때 main은 `6efeeaa93bee8c3be62be22c9dd0ab1677fe46f6`이다.
2. 원격에 같은 이름이 있으면 비어 있는 다음 번호를 쓰고, 그 이유를 보고서에 적는다. 브랜치는 지우지 않는다.

## 절대 규칙 (git-commit.md 11)
1. `main`에는 직접 커밋하거나 push하지 않는다. 변경은 `MVP2-fix163`(또는 실제로 쓴 번호)에서만 한다.
2. 브랜치는 push만 한다. **PR은 만들지 않는다.** PM이 PR을 열고 확인한 뒤 병합한다. 브랜치는 지우지 않는다.
3. GitHub 이슈(#468, #469)의 체크박스, 댓글, 닫기는 건드리지 않는다.
4. 새 음원, 새 `SfxId`, `SfxLibrary` 변경은 없다. 프리팹·씬 YAML을 손으로 고치지 않는다. 배치·템플릿은 `SettingsMenuSkin` 등 기존 코드 경로로 조정한다. Gameplay 코드가 App을 참조하지 않게 한다.

## 현재 상태 (main `6efeeaa9`)
- 언어만 위로 연다. `SettingsMenuSkin.WireDropdownTriggers`(636): `SetDropdownDirection(dropdown, dropdown.name == "LanguageDropdown")`. 위이면 앵커 y=1·피벗 y=0·위치 y=2, 아니면 앵커 y=0·피벗 y=1·위치 y=-2(`654-676`). 프리팹(`MainMenuPanel`/`SurfaceBasePanel`의 `LanguageDropdown/Template`)은 이미 아래(높이 84)이고, `SurfaceBaseSettingsDropdownTemplateTests.DropdownTemplate_UsesExpectedDirectionAndOpaquePopup`도 아래(`opensUpward: false`)를 기대한다. 런타임 코드가 언어만 덮어쓴다.
- 언어 줄은 카드 y=-144(높이 38), 바로 아래 ‘키 조작 변경’은 y=-231(높이 61). 간격은 약 37px라 템플릿 84를 아래로 열면 버튼을 가릴 수 있다. 그래서 위로 열리게 한 것으로 보인다. `FitDropdownTemplates`(`680-705`)는 해상도·프레임만 높이를 맞추고 언어는 건너뛴다. TMP_Dropdown은 아래 공간이 부족하면 목록을 위로 뒤집기도 한다.
- `PreviewLanguage`는 `Current`만 잠깐 바꾸고 `LanguageChanged`는 안 보낸다(`LocalizationService.cs` 80-87).
- 타이틀: `ControlSchemePanel.RefreshLanguage`(`202-206`, `Text("키 조작 변경", "Change Controls")`)는 `OnEnable`/`LanguageChanged`만 탄다(`58-62`). `MainMenuView.OnLanguageDropdownChanged`(`1060-1065`)는 `PreviewLanguage` 안에서 `RefreshSettingsLabels`(`884-` , 제목·적용/취소/기본값·해상도 ‘자동(기본값)’·프레임 옵션은 있음)만 돌려 버튼을 안 고친다.
- 지상·광산(`SurfaceBaseView`, 광산도 같은 프리팹): `OnLanguageDropdownChanged`(`1005-1011`)가 `PreviewLanguage`로 `RefreshSettingsLabels`(`841-894`)를 돈다. 해상도·프레임 **라벨**과 `FrameRatePresets.ApplyOptionLabels`는 있으나, 타이틀에 있는 `SetNamedLabel(..., "SettingsTitle", "settings.title")`과 `SetAutomaticOptionLabel(resolutionDropdown, "settings.resolution.auto")`, 적용·취소·기본값 `SetButtonLabel`이 없다. `EnsureResolutionDropdownOptions`(`937-948`)·`EnsureLanguageDropdownOptions`(`952-966`)는 옵션 **개수가 같을 때 문구를 다시 쓰지 않는다**. `SetSettingsDraft`(`718`, 끝부분 `RefreshSettingsLabels`만)는 `PreviewLanguage` 없이 적용된 `Current`로만 그린다. 적용 직후 창이 열려 있어도 `SurfaceBaseBinder.RefreshLanguage`(`293-298`)는 기지 라벨만 갱신하고 설정 창은 다시 안 그린다.
- 섹션 제목(오디오/디스플레이/시스템/조작)은 `SettingsMenuSkin.FormatVolume`이 `Current`(미리보기 포함)로 바꾼다. 마스터 음량 라벨을 갱신할 때만 타므로, 미리보기·다시 열기 경로가 빠지면 ‘디스플레이’도 늦거나 안 바뀐다.
- 키: `settings.title` = 설정 / Settings (`LocalizationService.cs:147`). 프리팹 `SettingsTitle` 기본 문구는 한국어다. 타이틀에서 제목이 안 바뀌면 `SetNamedLabel`이 TMP를 못 찾거나, 카드 그림에 ‘설정’이 박혀 있는지 본다. 문구는 TMP로 바꾼다.

## 할 일
1. **#469 방향.** `SetDropdownDirection`에서 언어도 해상도·프레임처럼 아래로 연다. `FitDropdownTemplates`에 언어(항목 2개, 아이템 높이 28)를 포함해 템플릿을 맞춘다. 그래도 약 37px 간격보다 목록이 크면, 스킨 코드로 ‘키 조작 변경’ 또는 언어 행 간격을 늘려 목록이 버튼·적용/취소를 덮지 않게 하고, 아래 공간을 확보해 TMP가 위로 뒤집지 않게 한다. 해상도·프레임 방향은 그대로 아래. `PromptB157SettingsAudioTests`의 기존 제목/푸터/디스플레이 간격은 깨지 않는다.
2. **#468 미리보기.** 언어를 고르면(적용 전) 타이틀·지상·광산 설정 창의 모든 라벨이 미리보기 언어로 다시 쓰인다. `RefreshSettingsLabels`에 제목·적용/취소/기본값·해상도 0번 ‘자동(기본값)’, 언어 드롭다운 옵션 문구를 포함하고, `ControlSchemePanel.RefreshLanguage`를 미리보기 경로에서도 부른다(`PreviewLanguage` 안 또는 그 직후). `EnsureResolutionDropdownOptions`/`EnsureLanguageDropdownOptions`는 개수가 같아도 문구를 다시 쓴다.
3. **다시 열기·적용·취소.** 지상 `SetSettingsDraft`도 타이틀처럼 `PreviewLanguage`(draft 언어)로 라벨을 그린다. 적용 후 창이 열린 채여도 설정 라벨이 따라가도록 `SurfaceBaseBinder.RefreshLanguage`(또는 동등한 경로)에서 설정 창을 다시 그린다. 취소는 기존대로 draft를 되돌린 뒤 같은 새로고침으로 이전 언어 글자가 돌아와야 한다. 설정 밖 화면 문구는 적용 전에는 바꾸지 않는다(`PreviewLanguage`가 이벤트를 안 보내는 이유는 유지).
4. **테스트.** 타이틀·지상 프리팹 각각: 언어 드롭다운 값을 바꾸면(적용 전) 제목, 키 조작 버튼, 해상도 0번, 프레임 ‘제한없음’/`Unlimited`, 적용/취소가 바로 맞는지, 취소를 흉내 낸 `SetSettingsDraft(이전값)`이면 한국어로 돌아가는지, 영어 draft로 `SetSettingsDraft`하면 다시 열 때도 `Settings`·`Auto (Default)`인지. 스킨이 붙은 **런타임**에서 언어 템플릿이 아래 방향이고, 펼친 목록 사각형이 `ChangeControls`·적용/취소와 겹치지 않는지. 기존 `PromptB116SettingsRangeTests.EnglishLanguageDropdown_RewritesUnlimited`와 프리팹 방향 테스트를 깨지 말고, 같은 파일이거나 새 EditMode 파일로 보강한다.

## 테스트

### Unity Test Runner
1. `Window > General > Test Runner`. **EditMode**에서 **Run All**. 전부 초록. 새로 넣은 새로고침·드롭다운 방향 테스트와 `PromptB116SettingsRangeTests`, `SurfaceBaseSettingsDropdownTemplateTests`, `PromptB157SettingsAudioTests`가 통과해야 한다.
2. **PlayMode**는 **추가하거나 고친 테스트만** Run Selected. 새로 없으면 PlayMode는 돌리지 않는다. 전부 Passed, Console에 이번 변경으로 생긴 빨간 오류 없음.

### 플레이어 시점 (타이틀·지상·광산)
1. Play → 타이틀에서 **설정**을 연다. 언어 줄을 누른다. 목록이 **버튼 아래**로 펼쳐져야 한다. 위로 올라가거나, ‘키 조작 변경’·적용/취소/기본값을 덮거나, 카드 밖으로 잘리거나, 같은 창의 해상도·프레임은 아래인데 언어만 위이면 실패다. 해상도·프레임도 한 번씩 열어 아래인지 본다.
2. 적용하지 말고 언어를 **English**로 바꾼다. 바로, 닫지 않은 채로: 맨 위 `Settings`, 버튼 `Change Controls`, 라벨 `Resolution`·`Frame Rate`, 해상도/프레임 0번 `Auto (Default)`, 프레임 맨 아래 `Unlimited`, 버튼 `Apply`/`Cancel`/`Defaults`, 섹션 `Audio`/`Display`/`System`/`Controls`. 하나라도 ‘설정’·‘키 조작 변경’·‘자동(기본값)’·‘제한없음’·‘디스플레이’로 남으면 실패다.
3. **취소**를 누른다. 다시 설정을 열면 모두 한국어(설정, 키 조작 변경, 자동(기본값), 제한없음, 적용/취소/기본값, 디스플레이)여야 한다.
4. 다시 영어를 고르고 **적용**한다. 창을 열어 둔 채와, 닫았다 다시 열었을 때 모두 2와 같은 영어여야 한다. 언어 드롭다운 안 ‘Korean’/‘English’도 처음 연 언어에 고정되면 안 된다. 한국어를 고르고 적용해 되돌린다.
5. **새 게임**(또는 이어하기)으로 지상 기지에 들어가 설정을 연다. 1~4를 반복한다. 특히 해상도·프레임 쪽과 맨 위 제목이 미리보기에서 바로 `Settings`로 바뀌는지 본다.
6. 지상에서 광산으로 들어가 설정을 연다(같은 `SurfaceBase` 창). 1~4를 다시 한다. 타이틀·지상·광산 중 한 곳에서만 실패해도 미완료다.

## 완료 후
- 한국어 conventional 커밋(예: `fix: 설정 언어 미리보기 새로고침과 드롭다운 아래 열림 (프롬프트 B-219)`)을 `MVP2-fix163`에 일반 push한다. PR이나 브랜치 삭제는 하지 않는다.
- 실수를 고쳤다면 `init/rules/lessons/YYYY-MM-DD-b219-주제.md` 하나로 기록한다. `init/rules/lessons.md`에는 줄을 추가하지 않는다.
- GitHub 이슈는 고치지 않는다. 체크, 댓글, 닫기는 PM이 한다.
- 결과 보고서 `work_process/MVP2/B-219-settings-language-refresh-result.md`
  - 기준 main 커밋, 만든 브랜치, 커밋 해시, 바꾼 파일
  - 미리보기에서 제목·키 조작·해상도 자동·프레임·적용/취소가 바로 바뀌는지, 취소/적용/다시 열기 동작
  - 드롭다운을 아래로 연 방법, 가림을 피한 간격·템플릿 높이, TMP 뒤집힘 여부
  - Test Runner(EditMode 전체, PlayMode는 고친 것만)와 위 1~6 플레이 결과. 직접 확인하지 못한 항목은 "미검증"
- **완료 체크리스트**: [ ] `MVP2-fix163` push 확인 [ ] 커밋 해시 기재 [ ] Unity 컴파일 오류 없음 [ ] EditMode 전체 초록 [ ] 고친 PlayMode만 돌려 초록(없으면 생략) [ ] 타이틀에서 미리보기로 제목·키 조작 변경 즉시 변경 [ ] 지상·광산에서 미리보기로 제목·해상도·프레임·자동/제한없음 즉시 변경 [ ] 취소 시 이전 언어 복귀 [ ] 적용 후·다시 열기에도 유지 [ ] 적용 전 설정 밖 화면은 안 바뀜 [ ] 언어 드롭다운이 타이틀·지상·광산에서 아래로 열림 [ ] 해상도·프레임 방향 불변 [ ] 목록이 키 조작·하단 버튼을 안 가림 [ ] TMP가 위로 안 뒤집음 [ ] 새 SFX 없음 [ ] 프리팹·씬 YAML 손수정 없음 [ ] Gameplay→App 참조 없음 [ ] main 직접 커밋 없음 [ ] PR 안 만듦 [ ] 브랜치 삭제 안 함 [ ] #468·#469 미수정
