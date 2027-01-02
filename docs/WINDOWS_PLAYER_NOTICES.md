# Windows x64 Player 고지 대조표 · #541

[인벤토리](THIRD_PARTY_INVENTORY.md) · [고지 초안](ThirdPartyNotices.txt) · [Unity 6000.5.4f1](https://unity.com/releases/editor/whats-new/6000.5.4f1) · [Windows Mono PDF](https://storage.googleapis.com/live-platform-resources-prd/templates/assets/Player_Windows_Mono_6000_5_4f1_eceb420a65/Player_Windows_Mono_6000_5_4f1_eceb420a65.pdf) · [Windows IL2CPP PDF](https://storage.googleapis.com/live-platform-resources-prd/templates/assets/Player_Windows_IL_2_CPP_6000_5_4f1_86fb73f793/Player_Windows_IL_2_CPP_6000_5_4f1_86fb73f793.pdf)

## 기존 빌드 증빙

**Windows x64 QA 두 건에서 Mono와 Unity 6000.5.4f1 (d550df8bd089)을 확인했다.** 아래 두 ID에는 Windows Mono PDF를 참고한다. 10월 QA와 현재 QA·Release 후보의 백엔드, Player 버전, 실제 배포 구성은 별도 확인이 필요하다.

| QA 빌드 ID | 프로젝트 전용 로컬 로그 | 같은 로그의 근거 |
|---|---|---|
| 20260922-061404 | `Player-prev.log` | 1–2행 `Windows-x64/Qa/20260922-061404/` 아래 Managed 및 MonoBleedingEdge 경로, 17행 엔진 버전 |
| 20260922-070019 | `Player.log` | 1–2행 `Windows-x64/Qa/20260922-070019/` 아래 Managed 및 MonoBleedingEdge 경로, 17행 엔진 버전 |

두 로그 모두 1행은 `Mono path[0]`, 2행은 `Mono config path`, 17행은 `Initialize engine version: 6000.5.4f1 (d550df8bd089)`이다. 로그는 실행 시 교체될 수 있다. 원본 ZIP, 커밋 및 배포 여부는 두 ID 모두 미확인이다.

### 10월 QA 패키지 대조용 기록

아래 SHA-256은 당시 작업 기록에 적힌 값이다. 원본 ZIP을 찾지 못해 재계산하지 않았다. 작업 기록과 소스 버전만으로는 실제 Player 백엔드와 리비전을 확정할 수 없다.

| 빌드 ID와 기록 | ZIP SHA-256 또는 소스 단서 |
|---|---|
| [20261013-025940](../work_process/notebook-visual-review-20261013.md#L9-L13) · 기록상 Unity 6000.5.4f1 | `1804a98e9383e9a533401d8a74d1dc531c593b3c27bf9586ef5dd0e8b03525d7` |
| [20261013-164846](../work_process/desktop-visual-polish-20261014.md#L34-L38) · 미커밋 변경 포함 | `cbd5e2382735ae8f303faf65cb869b194edc90a1728b445ba52886da9ea13a50` |
| [20261014-031757](../work_process/desktop-visual-polish-20261014.md#L111) | `30e18b85982cd4bfd6fbc991cb01f8294f8156958888f4f45d6884dce7ad56f8` |
| [20261017-114842](../work_process/pr182-192-combined-validation-20261017.md#L8) | `d3f4c9c95c1f270a5bf844396d5035d4d2e4cf4b2e3c7deb12a3af781f90ae4e` |
| [20261018-053134](../work_process/issue-160-adjacent-windows-validation-20261018.md#L15) | 소스 `3e65738d`의 ProjectVersion은 6000.5.4f1 (d550df8bd089) |
| [20261018-095024](../work_process/issue-160-adjacent-windows-validation-20261018.md#L31) | 소스 `f2f8f30b`의 ProjectVersion은 6000.5.4f1 (d550df8bd089) |
| [20261018-110530](../work_process/hud-build-composition-followup-20261018.md#L13-L16) | `5efd9a3c135da47de5d5c9047807276fbe0d869d65ae19c6663260b8da279cb9` |

### 보관 위치 조사 범위

- `a3e61e2e9` 기준으로 로컬 프로젝트의 `Builds/Windows-x64`는 비어 있었다. Builds, backups, ladder_qa 및 Git 이력에서 해당 ZIP과 BUILD_MANIFEST.json을 찾지 못했다. [Release 절차](https://github.com/Nobamb/sub-terra/issues/15)에도 패키지 링크나 빌드 ID가 없다.
- 조회 시점 [공개 릴리스](https://github.com/Nobamb/sub-terra/releases)와 [Actions 아티팩트](https://api.github.com/repos/Nobamb/sub-terra/actions/artifacts)는 각각 0건이었다. 조회된 [실행 기록](https://github.com/Nobamb/sub-terra/actions) 32건은 Localization 18건, Resource audit 13건, PR diff check 1건이다. 과거 업로드 여부나 만료 원인은 미확인이다.
- 위 과거 빌드에는 새 필드를 소급 적용하지 않는다. [새 manifest](MVP2_WINDOWS_QA.md#package-provenance)는 `unityVersion`, `unityRevision`, `scriptingBackend`, `gitCommit`, `gitWorktreeState`를 기록한다. `dirty` 상태의 커밋은 기준점만 나타내며 `unknown`은 미확인이다. 현재 후보는 같은 ID의 ZIP 목록과 로그를 확보해 Mono 런타임 또는 GameAssembly.dll 및 IL2CPP 메타데이터와 엔진 버전을 대조한다.

## 고지 검토 기준

두 보고서 모두 72건이다. 이름·버전·라이선스·저작권 표시가 같은 70건과 각 보고서에만 있는 2건씩 총 74건이다. FreeType을 제외하면 73건이다. **모든 행의 게임 배포 여부는 두 채널 모두 미확인**이다. Mono (Unity Fork)는 두 보고서 모두에 있다.

아래 M/I는 각각 Mono와 IL2CPP의 구성요소 쪽수이며, 괄호 안 숫자는 두 PDF에서 해당 조건이 시작되는 쪽이다. 저작권자·연도 또는 저자는 검색용 요약이다. 고지 확정 시 각 행의 원문과 조건·면책 문구를 함께 확인한다. 이 표를 배포용 원문으로 사용하지 않는다.

- Tetgen은 상용 항목이다. 35쪽의 2012년 협상 계약 적용 범위를 별도로 확인한다. Creating efficient triangle strips는 31쪽의 이메일 통지 조건과 이행 주체를 확인한다.
- MIT·BSD·BSL·Zlib 등은 각 조건의 고지 보존 및 배포 형태별 예외를 확인한다. Apache-2.0은 NOTICE 유무와 변경 표시를, libvpx·libwebm은 추가 특허 조항을 대조한다.
- AND는 함께 검토한다. fmt 예외, libjpeg-turbo의 IJG 표시, CPOL 및 개별 라이선스는 일반 MIT 문구로 대체하지 않는다. Public Domain 표시와 저자 정보도 구분한다.
- FreeType 권장 문구는 초안에 있다. mimalloc_rust의 저작권과 libtess2의 최초 발표 연도는 보고서만으로 확정할 수 없다.

## Mono에만 등재 (2)

| 구성요소, 버전 | M/I | 라이선스 (쪽) | 권리자·연도 / 저자 |
|---|---|---|---|
| LibTessDotNet, v1.0.68 | 7/– | SGI-B-2.0 (34) | 2011 Silicon Graphics, Inc. |
| purpleprotocol/mimalloc_rust, 0.2.4 | 9/– | MIT (31) | 해당 행에 표기 없음 |

## IL2CPP에만 등재 (2)

| 구성요소, 버전 | M/I | 라이선스 (쪽) | 권리자·연도 / 저자 |
|---|---|---|---|
| dotnet/runtime, 9.0.0 | –/4 | MIT (31) | .NET Foundation and Contributors |
| SHA-1 in C, 1 | –/10 | Public Domain (34) | Authors Steve Reid. James H. Brown. Public domain. |

## 공통 (70)

| 구성요소, 버전 | M/I | 라이선스 (쪽) | 권리자·연도 / 저자 |
|---|---|---|---|
| Tetgen, 1.4 | 2/2 | Tetgen Proprietary License (35) | WEIERSTRASS INSTITUTE FOR APPLIED ANALYSIS AND STOCHASTICS |
| MD5 (RFC 1321), master | 2/2 | Public Domain (34) | 1991-2, RSA Data Security, Inc. |
| Boehm-Demers-Weiser Garbage Collector, 326b5c5fb3b8b5023edc93da07e98e4bfda492df | 2/2 | Boehm-GC (15) | 1988, 1989 Hans-J. Boehm, Alan J. Demers · 1991-1996 Xerox Corporation. · 1996-1999 Silicon Graphics. · 1999-2011 Hewlett-Packard Development Company. · 1998 Fergus Henderson. · 2001 Red Hat Inc. |
| Boost C++ Libraries - boost, 1.64.0 | 2/2 | BSL-1.0 (20) | Chuck Allison and Jeremy Siek 2001, 2002. · Rani Sharoni 2003. |
| Box2D, v2.4.0 | 2/2 | MIT (31) | 2019 Erin Catto |
| Box2D, v3.1.1 | 2/2 | MIT (31) | 2022 Erin Catto |
| brotli, 1.0.9 | 3/3 | MIT (31) | 2009, 2010, 2013-2016 the Brotli Authors. |
| cityhash, 1.0.3 | 3/3 | MIT (31) | 2011 Google, Inc. |
| Clipper, 6.2.1 | 3/3 | BSL-1.0 (20) | 2010-2014 Angus Johnson |
| Code Project - Win32 process suspend/resume tool, 1.0 | 3/3 | CPOL-1.02 (20) | CodeProject, 1999-2022 |
| Creating efficient triangle strips, 2.0 | 3/3 | License for Creating efficient triangle strips (31) | 2000, Pierre Terdiman |
| Crunch, 104 | 3/3 | Zlib (35) | 2010-2012 Rich Geldreich and Tenacious Software LLC |
| CubeMapGen AMD, 1.66 | 3/3 | BSD-3-Clause (16) | 2005 ATI Research, Inc., |
| curl, 8.20.0 | 4/4 | curl (23) | 1996 - 2024, Daniel Stenberg |
| Cyan4973/xxHash, 0.8.0 | 4/4 | BSD-2-Clause (15) | 2012-2020 Yann Collet |
| DirectXTex texture processing library, feb2020 | 4/4 | MIT (31) | Microsoft Corporation. |
| double-conversion, 2.0.1 | 4/4 | BSD-3-Clause (16) | 2006-2012, the V8 project authors. |
| erich666/jgt-code, 20201105-snapshot-b4e004b9 | 4/4 | MIT (31) | 2015 Eric Haines |
| FLAC - Free Lossless Audio Codec, 1.3.4 | 4/4 | XIPH License (BSD) (35) | 2001-2009 Josh Coalson · 2011-2016 Xiph.Org Foundation |
| fmtlib/fmt, 12.1.0 | 4/5 | MIT (31) AND fmt-exception (24) | 2012 - present, Victor Zverovich and {fmt} contributors |
| gitlab.xiph.org/xiph/ogg, v1.1.1 | 5/5 | BSD-3-Clause (16) | 1994-2019 the Xiph.Org Foundation |
| google-sparsehash, 1.2 | 5/5 | BSD-3-Clause (16) | 1998 - 2007, Google Inc. |
| google/emoji-segmenter, 0.4.0 | 5/5 | Apache-2.0 (12) | 2019 Google LLC |
| google/UIforETW, v1.05 | 5/5 | Apache-2.0 (12) | 2015 Google Inc. |
| HarfBuzz, 8.0.1 | 5/5 | HarfBuzz Old-MIT License (26) | 2010-2022 Google, Inc. · 2015-2020 Ebrahim Byagowi · 2019,2020 Facebook, Inc. · 2012,2015 Mozilla Foundation · 2011 Codethink Limited · 2008,2010 Nokia Corporation and/or its subsidiary(-ies) · 2009 Keith Stribley · 2011 Martin Hosken and SIL International · 2007 Chris Wilson · 2005,2006,2020,2021,2022,2023 Behdad Esfahbod · 2004,2007,2008,2009,2010,2013,2021,2022,2023 Red Hat, Inc. · 1998-2005 David Turner and Werner Lemberg · 2016 Igalia S.L. · 2022 Matthias Clasen · 2018,2021 Khaled Hosny · 2018,2019,2020 Adobe, Inc · 2013-2015 Alexei Podtelezhnikov |
| ICU for C/C++ (ICU4C), 73.2 | 5/6 | ICU4C License (26) | 1991-2023 Unicode, Inc. |
| intel:vtune_profiler, 2019-update_5 | 6/6 | BSD-3-Clause (16) | 2005-2014 Intel Corporation. |
| JCash/voronoi, v0.9.0 | 6/6 | MIT (31) | 2015 Mathias Westerdahl |
| JochenKalmbach/StackWalker, 1.20 | 6/6 | BSD-3-Clause (16) | 2005 - 2017, Jochen Kalmbach |
| libatomic_ops, 7e44a3b8dcf457207d6394e4e52e327189155e4f | 6/6 | MIT (31) AND Boehm-GC (15) | 1991-1994 Xerox Corporation. · 1996-1999 Silicon Graphics. · 1999-2011 Hewlett-Packard Development Company, L.P. · 2005, 2007 Thiemo Seufer · 2007 NEC LE-IT. · 2008-2022 Ivan Maidanski · 2009 Bradley Smith · 2009 Takashi Yoshii. |
| libjpeg-turbo, 2.1.2 | 6/6 | Zlib (35) AND IJG (27) AND BSD-3-Clause (16) | 2010, Thomas G. Lane, Guido Vollbeding · 2009-2024 D. R. Commander. · 2015 Viktor Szathmáry. |
| libpng, v1.6.58 | 6/6 | libpng-2.0 (29) | 1995-2026 The PNG Reference Library Authors. · 2018-2026 Cosmin Truta. · 2000-2002, 2004, 2006-2018 Glenn Randers-Pehrson. · 1996-1997 Andreas Dilger. · 1995-1996 Guy Eric Schalnat, Group 42, Inc. |
| libvpx, 1.3.0 | 7/7 | libvpx BSD-3-Clause License with Additional IP Rights Grant (Patents) (29) | 2010, The WebM Project authors. |
| libwebm, libwebm-1.0.0.26 | 7/7 | libwebm BSD-3-Clause License with Additional IP Rights Grant (Patents) (30) | 2010, Google Inc. |
| lz4, 1.9.4 | 7/7 | BSD-2-Clause (15) | 2011-2020, Yann Collet. |
| LZMA SDK, 19.00 | 7/7 | Public Domain (34) | Author 2015-04-12 : Igor Pavlov |
| mbed TLS, 3.6.6 | 7/7 | Apache-2.0 (12) | The Mbed TLS Contributors |
| memononen/libtess2, v1.0.2 | 7/7 | SGI-B-2.0 (34) | [dates of first publication] Silicon Graphics, Inc. |
| meshoptimizer, v0.9 | 8/8 | MIT (31) | 2016-2018 Arseny Kapoulkine |
| Microsoft.AI.DirectML, 1.13.1 | 8/8 | MIT (31) | Microsoft Corporation. |
| Microsoft.Direct3D.D3D12, 1.618.1 | 8/8 | MIT (31) | Microsoft Corporation. |
| Microsoft.Direct3D.DirectStorage, 1.3.0 | 8/8 | MIT (31) | Microsoft Corporation. |
| Microsoft.GDK.RemoteIterationClientApi, 0.1.0-preview.26.3.6001 | 8/8 | MIT (31) | Microsoft Corporation |
| Microsoft/DirectX-Graphics-Samples, v1.5-dxr | 8/8 | MIT (31) | 2015 Microsoft |
| mimalloc, v3.1.6 | 8/8 | MIT (31) | 2018-2025 Microsoft Corporation, Daan Leijen |
| Mono (Unity Fork), 6000.5.4f1 | 9/9 | MIT (31) | 2001-2003 Ximian, Inc. · 2003-2010 Novell, Inc. · 2012 Xamarin Inc |
| musl, 1.1.22 | 9/9 | MIT (31) | 2005-2014 Rich Felker, et al. |
| nemtrif/utfcpp, v3.2.3 | 9/9 | BSL-1.0 (20) | 2006 Nemanja Trifunovic |
| nghttp2, 1.65.0 | 9/9 | MIT (31) | 2012, 2014, 2015, 2016 Tatsuhiro Tsujikawa · 2012, 2014, 2015, 2016 nghttp2 contributors |
| nothings / stb , b42009b3b9d4ca35bc703f5310eedc74f584be58 | 9/9 | Public Domain (34) | 2017 Sean Barrett |
| RadixRedux, 3806219d03fb6abc4f6c99744b55b0d1d161fc73 | 9/9 | Zlib (35) | 2018 Pierre Terdiman |
| rapidjson, version0.1 | 10/9 | MIT (31) | 2015 THL A29 Limited, a Tencent company, and Milo Yip |
| recastnavigation, 1.4 | 10/10 | Zlib (35) | 2009 Mikko Mononen |
| renderdoc, v0.26 | 10/10 | MIT (31) | 2015 Baldur Karlsson |
| smhasher, 20160109-snapshot-61a0530f | 10/10 | Public Domain (34) | Author Austin Appleby |
| smol-v, 4b52c165c13763051a18e80ffbc2ee436314ceb2 | 10/10 | Public Domain (34) | Authored 2016-2020 Aras Pranckevicius |
| SpookyHash, August 5th 2012 | 10/10 | Public Domain (34) | Author Bob Jenkins |
| SQLite, 3.50.0 | 10/10 | blessing (15) | SQLite code authors |
| stbrumme/crc32, crc32_v5 | 11/11 | Zlib (35) | 2011-2015 Stephan Brumme. |
| The FreeType Project, 2.13.3 | 11/11 | FTL (24) | 1996-2002, 2006 David Turner, Robert Wilhelm, and Werner Lemberg |
| tinyexr, v1.0.0 | 11/11 | BSD-3-Clause (16) | 2014 - 2016, Syoyo Fujita · 2002, Industrial Light & Magic, a division of Lucas Digital Ltd. LLC |
| TLSF, 3.1 | 11/11 | BSD-3-Clause (16) | 2006-2016, Matthew Conte |
| udis86, v1.7.2 | 11/11 | BSD-2-Clause (15) | 2002-2012, Vivek Thampi |
| UnitTest++, 1.4 | 11/11 | MIT (31) | 2006 Noel Llopis and Charles Nicholson |
| Unity-Technologies/HLSLcc, 20200923-snapshot-3ea1fcd6 | 11/11 | MIT (31) AND BSD-3-Clause (16) | 2012 James Jones · 2014-2016 Unity Technologies, · 2002-2008 Paul Hsieh, |
| videoInput, Legacy-0.1995 | 12/12 | Public Domain (34) | Author Theodore Watson |
| VRPN, version_07.31 | 12/12 | BSL-1.0 (20) | Iowa State University 2013. · University of North Carolina at Chapel Hill 2011 |
| Vulkan-Headers, 1.4.325 | 12/12 | MIT (31) AND Apache-2.0 (12) | 2015-2023 The Khronos Group Inc. |
| yoga-layout, 1.7.0 | 12/12 | BSD-3-Clause (16) | 2014-present, Facebook, Inc. |
| zlib, 1.3.1 | 12/12 | Zlib (35) | 1995-2024 Jean-loup Gailly and Mark Adler |
