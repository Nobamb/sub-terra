# 제3자 배포 자료 인벤토리

[#541](https://github.com/Nobamb/sub-terra/issues/541)의 첫 조사 기록이다. 기준은 `main`의 `52baa4193`과 Windows x64 QA·Release 패키지다. 아래의 저장소 근거는 구성요소와 출처를 찾는 데 사용한다. 실제 Player 포함 여부와 최종 고지는 배포본을 기준으로 확정한다.

## 런타임과 패키지

| 구성요소 | 버전과 저장소 근거 | 고지 근거와 남은 확인 |
| --- | --- | --- |
| Unity Windows Player와 FreeType | [Unity 6000.5.4f1 공식 고지 목록](https://unity.com/releases/editor/whats-new/6000.5.4f1) · [Mono](https://storage.googleapis.com/live-platform-resources-prd/templates/assets/Player_Windows_Mono_6000_5_4f1_eceb420a65/Player_Windows_Mono_6000_5_4f1_eceb420a65.pdf) · [IL2CPP](https://storage.googleapis.com/live-platform-resources-prd/templates/assets/Player_Windows_IL_2_CPP_6000_5_4f1_86fb73f793/Player_Windows_IL_2_CPP_6000_5_4f1_86fb73f793.pdf) | 두 PDF 모두 11쪽에 FreeType 2.13.3(FTL)을 명시한다. 24쪽부터 시작하는 FTL의 25쪽 권장 고지문을 [초안](ThirdPartyNotices.txt)에 수록했다. Windows x64 QA·Release 각각의 백엔드와 FreeType 배포 여부는 미확인이다. |
| Unity 2D Animation | `15.1.0` · `sub-terra/Packages/com.unity.2d.animation`에 임베드. 잠금 파일은 임베드 경로를 기록한다. | 로컬 `LICENSE.md`에 Unity Technologies ApS 및 Unity Companion License 기록. `Third Party Notices.md`에 Clipper(Angus Johnson, Boost 1.0), Eigen(저작권자 미기재, MPL 2.0), libigl(Alec Jacobson 외, MPL 2.0) 기록. 실제 배포 파일을 기준으로 고지·소스 제공 범위를 확정한다. [Unity Companion License](https://unity.com/legal/licenses/unity-companion-license) · [MPL FAQ](https://www.mozilla.org/en-US/MPL/2.0/FAQ/) |
| URP, Input System, Timeline, UGUI, AI Inference 및 전이 의존성 | `sub-terra/Packages/manifest.json`과 `packages-lock.json`. 예를 들어 URP는 선언 `17.6.0`, 잠금 `17.5.0`으로 기록이 다르다. | 빌드에 실제 사용된 해석 버전과 런타임 포함 범위 미확인. resolved 목록, Player 파일, 각 배포 버전의 LICENSE·NOTICE를 대조한다. |

## Windows Player 고지 확인 범위

[Windows Player 고지 대조표](WINDOWS_PLAYER_NOTICES.md)에 QA·Release 기록과 공식 PDF 공통 70건, Mono 전용 2건, IL2CPP 전용 2건을 정리했다. 과거 QA 두 건(20260922-061404, 20260922-070019)은 Player 로그에서 Mono와 Unity 6000.5.4f1 (d550df8bd089)을 확인했다. 현재 QA·Release 후보의 백엔드와 Player 버전은 미확인이다.

프로젝트의 `sub-terra/ProjectSettings/ProjectVersion.txt`와 로컬 설치본의 `Editor/Data/PlaybackEngines/WindowsStandaloneSupport/Variations/win64_player_nondevelopment_mono/UnityPlayer.dll`은 모두 `6000.5.4f1 (d550df8bd089)`이다. 이 설치본의 Windows 모듈에서는 별도 고지 파일이나 IL2CPP 변형을 찾지 못했다. 원문 출처는 위 Unity 공식 PDF 두 건이다.

`ProjectSettings.asset`의 `scriptingBackend`에는 Android만 명시되어 있다. 각 배포본의 백엔드를 빌드 기록에서 확인하고 해당 PDF의 나머지 항목도 실제 배포 구성과 대조해야 한다.

## Unity 임베드 패키지 고지 원문

`sub-terra/Packages`에서 Git에 포함된 임베드 패키지는 `com.unity.2d.animation`이다. 버전은 임베드된 [package.json](../sub-terra/Packages/com.unity.2d.animation/package.json)의 `15.1.0`으로 식별했다. 아래 파일은 해당 패키지에 동봉된 원문이다.

| 원문 | 수록 내용 | 배포 고지에 반영할 조건 |
| --- | --- | --- |
| [패키지 LICENSE](../sub-terra/Packages/com.unity.2d.animation/LICENSE.md) | Unity Technologies ApS © 2023, Unity Companion License | 패키지 런타임의 Player 포함 범위와 해당 배포 조건을 대조한다. |
| [Third Party Notices](../sub-terra/Packages/com.unity.2d.animation/Third%20Party%20Notices.md) | Clipper의 Boost Software License 1.0과 Eigen·libigl의 MPL 2.0 고지 및 라이선스 원문 | 실제 Player에 포함되는 구성요소를 식별하고 해당 원문의 저작권과 조건을 유지한다. MPL 적용 파일이 배포되면 해당 파일의 소스 제공 범위와 안내 방식도 확인한다. |
| [Animation Samples LICENSE](../sub-terra/Packages/com.unity.2d.animation/Samples~/AnimationSamples/LICENSE.md) | Unity Technologies © 2022, Unity Companion License | 샘플을 프로젝트로 가져왔는지, 샘플 파일이 배포본에 포함되는지 확인할 때 별도 근거로 사용한다. |

Windows Player의 실제 구성요소와 최종 고지 범위는 빌드 파일을 확보한 후 확정한다.

## 폰트와 게임 콘텐츠

| 구성요소 | 파일과 출처 근거 | 남은 확인 |
| --- | --- | --- |
| Noto Sans KR | `sub-terra/Assets/_Project/Fonts/NotoSansKR-Regular.ttf`, `NotoSansKR-Regular_SDF.asset`, `StartBriefingNotoSansKR_SDF.asset` | 로컬 TTF는 Regular `2.004-H2`. Adobe © 2014–2021, 예약 이름 `Source`, SIL OFL 1.1을 [Google Fonts 배포 고지 원문](https://github.com/google/fonts/blob/main/ofl/notosanskr/OFL.txt)과 대조했다. 실제 패키지에 포함되는 폰트 파일과 SDF·동적 폴백 범위는 미확인이다. |
| Liberation Sans | `sub-terra/Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt`에 Google Corporation·Red Hat 및 OFL 1.1 기록 | 실제 기본·대체 폰트와 빌드에 포함된 폰트 파일을 확인하고 해당 고지 원문을 연결한다. [SIL OFL FAQ](https://openfontlicense.org/ofl-faq/) |
| SeoulAlrim TTF Heavy | `sub-terra/Assets/_Project/Fonts/SeoulAlrimTTF-Heavy.ttf`와 대응 SDF 에셋 | 로컬 TTF는 `Version 1.020`, `Build 20250218`, 서울특별시 © 2024. [서울특별시 공식 ZIP](https://www.seoul.go.kr/upload/seoul/font/seoul_font3.zip)의 같은 TTF와 SHA-256이 일치한다. [서울시 공식 저작권 안내](https://www.seoul.go.kr/seoul/font.do)와 게임 패키지에 적용할 범위는 아래에 기록했다. |
| Pixabay 등 효과음 | `sub-terra/Assets/_Project/Audio/SFX/` · [효과음 출처 표](../init/sound-effect-address.md), [후보 목록](../init/sfx-adress/sfx-picks1.md) | 실제 파일별 출처·저작자·다운로드 시점 조건과 증빙을 연결한다. 게임에 통합된 배포와 원본 파일의 공개 여부를 각각 기록한다. [Pixabay 라이선스 요약](https://pixabay.com/service/license-summary/) |
| 배경음악 | `sub-terra/Assets/_Project/Audio/BGM/bgm1.mp3`부터 `bgm4.mp3`까지. 제작자는 네 곡 모두 Gemini 음악 생성으로 직접 만들었다고 확인했다. | Google은 일부 서비스에서 생성한 원본 콘텐츠에 소유권을 주장하지 않는다고 명시한다. 사용한 기능의 생성 시점 약관과 트랙별 생성 기록을 보관한다. [Gemini 음악 생성 안내](https://support.google.com/gemini/answer/16901237) · [Google 서비스 약관](https://policies.google.com/terms) |
| 인트로 영상 | `sub-terra/Assets/StreamingAssets/Video/sub-terra-intro*.mp4`. 제작자가 HyperFrames 사용을 확인했다. [여자 인트로 제작 기록](../work_process/MVP2/B-212-female-intro-result.md) | HyperFrames 도구는 Apache 2.0으로 공개되어 있다. 렌더에 들어간 폰트·이미지·음원·템플릿은 각 출처와 권리 조건을 기록한다. [HyperFrames LICENSE](https://github.com/heygen-com/hyperframes/blob/main/LICENSE) · [제3자 크레딧](https://github.com/heygen-com/hyperframes/blob/main/CREDITS.md) |
| 남자 캐릭터 모션 | 제작자 확인 기준 Grok Imagine 및 Gemini GIF로 제작 | Grok 소비자 약관은 사용자 콘텐츠의 권리와 입력물 권리 책임을 다루며, 결과물 사용 관련 허가·표시 조항을 연결한다. 실제 사용 서비스와 생성 시점에 적용된 허가·표시 조건을 확인한다. Gemini GIF의 기능명·생성 기록도 보관한다. [Grok 소비자 약관 §4](https://x.ai/legal/terms-of-service) · [Google 서비스 약관](https://policies.google.com/terms) |
| 여자 캐릭터 모션 | 제작자 확인 기준 남자 모션을 참조해 Wan 2.2 Animate로 제작 | 공식 Wan2.2-Animate-14B 모델 카드는 Apache 2.0과 생성물에 권리를 주장하지 않는다는 안내를 싣고 있다. 실제 사용 체크포인트·호스팅 서비스와 참조 입력물의 조건을 확인한다. [공식 모델 카드](https://huggingface.co/Wan-AI/Wan2.2-Animate-14B) |
| FFmpeg와 기타 제작 도구 | #541의 오디오·영상 제작 기록 | 도구 버전과 실행 파일·라이브러리의 실제 배포 포함 여부 미확인. 배포에 포함된 경우 해당 빌드의 구성·라이선스·소스 의무를 기록한다. [FFmpeg 법적 안내](https://ffmpeg.org/legal.html) |
| 이미지·아이콘·텍스처·외부 코드 | 원본 파일이나 공급자 메타데이터를 추가로 찾아야 하는 범위 | 도입 출처와 저작권자, 정확한 배포 파일, 계약상 사용·수정·재배포 조건을 건별로 기록한다. |

### 남녀 인트로 v8

남녀 HyperFrames 원본에서 각 이미지 38개와 음원 16개의 참조를 제작자가 확인했다. Codex로 생성·편집한 이미지, 기존 게임 이미지, Gemini `bgm3.mp3` 1곡, Pixabay 효과음 15개를 사용했다. HyperFrames와 GSAP는 제작 구성에 쓰였다. 배포 경로의 MP4 2개에서 길이와 트랙을 확인했다. 출처 미확인 FX 8개와 실제 CCTV 렌더 폰트, 일부 음원 증빙은 [소재·출처 목록](STEAM_AI_CONTENT_SURVEY.md#인트로-소재-조사)에 표시했다. [HyperFrames 원본 확인 · PR #553](https://github.com/Nobamb/sub-terra/pull/553#issuecomment-8248373028)

## 폰트별 배포 고지 근거

- **Noto Sans KR** — 로컬 OpenType 이름표의 버전은 `2.004-H2`다. [Google Fonts 배포 메타데이터](https://github.com/google/fonts/blob/main/ofl/notosanskr/METADATA.pb)는 같은 저작권자와 예약 이름을 기록하며 현재 가변 TTF를 배포한다. 로컬 Regular TTF의 최초 다운로드 묶음은 미확인이다. 폰트가 배포 패키지에 들어가면 Adobe 저작권 문구, 예약 이름 `Source`, OFL 1.1 전문을 고지 자료로 보존한다. 변환한 폰트의 이름도 배포 전에 OFL의 예약 이름 조건과 대조한다. [배포 고지 원문](https://github.com/google/fonts/blob/main/ofl/notosanskr/OFL.txt) · [OFL FAQ](https://openfontlicense.org/ofl-faq/)
- **서울알림체 Heavy** — 공식 ZIP의 `seoul_font/서울알림/TTF/SeoulAlrimTTF-Heavy.ttf`와 로컬 파일의 SHA-256은 모두 `732ce68b13e107f6c6f282877ea44598db1edad3787b9eed719e01fab53b0465`다. 서울시 배포 페이지에는 공공누리 제1유형 출처표시가 게시돼 있고, 서체 안내에는 무료 사용과 함께 서체 판매·유상양도·무단배포 제한이 적혀 있다. 고지 자료에는 저작권자 서울특별시와 공식 다운로드 페이지를 기록한다. Windows·Steam 패키지의 원본 TTF 동봉과 폰트 SDF 배포에 적용되는 조건은 서울시에 확인할 항목으로 남긴다. [서울시 서체 안내](https://www.seoul.go.kr/seoul/font.do)

## 효과음 출처표 보완 대상

`Assets/_Project/Audio/SFX/` 아래에 Git으로 관리되는 오디오 101개를 확장자를 뺀 파일명으로 [효과음 출처표](../init/sound-effect-address.md)와 대조했다. 101개 모두 각 파일에 해당하는 출처 URL이 기록돼 있다. 아래 13개의 다운로드 날짜가 비어 있고, 나머지 88개에는 날짜가 기재돼 있다. URL·날짜의 기록 유무를 대조한 결과이며 개별 다운로드 증빙이나 배포 권한의 확인 결과는 아니다.

| 폴더 | 다운로드 날짜 미확인 파일 |
| --- | --- |
| `Alert/` | `alarm_mine_wail.mp3`, `alert_risk_tick.mp3` |
| `UI/` | `ui_cancel_fail.mp3`, `ui_cctv_on.mp3`, `ui_confirm.mp3`, `ui_hover.mp3`, `ui_mine_reset_whoosh.mp3`, `ui_popup_close.mp3`, `ui_popup_open.mp3`, `ui_scan_tick.mp3` |
| `World/` | `world_facility_tag_beep.mp3`, `world_holo_close.mp3`, `world_holo_open.mp3` |

이 13개는 [`8c2ba737f`](https://github.com/Nobamb/sub-terra/commit/8c2ba737f)의 2026-10-22 Git 기록에서 처음 추가된 것으로 확인된다. 최초 등록 날짜로만 기록한다. 다운로드 기록이나 라이선스 증빙을 확보하면 출처표의 해당 행에 실제 날짜를 반영한다.

## 다음 조사에 남길 증빙

1. [Windows QA 패키지](MVP2_WINDOWS_QA.md)의 `BUILD_MANIFEST.json`과 ZIP 구성 파일 목록을 같은 커밋 기준으로 남긴다. Unity 버전·백엔드·패키지 해석 버전을 함께 기록한다.
2. 배포된 구성요소마다 파일 경로, 원출처 URL, 정확한 버전, 저작권자, 라이선스 원문 위치와 필요한 조치를 기록한다. 제작에만 쓴 구성요소는 어떤 결과물에 사용됐는지 기록한다.
3. [Steam 콘텐츠 설문 초안](STEAM_AI_CONTENT_SURVEY.md)에 BGM·모션·인트로의 파일 경로와 제작 경로, 부족한 증빙을 기록했다. 서울알림체는 서울시에 원본 TTF 동봉과 SDF 배포 조건만 별도로 문의한다. [ThirdPartyNotices.txt 초안](ThirdPartyNotices.txt)에 확인된 고지와 원문을 모았다. 출시 전 실제 포함 항목과 대응 소스 제공 위치를 확인해 배포본을 확정한다.

## 잠금 패키지 확인

[패키지 인벤토리](third-party-packages.json)에 잠금 파일에 있는 69개 항목의 버전과 출처를 등록했다. 임베드 패키지 버전은 패키지의 `package.json`과 대조한다. 이 목록은 의존성 기준이며 실제 Player 포함 범위는 Windows 빌드 검토에서 확인한다.

- `node tools/check-package-inventory.mjs`는 PR에 새로 생긴 의존성이나 버전·출처 변경이 목록에 반영됐는지 확인한다. 정상과 미등록·버전 변경·증빙 누락을 검사한다.
- `node tools/check-package-inventory.mjs --release`는 외부 배포 전 검토에 사용한다. `pending`이 있으면 실패한다. 항목별 배포 포함 여부, 근거 문서와 확인 결과를 기록한 뒤 검토 완료로 표시한다.
- 음원, 이미지, 제작 도구와 실제 배포 ZIP은 인벤토리의 각 항목 및 Windows 패키지 검증 절차에서 확인한다.

## Windows ZIP에 넣는 확인된 고지

Windows 빌드는 [동봉 목록](PackagedNotices.txt)을 `ThirdPartyNotices.txt`로 넣고, `Licenses/`에 Noto Sans KR과 Liberation Sans OFL 원문, Unity 2D Animation 라이선스와 제3자 고지를 넣는다. ZIP 생성 직후 다섯 파일의 누락·빈 파일·원문 해시 불일치를 검사한다. 검토 중인 항목은 [배포 고지 초안](ThirdPartyNotices.txt)에서 관리한다.

## 실제 Windows Release 포함 근거

[Windows Release 패키지 포함 근거](WINDOWS_RELEASE_PACKAGE_EVIDENCE.md)에 `20261231-133726`의 잠금 패키지 대조 결과를 기록했다. 21개의 직접 근거와 36개의 엔진 모듈 파일 대응을 확인했고, 12개의 직접 근거는 미확인이다. 서울알림체 TTF와 Unity AI Assistant 런타임, Version Control의 네이티브 DLL은 출시 검토에서 우선 확인한다.
