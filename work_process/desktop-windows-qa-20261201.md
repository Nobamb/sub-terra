# Windows QA 실화면 검증 · 2026-12-01~02

Windows x64 QA, Unity 6000.5.4f1, 2560×1440 클라이언트. GitHub의 `main`이 `fdaa8a06`임을 원격에서 다시 확인했다. 플레이어는 이 기준에 [PR #435](https://github.com/Nobamb/sub-terra/pull/435)의 빌드 수정 `5f321452`를 적용해 만든 것이다. 모든 실행을 별도 QA 경로에서 진행했다. 기존 13/18 체크포인트 원본의 SHA-256은 검사 전후에 같았다.

## 보건소

- 10m 복도에서 복사한 시설을 실제 Windows 플레이어로 불러왔다. 보건소, 충전기, 보관함 받침이 같은 지형 타일 상단선에 놓인다. 보건소의 바닥 접점은 통과다.
- 하트·십자 표시가 지붕 위에 두 차례 재생됐다. 같은 연출 단계의 캡처 간격은 **29.95초**였다. 플레이어를 가까이 두면 보건소 이름표가 하트 일부를 가린다.
- 화면 근거: `clinic-floor-half.png`, `clinic-offset-half.png`, `clinic-timeline/037-17369.png`, `clinic-cycle/037-19222.png`, `clinic-cycle/095-49169.png`. 시설 화면을 연 복사본에는 시작 위치와 산소만 설정했다.

## 영어 가이드 · 이슈 #409

- 같은 창에서 한국어와 영어로 전환해 자원·시설 탭을 열었다. 영어 `All / Resources / Facilities` 필터가 표시되고 선택이 바뀐다. `Resources`와 `Facilities`는 버튼 테두리에 가깝다.
- 기본 영어 목록의 긴 시설명인 `Settlement Terminal`과 `Emergency Escape Portal`은 카드 배치에 따라 오른쪽 경계에 걸린다. 구리 상세의 `Weight & Price`, `How to Obtain`, `Storage & Sales` 라벨은 두 줄로 표시되고, 아래의 `Cargo Management`·`Storage Chest` 관련 버튼은 초기 화면에서 일부가 잘린다. 노출된 `Cargo Management` 부분을 누르면 해당 상세가 열린다. 한국어 구리 상세의 두 관련 버튼은 첫 화면에서 온전히 보였다.
- 화면 근거: `guide-ko-resources-half.png`, `guide-en-resources-half.png`, `guide-en-facilities-half.png`, `guide-en-related-activated-half.png`. 비교 후 게임 설정을 한국어로 복원했다.

## 산소 경고와 재안내 · 이슈 #433

- 일반 복사본의 8m 사다리에서 산소 15/100일 때 빨간 HUD 위험 표시, 드론 말풍선, 하단 빨간 드론 경고 패널과 R 구출 버튼을 확인했다.
- 20m·산소 0의 일반 복사본에서 R 구출 창을 열었다가 닫았다. 체력 소진에 따른 긴급 이송을 확인하고 엘리베이터(1m)로 돌아왔을 때, “구출이 필요하면 머리 위 버튼을 누르거나 R 키를 누르세요” 안내가 표시됐다. 복귀 직후에도 이 안내가 남는다. 구출 창 닫기부터 안내가 처음 나타날 때까지의 정확한 시점은 측정하지 못했다.
- 별도 산소 시험 복사본에서 R 재열기와 수동 구출 확정으로 엘리베이터에 복귀하는 경로도 실행했다.
- 화면 근거: `demo-climb-east-half.png`, `oxygen-rescue-panel-half.png`, `oxygen-after-dismiss-half.png`, `rescue-arrival-half.png`, `oxygen-paid-rescue-arrival-half.png`.

## Demo 진행과 저장

- 일반 QA 복사본은 20m·산소 0·13/18에서 정상적으로 이어졌다. 긴급 이송 후 1m에서 체력과 산소가 100으로 돌아왔다. 게임 내 종료 확인 → 프로세스 종료 → 별도 실행 → 이어하기에서 13/18이 유지됐다. 이 복사본은 동쪽 사다리 8m의 산소 회복 구간에 저장했다. 목표는 심층 구역 해금이고 드릴 속도 Lv.2 구매에는 구리 3개, 철 5개가 더 필요했다.
- 보급 시험용 복사본에는 구리·철, 화물 용량과 산소 관련 업그레이드를 준비하고 기존 퀘스트 진행도를 유지했다. 실제 업그레이드 화면에서 드릴 속도 Lv.2, 드론 스캔 Lv.2, 최대 전력 Lv.1, 가스 저항 Lv.1을 구매해 14/18로 진행했다. 가스 저항의 추가 선행 조건으로 최대 전력 Lv.1이 표시됐다. 39m까지 직접 채굴해 리튬을 얻었고 15/18 및 다음 목표 '가스 정화'를 확인했다. 광맥에 남아 있다가 가스 중독 구조 화면이 표시됐다.
- 리튬 채취 직후 구조로 엘리베이터에 복귀해 저장했다. 15/18 보급 시험 복사본을 따로 만든 뒤 전진기지 건설 재료로 구리 15개를 보급했다. 이후 13m에 전진기지를 설치하고 17m에서 가스 블록을 채굴·접근해 **16/18**을 확인했다.
- 자원 정산기를 전진기지 범위 안에 설치하고 구리 1개를 실제 판매했다. 골드는 1,000G에서 1,010G로 증가했고 **17/18**에 도달했다. 긴급 탈출 포탈을 직접 설치한 뒤 100G와 전력 15를 사용해 엘리베이터(1m)로 이동했다. **18/18**과 “모든 데모 목표 완료”가 표시됐다.
- 마지막 보상을 수령한 뒤 게임 내 종료를 눌러 프로세스가 끝난 것을 확인했다. 별도 프로세스로 다시 실행한 뒤 슬롯의 목표 18/18, 이어하기 후 광산의 완료 HUD, 보상 수령 후 잔액 1,310G가 유지됐다. 저장 값은 `isDemoComplete=true`, `questRewardSettledCount=18`, 보상 대기 없음이었다.
- 보급 시험에서 남은 목표와 완료 상태 지속성을 검증했다. 추가 보급 없이 자원을 직접 모아 완주하는 경로는 일반 QA 복사본 13/18에서 남아 있다.
- 화면 근거: `demo-13-relaunch-menu-half.png`, `demo-13-reload-half.png`, `demo-upgrades-open-half.png`, `supplied-deep-unlock-half.png`, `supplied-lithium-try-half.png`, `supplied-current-15-half.png`, `supplied-gas-purify-try-half.png`, `supplied-17-half.png`, `supplied-demo-18-half.png`, `supplied-relaunch-menu-18-half.png`, `supplied-relaunch-in-mine-18-half.png`.

캡처와 로그는 데스크탑 Unity 프로젝트의 `Builds/DesktopQA-20261201/`에 있다.
