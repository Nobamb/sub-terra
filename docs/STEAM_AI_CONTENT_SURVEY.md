# Steam 콘텐츠 설문용 사전 생성 AI 사용 내역

#541 내부 검토 초안이다. [Steamworks 콘텐츠 설문](https://partner.steamgames.com/doc/gettingstarted/contentsurvey)은 플레이어가 접하는 사전 생성 콘텐츠와 게임 실행 중 생성되는 콘텐츠를 구분한다. 아래 경로는 저장소의 게임 씬, 프리팹, 에셋, 코드에서 확인한 연결이다. 제출할 Windows 빌드의 실제 포함 범위는 미검증이다.

## 설문에 입력할 문안 초안

> Sub-Terra에는 개발 과정에서 AI 도구로 미리 제작한 배경음악 네 곡과 남녀 광부 캐릭터의 모션 스프라이트가 포함됩니다. 배경음악은 Gemini의 음악 생성 기능으로 제작했습니다. 남자 광부 모션 제작에는 Grok Imagine과 Gemini의 GIF 생성 기능을 사용했고, 여자 광부 모션은 남자 광부 모션을 참고해 Wan 2.2 Animate로 제작했습니다. 이 음악과 스프라이트는 게임에 포함된 고정 파일로 제공됩니다.

인트로 MP4 두 편은 HyperFrames로 렌더링했다. 인트로에 실제 사용한 이미지·음악·음성 중 AI 생성물이 확인되면 그 범위를 위 문안에 추가한다. 게임 실행 중 생성 여부를 묻는 별도 항목은 릴리스 후보의 기능 범위를 확인한 후 작성한다.

## 플레이어가 접하는 위치와 저장소 근거

표의 경로는 `sub-terra/Assets/`를 기준으로 한다.

| 콘텐츠 | 파일과 연결 위치 | 제작 근거와 빠진 증빙 |
| --- | --- | --- |
| 배경음악 4곡 | `_Project/Audio/BGM/bgm1.mp3`은 MainMenu, `bgm2.mp3`는 SurfaceBase, `bgm3.mp3`와 `bgm4.mp3`는 Mine_Demo_Integration에 연결 | 제작자가 네 곡 모두 Gemini 생성이라고 확인했다. 곡별 생성 이력, 생성 시점의 기능·약관, 원본 내보내기 파일과 게임 파일 사이의 편집 기록 미확인. [Gemini 음악 생성 안내](https://support.google.com/gemini/answer/16901237) |
| 남자 광부 모션 | `_Project/Art/Characters/Player/AnimationSets/PlayerAnimationSet_Male.asset`과 연결 프레임. `_Project/Prefabs/Gameplay/Player/Player.prefab`에 남자 세트 연결 | 제작자가 Grok Imagine과 Gemini GIF를 사용했다고 확인했다. 동작별 원본 결과와 최종 PNG 대응, 입력 자료 권리, 생성일과 적용 서비스 조건 미확인. [Grok 소비자 약관](https://x.ai/legal/terms-of-service) · [Google 서비스 약관](https://policies.google.com/terms) |
| 여자 광부 모션 | `_Project/Art/Characters/Player/AnimationSets/PlayerAnimationSet_Female.asset`과 `_Project/Art/Characters/Player/Female/Frames/`의 연결 프레임. 같은 플레이어 프리팹에 여자 세트 연결 | 제작자가 남자 모션을 참조해 Wan 2.2 Animate로 제작했다고 확인했다. 실제 체크포인트·호스팅 서비스, 동작별 참조 입력과 최종 프레임 대응, 사용한 여자 캐릭터 참조 이미지의 출처 미확인. [공식 모델 카드](https://huggingface.co/Wan-AI/Wan2.2-Animate-14B) |
| 새 게임 인트로 | `StreamingAssets/Video/sub-terra-intro.mp4`, `StreamingAssets/Video/sub-terra-intro-female.mp4`. `_Project/Scripts/App/UI/Intro/NewGameIntroPlayer.cs`가 인트로 파일을 선택 | 제작자가 HyperFrames 사용을 확인했다. 여자 버전은 남자 버전에서 광부를 교체한 렌더본이다. 확정된 연결과 소재 후보는 [인트로 소재 조사](#인트로-소재-조사)에 기록했다. [인트로 제작 기록](../work_process/MVP2/B-212-female-intro-result.md) · [HyperFrames 라이선스](https://github.com/heygen-com/hyperframes/blob/main/LICENSE) |

## 인트로 소재 조사

B-205에 남은 제작 폴더명은 `hyperframes/sub-terra-intro`다. 여자 렌더의 구성 이름은 `sub-terra-intro-female`이다. 두 인트로를 추가한 병합 기록과 현재 작업 폴더에서 HyperFrames 구성 파일을 찾지 못했다. 남자 원본 MP4는 당시 `work_process/video/`에 별도로 보관했다는 기록이 있고, 여자 버전 작업 기록에는 제작자가 HyperFrames 소스를 보유하고 있다고 설명돼 있다. [남자 인트로 PR](https://github.com/Nobamb/sub-terra/pull/378) · [여자 인트로 PR](https://github.com/Nobamb/sub-terra/pull/402) · [원본 보유 기록](https://github.com/Nobamb/sub-terra/issues/394#issuecomment-7135815245)

| 항목 | 확인된 근거 | 미확인 범위 |
| --- | --- | --- |
| 광부 이미지·모션 | 여자 인트로는 기존 남자 인트로의 광부를 여자 광부로 교체한 렌더본이다. B-205는 남자 `_Project/Art/Characters/Player/Frames/Knockout/`와 `Idle/player_idle_01.png`를 재사용 대상으로 적었다. [B-205 제작 요청](../work_process/MVP2/prompt-B-205.md) · [B-212 결과](../work_process/MVP2/B-212-female-intro-result.md) | 두 MP4에 실제 들어간 남녀 프레임 파일과 생성 원본의 대응은 미확인이다. 광부 교체 기록만으로 개별 프레임의 AI 생성 여부를 확정할 수 없다. |
| 배경·시설·문양·드론 이미지 | B-205의 후보는 `_Project/Art/Backgrounds/mine-cavern-backdrop.png`, `_Project/Art/Tiles/Ground/`의 일반·어두운·심층 타일, `_Project/Art/Facilities/MVP/`의 광산 엘리베이터 본체·문, `_Project/Art/Tiles/ProtectedElevatorBlock.png`, `_Project/Art/Tiles/SealedGlyph/sealed_glyph_stone_01.png`와 `sealed_glyph_awakened_01.png`, `_Project/Art/Characters/Drone/digger_bot_idle.png`다. [B-205 제작 요청](../work_process/MVP2/prompt-B-205.md) | 각 이미지의 실제 렌더 참조와 원본 출처·AI 생성 여부가 남아 있다. |
| 영상 안의 음원·음성 | 제작 요청은 `ui_cctv_on.mp3`, `briefing_glitch_tick.wav`와 `briefing_glitch_tick_short.wav`, `empty_slot_noise_loop.wav`, `elevator_move_loop.wav`, `power_on_static.wav`를 재사용 후보로 들었다. #378은 MP4의 오디오 재생을 설명하고 B-212는 여자 MP4에 AAC 트랙이 있다고 기록한다. [B-205 제작 요청](../work_process/MVP2/prompt-B-205.md) · [B-212 결과](../work_process/MVP2/B-212-female-intro-result.md) | MP4에 믹싱된 파일, 음악·나레이션 포함 여부와 AI 생성 여부는 미확인이다. |
| 영상 뒤 게임 효과음 | `NewGameIntroPlayer.PlayTurnOn()`이 화면 켜짐 연출에서 `UiCctvOn`을 재생한다. `_Project/Audio/SFX/UI/ui_cctv_on.mp3`의 출처표 항목은 Pixabay의 TV Shutdown이다. [효과음 출처표](../init/sound-effect-address.md) · [기록된 음원](https://pixabay.com/sound-effects/film-special-effects-tv-shutdown-386167/) | 다운로드 날짜 미확인. 게임 코드의 재생 기록은 같은 음원의 MP4 내부 사용 증빙으로 쓰지 않는다. |
| 렌더 폰트·템플릿 | 제작 요청에는 설명 자막을 넣지 않는다는 기준이 있다. [B-205 제작 요청](../work_process/MVP2/prompt-B-205.md) | 영상 내부 UI 글자나 그래픽에 쓴 폰트와 템플릿은 미확인이다. 게임 UI의 런타임 폰트 목록만으로 렌더 폰트를 추정하지 않는다. |

## 제출 전에 채울 기록

- BGM은 최종 파일별로 생성 세션이나 내보내기 기록을 남기고, 모션은 원본 GIF·영상과 최종 애니메이션 세트의 대응을 기록한다.
- 제작자에게 남녀 HyperFrames 구성의 HTML·CSS·에셋 목록 또는 그 참조 목록만 요청한다. 이미지·오디오·폰트의 실제 사용을 대조하고 생성물의 원본·제작 도구가 확인되는 범위를 설문 문안에 추가한다.
- 릴리스 후보에서 실제 플레이어가 접하는 콘텐츠와 실행 중 생성 기능의 유무를 확인해 설문에 반영한다. 도구 라이선스와 별도로 입력물·결과물의 배포 권리를 확인한다. [제3자 배포 자료 인벤토리](THIRD_PARTY_INVENTORY.md)
