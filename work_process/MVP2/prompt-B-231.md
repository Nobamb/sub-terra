# B-231 2D 노멀맵·동적 조명으로 광산·시설 입체감 강화 (#542)

## 목표
광산 암벽·광석 타일과 조명 시설에 노멀맵을 넣고, 조명 시설 자리에 2D 광원을 두어 **광원 위치에 따라 표면의 밝은 면·어두운 면이 바뀌게** 한다. 기존 2D 그림체와 가독성, 깊이 어둠·가스 시야·조명 범위·전력 판정은 그대로 둔다.
#542는 "우선 소규모 시각 프로토타입에서 효과를 확인하고 확대 여부를 결정"하라고 하므로, **프로토타입 확인 → 1차 적용** 순서로 진행한다.

**요구 원본: GitHub 이슈 #542 본문과 댓글.** 작업 범위·검증 체크리스트·프로토타입 선행 확인은 #542를 따른다. 작업 시작 때 `gh issue view 542 --comments`(또는 GitHub 웹)로 최신 본문을 읽는다.
관련: #542, B-196(조명 후광·가스 시야), B-204(조명 켜짐 퍼짐), B-214(조명 깜빡임), B-228(튜토리얼 스포트라이트), B-230(대화창).

## 브랜치
1. `git fetch` 후 최신 `origin/main`에서 새 브랜치 **`MVP2-fix174`**를 만든다.
   - 이 문서를 쓸 때 main은 `52baa419`(PR #522 병합)이다.
   - 원격 `MVP2-fix` 마지막 번호는 173이다(B-230, PR #543으로 병합). 열린 PR은 없고, 174 이후 번호 브랜치도 없다(2026-12-28 확인).
2. 원격에 같은 이름이 있으면 비어 있는 다음 번호를 쓰고, 그 이유를 보고서에 적는다. 브랜치는 지우지 않는다.

## 절대 규칙 (git-commit.md 11)
1. `main`에는 직접 커밋하거나 push하지 않는다(11-2). `MVP2-fix174`에만 커밋하고, 브랜치만 push한다.
2. **PR은 만들지 않고 병합하지 않는다.** PM/사용자 승인 뒤에 PM이 진행한다. 브랜치는 지우지 않는다.
3. GitHub 이슈 #542의 체크박스, 본문, 댓글, 닫기는 건드리지 않는다.
4. 새 음원, 새 `SfxId`, `SfxLibrary` 변경은 없다.
5. 프리팹·씬 YAML을 손으로 고치지 않는다. 새 광원은 런타임 코드로 붙인다. 스프라이트 `.meta`의 Secondary Textures 변경은 허용하되 보고서에 목록을 적는다(11-6). Gameplay 코드가 App을 참조하지 않게 한다.
6. 원본 스프라이트 PNG(색·외곽·투명 영역)는 바꾸지 않는다. 노멀맵은 새 파일로 만든다.
7. 화면에 새 문구를 넣지 않는다. 넣게 되면 `init/rules/code.md` 3-7과 `docs/LOCALIZATION.md`에 따라 `Resources/Localization/ko.json` / `en.json`에 번역 키로 넣고 `node tools/check-localization.mjs`를 통과시킨다.
8. 하위 작업(노멀맵 생성 스크립트, 비교 캡처, 코드 조사 등)을 다른 에이전트나 도구에 맡겨 진행해도 된다.

## 현재 상태 (main `52baa419`)
- 렌더 파이프라인: Unity `6000.5.4f1`, URP `17.6.0`, 2D Renderer(`Assets/Settings/Renderer2D.asset`, Light Render Texture Scale 0.5, 블렌드 스타일 Multiply/Additive).
- 광원: `Mine_Demo_Integration` 씬에 **Global Light 2D 하나뿐**(흰색, Intensity 1, `m_UseNormalMap: 0`). 위치형 Light2D는 없다. 광부 헤드램프·드론 광원도 없다. 지상 기지 씬에는 Light2D가 없다.
- 재질: 광산 전경·배경 타일맵과 시설 프리팹(`Prefabs/Gameplay/Power/*`, `Buildings/*`)은 모두 URP `Sprite-Lit-Default`를 쓴다. 즉 이미 2D 조명을 받는 재질이다.
- 둥근 모서리: 플레이 중 `MineLayerTilemapGenerator.cs` 146-147행이 전경 타일맵에 `MineTileCornerVisual`을 붙이고, 이 컴포넌트가 재질을 `Resources/MineRoundedCorners.shader`로 바꾼다. 원래 재질이 Sprite-Lit이면 `_UseLighting = 1`로 조명을 받는다. 셰이더에 `_NormalMap` 선언은 있지만 **`NormalsRendering` 패스가 없어** 노멀맵이 조명에 반영되지 않는다(#542 지적과 같음, 실제 렌더링은 미검증).
- 노멀맵: 프로젝트 스프라이트 어디에도 Secondary Texture가 없다(`secondaryTextures: []`). 스프라이트 아틀라스도 없다.
- 실제 쓰이는 광산 타일(`Tilemaps/DemoWorld`): 암벽 `ground_normal_01`, 가스 `ground_gas_01`, 구리·철·리튬 `ore_*_01`, 금 섞인 변형 `*_gold_01`. `ground_normal_02/03`, `ground_dark_*`, `ground_deep_*`, `ground_hard_*`, `ore_*_02`는 광산 타일로 쓰이지 않는다(가이드 그림 등).
- 조명 시설: `LightFacility.prefab`에 `GasVisionClearanceSource`(반지름 5칸)와 `LightHaloVisual`(따뜻한 가산 후광, 정렬 23, 화면 안 최대 32개). 빛 세기는 `GasVisionClearanceSource.LightLevel`: 전력 공급 시 1, 무전력 시 `GasVisualRules.LightUnpoweredLevel = 0.6`. 켠 직후 퍼짐은 `VisualRadius`/`VisualOpacity`, 깜빡임은 `FacilityVisualDim`.
- 깊이 어둠: `DepthDarknessOverlayController`가 HUD 캔버스(`HUDCanvas`, Screen Space Overlay)에 덮개를 그린다. 10m부터 화면 50% → 30m 95%, 광부 주변과 켜진 조명 주변만 구멍. 가스 어둠은 `GasVisionWorldVeil`(월드, 정렬 80). 둘 다 그려진 결과 위에 덮으므로 새 조명 효과도 같이 어두워진다.
- 튜토리얼 스포트라이트(`TutorialHintOverlay`)와 대화창(`TutorialDialogueView`)은 Screen Space Overlay 캔버스라 2D 조명의 영향을 받지 않는다.
- 배경 동굴 그림(`MineBackdrop.shader`)은 조명 계산을 하지 않아 새 광원에 반응하지 않는다.
- 설정 창 표시 항목: 드론 말풍선, 튜토리얼 안내 표시, 대화 표시 속도. 그래픽 품질 항목은 없다.

## 할 일
### A. 프로토타입 확인 (먼저)
1. 테스트용 장면에서 같은 철 타일을 두 개 놓는다. 하나는 Sprite-Lit-Default, 하나는 플레이 중처럼 `MineRoundedCorners` 재질. 같은 노멀맵을 넣고 이동 광원(Point Light2D, Use Normal Map 켜기)을 좌우로 옮긴다.
2. 두 타일의 밝고 어두운 면 변화를 캡처해 비교한다. 프로토타입 노멀맵은 C의 생성 방식으로 철 타일 하나만 먼저 만든다.
3. `MineRoundedCorners` 쪽이 반응하지 않으면 B를 진행한다.
4. 프로토타입에서 효과가 거의 안 보이거나 그림체가 망가지면, 1차 적용을 멈추고 캡처와 이유를 보고서에 적은 뒤 PM 판단을 기다린다.

### B. 둥근 모서리 셰이더
1. `MineRoundedCorners.shader`에 `LightMode = NormalsRendering` 패스를 추가한다. URP Sprite-Lit-Default의 같은 패스를 기준으로 하고, 둥근 모서리 clip을 똑같이 적용해 잘린 모서리에 노멀이 남지 않게 한다.
2. 타일맵은 타일마다 다른 스프라이트를 쓰므로, 타일별 Secondary Texture `_NormalMap`이 실제로 넘어오는지 확인한다. 넘어오지 않으면 원인을 보고서에 적는다.
3. `_UseLighting`이 0일 때 기존과 똑같이 보이는지, 둥근 모서리 모양이 그대로인지 확인한다.

### C. 노멀맵 제작 (1차 대상)
1. 대상: `ground_normal_01`, `ground_gas_01`, `ore_copper_01`, `ore_iron_01`, `ore_lithium_01`, 금 변형 `ground_normal_gold_01`·`ground_gas_gold_01`·`ore_copper_gold_01`·`ore_iron_gold_01`·`ore_lithium_gold_01`, 조명 시설 `light_basic_cartoon_v3`.
2. 원본 그림의 밝기·외곽에서 높이 정보를 만들어 노멀맵을 생성한다(생성 스크립트 사용 가능, 다른 에이전트에 맡겨도 됨). 크기는 원본과 같게, 투명 영역은 평평한 노멀(128,128,255)로 둔다. 타일 가장자리는 옆 타일과 이어질 때 경계선이 생기지 않게 맞춘다.
3. 노멀맵은 원본 옆이 아니라 `Art/NormalMaps/` 아래에 `<원본이름>_n.png`로 둔다. Import는 Texture Type **Normal Map**, 압축·최대 크기는 원본과 맞춘다.
4. 원본 스프라이트의 Secondary Textures에 이름 `_NormalMap`으로 연결한다.
5. 생성 방법, 강도 값, 파일 목록을 보고서에 적는다. 광부·드론·다른 시설은 이번에 만들지 않는다.

### D. 조명 시설 광원
1. 조명 시설마다 Point Light2D를 런타임에 붙인다(예: `Gameplay/Hazards/LightNormalLight2D.cs`, `LightHaloVisual.EnsureFor`처럼 조명 소스에 붙이는 방식). 프리팹은 고치지 않는다.
2. 설정 기본값(제안): Use Normal Map 켜기, Normal Map Quality Fast, 그림자 끄기, 블렌드 스타일 Multiply, 바깥 반지름은 조명 판정 반지름 5칸에 맞춤, 따뜻한 색은 기존 후광 색에 가깝게.
3. 밝기는 `GasVisionClearanceSource.LightLevel`을 따라 전력 공급 시 기준값, 무전력 시 그 60%로 한다. 켜짐 퍼짐(`VisualRadius`)과 깜빡임(`FacilityVisualDim`)도 후광과 같이 따라간다.
4. 화면 밖 광원은 꺼서 비용을 줄인다. 동시에 켜지는 광원 수 상한을 두고 보고서에 적는다.
5. Global Light 2D의 색·밝기는 바꾸지 않는다. 광원이 없는 곳의 밝기가 지금과 같아야 한다.
6. 조명 시설이 철거되거나 광산이 초기화되면 광원도 같이 사라지게 한다. 다시 설치하면 새로 붙는다.

### E. 밝기 겹침 조정
- 새 광원 + 기존 후광 + 깊이 어둠·가스 어둠이 겹쳐 너무 밝거나 어두워지지 않게 광원 밝기와 후광 불투명도를 조정한다. 후광을 줄일 때는 `LightHaloVisual`의 표시 값만 조정하고, 판정 반지름·전력 판정은 건드리지 않는다. 바꾼 값과 이유는 보고서에 적는다.

### E-2. 성능이 떨어질 때
- 조명 여러 개·깊은 광산에서 프레임이 떨어지면 설정 창 항목을 새로 만들지 않고, 광원 수 상한 → Normal Map Quality → 광원 범위 순서로 낮춘다. 그래도 부족하면 보고서에 적고 PM 판단을 기다린다.

### F. 바꾸지 않을 것
- 깊이별 어둠 수치, 가스 시야 제한, 조명 범위·전력 판정, 무전력 기본 밝기 60%, 산소·전력 소비량, 게임 밸런스, 둥근 모서리 모양, 튜토리얼 스포트라이트·대화창, 배경 동굴 그림.
- 설정 창에 새 항목을 넣지 않는다. 광부 주변 이동 광원은 넣지 않고, 프로토타입 결과를 보고 넣을지 의견만 보고서에 적는다.
- 지상 기지는 대상이 아니다. 새 SFX 없음.

### G. 테스트 코드
- EditMode: 1차 대상 스프라이트에 `_NormalMap` Secondary Texture가 연결됨, 노멀맵 크기가 원본과 같고 Import Type이 Normal Map임, `MineRoundedCorners`에 NormalsRendering 패스가 있음, 조명 광원 밝기가 전력 공급/무전력(60%)에 따라 바뀜, 광원이 켜짐 퍼짐·깜빡임을 따라감, 무전력 기본값 0.6과 깊이 어둠 상수가 그대로임.

## 테스트
### Unity Test Runner
1. `Window > General > Test Runner` → **EditMode** → **Run All**. 새 실패가 없어야 한다. 기존 실패는 기준 main과 비교해 보고서에 적는다.
2. **PlayMode**는 추가하거나 고친 테스트만 실행한다. 기존 `Issue225RenderComparisonTests`(둥근 모서리 비교)는 고쳤을 때만 돌린다.
3. 언어 파일을 바꿨다면 `node tools/check-localization.mjs` 통과.

### 플레이어 시점
1. Play → 광산으로 내려가 조명 시설을 암벽 옆에 설치하고 전력을 연결한다. 조명 쪽을 향한 암벽 면이 밝고 반대쪽 면이 어두우면 통과다. 전과 똑같이 평평하면 실패다.
2. 같은 암벽 반대편에 조명을 옮기거나 하나 더 설치한다. 밝던 면과 어둡던 면이 서로 바뀌면 통과다. 구리·철·리튬 광석, 가스 블록, 금 섞인 블록에서도 같은지 본다.
3. 조명 시설의 전력 연결을 끊는다. 주변이 지금처럼 약하게(기본 밝기 60% 느낌) 남고 입체감도 같이 약해지면 통과다. 주변이 완전히 캄캄해지거나 전력 있을 때와 똑같으면 실패다.
4. 조명이 켜질 때 빛이 퍼지는 모습, 깜빡임이 전과 같은 느낌인지 본다. 입체 효과가 따로 늦게 켜지거나 깜빡임과 따로 놀면 실패다.
5. 10m보다 깊이, 30m 근처, 가스 지대로 간다. 깊이별 어둠과 가스 시야 제한이 전과 같고, 조명 주변만 보이는 범위도 전과 같으면 통과다. 깊은 곳이 전보다 확 밝아지거나 어두워지면 실패다.
6. 블록 경계를 본다. 둥근 모서리가 그대로이고, 타일 사이에 줄무늬·이음선이 보이거나 블록 바깥으로 빛 테두리가 새면 실패다.
7. 광물 색(구리 주황, 철 회색, 리튬 청록)과 금 반짝임이 전과 같이 구분되는지, HUD 글자·미니맵·버튼이 전과 같이 잘 보이는지 본다. 색이 바래거나 UI가 물들면 실패다.
8. 튜토리얼 안내가 나오는 퀘스트에서 스포트라이트가 전과 같이 주변을 어둡게 하고 대상만 밝히는지, 대화창이 전과 같이 보이는지 본다.
9. 조명을 여러 개(예: 10개 이상) 설치한 곳과 깊은 광산에서 움직이며 화면이 끊기는지 본다. 전보다 눈에 띄게 끊기면 실패다. 가능하면 프레임과 메모리를 적용 전과 비교해 보고서에 적는다.
10. 지상 기지를 둘러본다. 전과 달라진 곳이 있으면 실패다.
11. 가능하면 Windows 빌드에서도 1~7을 보고 에디터와 비교한다. 못 했으면 "미검증"으로 적는다.
12. 문제로 볼 것: 화면 전체가 누렇게 뜸, 조명이 꺼졌는데 빛이 남음, 새 소리 남, 콘솔 오류.
13. 적용 전(main)과 적용 후 같은 자리 화면을 나란히 캡처해 `work_process/MVP2/B-231-normal-lighting/`에 남긴다(조명 옆 암벽, 무전력 조명, 깊은 곳, 가스 지대).

## 참고 (PM 확인)
- 제안값: 프로토타입 먼저 → 1차 대상은 실제 쓰이는 광산 타일 10종 + 조명 시설만. 광부·드론·다른 시설은 결과 보고 뒤 확대 결정.
- 조명 시설마다 Point Light2D(노멀맵 켜기, 그림자 끄기, 반지름 5칸), 밝기는 전력 상태에 따라 100%/60%. Global Light 2D는 그대로.
- 광부 주변 이동 광원과 설정 창 그래픽 항목은 넣지 않음.
- 노멀맵은 원본 그림에서 자동 생성한 뒤 강도를 조정하는 방식. 생성 스크립트와 비교 캡처는 다른 에이전트에 맡겨도 됨.

## 완료 후
- 한국어 conventional 커밋(예: `feat: 둥근 모서리 셰이더에 노멀맵 조명 패스 추가 (프롬프트 B-231)`, `feat: 광산 타일과 조명 시설 노멀맵 추가 (프롬프트 B-231)`, `feat: 조명 시설에 2D 광원 추가와 전력 상태 연동 (프롬프트 B-231)`)을 `MVP2-fix174`에 일반 push한다. PR 생성, 병합, 브랜치 삭제는 하지 않는다.
- 실수를 고쳤다면 `init/rules/lessons/YYYY-MM-DD-b231-주제.md` 하나로 기록한다.
- GitHub 이슈는 고치지 않는다.
- 결과 보고서 `work_process/MVP2/B-231-normal-map-lighting-result.md`: 기준 main, 브랜치, 커밋, 바꾼 파일, 프로토타입 비교 결과와 캡처, 셰이더 변경, 노멀맵 생성 방법·강도·파일 목록·Secondary Texture를 바꾼 `.meta` 목록, 광원 설정값·상한, 후광 조정 값, 광부 이동 광원 의견, 확대 후보, 성능 비교(에디터·Windows 빌드), Test Runner와 위 1~12. 직접 못 본 항목은 "미검증".
- **완료 체크리스트**: [ ] `MVP2-fix174` push [ ] 커밋 해시 [ ] 컴파일 오류 없음 [ ] EditMode 전체, 새 실패 없음 [ ] 고친 PlayMode만(없으면 생략) [ ] 프로토타입 비교 캡처 [ ] 둥근 모서리 유지 + 노멀 반응 [ ] 광원 좌우 이동 시 밝고 어두운 면 바뀜 [ ] 전력 공급/무전력 60% 반영 [ ] 깊이 어둠·가스 시야·조명 범위·전력 판정 그대로 [ ] 타일 경계·외곽·색감·UI 가독성 [ ] 튜토리얼 스포트라이트·대화창 그대로 [ ] 조명 여러 개·깊은 광산 성능 비교 [ ] Windows 빌드 비교(못 하면 미검증) [ ] 원본 스프라이트 PNG 변경 없음 [ ] 새 문구 없음(넣었으면 언어 키) [ ] 새 SFX 없음 [ ] 프리팹·씬 YAML 손수정 없음 [ ] main 직접 커밋 없음 [ ] PR 안 만듦 [ ] 브랜치 삭제 안 함 [ ] #542 미수정
