# B-223 결과: 자원 정산기 앞 HUD 안내 `상호작용: 광물 정산` 제거 (#466)

## 기준·브랜치·커밋
- 기준 main: `00199532` (origin/main, 2026-12-13 fetch). 문서 작성 시점의 `4389bfaf` 이후 B-221·B-222(#474)가 이미 병합되어 있어 최신 origin/main을 그대로 기준으로 했다.
- 브랜치: `MVP2-fix167` (원격에 같은 이름 없음 확인 — `MVP2-fix165`, `MVP2-fix166`만 존재).
- 커밋: `fa68116f` docs: B-223 문서 추가, `d39e6439` fix: 자원 정산기 HUD 상호작용 안내 제거 (프롬프트 B-223).
- PR: #475 (사용자 요청으로 생성. 문서의 "PR은 만들지 않는다"보다 사용자 지시를 따름). 병합은 하지 않았다.

## 바꾼 파일
### `sub-terra/Assets/_Project/Scripts/App/Integration/GameplayHazardStatusBridge.cs`
- 상수 `SettlementPromptKorean`("상호작용: 광물 정산"), `SettlementPromptEnglish`("Interact: Settle minerals") 삭제.
- `ApplyOutpostStatus`: `gameState.SetInteractionPrompt(BuildInteractionPrompt(status))` → `gameState.SetInteractionPrompt(string.Empty)`.
  - 기존 `BuildInteractionPrompt`는 정산기 분기 말고는 모두 빈 문자열을 돌려줬으므로, 분기만 지우면 반복문이 아무 일도 하지 않는다. 그래서 `BuildInteractionPrompt`와 그것만 쓰던 `IsCurrentInteractionFacility`를 함께 지우고 빈 문자열을 직접 넣었다. 시설 상태가 바뀔 때 상호작용 칸을 비우는 기존 동작은 그대로다.
- `RefreshFacilityLanguage`: 정산 안내를 새 언어로 다시 넣던 블록 삭제. 전력 상태 갱신과 `LanguageChanged` 구독은 유지.
- `GameState`, `HudPresenter`, `BasicHudView`, `BasicHUD.prefab`, `PromptB106HudBuilder`, `DemoObjectiveDirector`는 건드리지 않았다. `InteractionPromptText` 오브젝트도 그대로다.

### 새 테스트 `sub-terra/Assets/_Project/Tests/EditMode/App/Integration/PromptB223SettlementPromptTests.cs`
- `SettlementInRange_Active_InteractionPromptStaysEmpty(Korean/English)`: 정산기가 상호작용 거리 안·활성이어도 `InteractionPrompt`가 빈 문자열.
- `SettlementInRange_LanguageChanged_InteractionPromptStaysEmpty`: 정산기 앞에서 한→영→한 전환해도 빈 문자열.
- `DroneRescuePrompt_StillUsesInteractionPrompt`(한/영 × 체크포인트 여부 4건): 드론 구조 완료 안내가 여전히 `InteractionPrompt`에 들어감.

## 다른 곳의 같은 문구
- `Assets/_Project` 아래 `.cs`/`.prefab`/`.unity`/`.asset`에서 `광물 정산`, `Settle minerals` 검색 결과 이 파일 외에는 없음. 정산기 머리 위 이름표는 `자원 정산기`/`Settlement Terminal`로 별개 문구이며 그대로다.

## Test Runner
- 대상 fixture(`PromptB223SettlementPromptTests`, `PromptB51PowerInteractionTests`): 12/12 통과.
- EditMode 전체(변경 적용): Pass 3136 / Fail 34 / Skip 1.
- EditMode 전체(변경을 `git stash`로 뺀 기준선): Pass 3130 / Fail 33 / Skip 1.
- 차이: 변경 후에만 실패한 것은 `PromptB150MainMenuTests.DeleteButton_Hover_FadesInWhiteTrashIcon` 1건. 메인 메뉴 삭제 버튼 hover 연출 테스트로 이번 변경과 무관하며, 변경 적용 상태에서 해당 fixture만 다시 돌리자 통과했다(B150+B223+B51 29/29). 전체 실행 시 순서·타이밍에 따른 불안정으로 판단. 나머지 33건은 기준선과 동일(폰트 글리프, 패널 레이아웃, 배치 등 기존 실패).
- 전체 실행이 씬·프리팹·폰트·ProjectSettings 등을 다시 저장해 dirty가 생겨 `git restore`로 되돌렸다(lessons `2026-11-17-issue306-editmode-flag-filter.md`에 기록된 기존 현상).
- PlayMode: 고친 PlayMode 테스트가 없어 생략.

## 플레이어 시점
에디터 Play(Bootstrap 시작) → MCP로 `Mine_Demo_Integration` 로드 → 무료 지갑으로 전진기지 코어·자원 정산기를 배치 → 플레이어를 정산기 옆(거리 0.65, 상호작용 범위 2)으로 이동해 확인했다. 전력 연결 상태(supply 10, 활성 시설 1)와 정산기 이름표(`자원 정산기` / `Settlement Terminal`) 표시로 정산기가 상호작용 대상임을 확인했다.

1. 정산기 앞, 한국어: `GameState.InteractionPrompt`와 `InteractionPromptText.text` 모두 빈 문자열. 장면의 활성 TMP 중 `광물 정산` 문구 없음. — **값으로 확인**. 단, 이 경로(메인 메뉴에서 광산 직접 로드)는 저장 복원 게이트 때문에 HUD 캔버스가 숨겨져 있어 HUD 화면 자체는 캡처로 보지 못했다 → 화면상 확인은 **미검증**.
2. E로 정산 창을 연 상태: **미검증**(창을 열지 않음). 정산 창 안 문구는 이번 변경 경로와 무관.
3. 정산기에서 벗어났을 때 빈 틈: **미검증**(화면). `InteractionPromptText`는 레이아웃 그룹이 없어 빈 문자열이면 그려지지 않는다는 구조만 확인. 깊이·골드·화물 표시 코드는 변경 없음.
4. 영어 전환 후 정산기 앞: `InteractionPrompt`·HUD 텍스트 모두 빈 문자열, `Settle minerals` 없음 — **값으로 확인**, 화면은 **미검증**. 끝난 뒤 한국어로 되돌림.
5. 가스·산소·전력 표시: 전력 상태 값은 정상 갱신 확인. 가스·산소 표시는 **미검증**(코드 경로 변경 없음).
6. 다른 시설 이름표·상호작용: 정산기 이름표 정상 표시 확인. 보관함·충전기·보건소는 **미검증**(B-51 테스트로 보관함·충전기 상호작용 문구가 비어 있음은 통과).

## 완료 체크리스트
- [x] `MVP2-fix167` push
- [x] 커밋 해시 `d39e6439`
- [x] 컴파일 오류 없음
- [x] EditMode 전체, 새 실패 없음 (B150 1건은 단독 재실행 통과, 무관)
- [x] 고친 PlayMode만(없음 → 생략)
- [ ] 한국어에서 정산기 앞 HUD에 정산 안내 없음 — 값 확인, 화면 미검증
- [ ] 영어에서도 없음 — 값 확인, 화면 미검증
- [ ] 정산 창을 열어도 없음 — 미검증
- [ ] 벗어나도 빈 틈 없음 — 미검증
- [x] 드론 구조 완료 안내 그대로 (EditMode 테스트)
- [ ] 가스·산소·전력 표시 그대로 — 전력만 확인, 가스·산소 미검증
- [ ] 시설 이름표·정산 창 문구 그대로 — 정산기 이름표만 확인
- [x] 프리팹·씬 YAML 손수정 없음
- [x] 새 SFX 없음
- [x] main 직접 커밋 없음
- [ ] PR 안 만듦 — 사용자 요청으로 #475 생성
- [x] 브랜치 삭제 안 함
- [x] #466 미수정
