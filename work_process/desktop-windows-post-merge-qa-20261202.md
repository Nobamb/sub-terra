# Windows QA 병합 후 검증 · 2026-12-02

## 기준

- 빌드 기준 `main`은 `be7ffc21`이다. #435(`6a43bd32`), #436(`e556417d`), #437(`cc9b342a`)의 병합 커밋이 모두 포함돼 있다.
- Unity 6000.5.4f1에서 저장소의 `PhasePWindowsBuildGate.BuildQa`로 Windows x64 QA 패키지를 한 번 생성했다. 빌드에 별도 소스 패치를 적용하지 않았다.
- 빌드 ID `20261202-070002`, 게임 1.0, 세이브 v6. ZIP의 SHA-256은 `d7b5d3d580f7bb957ba1e8441c722f0dda17baad165b24069187f18ce9ed7192`이다.

## 결과

| 항목 | 확인 |
| --- | --- |
| 첫 전진기지 정산기 | 준비한 16/18 QA 슬롯에서 리튬 1개 판매. 퀘스트 클리어 17/18, 판매 40G와 퀘스트 보상 100G를 확인했다. |
| 둘째 전진기지 정산기 | 별도의 16/18 QA 슬롯에서 같은 절차로 17/18과 동일한 판매·보상을 확인했다. |
| Demo 완료 저장 | 기존 일반 완주 슬롯의 복사본을 이어한 뒤 게임을 메뉴로 정상 종료했다. 새 프로세스로 다시 실행해 슬롯과 광산 HUD에서 18/18, 엘리베이터 위치, 1,610G를 확인했다. 저장 파일의 완료 플래그와 마지막 보상 정산 18건도 유지됐다. |
| 자동 검사 | 관련 EditMode 192개 통과. 판매 퀘스트 전이·시설 배치·정산 서비스, 영어 가이드, 산소 경고, 구출 팝업 한·영 제목 검사를 포함한다. |

원본 18/18 QA 슬롯의 SHA-256은 검증 전후 동일했다. 양쪽 판매와 완료 슬롯의 두 실행에서 `ComputeBuffer`, `GraphicsBuffer`, `Leak Detected`, `NullReferenceException`은 로그에서 검색되지 않았다.

## 후속 확인

- 공식 QA 플레이어 로그 4개에서 모두 활성 `RenderTexture`가 해제된다는 경고가 나왔다. 이어하기·판매·저장 검증은 통과했다. 로그상 장면 준비 중 발생하는 사례가 있으며 원인과 화면 영향은 미검증이다.
- 빌드·로그·스크린샷은 데스크탑 로컬 `sub-terra/Builds/DesktopQA-Main-PostMerge-20261202/`에 보관했다. 화면 근거는 `main-first-core-advanced-half.png`, `main-second-core-advanced-half.png`, `main-complete-menu-after-half.png`, `main-complete-continue-after-half.png`이다.

[병합 전 일반 Demo QA 기록](demo-409-433-windows-qa-20261202.md)
