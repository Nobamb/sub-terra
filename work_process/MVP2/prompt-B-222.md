# B-222 보건소 이름표를 다른 시설처럼 낮추기 (#467)

## 목표
보건소에 가까이 가면 이름표(`보건소` / `Clinic`)가 충전기 이름표보다 약 0.6칸 위에 떠 있다. 하트가 가장 높이 떴을 때도 이름표와 겹치지 않는 선까지만 낮춰, 충전기 이름표 높이에 가깝게 맞춘다. 충전기·보관함·자원 정산기 이름표와 하트 연출은 바꾸지 않는다. 관련: #467, PR #445. B-221(미니맵, `MVP2-fix165`)과는 따로 진행한다.

## 브랜치
1. `git fetch` 후 최신 `origin/main`에서 새 브랜치 **`MVP2-fix166`**를 만든다. 이 문서를 쓸 때 main은 `4389bfaf0ac2b1d39ce12af4ccf69cac5052ebae`(PR #472, B-220)이다. 원격에 `MVP2-fix165`·`MVP2-fix166`은 없다. B-221 브랜치에서 따지 않는다.
2. 원격에 같은 이름이 있으면 비어 있는 다음 번호를 쓰고, 그 이유를 보고서에 적는다. 브랜치는 지우지 않는다.

## 절대 규칙 (git-commit.md 11)
1. `main`에는 직접 커밋하거나 push하지 않는다(11-2). 변경은 `MVP2-fix166`(또는 실제로 쓴 번호)에서만 한다.
2. 브랜치는 push만 한다. **PR은 만들지 않는다.** PM이 PR을 열고 확인한 뒤 병합한다. 브랜치는 지우지 않는다.
3. GitHub 이슈 #467의 체크박스, 댓글, 닫기는 건드리지 않는다.
4. 새 음원, 새 `SfxId`, `SfxLibrary` 변경은 없다. 프리팹·씬 YAML을 손으로 고치지 않는다. 이름표 문구는 기존 `ItemDisplayNames.LocalizedBuilding`(`FacilityProximityLabelController.cs` 145행)을 그대로 쓴다. 새 문구를 코드에 넣지 않는다.

## 현재 상태 (main `4389bfaf`)
- `sub-terra/Assets/_Project/Scripts/App/Integration/FacilityNameTagAnchor.cs`
  - 11행 `Gap = 0.1f`, 14행 `ClinicHeartHalfHeightFactor = 0.65f`.
  - 기본 25행: 시설 그림 `SpriteRenderer.bounds`(투명 여백 포함 스프라이트 전체) 윗면 + `Gap`. 충전기·보관함·정산기는 이 값만 쓴다.
  - 보건소만 26-29행에서 더한다. `reserveClinicHeartSpace && BuildingId == ClinicBasic`일 때 `IconLift` 0.42 + `IconRise` 0.28 + `bounds.size.x × IconWidth(0.34) × 0.65`.
- 호출: `FacilityProximityLabelController.cs` 146행은 모든 근접 이름표에 `reserveClinicHeartSpace: true`를 넘기지만, 26행 조건 때문에 보건소만 올라간다. CCTV 쪽 `BuildingInstanceFacilityLocator.cs` 60행은 기본값(false)이라 보건소도 기본 높이.
- 이름표 피벗은 아래 가운데(`sub-terra/Assets/_Project/Scripts/App/UI/FacilityNameTag/FacilityNameTagVisual.cs` 130행). `Compute`가 주는 위치 = 이름표 아래 변. `TagRect`(컨트롤러 388-392행)도 anchor.y부터 위로 잡는다.
- 하트 연출(`sub-terra/Assets/_Project/Scripts/Gameplay/Building/FacilityIdleEffects.cs`):
  - 중심 282-283행 = **보이는 그림** 사각형의 `ClinicTower`(0.50, 0.99, `FacilityIdleAnchors.cs` 51행) + 위로 `IconLift + IconRise × 진행`. 보이는 사각형은 `FacilityIdleAnimation.cs` 316-322행에서 `FacilityGroundedVisual.GetVisibleBounds`로 잡는다.
  - 아이콘 크기 137행 = `IconWidth` × 보이는 폭. 완료 순간 최대 약 1.16배(146행), 박동 최대 1.08배(310-311행).
  - 하트 그림은 160px 셀 안에서 위 17px·아래 13px이 투명하다. 실제 하트 꼭대기는 셀 반높이(0.5)가 아니라 중심에서 셀의 약 0.394 위.
  - + 입자(323-325행)는 하트 중심에서 최대 `0.75 × 크기` 위까지 올라간다.
- 어긋남의 원인: 이름표는 스프라이트 **전체** 윗면(보건소는 보이는 윗면보다 약 0.31칸 위)을 기준으로 올리고, 하트는 **보이는 그림**을 기준으로 뜬다. 게다가 반높이 0.65(실제 약 0.394)와 스프라이트 전체 폭(약 2.16, 보이는 폭 1.8)을 써서 여유가 겹친다.
- 대략값(시설 루트 기준, 프리팹 + 런타임 접지 `FacilityGroundedVisual.Apply` 계산):
  - 하트 꼭대기 최대 약 0.99(완료+박동). + 입자 꼭대기 약 1.2.
  - 지금 보건소 이름표 아래 변 약 1.59(여유 약 0.6칸).
  - 충전기(런타임 2×2, `BuildingInstance.cs` 15-16행) 이름표 약 0.98.
  - 보건소 이름표를 약 1.05~1.1까지 내리면 하트와 약 0.05~0.1칸 떨어지고 충전기와는 약 0.1칸 차이가 된다. 이슈의 "충전기 이름표 높이에 가깝게"에 맞는다.
- 테스트: `sub-terra/Assets/_Project/Tests/EditMode/App/UI/FacilityNameTagTests.cs` `ProximityAnchor_ClearsClinicHeartAndKeepsOtherAnchors` 252-284행. 266-267행 `heartPeak = roof + IconLift + IconRise + 폭×IconWidth×0.625`. 271행 보건소 근접 위치 > `heartPeak`. 272-273행 예약 없는 보건소 = `roof + Gap`(CCTV). 274-275행 충전기는 예약 여부와 관계없이 같다. 테스트 그림은 64×32 합성 스프라이트라 투명 여백이 없다.

## 할 일
1. `FacilityNameTagAnchor`의 보건소 추가분(26-29행)만 바꾼다. 이름표 아래 변이, 하트가 가장 높이 떠 완료·박동으로 커진 **하트 꼭대기보다 약 0.05~0.1칸** 위에 오게 한다.
   - 권장: 보건소 그림의 보이는 사각형(`FacilityGroundedVisual.GetVisibleBounds`, public, `FacilityGroundedVisual.cs` 85행)을 그림 트랜스폼으로 월드 좌표로 바꿔 하트 중심 최대 높이(`ClinicTower` 0.99 + `IconLift` + `IconRise`)를 구하고, 거기에 하트 꼭대기(아이콘 크기 × 약 0.394 × 최대 배율 약 1.25)와 작은 간격을 더한다. `IdleFxContext`는 internal이라 쓰지 않는다.
   - 보이는 사각형을 못 구하면 기존 식에서 빼는 고정 여유를 쓴다. 값은 상수로 두고 이유를 주석에 적는다. 그림을 못 찾는 폴백(35-36행)은 그대로 둔다.
2. 바꾸지 않는 것: `FacilityIdleAnchors`의 `IconLift`/`IconRise`/`IconWidth`/`ClinicTower`, 하트 연출, 146행의 `true`, CCTV 기준점(예약 없음), 보건소가 아닌 시설 이름표.
3. 테스트 252-284행을 고친다. 보건소 근접 이름표는 예전 추가량(`IconLift + IconRise + 폭×IconWidth×0.65`)보다 낮고, 하트 꼭대기(합성 그림 기준: 그림 꼭대기 근처 `ClinicTower` + `IconLift` + `IconRise` + 아이콘 크기 × 약 0.394)보다는 위. 272-275행(CCTV 기준점, 충전기 불변)은 유지한다. PlayMode `CoreCctvPopupPlayModeTests.cs` 1156행은 예약 없는 호출이라 영향이 없어야 한다. 깨지면 원인을 보고서에 적는다.

## 테스트

### Unity Test Runner
1. Unity에서 이 브랜치를 연다. `Window > General > Test Runner`.
2. **EditMode** → **Run All**. `FacilityNameTagTests.ProximityAnchor_ClearsClinicHeartAndKeepsOtherAnchors`가 초록이고, 새 실패가 없어야 한다.
3. **PlayMode**는 **추가하거나 고친 테스트만** 실행한다. 없으면 생략한다.

### 플레이어 시점
1. Play → 새 게임 또는 이어하기로 **지상 기지**에 간다. 보건소와 충전기를 가까이 두고, 둘 다 이름표가 뜨는 자리에 선다. 보건소 이름표 `보건소`의 아래 변이 충전기 이름표와 거의 같은 높이이거나 조금(약 0.1칸) 위면 통과. 지금처럼 충전기보다 반 칸 넘게 높으면 실패다.
2. 보건소를 이용해 하트가 떠오르게 한다. 하트가 가장 높이 올라가고 커지는 순간(완료 순간, 두근거릴 때) 이름표 아래 변이 하트 위에 살짝 떨어져 있으면 통과. 하트가 이름표 테두리나 글자를 가리면 실패다. + 입자는 하트보다 조금 더 위로 올라가 이름표 아래쪽을 스칠 수 있다. 보이면 보고서에 적는다(실패로 보지 않는다).
3. 보관함·자원 정산기 가까이 가서 이름표 높이가 전과 같은지 본다. 달라졌으면 실패다.
4. 설정에서 언어를 **English**로 적용하고 1을 다시 한다. 이름표가 `Clinic`이고 높이 관계는 같아야 한다. 끝나면 한국어로 되돌려 적용한다.

## 완료 후
- 한국어 conventional 커밋(예: `fix: 보건소 이름표를 하트 바로 위로 낮춤 (프롬프트 B-222)`)을 `MVP2-fix166`에 일반 push한다. PR이나 브랜치 삭제는 하지 않는다.
- 실수를 고쳤다면 `init/rules/lessons/YYYY-MM-DD-b222-주제.md` 하나로 기록한다.
- GitHub 이슈는 고치지 않는다.
- 결과 보고서 `work_process/MVP2/B-222-clinic-nametag-height-result.md`: 기준 main, 브랜치, 커밋, 바꾼 식, 하트 꼭대기와 이름표 간격, 충전기와의 남은 높이 차, Test Runner와 위 1~4. 직접 못 본 항목은 "미검증".
- **완료 체크리스트**: [ ] `MVP2-fix166` push [ ] 커밋 해시 [ ] 컴파일 오류 없음 [ ] EditMode 전체, 새 실패 없음 [ ] 고친 PlayMode만(없으면 생략) [ ] 보건소 이름표가 이전보다 낮고 충전기와 비슷함 [ ] 하트 최대 높이에서도 안 겹침 [ ] 충전기·보관함·정산기 높이 불변 [ ] CCTV 기준점 불변 [ ] 하트 연출 불변 [ ] 새 SFX 없음 [ ] 프리팹·씬 YAML 손수정 없음 [ ] main 직접 커밋 없음 [ ] PR 안 만듦 [ ] 브랜치 삭제 안 함 [ ] #467 미수정
