# B-222 결과: 보건소 이름표를 하트 바로 위로 낮춤 (#467)

## 기준·브랜치·커밋
- 기준 main: `7855fbbf` (PR #473, B-221 병합). 문서 작성 시점의 `4389bfaf`(PR #472) 뒤에 B-221이 병합되어 `git fetch` 후 최신 `origin/main`에서 땄다.
- 브랜치: `MVP2-fix166` (원격에 같은 이름 없음 확인).
- 커밋: 아래 "커밋" 항목 참고.
- push·PR: `MVP2-fix166`를 push했고, 사용자 요청으로 main 대상 PR #474를 열었다(문서의 'PR은 만들지 않는다'보다 사용자의 직접 요청을 따름). 브랜치 삭제와 #467 수정은 하지 않았다.

## 바꾼 파일
| 파일 | 내용 |
|---|---|
| `Scripts/App/Integration/FacilityNameTagAnchor.cs` | 보건소 근접 이름표 추가분(기존 26-29행)만 새 식으로 바꿈 |
| `Tests/EditMode/App/UI/FacilityNameTagTests.cs` | `ProximityAnchor_ClearsClinicHeartAndKeepsOtherAnchors`의 하트 꼭대기 기준과 "이전보다 낮음" 검사 |

프리팹·씬 YAML 손수정 없음. 새 SFX, `SfxId`, `SfxLibrary` 변경 없음. `FacilityIdleAnchors`·하트 연출·`FacilityProximityLabelController` 146행 `true`·CCTV 기준점은 그대로다.

## 바꾼 식
이전: `y = 스프라이트 전체 윗면 + Gap + IconLift + IconRise + 스프라이트 전체 폭 × IconWidth × 0.65`

이후 (`ClinicHeartClearanceY`):
1. 하트 연출(`FacilityIdleAnimation.BuildContext`)과 똑같이, 그림이 `Simple`이면 `FacilityGroundedVisual.GetVisibleBounds(sprite)`, 아니면 `renderer.size` 사각형을 그림 트랜스폼으로 월드 좌표로 바꾼다.
2. 하트 중심 최대 높이 = 보이는 아래 + 보이는 높이 × `ClinicTower.y`(0.99) + `IconLift` + `IconRise`
3. 하트 꼭대기 = 중심 + `IconWidth` × 보이는 폭 × 0.394(투명 여백을 뺀 실제 반높이) × 1.25(완료 튀어 오름 1.16 × 박동 1.08)
4. 이름표 아래 변 = 하트 꼭대기 + 0.08칸

상수 `ClinicHeartTopFactor`(0.394), `ClinicHeartMaxScale`(1.25), `ClinicHeartClearance`(0.08)에 이유를 주석으로 남겼다. 보이는 사각형은 항상 구해지므로 별도의 고정 여유 폴백은 두지 않았다. 그림을 못 찾을 때의 폴백(`FallbackHeight`)은 그대로다.

## 측정값 (편집기, 실제 프리팹 + `BuildingInstance.Initialize`로 런타임 접지 적용, 시설 루트 기준 칸)
| 항목 | 값 |
|---|---|
| 보건소 근접 이름표 (이전) | 1.589 |
| 보건소 근접 이름표 (이후) | **1.072** (0.517칸 낮아짐) |
| 보건소 하트 꼭대기 최대 (완료 + 박동) | 0.992 → 이름표와 **0.08칸** 간격 |
| 보건소 + 입자 꼭대기 최대 (추정) | 약 1.264 → 이름표 아래 변보다 약 0.19 위까지 갈 수 있음 (문서상 실패 아님) |
| 충전기(2×2) 근접 이름표 | 0.982 (변화 없음) → 보건소와 **0.09칸** 차이 |
| 보건소 CCTV 기준점(예약 없음) | 0.411 (변화 없음) |

## 테스트
### Unity Test Runner
- EditMode 전체(편집기 플래그 실행, 2026-12-12 00:17 시작): 통과 3,130 / 실패 33 / 건너뜀 1. B-218 기준선(`Builds/B218/editmode-final/EditMode-results.xml`)과 이름을 비교했다. **새 실패 0개.** 33개 모두 기준선에 있다(B-221과 같은 수).
- `FacilityNameTagTests.ProximityAnchor_ClearsClinicHeartAndKeepsOtherAnchors`: 통과(실패 목록에 없음).
- PlayMode: 추가하거나 고친 테스트가 없어 생략. `CoreCctvPopupPlayModeTests.cs` 1156행은 예약 없는 호출이라 식이 바뀌지 않는다.
- 테스트 실행이 건드린 에셋(`NotoSansKR-Regular_SDF.asset`, `InventoryPanel`/`MainMenuPanel`/`ViewSocket` 프리팹, `Mine_Demo_Integration.unity`, `TimeManager.asset`, 퀘스트 마스크 meta, 103 메인 메뉴 PNG)은 `git restore`로 되돌렸다.

### 플레이어 시점
1. 보건소·충전기 이름표 높이 비교: **미검증** (편집기 수치로만 1.072 대 0.982 확인)
2. 하트 최대 높이에서 겹침: **미검증** (수치상 0.08칸 간격)
3. 보관함·자원 정산기 높이 불변: **미검증** (코드상 보건소 조건 분기만 바뀜)
4. English에서 `Clinic`: **미검증** (문구 코드 변경 없음)

## 완료 체크리스트
- [x] `MVP2-fix166` push
- [x] 커밋 해시 (아래)
- [x] 컴파일 오류 없음
- [x] EditMode 전체, 새 실패 없음
- [x] 고친 PlayMode만 (없어서 생략)
- [ ] 보건소 이름표가 이전보다 낮고 충전기와 비슷함 (수치 확인, 플레이 미검증)
- [ ] 하트 최대 높이에서도 안 겹침 (수치 확인, 플레이 미검증)
- [x] 충전기·보관함·정산기 높이 불변 (코드·충전기 수치)
- [x] CCTV 기준점 불변
- [x] 하트 연출 불변
- [x] 새 SFX 없음
- [x] 프리팹·씬 YAML 손수정 없음
- [x] main 직접 커밋 없음
- [ ] PR 안 만듦 (사용자 요청으로 PR #474 생성)
- [x] 브랜치 삭제 안 함
- [x] #467 미수정

## 커밋
- `04286796` fix: 보건소 이름표를 하트 바로 위로 낮춤 (코드·테스트)
- 이 보고서는 뒤의 docs 커밋에 들어간다.
