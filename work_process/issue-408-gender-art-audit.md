# #408 여자 광부 퀘스트·가이드 이미지 조사

기준은 `main`의 `78070cbb`입니다. 퀘스트 원본 PNG 18개, 지상 프리팹과 광산 씬의 썸네일 항목 각 18개, 가이드 스킨의 여자 스프라이트 참조 91개를 대조했습니다. Unity 화면은 미검증입니다. [이슈 #408](https://github.com/Nobamb/sub-terra/issues/408)

## 퀘스트 이미지 제작 목록

기존 원본은 `Assets/_Project/Art/UI/Gameplay/Quest/Thumbnails/`에 있습니다. 여자 버전은 `Thumbnails/Female/`에 같은 이름으로 제작합니다. 각 원본의 캔버스 비율, 시설 위치와 행동이 읽히는 구도를 기준으로 삼습니다.

| 장면 | 필요한 여자 버전 파일 | 구도에서 유지할 요소 |
| --- | --- | --- |
| 채굴 4장 | `mine_block.png`, `mine_copper.png`, `mine_iron.png`, `mine_lithium.png` | 드릴 접점과 각 자원의 색·모양 |
| 업그레이드·심층 2장 | `upgrade_drill_speed.png`, `unlock_deep_zone.png` | 드릴 개선과 심층 해금의 시각적 단서 |
| 이동 2장 | `travel_to_surface.png`, `return_to_mine.png` | 이동 방향과 귀환·재진입 장면 구분 |
| 설치·보관 4장 | `place_support_in_danger.png`, `place_ladder.png`, `place_light_at_depth.png`, `store_mineral.png` | 완충판 착지, 사다리 접점, 조명 설치, 보관함에 넣는 동작 |
| 전진기지·시설 4장 | `install_outpost_core.png`, `charge_near_outpost.png`, `heal_near_outpost.png`, `purify_gas_with_outpost.png` | 청록 돔, 충전기 케이블 연결, 치료 표시, 정화 범위 바깥의 가스 |
| 정산·긴급 탈출 2장 | `sell_at_settlement.png`, `emergency_escape_return.png` | 구리·철이 섞인 광물, 포탈 사용에서 전진기지 도착으로 이어지는 두 장면 |

## 성별별 표시 경로

| 위치 | 현재 코드와 에셋 | 다음 변경 |
| --- | --- | --- |
| 새 게임·이어하기 | `SaveRuntimeController.StartNewGame`이 선택 성별을 게임 상태에 넣습니다. 이어하기는 `SaveDataMapper.RestoreGender`로 복원하고 `SaveRuntimeController`가 `PlayerGenderPresentation`에 적용합니다. 기존 저장의 기본값은 남자입니다. | 기존 저장 값과 복원 경로를 사용합니다. |
| 퀘스트 상세 | `DemoObjectiveView` → `QuestThumbnailView.Show` → 목표 ID로 `QuestThumbnailEntry.primary`를 표시합니다. 여자 스프라이트 칸은 아직 없습니다. | 선택 성별이 여자이고 해당 카드의 여자 스프라이트가 있을 때 그 그림을 사용합니다. 남자 선택과 여자 파일 누락 시 기존 `primary`를 사용합니다. |
| 퀘스트 참조 설정 | `PromptB1072QuestThumbnailBuilder.Configure`가 목표 18개의 `primary`를 연결합니다. 지상 `Prefabs/UI/SurfaceBasePanel.prefab`과 광산 `Scenes/App/Mine_Demo_Integration.unity`에 각각 직렬화됩니다. | 같은 빌더에서 여자 파일을 선택 참조로 읽고 기존 참조 갱신 메뉴로 지상·광산에 반영합니다. 기존 카드 테두리와 크기·비율 설정을 유지합니다. |
| 가이드 카드·시연 | `GameGuideCardView`는 `ShowThumb`을 호출하고 상세 시연도 `GameGuideStageView.Bind`를 거칩니다. `GuidePlayerArt.ForGender`가 여자용 키·프레임 수를 적용하며 스테이지는 활성화·업데이트 시 성별을 다시 확인합니다. | 기존 경로로 게임 안의 카드와 재생을 먼저 확인합니다. 메인 메뉴 조작법 미리보기에는 별도 남자 고정이 있으므로 게임 가이드 화면에서 재현합니다. |

`Resources/UI/GameGuideSkin.asset`의 여자 참조 91개는 모두 `Art/Characters/Player/Female/Frames/` 안의 에셋을 가리킵니다. 걷기 39, 채굴 23, 사다리 25, 대기·점프 포즈·피격·쓰러짐 각 1개입니다. 실제 가이드에서 남자 그림이 보이면 시연 파일 제작 전에 선택·복원된 성별, 카드 바인딩 시점, 해당 스프라이트 키를 확인합니다.

## 다음 구현과 검수

1. `QuestThumbnailEntry`에 여자 참조를 추가하고 남자·여자·여자 파일 누락 시 선택 규칙을 검사합니다. 기존 목표 ID, 남자 참조와 자리 표시 동작을 유지합니다.
2. 대표 여자 시안으로 일반 채굴과 긴급 탈출을 먼저 비교합니다. 기본 자세와 두 장면 구도가 맞으면 나머지 16장에 같은 외형 기준을 적용합니다.
3. 데스크탑에서 빌더로 지상·광산 참조를 갱신합니다. **여자 새 게임 → 여자 저장 이어하기 → 남자 새 게임**에서 카드 18장과 가이드 걷기·점프·사다리·채굴의 정지 화면·재생을 확인합니다. 기존 성별별 가이드 키 검사는 `PromptB208FemalePlayerTests`와 `PromptB210PlayerMotionTests`에 있습니다.
