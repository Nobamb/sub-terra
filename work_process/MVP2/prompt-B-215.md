# B-215 건설 창 완충판 미리보기 중앙 정렬 + 설명 「10%」 (#349 남은 항목)

## 목표
#349의 남은 두 항목만 끝낸다. 이미 끝난 이름 변경, 높이 조절, 착지 피해 10%, 아트 분리, 힌트 홀로그램은 건드리지 않는다.
1. 건설 창에서 완충판을 고르면, 미리보기(상세 아이콘)가 칸 **중앙**에 보이고, 지금 월드의 낮은 완충판 모습과 맞는다.
2. 같은 창의 시설 설명에서 「약 10%」를 「10%」로 바꾼다(「약」만 뺀다).
관련: #349(이 작업의 남은 항목), #333(비용·옛 규칙), #367(천장 끼임, 이번 범위 아님). 가이드 문구는 #362에서 따로 다뤘다.

## 브랜치
1. `git fetch` 후 최신 `origin/main`에서 새 브랜치 **`MVP2-fix159`**를 만든다. fix158은 B-214가 썼다. 이 문서를 쓸 때 main은 `c22a9023bc7e5d5bf8bb5eced8f2f2a131ef733f`이다(#428 병합 후).
2. 원격에 같은 이름이 있으면 비어 있는 다음 번호를 쓰고, 그 이유를 보고서에 적는다. 브랜치는 지우지 않는다.
3. B-216(#415, `MVP2-fix160`)과 겹치는 파일은 없다. 같이 진행 중이어도 rebase는 필요 없다.

## 절대 규칙 (git-commit.md 11)
1. `main`에는 직접 커밋하거나 push하지 않는다. 변경은 `MVP2-fix159`(또는 실제로 쓴 번호)에서만 한다.
2. 브랜치는 push만 한다. **PR은 만들지 않는다.** PM이 PR을 열고 확인한 뒤 병합한다. 브랜치는 지우지 않는다.
3. GitHub 이슈의 체크박스, 댓글, 닫기는 건드리지 않는다(#349 포함).
4. 새 음원, 새 `SfxId`, `SfxLibrary` 변경은 없다.
5. 프리팹·씬 YAML을 손으로 고치지 않는다. 아이콘 참조는 데이터 에셋과 빌더로 바꾼다. Gameplay 코드가 App을 참조하지 않게 한다.
6. 완충판의 높이 값, 피해 비율, 월드 그림(`cushion_pad_top.png`, `cushion_pad_post.png`), 설치 비용, 높이 조절·홀로그램 동작은 바꾸지 않는다. 건설 창 레이아웃을 다른 시설까지 밀거나 옮기지 않는다.

## 현재 상태 (main `c22a902`)
- #349의 기능 항목은 main에 있다. 완료 조건에서 비어 있는 것은 미리보기 중앙 정렬과 설명 「약」 제거뿐이다.
- 건설 창: `B`로 연다. `BuildingMenuView.detailIcon`이 `Building_Support_Basic`의 `icon`을 넣고 `preserveAspect`를 켠다. `DetailIcon` 칸은 이미 가운데 피벗(앵커 늘림, sizeDelta -8, pivot 0.5)이다.
- 지금 아이콘은 `Art/Facilities/MVP/support_pillar_mine.png`(256×563 RGBA, 옛 키 큰 버팀목). 월드는 낮은 `cushion_pad_top.png`(256×150)와 타일 기둥 `cushion_pad_post.png`(100×142)를 쓴다. 아이콘과 월드 그림이 달라, 미리보기에서 한쪽으로 쏠리거나 옛 키 큰 기둥이 보인다.
- 이 PNG의 스프라이트 시트에 `support_pillar_mine_0`(rect 2,0,252×561, pivot 0,0)가 있다. Tight mesh(`spriteMeshType: 1`)다. 가이드 스킨 `GameGuideSkin`의 `fac.support`와 `PromptB140GameGuideSkinBuilder`가 같은 파일을 쓰므로, **이 파일을 덮어쓰지 않는다.**
- 한국어 설명은 `Data/Buildings/Building_Support_Basic.asset`의 `description`: 「착지 피해를 약 10%로 줄여 주는 발판입니다. 위에 서서 위/아래 방향키로 높이를 조절합니다.」
- 같은 문장을 덮어쓰는 빌더가 두 곳이다. `Editor/DataValidation/MvpDataAssetBuilder.cs`(EnsureBuilding 호출), `PromptB199CushionPadBuilder.cs`의 `Description` 상수. 빌더를 다시 돌리면 에셋 문구가 되돌아가므로 둘 다 고친다.
- 영어 건설 창은 `LocalizationService`의 `building.support.basic.description`: "Reduces fall damage to about 10% of normal. …"를 쓴다(`Get(id + ".description", asset설명)`). 한국어 키는 없고 에셋이 폴백이다.
- 아래 문구에도 「약 10%」가 있지만, #349 범위(건설 창 설명)가 아니므로 **이번엔 바꾸지 않는다.** 퀘스트 `DemoObjectiveCatalog`(및 영어 `place_support_in_danger`), `PhaseQPanelLayoutBuilder`.

## 할 일
### 1. 건설 창 미리보기 중앙 정렬
1. 새 메뉴 아이콘을 만든다. 예: `Art/Facilities/MVP/cushion_pad_menu.png`. 월드의 윗면+짧은 기둥(기본/최소 높이)을 한 장으로 합성하거나, 같은 모습으로 그린다. 옛 키 큰 버팀목을 쓰지 않는다.
2. 투명 여백을 사방에 비슷하게 두고, 피벗은 중앙(0.5, 0.5), Import는 **Full Rect**(Tight 아님)로 해 UI Image가 칸 한가운데에 오게 한다. 크기는 다른 시설 아이콘과 크게 어긋나지 않게(정사각이나 짧은 세로).
3. `Building_Support_Basic.icon`이 새 그림을 가리키게 한다. `MvpDataAssetBuilder.LoadFacilityIcon` 경로도 새 파일로 바꾼다. `support_pillar_mine.png`와 가이드 `fac.support`는 그대로 둔다.
4. 건설 창의 상세 미리보기와 목록 아이콘이 모두 중앙에 보이게 한다. `DetailIcon` 칸 위치나 다른 시설의 아이콘은 바꾸지 않는다. 프리팹 YAML을 손으로 고치지 않는다.

### 2. 설명 「약 10%」→「10%」
1. 에셋 설명을 「착지 피해를 10%로 줄여 주는 발판입니다. 위에 서서 위/아래 방향키로 높이를 조절합니다.」로 바꾼다. 「약」만 빼고 나머지는 유지한다.
2. `MvpDataAssetBuilder.cs`와 `PromptB199CushionPadBuilder.Description`도 같은 문장으로 바꾼다.
3. 영어 `LocalizationService`의 `building.support.basic.description`에서 "about 10%"를 "10%"로 바꾼다. 나머지 문장은 유지한다. 예: "Reduces fall damage to 10% of normal. Stand on the pad and press Up or Down to adjust its height."
4. 퀘스트·PhaseQ·가이드 문구는 바꾸지 않는다.

## 테스트 (플레이어 시점)
1. Unity에서 Play를 켠 뒤 **새 게임**을 시작하고 광산에 들어간다.
2. **B**를 눌러 건설 창을 연다. 목록에서 **완충판**을 고른다.
3. 상세 미리보기 칸을 본다. 그림이 한쪽으로 쏠리지 않고 칸 중앙에 있는지, 월드의 낮은 완충판(짧은 기둥)과 같은 모습인지 확인한다. 옛 키 큰 버팀목이 보이면 실패다.
4. 같은 칸의 설명에 「약 10%」가 없고 「10%」로 적혀 있는지 본다. 높이 조절 안내 문장은 그대로여야 한다.
5. 설정에서 언어를 **English**로 바꾼 뒤 건설 창을 다시 연다. 완충판 설명에 "about 10%"가 없고 "10%"로 보이는지 확인한다. 다시 한국어로 되돌린다.
6. 같은 창에서 조명, 충전기, 보관함 등 다른 시설을 골라, 미리보기 위치와 설명이 이 작업 전과 같은지 본다.
7. 구리 1개로 완충판을 설치한다. 월드 그림, 만적 점프로 최소 높이에 오르기, 위/아래 키 높이 조절이 이전과 같은지 본다.
8. Unity Console에 새 빨간 오류가 없고, EditMode에 새 실패가 없는지 본다.

## 완료 후
- 한국어 conventional 커밋(예: `fix: 건설 창 완충판 미리보기를 가운데 두고 설명에서 약을 뺀다 (프롬프트 B-215)`)을 `MVP2-fix159`에 일반 push한다. PR이나 브랜치 삭제는 하지 않는다.
- 실수를 고쳤다면 `init/rules/lessons/YYYY-MM-DD-b215-주제.md` 하나로 기록한다. `init/rules/lessons.md`에는 줄을 추가하지 않는다.
- GitHub 이슈는 고치지 않는다. 체크, 댓글, 닫기는 PM이 한다.
- 결과 보고서 `work_process/MVP2/B-215-cushion-pad-build-menu-result.md`
  - 기준 main 커밋, 만든 브랜치, 커밋 해시, 바꾼 파일
  - 새 아이콘 경로·크기·피벗·Mesh, 설명 문장(한·영), 빌더 두 곳 수정 여부
  - 테스트 결과(직접 확인하지 못한 항목은 "미검증"), 위 사용자 테스트 가이드
- **완료 체크리스트**: [ ] `MVP2-fix159` push 확인 [ ] 커밋 해시 기재 [ ] Unity 컴파일 오류 없음 [ ] EditMode 새 실패 없음 [ ] 건설 창 완충판 미리보기가 칸 중앙 [ ] 아이콘이 낮은 완충판 모습 [ ] 설명 「10%」, 「약」 없음 [ ] 영어 "10%", "about" 없음 [ ] 다른 시설 미리보기 불변 [ ] 월드 그림·높이·피해·비용 불변 [ ] `support_pillar_mine.png`·가이드 스킨 미변경 [ ] 퀘스트·PhaseQ 문구 미변경 [ ] 새 SFX 없음 [ ] Gameplay→App 참조 없음 [ ] 프리팹·씬 YAML 손수정 없음 [ ] main 직접 커밋 없음 [ ] PR 안 만듦 [ ] 브랜치 삭제 안 함 [ ] #349 미수정
