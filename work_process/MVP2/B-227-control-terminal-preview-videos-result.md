# B-227 조작 방식 미리보기 영상 교체 결과

- 기준 `origin/main`은 `229774b2`이며 작업 브랜치는 `MVP2-fix170`이다.
- `ControlTerminalView`의 320×180 시연 무대에 무음 반복 재생을 연결했다. `GuideVideoPolicy`가 조작 11종에 `Video/controls-*.mp4` 경로를 배정한다. 메인 메뉴는 남자 영상으로 고정하며 지상 기지와 광산은 현재 광부 성별을 사용한다. 영상 파일을 선택할 수 없으면 기존 시연을 사용한다.
- 녹화에 앞서 기준 브랜치의 Unity 컴파일을 막던 `PromptB107QuestUiBuilder.cs`의 `label` 참조를 `66728508`에서 수정했다. 퀘스트 보상 슬롯의 직렬화 기본값에 기존 한국어 표시값을 사용한다.

## 녹화와 인코딩

Unity Bootstrap에서 시작해 활성 세이브 슬롯이 없는 광산 Play 세션을 열었다. 런타임에서 갱도와 사다리 프리팹, 채굴용 바위를 배치하고, `gender` 및 `spawn` 디버그 명령에 해당하는 성별 전환과 타일 배치 API를 사용했다. 디버그 터미널을 열지 않고 실제 입력 시스템으로 WASD, Space, 방향키, Enter, 마우스 클릭을 재현했다. 남녀 원본의 이동 거리, 사다리 오르내리기, 점프와 착지, 채굴 6종의 대상 블록 제거를 확인했다.

광산 진입 때 바뀐 Unity 창 제목으로 첫 OBS 요청이 `TARGET_CHANGED / WINDOW_TITLE_NOT_FOUND`를 반환했다. 사용자 승인 후 OBS의 기존 창 캡처 소스에서 현재 광산 창을 선택했고 `policy_ready: true`를 확인했다. 녹화는 성별마다 58초를 요청해 조작 11종을 연속으로 찍었으며, 두 번 모두 Windows 로컬 승인을 받았다. 장면 전환 부분을 빼고 조작별로 잘랐다.

| 촬영 | OBS 결과 | 원본 상대 경로 |
| --- | --- | --- |
| 남자 광부 | `RECORDING_FINISHED` · `TIME_LIMIT` | `recordings/2026-12-17_16-03-34.mkv` |
| 여자 광부 | `RECORDING_FINISHED` · `TIME_LIMIT` | `recordings/2026-12-17_16-04-51.mkv` |

`ffprobe`로 MP4 22개 모두 **640×360, 30fps, 3.800초, H.264 yuv420p, 오디오 트랙 없음**을 확인했다. 전체 크기는 8,116,026바이트다. Unity가 생성한 `.meta` 22개를 포함한다. 원본 MKV는 OBS 저장 폴더에 있다.

| 조작 | 원본 시작(초) | 남자 파일 | 바이트 | 여자 파일 | 바이트 |
| --- | ---: | --- | ---: | --- | ---: |
| 왼쪽 걷기 | 0.750 | `controls-move-left.mp4` | 534888 | `controls-move-left-female.mp4` | 538058 |
| 오른쪽 걷기 | 5.550 | `controls-move-right.mp4` | 556144 | `controls-move-right-female.mp4` | 494112 |
| 사다리 오르기 | 10.350 | `controls-ladder-up.mp4` | 652467 | `controls-ladder-up-female.mp4` | 600305 |
| 사다리 내려오기 | 15.150 | `controls-ladder-down.mp4` | 798484 | `controls-ladder-down-female.mp4` | 860543 |
| 제자리 점프와 착지 | 19.950 | `controls-jump.mp4` | 530480 | `controls-jump-female.mp4` | 505205 |
| 왼쪽 블록 채굴 | 24.750 | `controls-mine-left.mp4` | 122986 | `controls-mine-left-female.mp4` | 127477 |
| 오른쪽 블록 채굴 | 29.550 | `controls-mine-right.mp4` | 118712 | `controls-mine-right-female.mp4` | 123772 |
| 위쪽 블록 채굴 | 34.350 | `controls-mine-up.mp4` | 117258 | `controls-mine-up-female.mp4` | 123661 |
| 발밑 블록 채굴 | 39.150 | `controls-mine-down.mp4` | 418680 | `controls-mine-down-female.mp4` | 360142 |
| Enter로 바라보는 블록 채굴 | 43.950 | `controls-mine-facing.mp4` | 141200 | `controls-mine-facing-female.mp4` | 145272 |
| 게임 커서로 블록 선택 후 클릭 채굴 | 48.750 | `controls-mine-mouse.mp4` | 123355 | `controls-mine-mouse-female.mp4` | 122825 |

## 검증

- 광산 설정의 조작 방식 1·2·3에서 남녀 키 호버 38건의 파일, 16:9 비율, `VideoPlayer` 무음·반복 설정을 확인했다. 다른 키로 바꿨을 때 새 영상이 재생됐고, 마우스 이탈과 창 닫기 뒤 영상 플레이어가 해제됐다. 점프 영상은 끝에서 처음으로 돌아가는 프레임을 확인했다.
- 지상 기지 설정에서 여자 광부 점프, 메인 메뉴 설정에서는 현재 광부가 여자여도 남자 광부 점프가 재생됐다. 화면 캡처에서 영상과 키보드 그림, 기능 이름의 배치를 확인했다. 광산 설정에서 영어를 적용한 뒤 `Jump` 캡션과 영상 재생을 확인하고 원래 언어로 복원했다.
- 광산 게임 가이드에서 기본 조작 `guide-ctrl-move.mp4`와 자원·시설 `guide-fac-ladder.mp4` 상세 재생을 확인했다. 파일 선택에서 여자 → 남자 → 코드 시연 순서를 확인했다. 광산 설정의 영상 플레이어에 손상된 임시 MP4를 넘겨 기존 코드 시연으로 돌아갔고, 다른 키에 호버하면 정상 영상이 다시 재생됐다.
- 키 호버음 청취, Windows 배포 빌드, 세 화면에서 모든 키 조합 반복 검사는 미검증이다. 수동 확인은 Windows 빌드에서 설정 → 키 조작 변경을 열고 각 조작 방식의 키를 호버한 다음, 영상과 키 호버음을 확인한다.
- 최종 EditMode 전체 실행은 통과 3,158건, 실패 45건, 건너뜀 1건이다. `229774b2`에 컴파일 복구만 적용하고 B-227 소스 변경을 제외한 기준 실행은 통과 3,146건, 실패 45건, 건너뜀 1건이다. 결과 XML을 테스트 이름으로 비교해 실패 45건이 동일하고 신규 12개 테스트가 모두 통과한 것을 확인했다. `GuideVideoPolicyTests`와 `ControlTerminalTests` 총 93개가 통과했다. 코드 채굴 시연의 프레임을 검사하는 케이스는 바인딩하는 동안만 영상 선택을 끄고 원래 값으로 복원한다.
- PlayMode 테스트 코드는 변경하지 않았다. EditMode가 자동으로 수정한 씬, 프리팹, 글꼴, 프로젝트 설정과 화면 증거 파일은 검사 전 상태로 복원했다.
