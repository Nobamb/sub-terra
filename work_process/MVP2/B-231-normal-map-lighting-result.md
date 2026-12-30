# B-231 2D 노멀맵·동적 조명 결과 보고 (#542)

- 기준 main: `fbdf3ad2` (문서 작성 시점 `52baa419` 이후 #545~#549가 병합돼 최신 main에서 시작했다. 셰이더·타일·조명 코드와 겹치는 변경은 없었다)
- 브랜치: `MVP2-fix174` (원격에 같은 이름 없음)
- PR·병합·이슈 수정은 하지 않았다.
- 커밋
  - `e463382a` 둥근 모서리 셰이더 노멀 패스
  - `710cc838` 노멀맵 11개, 연결 빌더, 생성 스크립트, 에셋 테스트
  - `75858a60` 조명 시설 광원, 후광 조정, 광원 테스트
  - 이 보고서와 캡처, 교훈 파일은 그다음 문서 커밋에 있다.
- 바꾼 코드: `MineRoundedCorners.shader`, `LightNormalLight2D.cs`(신규), `LightHaloVisual.cs`, `GasVisualRules.cs`, `SubTerra.Gameplay.Hazards.asmdef`, `PromptB231NormalMapBuilder.cs`(신규), `tools/normal-maps/generate_normal_maps.py`(신규)
- Inspector에서 새로 연결할 참조는 없다.

## 요약
- 조명 시설 주변의 암벽·광석·가스 블록과 조명 시설 자체가 광원 방향에 따라 밝고 어두워진다.
- 조명 주변 국소 명암 대비(표준편차/평균)는 전력 공급 +32%, 무전력 +26%, 조명 2개 +53%다.
- 광원이 닿지 않는 곳, 깊이 어둠, 가스 막의 밝기는 적용 전과 같다.

## 프로토타입 (A)
철 타일을 `Sprite-Lit-Default`와 `MineRoundedCorners`로 나란히 두고 Point Light2D를 좌우로 옮겼다. 밝기 배율은 광원을 껐을 때 대비 값이다.

| 셰이더 | 재질 | 가까운 광원 밝기 | 좌우 이동 시 면별 차이 |
|---|---|---|---|
| 수정 전 | Sprite-Lit-Default | 1.29배 | 0.198 |
| 수정 전 | MineRoundedCorners | 0.99배(반응 없음) | 0.000 |
| 수정 후 | MineRoundedCorners | 1.32배 | 0.200 |

- 원인: URP 노멀 버퍼의 초기값이 법선 0이라, `NormalsRendering` 패스가 없는 타일은 입체감뿐 아니라 광원 밝기까지 받지 못했다.
- 타일별 `_NormalMap` Secondary Texture는 `TilemapRenderer`에서 정상으로 넘어온다.
- 캡처: `B-231-normal-lighting/00-prototype-old-shader-vs-new-shader.png` (왼쪽 절반 수정 전, 오른쪽 절반 수정 후, 위 광원 왼쪽, 아래 광원 오른쪽)

## 셰이더 (B)
- `MineRoundedCorners.shader`에 `NormalsRendering` 패스를 추가했다. 모서리 계산은 `ClipCorner` 하나로 묶어 두 패스가 같은 모서리를 자른다.
- 광원을 끈 상태에서 수정 전후 렌더 결과의 픽셀 차이는 0이다(색과 둥근 모서리 유지).
- `_UseLighting = 0` 경로의 코드는 그대로다. 이 값으로 따로 렌더해 비교하지는 않았다(미검증).

## 노멀맵 (C)
- 생성: `python tools/normal-maps/generate_normal_maps.py` (Pillow, numpy, scipy). 원본 PNG는 읽기만 한다.
- 연결: Unity 메뉴 `SubTerra/MVP2/B-231 Apply Normal Maps` (`PromptB231NormalMapBuilder`)
- 방법: 밝기를 큰 덩어리(블러 7px)와 결(1.6px - 6px)로 나눠 높이를 만들고 기울기를 노멀로 바꾼다. 기울기는 약 55도에서 부드럽게 막는다.
  - 가스 타일은 바위 틈이 밝게 빛나므로 덩어리 높이를 뒤집었다.
  - 금 변형은 바탕 타일의 높이를 그대로 쓰고, 바탕과 달라진 노란 픽셀만 솟게 했다.
  - 타일 가장자리 10px는 평평한 노멀로 돌아가 옆 타일과 이음선이 없다. 투명 영역은 (128,128,255)다.

| 대상 | 덩어리 | 결 | 강도 |
|---|---|---|---|
| 암벽·구리·철 | 1.0 | 0.22 | 6.0 |
| 가스 | 1.0(뒤집음) | 0.16 | 6.0 |
| 리튬 | 0.9 | 0.35 | 4.5 |
| 조명 시설 | 외곽 경사 9, 결 3 | | 5.0 |

- 새 파일(`Art/NormalMaps/`): `ground_normal_01_n`, `ground_normal_gold_01_n`, `ground_gas_01_n`, `ground_gas_gold_01_n`, `ore_copper_01_n`, `ore_copper_gold_01_n`, `ore_iron_01_n`, `ore_iron_gold_01_n`, `ore_lithium_01_n`, `ore_lithium_gold_01_n`, `light_basic_cartoon_v3_n`
- Secondary Texture를 바꾼 `.meta` 11개: 위 원본 11개의 `.png.meta`
  - Sprite Editor API가 저장하면서 스프라이트의 `pivot` 값을 (0,0)에서 (0.5,0.5)로 함께 적었다. 정렬이 Center라 이 값은 쓰이지 않으며 표시 위치는 그대로다. `light_basic_cartoon_v3`에는 WebGL 기본 설정 블록도 추가됐다.

## 조명 광원 (D)
`LightNormalLight2D`를 `LightHaloVisual`이 처음 보일 때 시설의 자식으로 붙인다. 프리팹과 씬은 바꾸지 않았다.

| 항목 | 값 |
|---|---|
| 종류 / 블렌드 / 그림자 | Point / Multiply / 끔 |
| Normal Map Quality / Distance | Fast / 0.4 |
| 세기 / 색 | 3.2 / (1, 0.80, 0.50) |
| 바깥 반지름 | `VisualRadius` (최종 5칸) |
| 동시 광원 상한 | 16개 (넘으면 광원 없이 기존 후광만) |

- 후광이 계산한 밝기 비율(전력 100%/60%, 켜짐 퍼짐, 깜빡임, 화면 밖 끄기)을 그대로 받아 따로 놀지 않는다.
- `Light2D`의 노멀맵 품질·거리에는 공개 setter가 없어 `JsonUtility.FromJsonOverwrite`로 넣는다. URP를 올려 필드 이름이 바뀌면 `LightNormalLight2DTests.LightUsesNormalMapsWithoutShadows`가 실패한다.
- `SubTerra.Gameplay.Hazards.asmdef`에 `Unity.RenderPipelines.Universal.2D.Runtime` 참조를 추가했다. Global Light 2D는 바꾸지 않았다.

## 밝기 겹침 (E)
- 광원이 켜진 조명의 후광 표시를 0.55배로 낮췄다(`LightHaloScaleWithNormalLight`). 0.65 불투명도의 후광이 바위 결을 안개처럼 덮었기 때문이다.
- 광원 가상 높이를 0.8에서 0.4로 낮췄다. 0.8에서는 노멀맵이 없는 광부와 램프 금속이 광원 앞에서 하얗게 떴다. 0.4에서도 광원 바로 앞에서는 전보다 밝다.
- 조명 바로 아래 바닥의 평균 밝기는 전력 공급 104.4 → 87.1, 무전력 88.0 → 74.7(0~255)로 약 15% 낮아졌다. 빈 공간의 노란 막이 옅어진 만큼이며 광물 색 구분은 더 또렷하다. 더 밝게 원하면 이 배율을 올리면 된다.
- 판정 반지름, 전력 판정, 깊이 어둠, 가스 시야 수치는 바꾸지 않았다.

## 성능 (에디터, 30m대 깊이, 조명 16개, 3초씩 번갈아 3회)
| | 프레임 시간 | 그래픽 메모리 |
|---|---|---|
| 광원 켬 | 4.53 / 5.20 / 5.15 ms | 918MB |
| 광원 끔 | 4.49 / 4.48 / 4.94 ms | 912MB |

차이가 측정 편차와 비슷해 품질·범위는 낮추지 않았다. 에디터 수치이며 빌드 성능은 아니다.

## 테스트
| EditMode 전체 | 통과 | 실패 | 건너뜀 |
|---|---|---|---|
| 적용 전 (`fbdf3ad2`) | 3298 | 42 | 1 |
| 적용 후 | 3323 | 40 | 1 |

- 새 실패는 없다. 적용 후 실패 40개는 모두 적용 전에도 있던 실패다.
- 새 테스트 23개는 모두 통과했다(`LightNormalLight2DTests` 10개, `PromptB231NormalMapTests` 13개).
- 사라진 실패 2개는 `PromptB229OxygenRefillerTests`의 폰트 글리프 검사다. 이번에 폰트를 고치지 않았으므로 해결된 것으로 보지 않는다(편집기에 올라온 동적 폰트 상태의 영향으로 추정).
- 중간 실행에서 `PromptB150MainMenuTests.DeleteButton_Hover_FadesInWhiteTrashIcon`이 한 번 실패했다. EditMode의 `Time.unscaledDeltaTime`은 마지막 플레이의 마지막 프레임 값에 멈추는데, 수직동기를 끈 성능 측정 직후라 0.00045초가 남아 페이드가 끝나지 않았다. 일반 플레이 뒤 다시 돌리자 통과했다.
- `LightVisibilityTests`의 후광 알파 기대값 2곳은 E에서 낮춘 배율을 곱한 값으로 바꿨다.
- PlayMode 테스트는 추가하거나 고치지 않아 실행하지 않았다. 언어 파일도 바꾸지 않았다.

### 플레이어 시점
플레이는 Bootstrap → 메인 메뉴 → 광산 순서로 들어가 저장 슬롯 없이 시험용 방을 만들어 확인했다. 전력 상태는 케이블 연결 대신 `PowerFacility` 상태를 코드로 바꿨다.

| 번호 | 결과 |
|---|---|
| 1. 조명 옆 암벽 입체감 | 통과 (코드로 전력 상태 전환) |
| 2. 반대편 조명에서 면이 바뀜 | 프로토타입에서 철·암벽 통과. 다른 타일은 노멀맵 연결과 화면만 확인 |
| 3. 무전력 60% | 통과 |
| 4. 켜짐 퍼짐·깜빡임 | EditMode 테스트로 같은 비율 확인. 움직이는 화면은 미검증 |
| 5. 깊이 어둠·가스 시야 | 통과. 어두운 영역 15.185 → 15.185, 가스 막 47.23 → 47.17 |
| 6. 블록 경계 | 통과. 이음선·빛 테두리 없음 |
| 7. 광물 색·HUD | 통과. 미니맵은 펼쳐 보지 않아 미검증 |
| 8. 스포트라이트·대화창 | 대화창과 채굴 안내 표시는 화면에서 정상. 전체 튜토리얼 진행은 미검증 |
| 9. 여러 조명 성능 | 통과 (위 표). 이동하며 끊김은 미검증 |
| 10. 지상 기지 | 미검증 (조명 시설이 없어 새 코드가 실행되지 않음) |
| 11. Windows 빌드 | 미검증 |
| 12. 콘솔·잔류 빛 | 광원 관련 오류 없음. 시설 제거 시 광원 수 4 → 3 |

캡처(왼쪽 적용 전, 오른쪽 적용 후): `B-231-normal-lighting/01`~`06`. "적용 전"은 광원 컴포넌트만 제거해 찍었고, 광원이 없을 때 새 셰이더가 이전과 픽셀 단위로 같음을 확인했다.

## 의견과 남은 일
- **광부 이동 광원**: 넣는다면 효과는 클 것이다. 다만 광부 주변이 항상 밝아져 깊이 어둠의 긴장감과 부딪히고 조명 시설의 가치를 낮출 수 있다. 세기를 1 이하로 두고 따로 시험하는 편이 좋다.
- **확대 후보**: 광부(조명 앞에서 평평하게 밝아지는 것이 가장 눈에 띈다) → 충전기·정산기 같은 금속 시설 → 드론.
- **빌드 확인**: Windows 빌드에서 광원이 켜지고 노멀이 반응하는지 먼저 봐야 한다. 셰이더 변형 포함 여부는 에디터에서 알 수 없다.
- 교훈: `init/rules/lessons/2026-12-30-b231-normal-light-needs-normals-pass.md`
- 저장 형식 변경, 새 문구, 새 효과음, 원본 PNG 변경은 없다.

## 완료 체크리스트
- [x] `MVP2-fix174` push, 커밋 해시
- [x] 컴파일 오류 없음, EditMode 전체 새 실패 없음
- [x] 고친 PlayMode 없음(생략)
- [x] 프로토타입 비교 캡처, 둥근 모서리 유지와 노멀 반응, 좌우 이동 시 면 바뀜
- [x] 전력 공급/무전력 60%
- [x] 깊이 어둠·가스 시야·조명 범위·전력 판정 그대로
- [x] 타일 경계·외곽·색감, HUD 가독성 (미니맵은 미검증)
- [ ] 튜토리얼 스포트라이트 전체 흐름 (미검증)
- [x] 조명 16개·깊은 광산 성능 비교 (에디터)
- [ ] Windows 빌드 비교 (미검증)
- [x] 원본 PNG·새 문구·새 SFX·프리팹/씬 YAML 변경 없음
- [x] main 직접 커밋 없음, PR 없음, 브랜치 삭제 없음, #542 미수정
