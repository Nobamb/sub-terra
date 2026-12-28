# B-229 새 시설 '산소보충기' 추가: 건설창·게임 가이드·남녀 영상·튜토리얼 퀘스트 (#530)

## 목표
새 시설 **산소보충기**를 넣는다. 건설창(B)에서는 보건소와 보관함 사이에 보이고, 비용은 구리 3개이며, 전진기지(또는 엘리베이터) 전력망에 연결됐을 때만 산소를 채운다.
게임 가이드(G)의 산소 안내에 산소보충기를 넣고, 자원·시설 탭의 산소보충기 항목으로 가는 링크를 건다. 자원·시설 탭에는 산소보충기 그림 썸네일과 남자·여자 광부 상세 영상을 넣는다.
데모 퀘스트는 '전진기지에서 회복'과 '심층 구역 해금' 사이에 **전진기지에서의 호흡**을 넣는다. 전진기지 근처에 산소보충기를 놓고 실제로 쓰면 끝난다.

**요구 원본: GitHub 이슈 #530 본문(첨부 그림 포함)과 댓글.** 이 문서에는 옮기지 않는다. 작업 시작 때 `gh issue view 530 --comments`(또는 GitHub 웹)로 최신 본문을 읽는다.
관련: #530, #482/B-225(가이드 시설 영상), #501(시설 목록 썸네일 = 시설 그림), #492/B-228(튜토리얼 안내), #86(보건소 추가 선례). 이슈 댓글(Nobamb): "UI·기획·가이드 영상 촬영이 함께 들어간 작업이라 Nobamb가 직접 진행합니다."

## 브랜치
1. `git fetch` 후 최신 `origin/main`에서 새 브랜치 **`MVP2-fix172`**를 만든다.
   - 이 문서를 쓸 때 main은 `56f001af`(PR #519 병합)이다.
   - 원격 `MVP2-fix` 마지막 번호는 171이다(B-228·B-228-1, PR #528로 병합). B-229 이상 프롬프트와 `MVP2-fix172` 이상 브랜치는 없다(2026-12-23 확인).
   - 열린 PR은 `codex/*` 8개(#520~#524, #532~#534)뿐이고 `MVP2-fix` 브랜치 PR은 없다.
2. 원격에 같은 이름이 있으면 비어 있는 다음 번호를 쓰고, 그 이유를 보고서에 적는다. 브랜치는 지우지 않는다.

## 절대 규칙 (git-commit.md 11)
1. `main`에는 직접 커밋하거나 push하지 않는다(11-2). `MVP2-fix172`에만 커밋하고, 브랜치만 push한다.
2. **PR은 만들지 않고 병합하지 않는다.** PM/사용자 승인 뒤에 PM이 진행한다. 브랜치는 지우지 않는다.
3. GitHub 이슈 #530의 체크박스, 본문, 댓글, 닫기는 건드리지 않는다.
4. 새 음원, 새 `SfxId`, `SfxLibrary` 변경은 없다(#530에 새 효과음 요청 없음). 영상은 소리 없이 만든다.
5. 프리팹·씬 YAML을 손으로 고치지 않는다. 에셋·프리팹·씬 등록은 보건소 선례처럼 에디터 빌더(`Editor/DataValidation/PromptB86ClinicBuilder.cs`)로 한다. Gameplay 코드가 App을 참조하지 않게 한다(공용 값은 Shared에 둔다).
6. 새 화면 문구는 모두 `init/rules/code.md` 3-7에 따라 번역 키로 `Resources/Localization/ko.json` / `en.json`에 넣는다. 코드에 한국어·영어 문구를 직접 쓰지 않는다. 언어를 바꾸면 떠 있는 창·안내도 바로 바뀌게 한다.
7. PR #519로 들어온 한·영 키 자동 검사가 있다. 새 키는 ko/en 양쪽에 넣고, 영어 값에 한글이 남지 않게 한다.
8. 하위 작업(그림 생성·가공, 코드 조사, 영상 변환 등)을 다른 에이전트에 맡겨 진행해도 된다.
9. OBS MCP: 대상 등록·비밀번호·OBS 설정은 바꾸지 않는다. **대상 선택과 녹화 시작마다** 뜨는 Windows 승인창은 사용자가 승인한다. 정책 파일과 캡처 원본 절대 경로는 커밋하지 않는다.

## 현재 상태 (main `56f001af`)
- 시설 id: `Scripts/App/Core/Data/DataIds.cs` 33-41행. 보건소 `building.clinic.basic`, 보관함 `building.storage.basic`. 산소보충기는 없다.
- 시설 데이터: `Data/Buildings/Building_Clinic_Basic.asset`(구리 3, powerDraw 3), 배치 `Data/Buildings/Placement/clinic_basicPlacement.asset`(2×2, 지면 필요, 구리 3). 목록 `Data/Catalog/GameDataCatalog.asset` 22-31행 순서 = 완충판·사다리·조명·충전기·보건소·보관함·정산기·전진기지·긴급 탈출 포탈.
- 건설창: `Prefabs/UI/BuildingMenu.prefab`의 왼쪽 레일(`Select_<id>`)과 `>>` 목록(`Row_<id>`)이 미리 만든 9칸이고 같은 순서다. `BuildingMenuView.cs` 1136-1180행이 칸의 `BuildingId`로 항목을 찾아 채운다. 레일은 고정 높이 안에 버튼을 나눠 둔다(B-86 빌더 36-39행).
- 건설창 문구: 이름은 `BuildingMenuModels.cs` `DisplayName` → `ItemDisplayNames.LocalizedBuilding`(26-41행), 설명은 `Description` → 키 `<시설 id>.description`(ko 1098-1104행).
- 전력 연결: 충전기·보건소·정산기는 엘리베이터/전진기지 공급 범위 안에서만 쓴다. `OutpostService.cs` 135-137·1104-1107행 `IsProximityPoweredFacility`, `GameplayEventBridge.cs` 355·557행, 건설창 운영 조건 라벨 '전진기지 범위 내'는 `BuildingMenuDisplayFormatter.cs` 117-128행 `RequiresOutpostArea`. 연결 안 됨 안내는 `facility.interaction.power_disconnected`.
- 보건소 사용: 가까이서 E → `OutpostPanelPresenter.cs` 132-134·190-193행 `RequestHeal` → `OutpostService.TryHeal`(254-288행, 체력 `RestoreFull`, 재사용 대기 `FacilityUseCooldownSeconds` = 5분, 31행). 결과 팝업은 `FacilityServicePopupView.cs`(보건소/충전기 두 모양).
- 산소: `PlayerSurvivalController.cs` 100-107행 `RefillOxygen()`이 최대치까지 채운다.
- 게임 가이드: `GameGuideCatalog.cs` 산소 카드 `mech.oxygen` 314-321행(링크 `fac.ladder`, `mech.power`, `mech.gas`), 시설 카드 364-427행(보관함·충전기·보건소·정산기·전진기지·사다리·완충판·조명·포탈·엘리베이터). 카드끼리 링크는 `.Link("fac.clinic")`처럼 카드 id로 건다.
- 가이드 썸네일: 자원·시설 탭 목록 카드는 아이콘형이다(`GameGuideCardView.cs` 104-114행 `bld:<시설 id>` → `GameGuideSkin.cs` 101-110행이 `BuildingData.icon` 사용, #501). 자세히 보기는 영상(`GameGuidePopupView.Detail.cs` 49행 `EnableVideo(Loop)`).
- 가이드 영상: `GuideVideoPolicy.cs` 시설 접두어 `Video/guide-fac-`, `FacilityIds` 10개, 여자 `-female`, 없으면 남자 → 코드 시연. 기존 시설 영상은 960×360(8:3), H.264, 30fps, 무음, 3~4초(B-225).
- 데모 퀘스트: `DemoObjectiveIds.cs` `Ordered` 13번째 `HealNearOutpost` → 14번째 `UnlockDeepZone`, `RequiredCount = 18`. `DemoObjectiveCatalog.cs`에서 회복 퀘스트 다음은 심층 구역 해금이고 보상은 구리 3·철 2.
- 회복 퀘스트 완료: `DemoObjectiveDirector.cs` 381-390행(보건소를 전진기지 10칸 안 `FacilityCoreRange`에 놓음) + 199-203행(그 퀘스트 중 보건소 회복 성공) → `HealedNearOutpost`.
- 세이브: `DemoObjectiveTransitionEngine.cs` 30-47행과 `DemoObjectiveCatalog.ResolveObjectiveId`는 저장된 id의 순서와 완료 개수가 다르면 **완료 개수 기준**으로 퀘스트를 다시 잡는다. 중간에 퀘스트를 끼우면 뒤쪽 퀘스트를 하던 세이브가 한 칸 되돌아간다. 보건소를 끼울 때는 `SaveMigrationService.cs` 98-129행(v2→v3)에서 완료 개수를 +1 했다.
- 튜토리얼 안내(B-228)는 **main에 있다**(PR #528). `TutorialHintCatalog.cs` 155-156행 회복 퀘스트 = 건설 단계 + 시설 사용(`UseFacility`), `DemoObjectiveDirector.IsQuestFacilityPlaced` 41-48행.
- 퀘스트 썸네일: `QuestThumbnailView.cs`는 프리팹에 등록된 항목을 찾고, 없으면 '준비 중' 자리 표시를 보인다. 새 퀘스트 그림은 없다.

## 할 일
### A. 시설 데이터·그림
1. id 제안 `building.oxygen_refiller.basic`를 `DataIds.Buildings`에 추가한다. `ItemDisplayNames.LocalizedBuilding`에 이름 키를 연결한다.
2. 에디터 빌더(B-86 방식)로 `Building_OxygenRefiller_Basic.asset`, 런타임 프리팹, `Placement/oxygen_refiller_basicPlacement.asset`를 만들고 카탈로그·배치 시스템·건설창에 등록한다.
   - 비용 **구리 3개**, 전력 소비·크기·지면 조건은 보건소와 같게 둔다(다르면 보고서에 적는다).
   - 카탈로그·레일·목록 모두 **보건소 다음, 보관함 앞**에 넣는다. 버튼이 10개가 되므로 레일 버튼이 겹치거나 잘리지 않게 간격·크기를 맞춘다.
3. 그림: 월드 그림과 아이콘은 #530 첨부 그림('투명 배경의 산소 충전소')을 바탕으로 기존 시설 그림체·크기에 맞춘다. 아이콘은 `BuildingData.icon`에 넣어 건설창과 가이드 목록 썸네일이 같은 그림을 쓰게 한다. 그림 생성·가공은 다른 에이전트에 맡겨도 된다.
4. 이름: ko `산소보충기`, en 제안 `Oxygen Refiller`. 키 `building.oxygen_refiller.basic.name`.

### B. 사용 동작
1. 전진기지(또는 엘리베이터) 전력망에 연결됐을 때만 쓸 수 있다. 위 '전력 연결' 목록들에 산소보충기를 넣는다. 연결 안 됐으면 보건소와 같은 '전력망 미연결' 안내를 보인다.
2. 가까이서 E → 산소를 **최대치까지** 채운다(`RefillOxygen`). 재사용 대기는 보건소와 같은 5분(제안). 결과 문구는 보건소 결과 팝업 방식을 따르고, 산소보충기 전용 모양은 코드로 만들어도 된다.
3. 가까이 가면 시설명 말풍선에 '산소보충기'가 보이게 한다(`ShowsProximityName` 등 보건소가 들어간 목록 확인).
4. 우클릭 이동, 미니맵 표시, 저장·불러오기 복원, CCTV 연결 목록은 보건소가 들어간 곳을 확인해 산소보충기도 빠지지 않게 한다. 넣은 곳과 뺀 곳을 보고서에 적는다.
5. 건설창 상세 설명 키 `building.oxygen_refiller.basic.description`: 다른 시설 설명과 같은 길이·말투로 쓴다. 예) ko '전력망에 연결되면 플레이어 산소를 최대치까지 보충합니다.' / en 'Refills your oxygen to maximum when connected to the power grid.'

### C. 게임 가이드
1. 산소 카드 `mech.oxygen`: 산소보충기 안내 줄(라벨 예: 기존 `guide.label.recovery` 재사용)을 더하고, 링크에 `fac.oxygen_refiller`를 넣는다.
2. 자원·시설 탭에 `fac.oxygen_refiller` 카드를 **보건소 다음, 보관함 앞**에 넣는다(제안). 규격은 보건소 카드와 같게: 요약, 효과, 연결(기존 `guide.powered.range`), 재사용(기존 `guide.powered.cooldown`), 필요하면 미니맵 줄, 링크.
3. 목록 썸네일은 A-3 아이콘(산소보충기 그림)이다. 자세히 보기 영상은 `GuideVideoPolicy.FacilityIds`에 `fac.oxygen_refiller`를 넣어 `guide-fac-oxygen_refiller.mp4` / `-female.mp4`로 연결한다.
4. 코드 시연 대체(`GuideDemoLibrary`)는 영상이 없을 때만 보이므로 시설 그림을 쓰는 간단한 장면이면 된다.

### D. 가이드 영상 녹화 (B-225 방식, 사용자와 같이)
1. Unity: `Scenes/Bootstrap/Bootstrap.unity`부터 Play, Game 탭을 독립 창으로, 1920×1080, Scale 1x.
2. `obs_status` → `obs_list_targets` → `obs_select_target`(승인) → `obs_screenshot`으로 Game 창만 찍히는지 본다.
3. 장면: 전진기지 근처 산소보충기로 걸어가 E → 산소가 차는 모습과 HUD 산소 게이지가 오르는 모습. 시작 순간 산소보충기와 광부가 보이게 선다. `gender male` 먼저, `O2 20`으로 산소를 줄이고, 재료는 `copper 10`.
4. `obs_record_start(target_id, duration_seconds=8)` → 승인 → 플레이 → `obs_record_stop` → `FINISHED`와 `relative_path` 확인.
5. 변환: `ffmpeg -y -ss <시작초> -t 4 -i "<storage.root>\<relative_path>" -vf "crop=iw:trunc(iw*3/16)*2:0:<y>,scale=960:360:flags=lanczos,fps=30" -an -c:v libx264 -pix_fmt yuv420p -crf 20 -movflags +faststart sub-terra\Assets\StreamingAssets\Video\guide-fac-oxygen_refiller.mp4`
6. `gender female`로 3~5를 반복해 `-female.mp4`로 저장한다. `.mp4.meta`도 커밋하고 MKV 원본은 커밋하지 않는다. `ffprobe`로 960×360, 30fps, 무음, 3~4초를 확인한다.
7. 녹화를 못 하면 코드 시연이 대신 나온다. 그 경우 보고서에 "미검증"으로 적고 파일 없이 끝내지 않도록 PM에게 알린다.

### E. 데모 퀘스트 '전진기지에서의 호흡'
1. `DemoObjectiveIds`: `OxygenNearOutpost = "demo.quest.oxygen_near_outpost"`(제안)를 `HealNearOutpost`와 `UnlockDeepZone` 사이에 넣고 `RequiredCount = 19`.
2. `DemoObjectiveCatalog`: 회복 퀘스트의 다음을 새 퀘스트로, 새 퀘스트는 신호(새 `DemoProgressSignal.OxygenRefilledNearOutpost`)로 끝나고 다음은 심층 구역 해금. 보상은 회복 퀘스트와 같은 구리 3·철 2(제안).
3. 완료 조건: 회복 퀘스트와 같은 방식으로, 이 퀘스트 중에 산소보충기를 전진기지 10칸 안에 놓고 그 산소보충기로 산소를 채우면 끝난다. `IsQuestFacilityPlaced`, `PrepareEnteredObjective`, `NotifyOutpostAlreadyInstalled`에도 넣는다.
4. 문구: `demo.quest.oxygen_near_outpost.title/.description/.hint`. ko 제목 `전진기지에서의 호흡`, en 제안 `Breathing at the Outpost`. 설명·힌트는 회복 퀘스트 문구 틀(전진기지 10칸 안에 설치 후 사용)을 따른다.
5. 세이브: 예전 세이브에서 심층 구역 해금 이후 퀘스트를 하던 슬롯이 한 칸 되돌아가지 않게 한다. 저장된 `currentObjectiveId`가 있으면 그 id의 새 순서로 완료 개수를 맞추는 방법을 우선 검토하고, 저장 버전을 올릴지는 영향 범위를 보고 정한다. 데모를 끝낸 세이브는 끝난 상태로 둔다. 방법을 보고서에 적는다.
6. 튜토리얼 안내: `TutorialHintCatalog`에 새 퀘스트를 회복 퀘스트와 같은 단계(건설창 → 산소보충기 버튼 → 전진기지 근처 설치 → 산소보충기 앞 E)로 넣는다. 건설창을 열면 산소보충기 버튼이 강조돼야 한다.
7. 퀘스트 창의 진행 표시(`n/18`)와 저장 슬롯 표시가 19 기준으로 나오는지 확인한다.
8. 퀘스트 썸네일은 이슈에 없다. 그림이 없으면 '준비 중' 자리 표시가 보이므로, 상태를 보고서에 적고 PM 결정을 기다린다(아래 참고).

### F. 바꾸지 않을 것
- 기존 시설의 비용·동작·그림, 기존 퀘스트의 끝나는 조건·보상, 기존 가이드 카드 내용과 영상, 대화창·초상.
- 새 SFX 없음.

### G. 테스트 코드
- EditMode: 카탈로그·건설창 순서에서 산소보충기가 보건소와 보관함 사이, 비용 구리 3, 전력 미연결이면 사용 불가·연결이면 산소 최대치, 재사용 대기, 퀘스트 19개 순서와 새 퀘스트 완료 조건(근처에 놓기 + 사용), 예전 세이브 복원(회복 중·심층 해금 이후·데모 완료), 새 퀘스트 안내 단계와 강조 시설, 가이드 산소 카드 링크와 새 시설 카드, `fac.oxygen_refiller` 영상 경로 남·여, 새 언어 키가 ko/en 둘 다 있음.
- 가이드 코드 시연을 검사하던 테스트가 영상 때문에 깨지면 그 테스트에서만 `GuideVideoPolicy.Enabled = false`로 두고 되돌린다(B-217 방식).

## 테스트

### Unity Test Runner
1. `Window > General > Test Runner` → **EditMode** → **Run All**. 새 실패가 없어야 한다. 기존 실패는 기준선과 비교해 보고서에 적는다.
2. **PlayMode**는 추가하거나 고친 테스트만 실행한다. 없으면 생략한다.

### 플레이어 시점
1. Play → 새 게임 → 광산 → **B**. 왼쪽 버튼과 `>>` 목록 모두 **보건소 바로 아래, 보관함 바로 위**에 산소보충기가 있으면 통과다. 버튼끼리 겹치거나 글자가 잘리면 실패다.
2. 산소보충기를 고른다. 필요 자원이 **구리 3**이고, 상세 설명이 보건소 설명과 비슷한 길이로 보이며, 그림이 첨부 그림의 산소보충기면 통과다.
3. 전진기지에서 멀리 떨어진 곳에 산소보충기를 놓고 앞에서 E. 전력망 미연결 안내가 나오고 산소가 안 차면 통과다. 산소가 차면 실패다.
4. 전진기지 10칸 안에 산소보충기를 놓고(디버그 `O2 20`) 앞에서 E. 산소 게이지가 최대까지 차고 결과 안내가 보이면 통과다. 바로 다시 E를 누르면 재사용 대기 시간이 보여야 한다.
5. **G** → 핵심 메커니즘 → **산소**. 산소보충기 안내 줄이 있고, 아래 관련 항목에서 산소보충기를 누르면 자원·시설 탭의 산소보충기 자세히 보기로 가면 통과다.
6. 자원·시설 탭: 산소보충기 카드 썸네일이 산소보충기 그림이면 통과다(영상 첫 장면이나 빈 칸이면 실패). 카드를 누르면 남자 광부가 산소보충기를 쓰는 영상이 소리 없이 반복되고, 설명 줄이 보건소 카드와 같은 구성이면 통과다.
7. 여자 광부로 6을 다시 한다(또는 디버그 `gender female`). 여자 광부 영상이 나오면 통과다.
8. 퀘스트: '전진기지에서 회복'을 끝낸다. 다음 퀘스트가 **전진기지에서의 호흡**이고, 끝내면 **심층 구역 해금**이 나오면 통과다. 진행 표시가 `/19`인지 본다.
9. 그 퀘스트 중 B를 누르면 산소보충기 버튼이 빛·테두리로 강조되고, 건설·설치·사용 단계에 맞춰 스포트라이트와 키 표시가 옮겨 가면 통과다. 전진기지에서 먼 곳에 놓고 쓰면 퀘스트가 끝나면 안 된다.
10. 설정 → 언어 **English** → 적용. 건설창 이름·설명, 가이드 산소 안내·시설 카드, 퀘스트 제목·설명, 결과 안내가 모두 영어로 바뀌고 `building.oxygen...` 같은 키가 그대로 보이면 실패다. 창을 연 채로 바꿔도 바로 바뀌어야 한다. 끝나면 한국어로 되돌린다.
11. 예전 세이브(가능하면 심층 구역 해금 이후 퀘스트 진행 중 슬롯)로 이어하기. 진행하던 퀘스트가 그대로면 통과, 앞 퀘스트로 돌아가 있으면 실패다.
12. 문제로 볼 것: 새 소리 남, 산소보충기가 바닥에서 뜨거나 묻힘, 기존 시설 순서·영상 바뀜, 퀘스트 썸네일 칸이 비어 '준비 중'만 보임(E-8 참고).

## 참고 (PM 확인)
- 영어 이름 `Oxygen Refiller`, 재사용 대기 5분, 산소 최대치 회복, 새 퀘스트 보상 구리 3·철 2, 가이드 카드 위치(보건소 다음)는 이슈에 없어 제안값이다.
- 새 퀘스트 썸네일(남·여)은 이슈에 없다. 없으면 '준비 중' 표시가 보인다.
- 영상 녹화는 B-225처럼 같은 프롬프트 안에서 한다. 따로 떼려면 PM이 정한다.

## 완료 후
- 한국어 conventional 커밋(예: `feat: 산소보충기 시설과 건설창·사용 동작 추가 (프롬프트 B-229)`, `feat: 가이드 산소보충기 항목과 남녀 영상 추가 (프롬프트 B-229)`, `feat: 전진기지에서의 호흡 퀘스트 추가 (프롬프트 B-229)`)을 `MVP2-fix172`에 일반 push한다. PR 생성, 병합, 브랜치 삭제는 하지 않는다.
- 실수를 고쳤다면 `init/rules/lessons/YYYY-MM-DD-b229-주제.md` 하나로 기록한다.
- GitHub 이슈는 고치지 않는다.
- 결과 보고서 `work_process/MVP2/B-229-oxygen-refiller-result.md`: 기준 main, 브랜치, 커밋, 바꾼 파일, 시설 id·비용·크기, 그림 출처와 가공, 전력 연결·사용 목록에 넣은 곳, 가이드 키와 링크, 영상 2개 이름·길이·크기(ffprobe)·찍은 장면·OBS 결과(상대 경로만), 퀘스트 순서·완료 조건·보상, 세이브 처리 방법, 튜토리얼 안내 단계, 퀘스트 썸네일 상태, 추가한 언어 키, Test Runner와 위 1~12. 직접 못 본 항목은 "미검증".
- **완료 체크리스트**: [ ] `MVP2-fix172` push [ ] 커밋 해시 [ ] 컴파일 오류 없음 [ ] EditMode 전체, 새 실패 없음 [ ] 고친 PlayMode만(없으면 생략) [ ] 건설창 보건소·보관함 사이 [ ] 구리 3 [ ] 전력 연결 때만 산소 보충 [ ] 가이드 산소 안내 + 시설 링크 동작 [ ] 가이드 썸네일 = 산소보충기 그림 [ ] 남·여 상세 영상 [ ] 건설창·가이드 설명 같은 규격 [ ] 전진기지에서의 호흡 위치·완료 조건 [ ] 튜토리얼 안내 연결 [ ] 예전 세이브 진행 유지 [ ] 한·영 전환 즉시 반영, 문구는 모두 언어 키 [ ] 960×360·30fps·무음 [ ] MKV·정책 파일 미커밋 [ ] 새 SFX 없음 [ ] 프리팹·씬 YAML 손수정 없음 [ ] main 직접 커밋 없음 [ ] PR 안 만듦 [ ] 브랜치 삭제 안 함 [ ] #530 미수정
