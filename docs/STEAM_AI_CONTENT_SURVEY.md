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
| 새 게임 인트로 | `StreamingAssets/Video/sub-terra-intro.mp4`, `StreamingAssets/Video/sub-terra-intro-female.mp4`. `_Project/Scripts/App/UI/Intro/NewGameIntroPlayer.cs`가 인트로 파일을 선택 | 제작자가 HyperFrames 사용을 확인했다. 두 영상에 사용한 이미지·음원·음성·폰트·템플릿의 출처 목록과 실제 AI 생성 소재의 범위 미확인. [인트로 제작 기록](../work_process/MVP2/B-212-female-intro-result.md) · [HyperFrames 라이선스](https://github.com/heygen-com/hyperframes/blob/main/LICENSE) |

## 제출 전에 채울 기록

- BGM은 최종 파일별로 생성 세션이나 내보내기 기록을 남기고, 모션은 원본 GIF·영상과 최종 애니메이션 세트의 대응을 기록한다.
- 인트로 프로젝트의 소재 목록에서 사전 생성 AI 결과물을 식별해 설문 문안을 확정한다.
- 릴리스 후보에서 실제 플레이어가 접하는 콘텐츠와 실행 중 생성 기능의 유무를 확인해 설문에 반영한다. 도구 라이선스와 별도로 입력물·결과물의 배포 권리를 확인한다. [제3자 배포 자료 인벤토리](THIRD_PARTY_INVENTORY.md)
