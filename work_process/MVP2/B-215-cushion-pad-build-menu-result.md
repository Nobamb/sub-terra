# B-215 건설 창 완충판 미리보기 정렬 + 설명 「10%」 결과

## 기준
- 기준 main: `c22a9023` (#428 병합 후), 브랜치 `MVP2-fix159` (origin/main에서 생성, 원격에 같은 이름 없음)
- 커밋/푸시: **아직 안 함**(사용자 동의 전). 커밋 해시는 커밋 후 기재.

## 바꾼 파일
- `Art/Facilities/MVP/cushion_pad_menu.png`(+meta) 신규
- `Editor/DataValidation/PromptB215CushionPadMenuIconBuilder.cs` 신규(메뉴 `SubTerra/MVP2/Build B-215 Cushion Pad Menu Icon`)
- `Data/Buildings/Building_Support_Basic.asset`: 빌더가 `icon`·`description`만 갱신
- `Editor/DataValidation/MvpDataAssetBuilder.cs`: 설명을 `PromptB199CushionPadBuilder.Description` 상수로 공유, 아이콘 경로를 `cushion_pad_menu.png`로
- `Editor/DataValidation/PromptB199CushionPadBuilder.cs`: `Description`에서 「약」 제거
- `Scripts/Shared/Localization/LocalizationService.cs`: 영어 "about 10%" → "10%"
- `Tests/EditMode/App/Integration/PromptB215CushionPadMenuTests.cs` 신규
- `init/rules/lessons/2026-11-30-b215-editmode-language-preview.md` 신규

## 새 아이콘
- 경로 `Art/Facilities/MVP/cushion_pad_menu.png`, **320×273 RGBA**, 피벗 **중앙(0.5, 0.5)**, Mesh **Full Rect**, PPU 256
- 월드 낮은 완충판(윗면 `cushion_pad_top` + 최소 높이 기둥 `cushion_pad_post` 아래 59행)을 합성. 불투명 영역 기준 사방 여백 동일(좌우 35, 상하 36).
- 실제 `SupportPillar` 프리팹을 256px/유닛으로 찍은 화면과 위치를 맞춰 배치(평균 픽셀 오차 ≈1/채널).
- `support_pillar_mine.png`, 가이드 스킨 `fac.support`, 월드 그림 PNG는 변경 없음.

## 설명 문장
- 한: 착지 피해를 10%로 줄여 주는 발판입니다. 위에 서서 위/아래 방향키로 높이를 조절합니다.
- 영: Reduces fall damage to 10% of normal. Stand on the pad and press Up or Down to adjust its height.
- 빌더 두 곳(MvpDataAssetBuilder, PromptB199CushionPadBuilder) 모두 수정(한 상수를 공유).
- 퀘스트(`DemoObjectiveCatalog`, 영어 `place_support_in_danger`), `PhaseQPanelLayoutBuilder` 문구는 문서대로 변경하지 않음.

## 테스트
- EditMode(스크립트 리로드 후 전체): Pass 3046 / Fail 38 — 기준 38개와 동일, 신규 B-215 테스트 7개 통과. 38개는 이번 변경과 무관한 기존 실패(UI 레이아웃, 씬 미저장, 누수 구독자 등).
- 편집 모드 렌더로 건설 창 레일 목록 아이콘이 칸 중앙에 낮은 완충판으로 보임을 확인.
- **미검증**: Play 모드 새 게임에서 B 창 상세 미리보기 칸(상세 카드)의 실제 모습, 영어 전환 화면, 다른 시설 미리보기 불변(코드상 변경 없음), 구리 1개 설치·높이 조절 실플레이, Console 새 오류 확인.

## 사용자 테스트 가이드
1. Bootstrap에서 Play → 새 게임 → 광산 → `B`로 건설 창 → 완충판 선택.
2. 상세 미리보기가 칸 중앙에 낮은 완충판(짧은 기둥)으로 보이는지, 설명에 「약」이 없는지 확인.
3. 설정에서 English로 바꿔 "10%"만 보이는지 확인 후 한국어로 되돌림.
4. 조명·충전기·보관함 미리보기가 이전과 같은지, 구리 1개 설치와 높이 조절이 이전과 같은지 확인.
