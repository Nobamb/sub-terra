# Steam 콘텐츠 설문용 사전 생성 AI 사용 내역

#541 내부 검토 초안이다. [Steamworks 콘텐츠 설문](https://partner.steamgames.com/doc/gettingstarted/contentsurvey)은 플레이어가 접하는 사전 생성 콘텐츠와 게임 실행 중 생성되는 콘텐츠를 구분한다. 아래 경로는 저장소의 게임 씬, 프리팹, 에셋, 코드에서 확인한 연결이다. 제출할 Windows 빌드의 실제 포함 범위는 미검증이다.

## 설문에 입력할 문안 초안

> Sub-Terra에는 개발 과정에서 AI 도구로 미리 제작한 배경음악 네 곡과 남녀 광부 캐릭터의 모션 스프라이트가 포함됩니다. 배경음악은 Gemini의 음악 생성 기능으로 제작했습니다. 남자 광부 모션 제작에는 Grok Imagine과 Gemini의 GIF 생성 기능을 사용했고, 여자 광부 모션은 남자 광부 모션을 참고해 Wan 2.2 Animate로 제작했습니다. 새 게임 인트로 두 편에는 기존 게임 아트를 참조해 Codex로 생성·편집한 동굴 배경, 광부와 드론 이미지, 그리고 위 배경음악 중 한 곡이 쓰였습니다. 제작한 콘텐츠는 게임에 포함된 고정 파일로 제공됩니다.

게임 실행 중 생성 여부를 묻는 별도 항목은 릴리스 후보의 기능 범위를 확인한 후 작성한다.

## 플레이어가 접하는 위치와 저장소 근거

표의 경로는 `sub-terra/Assets/`를 기준으로 한다.

| 콘텐츠 | 파일과 연결 위치 | 제작 근거와 빠진 증빙 |
| --- | --- | --- |
| 배경음악 4곡 | `_Project/Audio/BGM/bgm1.mp3`은 MainMenu, `bgm2.mp3`는 SurfaceBase, `bgm3.mp3`와 `bgm4.mp3`는 Mine_Demo_Integration에 연결 | 제작자가 네 곡 모두 Gemini 생성이라고 확인했다. 곡별 생성 이력, 생성 시점의 기능·약관, 원본 내보내기 파일과 게임 파일 사이의 편집 기록 미확인. [Gemini 음악 생성 안내](https://support.google.com/gemini/answer/16901237) |
| 남자 광부 모션 | `_Project/Art/Characters/Player/AnimationSets/PlayerAnimationSet_Male.asset`과 연결 프레임. `_Project/Prefabs/Gameplay/Player/Player.prefab`에 남자 세트 연결 | 제작자가 Grok Imagine과 Gemini GIF를 사용했다고 확인했다. 동작별 원본 결과와 최종 PNG 대응, 입력 자료 권리, 생성일과 적용 서비스 조건 미확인. [Grok 소비자 약관](https://x.ai/legal/terms-of-service) · [Google 서비스 약관](https://policies.google.com/terms) |
| 여자 광부 모션 | `_Project/Art/Characters/Player/AnimationSets/PlayerAnimationSet_Female.asset`과 `_Project/Art/Characters/Player/Female/Frames/`의 연결 프레임. 같은 플레이어 프리팹에 여자 세트 연결 | 제작자가 남자 모션을 참조해 Wan 2.2 Animate로 제작했다고 확인했다. 실제 체크포인트·호스팅 서비스, 동작별 참조 입력과 최종 프레임 대응, 사용한 여자 캐릭터 참조 이미지의 출처 미확인. [공식 모델 카드](https://huggingface.co/Wan-AI/Wan2.2-Animate-14B) |
| 새 게임 인트로 | `StreamingAssets/Video/sub-terra-intro.mp4`, `StreamingAssets/Video/sub-terra-intro-female.mp4`. `_Project/Scripts/App/UI/Intro/NewGameIntroPlayer.cs`가 인트로 파일을 선택 | 제작자가 HyperFrames 사용을 확인했다. 여자 버전은 남자 버전에서 광부를 교체한 렌더본이다. 원본에서 확인된 최종 소재는 [인트로 소재 조사](#인트로-소재-조사)에 기록했다. [인트로 제작 기록](../work_process/MVP2/B-212-female-intro-result.md) · [HyperFrames 라이선스](https://github.com/heygen-com/hyperframes/blob/main/LICENSE) |

## 인트로 소재 조사

제작자가 남녀 HyperFrames 원본의 `index.html`, descent·wake·monitor 구성, `SPEC.md`, `REVIEW.md`를 대조했다. 최종 구성은 v8이며 남녀 각각 49.2초, 이미지 38개와 음원 16개를 참조한다. 두 버전은 광부 이미지와 헤드램프 위치가 다르고, 음원은 같다. 아래는 실제 참조 목록이다. [제작자 확인 · PR #553](https://github.com/Nobamb/sub-terra/pull/553#issuecomment-8248373028)

### 이미지

| 원본 구성 경로 | 사용 파일과 제작 근거 |
| --- | --- |
| `assets/paint5/` | `s_entrance.jpg`, `s_copper.jpg`, `s_iron.jpg`, `s_lithium.jpg`는 게임 동굴 배경과 광석 타일을 참조해 Codex 이미지 생성으로 제작했다. `g_entrance.png`, `g_copper.png`, `g_iron.png`, `g_lithium.png`는 해당 이미지에서 광물을 분리한 발광 레이어다. |
| `assets/paint/` | `glyph_chamber.jpg`, `fg_rocks.png`는 게임 아트를 참조해 Codex 이미지 생성으로 제작했다. `veins_glow.png`는 광맥 발광 레이어다. |
| `assets/anim/` | `miner_1.png`~`miner_6.png`, `face_1.png`~`face_3.png`, `drone_1.png`, `drone_2.png`. 남자판은 게임 스프라이트를 기반으로 Codex 이미지 생성으로 제작했다. 여자판 광부는 남자판 프레임과 여자 광부 대기 이미지를 참고해 Codex의 GPT 이미지 편집(sprite-gen)과 후처리로 제작했다. 여자판 시작 자세에는 기존 `Knockout/knockout_47.png` 편집본을 사용했다. 드론은 두 버전에서 같은 파일을 사용한다. |
| `assets/art/` | `mine-cavern-copper.png`, `char/player_idle_01.png`(남·여 각각), `char/digger_bot_idle.png`, `fac/elevator_station_mine.png`, `tiles/ground_normal_01.png`~`ground_normal_03.png`, `tiles/elevator_protected_block.png`(`ground_normal_01` 색상 가공)을 게임 에셋에서 재사용했다. |
| `assets/fx/` | `glow_cyan.png`, `glow_warm.png`, `mist.png`, `mote_c.png`, `mote_w.png`, `noise.png`, `shadow.png`, `vignette.png`. 제작 도구와 원본 출처는 미확인이다. 드론 스캔 광선은 HTML·CSS·SVG로 구성했다. |

### 음원·폰트·제작 도구

- 배경음악은 Gemini로 제작한 게임 음원 `bgm3.mp3`를 재사용했다.
- 효과음은 `ui_cctv_on.mp3`, `empty_slot_noise_loop.wav`, `briefing_glitch_tick_short.wav`, `briefing_glitch_tick.wav`, `power_on_static.wav`, `elevator_move_loop.wav`, `ui_mine_reset_whoosh.mp3`, `portal_idle_loop.wav`, `unlock_glow.wav`, `portal_activate.wav`, `footstep.wav`, `ui_scan_tick.mp3`, `drone_scan_ping.wav`, `scan_mark_click.wav`, `glitch_popup_close.wav`를 재사용했다. 15개 모두 출처표에 원본 URL이 있다. [Pixabay 원본과 편집 이력](../init/sound-effect-address.md)
- CCTV 글자의 CSS에는 `IBM Plex Mono, monospace`가 지정돼 있다. 구성 폴더에 폰트 파일이 없으며 렌더 당시 적용된 폰트 이름과 버전은 미확인이다.
- HyperFrames와 GSAP로 영상 구성과 렌더를 진행했다. 원본 대조에서 별도 음성 파일과 외부 영상 클립 참조는 발견되지 않았다.
- MP4 종료 후 게임 코드가 `UiCctvOn`을 별도로 재생한다. 위 목록의 MP4 내부 효과음과 구분되는 재생이다. [NewGameIntroPlayer.cs](../sub-terra/Assets/_Project/Scripts/App/UI/Intro/NewGameIntroPlayer.cs)

### 저장소 MP4 대조

저장소의 남녀 MP4는 각각 49.200초, 1920×1080 H.264 영상 1트랙과 AAC 오디오 1트랙이다. 구성 버전과 재생 시간은 일치한다. 렌더 당시 내보낸 파일의 해시, 개별 프레임 및 오디오 큐의 원본 대조는 미검증이다.

| 배포 경로 아래 파일 | SHA-256 |
| --- | --- |
| `sub-terra-intro.mp4` | `76ec3207f003ecbf61340e27c0cde79fc662feb1919166d05a255f68440d4cc7` |
| `sub-terra-intro-female.mp4` | `0046838470750bbec69753b6db504299d49910166f0a14547cf93d3bd485e5a4` |

### 배포 증빙 남은 항목

2026-12-31 기준으로 #553 제작자 댓글, 저장소와 로컬 QA 자료를 확인했다. 아래 자료는 확보되지 않았다. 팀원이 원본을 보유한 경우 표의 최소 항목만 받아 갱신한다.

| 대상 | 확보한 근거 | 필요한 증빙 |
| --- | --- | --- |
| `assets/fx/` 8개 | HyperFrames v8의 최종 참조에 포함된 파일명 | 파일별 제작 도구와 직접 제작 여부. 외부 소재를 사용한 경우 원본 URL 또는 파일에 대응하는 출처 기록 |
| CCTV 글자 | CSS의 `IBM Plex Mono, monospace` 지정과 폰트 파일 미동봉 기록 | 렌더 환경에서 실제 사용한 폰트 이름·버전과 출처. 가능하면 해당 장면에서 브라우저가 표시한 렌더 폰트 기록 |
| `ui_cctv_on.mp3` | Pixabay [TV Shutdown · 386167](https://pixabay.com/sound-effects/film-special-effects-tv-shutdown-386167/) | 다운로드 일자, 다운로드 내역 또는 당시 증빙 |
| `ui_mine_reset_whoosh.mp3` | Pixabay [Epic Whoosh · 450462](https://pixabay.com/sound-effects/technology-epic-whoosh-450462/)와 편집 기록 | 다운로드 일자, 다운로드 내역 또는 당시 증빙 |
| `ui_scan_tick.mp3` | Pixabay [Sci-Fi Door · 14782](https://pixabay.com/sound-effects/film-special-effects-sci-fi-door-14782/) | 다운로드 일자, 다운로드 내역 또는 당시 증빙 |

세 효과음의 원본 링크는 [효과음 출처표](../init/sound-effect-address.md)와 일치한다. Git 최초 등록일은 저장소 이력으로만 남긴다. `power_on_static`은 별도 확인된 작성자 `biww`를 출처표에 기록했다.

## 제출 전에 채울 기록

- BGM은 최종 파일별로 생성 세션이나 내보내기 기록을 남기고, 모션은 원본 GIF·영상과 최종 애니메이션 세트의 대응을 기록한다.
- 인트로 추가 확인은 `assets/fx/` 8개의 제작 출처, CCTV 렌더에 적용된 폰트 이름·버전, Pixabay 기록의 빈 항목에 한한다. `ui_cctv_on`, `ui_mine_reset_whoosh`, `ui_scan_tick`은 다운로드 일자·증빙이 필요하다. `power_on_static`은 기록된 Pixabay 소재 ID 561890에서 작성자 biww를 확인했다. [작성자 표시](https://pixabay.com/el/sound-effects/%CF%84%CE%B1%CE%B9%CE%BD%CE%AF%CE%B1-%CE%B5%CE%B9%CE%B4%CE%B9%CE%BA%CE%AC-%CE%B5%CF%86%CE%AD-short-electric-zap-561890/) 릴리스 후보에서 두 MP4가 교체되면 해시를 다시 확인한다.
- 릴리스 후보에서 실제 플레이어가 접하는 콘텐츠와 실행 중 생성 기능의 유무를 확인해 설문에 반영한다. 도구 라이선스와 별도로 입력물·결과물의 배포 권리를 확인한다. [제3자 배포 자료 인벤토리](THIRD_PARTY_INVENTORY.md)
