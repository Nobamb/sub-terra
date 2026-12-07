# B-219 결과: 설정 언어 미리보기 새로고침(#468)과 언어 드롭다운 아래 열림(#469)

## 기준·브랜치·커밋
- 기준 main: `6efeeaa93bee8c3be62be22c9dd0ab1677fe46f6` (`git fetch` 후 `origin/main`과 같음)
- 브랜치: `MVP2-fix163` (원격에 같은 이름 없음, `MVP2-fix162`까지 존재)
- 커밋: `87bc3c66` fix(코드·테스트·교훈). 이 보고서와 프롬프트 문서는 뒤의 docs 커밋에 들어간다.
- push·PR: 사용자 요청으로 `MVP2-fix163`을 push하고 main 대상 PR을 열었다(문서의 'PR은 만들지 않는다'보다 사용자의 직접 요청을 따름).

## 바꾼 파일
| 파일 | 내용 |
|---|---|
| `Scripts/App/UI/MainMenu/SettingsMenuSkin.cs` | 언어 템플릿도 아래로(앵커 y=0·피벗 y=1·위치 y=-2). `FitDropdownTemplates`에 언어 포함. `EnsureLanguageListClearance`로 '키 조작 변경'만 필요한 만큼 내림. `ListHeight`·`CardRect` 공개 도우미 |
| `Scripts/App/UI/MainMenu/SettingsSession.cs` | `ResolutionPresets.ApplyOptionLabels`, `LanguageOptionLabels`(언어 목록은 화면 언어와 무관하게 `한국어`/`English`로 고정), 공용 `SettingsDropdownLabels.Apply`(개수가 같아도 문구를 다시 씀). 프레임도 같은 도우미 사용 |
| `Scripts/App/UI/MainMenu/ControlSchemePanel.cs` | `SetLanguagePreview(code)`: 키 조작 변경·돌아가기 버튼과 단말 글자를 초안 언어로 그림. 이후 열기·순환도 같은 언어 |
| `Scripts/App/UI/MainMenu/MainMenuView.cs` | 미리보기에 언어 옵션 문구와 조작 패널 언어 추가. 해상도·언어 옵션은 개수가 같아도 문구 갱신 |
| `Scripts/App/UI/SurfaceBase/SurfaceBaseView.cs` | 미리보기에 제목·적용/취소/기본값·해상도 옵션(0번 자동)·언어 옵션 추가. `SetSettingsDraft`도 초안 언어로 그림. 공개 `RefreshSettingsLanguagePreview()`(창이 켜져 있을 때만). 미리보기 중 음량 변경도 섹션 제목을 초안 언어로 유지 |
| `Scripts/App/UI/SurfaceBase/SurfaceBaseBinder.cs` | `RefreshLanguage`에서 열린(닫히는 중 포함) 설정 창을 다시 그림 |
| `Tests/EditMode/App/UI/PromptB219SettingsLanguagePreviewTests.cs` (+ `.meta`) | 새 EditMode 7개 |
| `init/rules/lessons/2026-12-07-b219-reopen-during-close-reads-stale-window.md` | 검증 중 실수 교훈 |

프리팹·씬 YAML 수정 없음. 새 SFX·`SfxId`·`SfxLibrary` 변경 없음. Gameplay 코드 변경 없음.

## 미리보기·취소·적용·다시 열기
- 원인: 지상·광산 `RefreshSettingsLabels`에 제목·하단 버튼·해상도 자동 문구가 없었다. 두 화면 모두 '키 조작 변경'은 `ControlSchemePanel`이 적용 언어로만 그렸다. 해상도·언어 옵션은 개수가 같으면 문구를 다시 쓰지 않았다. 지상 `SetSettingsDraft`는 `PreviewLanguage` 없이 그렸다.
- 이제 언어를 고르면(적용 전) 제목, 키 조작 변경, 해상도·프레임 라벨, 해상도·프레임 0번 '자동(기본값)', 프레임 끝 '제한없음', 적용/취소/기본값, 섹션 제목이 바로 바뀐다. 언어 목록 항목만은 사용자 요청에 따라 화면 언어와 무관하게 각 언어의 자기 이름(`한국어`, `English`)으로 고정한다. 영어 화면에서도 `Korean`으로 바뀌지 않는다. `PreviewLanguage`는 여전히 `LanguageChanged`를 내지 않아 설정 밖 화면은 그대로다.
- 취소: 바인더가 적용값으로 되돌린 초안을 `SetSettingsDraft`로 넣어 같은 경로로 이전 언어 글자가 돌아온다.
- 적용: 초안 = 적용 언어가 되고, 지상은 `LanguageChanged` 때 열린 창을 다시 그린다. 다시 열어도 같은 언어다.

## 드롭다운 아래 열기와 가림 회피
- 런타임에서 세 드롭다운 모두 아래로 연다. 언어 템플릿 높이는 2 × 28 = 56(기존 84)이다.
- 언어 줄 아래(카드 기준 y=-163)에서 목록 끝 = -163 - 2 - 56 = -221이다. 여백 6을 두면 '키 조작 변경' 윗변은 -227 이하여야 한다. 기존 윗변 -200.5라 26.5px 내렸다(중심 -231 → -257.5). 배경음·효과음 줄이 추가된 런타임에서는 전체가 -52 이동하므로 간격은 같다.
- 내린 버튼은 카드 그림의 '조작' 본문 칸 가운데(약 -255)에 놓인다. 아랫변 -288과 하단 버튼 윗변 -320 사이는 32px다. 조작 제목(`ControlsTitle`)과 하단 버튼 위치는 바꾸지 않았다.
- 이미 간격이 충분하면 아무것도 하지 않아 다시 열어도 더 내려가지 않는다(테스트로 확인).
- TMP 뒤집힘: 카드가 자리를 잡은 뒤 연 목록은 타이틀·지상·광산 모두 `pivot=(0.5, 1)`로 아래로 열렸다. 예외로, 설정을 연 **같은 프레임**에 스크립트로 `Show()`하면 카드가 아직 화면 위(등장 시작 y=850)에 있어 TMP가 위로 뒤집는다. 이때 드롭다운도 화면 밖이라 사람이 클릭할 수 없는 상태다.

## 테스트
### EditMode
- 관련 묶음(B219·B116·드롭다운 템플릿·B157·B104): 56개 통과, 0 실패. 언어 목록 이름 고정 후 다시 컴파일해 재실행했고, 다시 56개 통과했다.
- B219 단독: 7개 통과.
- 전체(스크립트 리로드 뒤): 통과 3,111 / 실패 33 / 건너뜀 1. 실패 33개는 모두 B-218 최종 전체 결과(`Builds/B218/editmode-final/EditMode-results.xml`, 실패 34)에 있던 것이다. 새 실패는 0개다. B-218에서 한 번 실패했던 `PromptB150MainMenuTests.DeleteButton_Hover_FadesInWhiteTrashIcon`은 이번에 통과했다.
- 전체 실행이 다시 저장한 범위 밖 에셋(`MainMenuPanel.prefab`, `InventoryPanel.prefab`, `ViewSocket.prefab`, `Mine_Demo_Integration.unity`, `NotoSansKR-Regular_SDF.asset`, `ProjectSettings/*` 등)은 `git restore`로 되돌렸다.
- 새 테스트 내용: 타이틀·지상 프리팹 각각에서 언어 값을 바꾸면(적용 전) 제목·키 조작·해상도 0번·프레임 0번/끝·적용/취소/기본값·디스플레이·라벨이 바뀌는지, 언어 옵션은 영어 화면에서도 `한국어`/`English`로 유지되는지 본다. 설정 밖 `SettingsButton` 문구는 유지되는지, 적용 언어가 그대로인지도 본다. 취소(`SetSettingsDraft` 한국어) 복귀와 영어 초안으로 다시 열기를 확인한다. 지상은 창이 꺼져 있으면 다시 그리지 않고 켜져 있으면 다시 그리는지 본다. 스킨이 붙은 런타임에서는 세 드롭다운이 아래 방향인지, 언어 목록이 키 조작·적용·취소·기본값과 겹치지 않고 카드 안에 있는지, 키 조작 버튼이 하단 버튼 위에 있는지, 다시 열어도 위치가 그대로인지 확인한다.
- 기존 `PromptB116SettingsRangeTests.EnglishLanguageDropdown_RewritesUnlimited`와 `SurfaceBaseSettingsDropdownTemplateTests`(프리팹 방향 아래)는 통과한다.

### PlayMode
- 추가·수정한 PlayMode 테스트가 없어 실행하지 않았다.

### 플레이 확인 (Bootstrap → 타이틀 → 이어하기 슬롯 1 → 지상 → 광산, MCP로 버튼·드롭다운 조작과 화면 캡처)
| 항목 | 타이틀 | 지상 | 광산 |
|---|---|---|---|
| 1. 언어 목록 아래로, 키 조작·하단 버튼 안 가림 | 확인 | 확인 | 확인 |
| 해상도·프레임 아래로 | 프레임 확인 | 프레임 확인 | 미검증(해상도·프레임 목록은 열지 않음) |
| 2. 적용 전 미리보기로 전체 문구 전환 | 한→영 확인 | 영→한 확인 | 한→영 확인 |
| 3. 취소 후 다시 열면 이전 언어 | 확인 | 미검증(지상에서는 취소 대신 적용으로 진행) | 확인 |
| 4. 적용 후 유지, 다시 열기 | 확인(영어) | 적용 직후 닫히는 창 제목 '설정' 확인, 다시 열기 미검증 | 확인(영어) |
| 설정 밖 화면은 적용 전 그대로 | 확인(타이틀 버튼) | 확인(기지 라벨 영어 유지) | 확인(HUD 한국어 유지) |
- 해상도 드롭다운 목록은 세 곳 모두 직접 펼쳐 보지 않았다(방향은 EditMode 런타임 테스트로만 확인).
- 실제 마우스 클릭 대신 `onClick.Invoke`·`TMP_Dropdown.value`·`Show()`로 조작했다. 실제 마우스 입력은 미검증이다.
- 끝에 언어를 한국어로 적용해 되돌렸다. 플레이 중 자동 저장으로 바뀐 슬롯 1 파일 3개는 플레이 전 백업으로 바이트 단위로 복원했다.
- 언어 목록 이름 고정 후 타이틀에서 영어 미리보기 상태로 목록을 열어 `한국어`/`English` 표시를 확인했다. 적용하지 않고 종료했고, 부팅 때 다시 써진 슬롯 1 파일도 백업으로 복원했다.
- 플레이 중 Console 빨간 오류 없음.

## 완료 체크리스트
- [x] `MVP2-fix163` push 확인
- [x] 커밋 해시 기재 (`87bc3c66`)
- [x] Unity 컴파일 오류 없음
- [ ] EditMode 전체 초록 — 새 실패 0, 기존 실패 33(B-218 기준선과 같음)
- [x] 고친 PlayMode만 돌려 초록 — 해당 없음(생략)
- [x] 타이틀에서 미리보기로 제목·키 조작 변경 즉시 변경
- [x] 지상·광산에서 미리보기로 제목·해상도·프레임·자동/제한없음 즉시 변경
- [x] 취소 시 이전 언어 복귀 (타이틀·광산 플레이, 지상은 EditMode)
- [x] 적용 후·다시 열기에도 유지 (타이틀·광산 플레이, 지상은 EditMode·닫히는 창)
- [x] 적용 전 설정 밖 화면은 안 바뀜
- [x] 언어 드롭다운이 타이틀·지상·광산에서 아래로 열림
- [x] 해상도·프레임 방향 불변 (아래)
- [x] 목록이 키 조작·하단 버튼을 안 가림
- [x] TMP가 위로 안 뒤집음 (카드가 자리 잡은 뒤 기준)
- [x] 새 SFX 없음
- [x] 프리팹·씬 YAML 손수정 없음
- [x] Gameplay→App 참조 없음
- [x] main 직접 커밋 없음
- [ ] PR 안 만듦 — 사용자 요청으로 PR 생성
- [x] 브랜치 삭제 안 함
- [x] #468·#469 미수정
