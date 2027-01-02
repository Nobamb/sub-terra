# Windows Release 패키지 포함 근거 · #541

검토 기준은 Windows x64 Mono Release `20261231-133726`이다. Unity 6000.5.4f1(`d550df8bd089`)에서 커밋 `93367eb7`의 깨끗한 작업 폴더로 만들었다. ZIP SHA-256은 `fea5493aeb5cd76829c3e39cd1ef04a193ca490eb75788ba882b57df370fb01c`이다. `tools/check-windows-package.ps1 -RequireEvidence`로 ZIP·manifest·체크섬·검사 기록을 다시 대조했다.

## 근거와 판정 범위

- **직접 근거 21개**는 ZIP의 Managed DLL 이름과 같은 버전 패키지의 `.asmdef`가 일치하거나, 패키지 DLL과 ZIP DLL의 SHA-256이 일치하거나, 같은 빌드 로그의 Used Assets 목록에 해당 패키지 경로가 있는 항목이다.
- **엔진 모듈 대응 36개**는 ZIP에서 이름이 대응하는 `UnityEngine.*Module.dll`을 확인한 항목이다. 엔진 모듈의 실제 파일은 확인됐고 개별 잠금 패키지와 내부 구성요소의 정확한 대응은 미확인이다. [Unity Windows Mono 고지](WINDOWS_PLAYER_NOTICES.md)
- **직접 근거 미확인 12개**는 위 방법으로 표시할 수 있는 근거를 찾지 못했다. 다른 DLL이나 엔진 바이너리에 포함된 구성요소는 별도 확인이 필요하다.
- 이 표는 빌드 1개의 포함 근거다. 실제 실행 여부, 배포 권리, 최종 고지 검토는 별개이며 패키지 인벤토리의 69개 검토 상태는 그대로 `pending`이다.

## 출시 전에 우선 확인할 항목

| 항목 | Release에서 확인한 근거 | 후속 확인 |
| --- | --- | --- |
| 서울알림체 Heavy | Used Assets에 `Assets/_Project/Fonts/SeoulAlrimTTF-Heavy.ttf` 2.4MB가 표시된다. | 패키징된 TTF와 SDF 사용 범위 및 배포 조건을 서울시에 확인한다. [서울시 서체 안내](https://www.seoul.go.kr/seoul/font.do) |
| Unity AI Assistant | `Unity.AI.MCP.Runtime.dll`, `Unity.AI.Tracing.dll`이 ZIP과 Player 어셈블리 목록에 있다. | Release에서 필요한지 담당자와 확인하고, 실행 중 AI 기능의 실제 사용 여부는 남은 Steam 설문 검토에 반영한다. 패키지 `LICENSE.md`와 `Third Party Notices.md`를 검토한다. |
| Unity Version Control | `Plugins/x86_64/libonigwrap.dll`이 `com.unity.collab-proxy` 2.12.4의 `Lib/Editor/TextMateSharp/Onigwrap/libonigwrap/win-x64/libonigwrap.dll`과 같은 SHA-256이다. | Release에 필요한 DLL인지 확인한 뒤 동봉 또는 제외를 결정한다. 패키지 고지와 네이티브 DLL 원본의 고지를 확인한다. |
| Unity App UI | `AppUINativePlugin.dll`이 x86_64 및 ARM64 폴더에 있다. 두 파일 모두 `com.unity.dt.app-ui` 2.1.7의 해당 아키텍처 DLL과 같다. | x64 배포에 ARM64 파일을 함께 넣는 이유와 필요한 고지를 확인한다. |
| Noto Sans KR·Liberation Sans | Used Assets에 Noto TTF 및 Liberation Sans SDF가 있고 ZIP에 각 OFL 원문이 있다. | 실제 사용한 대체 폰트와 추가 고지 범위를 확인한다. |
| 임베드된 Unity 2D Animation | 패키지 런타임 DLL과 자산이 있고 ZIP에 패키지 라이선스와 제3자 고지가 있다. | Clipper·Eigen·libigl의 포함 범위와 소스 제공 여부는 미확인이다. |

## 서울알림체 배포 조건과 문의 범위

서울시 안내는 서울서체를 무료로 내려받아 사용할 수 있다고 설명하고, 서체 판매·유상양도·무단배포를 제한한다. 같은 안내에는 공공누리 제1유형이 표시된다. 공공누리 안내는 출처표시 조건으로 상업적 이용과 변형을 설명한다. 상용 게임 ZIP에 원본 TTF를 포함하는 경우, 원본 없이 미리 구운 SDF만 포함하는 경우에 대한 서울시의 구체적인 답변은 확보하지 못했다. [서울시 서체 안내](https://www.seoul.go.kr/seoul/font.do) · [서울시 영문 안내](https://english.seoul.go.kr/seoul-views/seoul-symbols/5-fonts/) · [공공누리 제1유형](https://www.kogl.or.kr/info/licenseType1.do)

현재 빌드의 Used Assets에는 서울알림체 Heavy 원본 TTF가 있다. HUDCanvas가 쓰는 SeoulAlrimTTF-Heavy_SDF에서 원본 TTF를 참조하고, 아틀라스가 동적 모드로 설정돼 있다. 현 구성은 원본 TTF 포함 여부부터 확인해야 한다. 원본을 빼거나 폰트를 바꾸는 경우에는 한·영 HUD 및 저장·이어하기 시의 글자 표시와 글리프 잘림을 새 빌드에서 확인한다.

공공누리의 [서울서체 개별 등록](https://www.kogl.or.kr/recommend/recommendDivView.do?atcUrl=personal&division=font&recommendIdx=143058)에도 서울알림체와 제1유형이 표시된다. [서울시 다운로드 페이지](https://www.seoul.go.kr/seoul/font.do)의 서체 무단배포 제한과 함께 적용 범위를 확인할 필요가 있다. 담당은 디자인정책담당관(02-2133-2193)이다. 공개 안내 확인은 끝났으며, 게임 ZIP에 포함하는 두 방식의 추가 허락 및 출처표시 방식은 담당 부서 회신 전까지 미확인이다. 검증 빌드는 팀 내부에서만 사용한다.

**서울시 문의 초안**

> 안녕하세요. Windows 게임의 UI에 서울알림체 Heavy(TTF, Version 1.020)를 사용하고 있습니다. 무료 데모 ZIP과 향후 유료 Steam 빌드에서 ① Unity 데이터에 원본 TTF를 포함해 동적 글리프를 생성하는 방식과 ② 원본 TTF 없이 미리 생성한 SDF 아틀라스만 동봉하는 방식이 각각 허용되는지 확인 부탁드립니다. 별도 허락이 필요하다면 신청 방법과 권장 출처표시 문구·위치도 안내 부탁드립니다.

## Unity AI Assistant·Version Control 필요성 검토

Release ZIP에서 관리 어셈블리 167개의 메타데이터를 읽었다. 이 중 게임 어셈블리는 13개다. 관리 어셈블리의 정적 참조, 네이티브 가져오기 이름, Player 시작 등록 60건을 확인했다. DLL을 로드하거나 실행하지 않았다.

| 후보 | 확인한 근거 | 판단 |
| --- | --- | --- |
| AI Assistant 런타임 | 패키지의 두 런타임 asmdef는 플랫폼 제한이 비어 있다. ZIP의 관리 어셈블리에 두 DLL을 향하는 직접 참조가 없었다. Player 시작 목록에는 Unity.AI.Tracing이 등록돼 있다. | 게임에서 사용 중인 근거를 찾지 못했다. Release 제외 실험을 권장하며 시작 등록과 함께 제거되는지 확인한다. 메타데이터만으로 동적 로드나 기능 실행 여부는 판단하지 않았다. |
| Version Control의 libonigwrap | 같은 SHA-256의 패키지 원본이 Editor/TextMateSharp 아래에 있고, 해당 DLL의 importer에서 Editor와 Win64 Standalone이 모두 활성화돼 있다. Player 관리 어셈블리의 직접 P/Invoke에서 해당 이름을 찾지 못했다. | 에디터 도구와 별도로 Release에서 우선 제외를 검토할 후보다. 에디터 사용과 Win64 Player 포함을 분리하고 새 ZIP에서 DLL 누락 없이 게임이 정상 동작하는지 확인한다. |

### DLL 제외 빌드와 Windows 검증

Windows Release 프로필에서 설치된 에디터 도구는 유지하고, Player의 관리 어셈블리에서 Unity AI Assistant DLL 두 개를, 네이티브 플러그인에서 Version Control의 win-x64 DLL을 제외했다. 이 프로필에서만 빌드 필터를 활성화한다. Unity가 별도로 작성하는 시작 목록에서 같은 두 어셈블리의 항목을 제거하고, 세 DLL 중 하나라도 Player에 남아 있으면 ZIP 생성 전에 실패한다.

- Unity 6000.5.4f1, Windows x64 Mono Release `20270101-060043`, 커밋 `dd6b9e4a`. 빌드·고지·해시·manifest 검사 및 `check-windows-package.ps1 -RequireEvidence` 통과. ZIP SHA-256은 `76987a94708b46f65ad1565498859341a3e170aa40c3306023a7ebb07b50f301`이다.
- 기존 Release와 비교해 대상 DLL 3개가 모두 빠졌다. `ScriptingAssemblies.json`의 대상 어셈블리는 2개에서 0개, `RuntimeInitializeOnLoads.json`의 시작 등록은 60개에서 59개로 줄었다. 제거된 시작 등록은 Unity.AI.Tracing의 메인 스레드 ID 초기화 1건이다.
- 검사를 통과한 ZIP의 Player에서 메인 메뉴를 띄웠다. 실제 저장 슬롯 확인은 메뉴에서 멈췄다.
- 같은 DLL 제외 설정의 별도 내부용 Release에서 저장 경로만 QA 복사본으로 바꿨다. 마우스로 슬롯 2와 Continue를 눌러 광산 1m와 HUD·브리핑이 나오는 것을 확인했다. 이 검사용 소스 변경은 커밋하지 않았으며, 최종 배포 ZIP 자체에서의 이어하기는 격리된 Windows 사용자 환경에서 재확인한다.
- 폰트의 외부 배포 조건은 서울시 회신 전까지 미확인이다. 대상 DLL 제외와 이 항목은 별도 판정으로 유지한다.

## 잠금 패키지 69개 대조

`Managed/`와 `Plugins/`는 ZIP의 `sub-terra_Data/` 아래 경로다. 로그 대표 경로는 `Packages/<패키지 ID>/` 기준이다. 파일 수는 Used Assets 로그의 행 수다.

| 패키지 | 잠금 버전 | ZIP·빌드 근거 |
| --- | --- | --- |
| `com.unity.2d.animation` | 15.1.0 | `Managed/Unity.2D.Animation.Runtime.dll` · `Managed/Unity.2D.IK.Runtime.dll` · 로그 47건 · `Runtime/BatchedDeformation/BoneTransformsChangeDetectionJob.cs` |
| `com.unity.2d.aseprite` | 5.0.3 | 직접 근거 미확인 |
| `com.unity.2d.common` | 14.0.1 | `Managed/Unity.2D.Common.Runtime.dll` · `Managed/Unity.InternalAPIEngineBridge.001.dll` · 로그 10건 · `Runtime/InternalBridge/InternalEngineBridge.cs` |
| `com.unity.2d.psdimporter` | 14.0.3 | 직접 근거 미확인 |
| `com.unity.2d.sprite` | 1.0.0 | 직접 근거 미확인 |
| `com.unity.2d.spriteshape` | 15.0.3 | `Managed/Unity.2D.SpriteShape.Runtime.dll` · 로그 17건 · `Runtime/SpriteShapeObjectPlacement.cs` |
| `com.unity.2d.tilemap` | 1.0.0 | 직접 근거 미확인 |
| `com.unity.2d.tilemap.extras` | 8.0.3 | `Managed/Unity.2D.Tilemap.Extras.dll` · 로그 8건 · `Runtime/Tiles/RuleOverrideTile/AdvancedRuleOverrideTile.cs` |
| `com.unity.2d.tooling` | 3.0.1 | 직접 근거 미확인 |
| `com.unity.ai.assistant` | 2.16.0-pre.1 | `Managed/Unity.AI.MCP.Runtime.dll` · `Managed/Unity.AI.Tracing.dll` · 로그 11건 · `Modules/Unity.AI.MCP.Runtime/Serialization/UnityTypeConverters.cs` |
| `com.unity.ai.inference` | 2.6.1 | `Managed/Unity.InferenceEngine.dll` · `Managed/Unity.InferenceEngine.Tokenization.dll` · 로그 482건 · `Runtime/Core/Resources/Sentis/ComputeShaders/ConvGeneric.compute` |
| `com.unity.burst` | 1.8.29 | `Managed/Unity.Burst.dll` · `Managed/Unity.Burst.Unsafe.dll` SHA-256 일치 · 로그 47건 · `Runtime/CompilerServices/SkipLocalsInitAttribute.cs` |
| `com.unity.collab-proxy` | 2.12.4 | `Plugins/x86_64/libonigwrap.dll` SHA-256 일치 |
| `com.unity.collections` | 6.5.0 | `Managed/Unity.Collections.dll` · `Managed/Unity.Collections.LowLevel.ILSupport.dll` · `Managed/Unity.Collections.LowLevel.ILSupport.dll` SHA-256 일치 · 로그 55건 · `Unity.Collections/GenerateTestsForBurstCompatibilityAttribute.cs` |
| `com.unity.dt.app-ui` | 2.1.7 | `Plugins/ARM64/AppUINativePlugin.dll` SHA-256 일치 · `Plugins/x86_64/AppUINativePlugin.dll` SHA-256 일치 |
| `com.unity.ext.nunit` | 2.1.0 | 직접 근거 미확인 |
| `com.unity.ide.rider` | 3.0.38 | 직접 근거 미확인 |
| `com.unity.ide.visualstudio` | 2.0.26 | 직접 근거 미확인 |
| `com.unity.inputsystem` | 1.19.0 | `Managed/Unity.InputSystem.dll` · `Managed/Unity.InputSystem.ForUI.dll` · 로그 372건 · `InputSystem/Plugins/PlayerInput/DefaultInputActions.inputactions` |
| `com.unity.mathematics` | 1.4.0 | `Managed/Unity.Mathematics.dll` |
| `com.unity.multiplayer.center` | 1.0.1 | `Managed/Unity.Multiplayer.Center.Common.dll` · 로그 5건 · `Common/IOnboardingSectionAnalyticsProvider.cs` |
| `com.unity.nuget.mono-cecil` | 1.11.6 | 직접 근거 미확인 |
| `com.unity.nuget.newtonsoft-json` | 3.2.2 | `Managed/Newtonsoft.Json.dll` SHA-256 일치 |
| `com.unity.render-pipelines.core` | 17.5.0 | `Managed/Unity.InternalAPIEngineBridge.RenderPipelines.Core.Runtime.Shared.dll` · `Managed/Unity.PathTracing.Runtime.dll` · `Managed/Unity.RenderPipelines.Core.Runtime.dll` · `Managed/Unity.RenderPipelines.Core.Runtime.Shared.dll` · `Managed/Unity.RenderPipelines.Core.ShaderLibrary.dll` · `Managed/Unity.RenderPipelines.GPUDriven.Runtime.dll` · `Managed/Unity.SurfaceCache.Runtime.dll` · `Managed/Unity.UnifiedRayTracing.Runtime.dll` · 로그 343건 · `Runtime/Vrs/Shaders/VrsTexture.compute` |
| `com.unity.render-pipelines.universal` | 17.5.0 | `Managed/Unity.RenderPipeline.Universal.ShaderLibrary.dll` · `Managed/Unity.RenderPipelines.Universal.2D.Runtime.dll` · `Managed/Unity.RenderPipelines.Universal.Runtime.dll` · `Managed/Unity.RenderPipelines.Universal.Shaders.dll` · 로그 337건 · `Textures/SMAA/AreaTex.tga` |
| `com.unity.render-pipelines.universal-config` | 17.5.0 | `Managed/Unity.RenderPipelines.Universal.Config.Runtime.dll` · 로그 1건 · `Runtime/ShaderConfig.cs` |
| `com.unity.searcher` | 4.9.4 | 직접 근거 미확인 |
| `com.unity.shadergraph` | 17.5.0 | `Managed/Unity.RenderPipelines.ShaderGraph.ShaderGraphLibrary.dll` · 로그 1건 · `ShaderGraphLibrary/DummyShaderGraphLibrary.cs` |
| `com.unity.test-framework` | 1.7.0 | 직접 근거 미확인 |
| `com.unity.test-framework.performance` | 3.5.0 | 직접 근거 미확인 |
| `com.unity.timeline` | 1.8.12 | `Managed/Unity.Timeline.dll` · 로그 69건 · `Runtime/Animation/AnimationPreviewUpdateCallback.cs` |
| `com.unity.ugui` | 2.5.0 | `Managed/Unity.InternalAPIEngineBridge.004.dll` · `Managed/Unity.TextMeshPro.dll` · `Managed/UnityEngine.UI.dll` · 로그 142건 · `Runtime/UGUI/EventSystem/UIElements/UIToolkitInteroperabilityBridge.cs` |
| `com.unity.visualscripting` | 1.9.11 | `Managed/Unity.VisualScripting.Core.dll` · `Managed/Unity.VisualScripting.DocCodeExamples.dll` · `Managed/Unity.VisualScripting.Flow.dll` · `Managed/Unity.VisualScripting.State.dll` · `Managed/Unity.VisualScripting.Antlr3.Runtime.dll` SHA-256 일치 · 로그 726건 · `Runtime/VisualScripting.Core/Listeners/UI/UnityOnScrollbarValueChangedMessageListener.cs` |
| `com.unity.modules.accessibility` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.AccessibilityModule.dll` |
| `com.unity.modules.adaptiveperformance` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.AdaptivePerformanceModule.dll` |
| `com.unity.modules.ai` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.AIModule.dll` |
| `com.unity.modules.androidjni` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.AndroidJNIModule.dll` |
| `com.unity.modules.animation` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.AnimationModule.dll` |
| `com.unity.modules.assetbundle` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.AssetBundleModule.dll` |
| `com.unity.modules.audio` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.AudioModule.dll` |
| `com.unity.modules.cloth` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.ClothModule.dll` |
| `com.unity.modules.director` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.DirectorModule.dll` |
| `com.unity.modules.hierarchycore` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.HierarchyCoreModule.dll` |
| `com.unity.modules.imageconversion` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.ImageConversionModule.dll` |
| `com.unity.modules.imgui` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.IMGUIModule.dll` |
| `com.unity.modules.jsonserialize` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.JSONSerializeModule.dll` |
| `com.unity.modules.particlesystem` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.ParticleSystemModule.dll` |
| `com.unity.modules.physics` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.PhysicsModule.dll` |
| `com.unity.modules.physics2d` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.Physics2DModule.dll` |
| `com.unity.modules.physicscore2d` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.PhysicsCore2DModule.dll` |
| `com.unity.modules.screencapture` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.ScreenCaptureModule.dll` |
| `com.unity.modules.subsystems` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.SubsystemsModule.dll` |
| `com.unity.modules.terrain` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.TerrainModule.dll` |
| `com.unity.modules.terrainphysics` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.TerrainPhysicsModule.dll` |
| `com.unity.modules.tilemap` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.TilemapModule.dll` |
| `com.unity.modules.ui` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.UIModule.dll` |
| `com.unity.modules.uielements` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.UIElementsModule.dll` |
| `com.unity.modules.umbra` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.UmbraModule.dll` |
| `com.unity.modules.unityanalytics` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.UnityAnalyticsModule.dll` |
| `com.unity.modules.unitywebrequest` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.UnityWebRequestModule.dll` |
| `com.unity.modules.unitywebrequestassetbundle` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.UnityWebRequestAssetBundleModule.dll` |
| `com.unity.modules.unitywebrequestaudio` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.UnityWebRequestAudioModule.dll` |
| `com.unity.modules.unitywebrequesttexture` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.UnityWebRequestTextureModule.dll` |
| `com.unity.modules.unitywebrequestwww` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.UnityWebRequestWWWModule.dll` |
| `com.unity.modules.vectorgraphics` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.VectorGraphicsModule.dll` |
| `com.unity.modules.vehicles` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.VehiclesModule.dll` |
| `com.unity.modules.video` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.VideoModule.dll` |
| `com.unity.modules.wind` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.WindModule.dll` |
| `com.unity.modules.xr` | 1.0.0 | 엔진 모듈 대응 · `Managed/UnityEngine.XRModule.dll` |
