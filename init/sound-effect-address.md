# 효과음 출처 기록

- 파일을 `Assets/_Project/Audio/SFX/`에 넣을 때마다 이 표의 해당 줄을 채운다. Pixabay 파일도 받은 페이지 주소를 남긴다.
- 같은 이름으로 덮어쓰면 새 줄을 만들지 말고 그 줄의 주소·날짜·비고를 고친다.
- 음원 파일은 고치지 않는다. 게임에 맞추는 조정(음량·피치·재생 구간·페이드아웃)은 `Resources/SfxLibrary.asset`의 칸 값으로만 한다.

| 파일 이름 | 게임 안에서 쓰는 곳 | 받은 페이지 주소 | 받은 날짜 | 비고 |
|---|---|---|---|---|
| ui_click | 공통 버튼 클릭 | https://pixabay.com/sound-effects/technology-sci-fi-ui-click-sound-596258/ | 2026-10-25 | Sci-Fi UI Click Sound (SoundShelfStudio). 앞 무음 정리, "딸깍" 본체 0.2초만, 모노로 합침, 리미터 약 +6dB(1.39→0.20초). 파일 형식은 기존과 같은 mp3. 이전 원본 ui-click-retro-514601에서 교체 |
| ui_hover | 버튼 호버 (선택, 기본 끔) | https://pixabay.com/sound-effects/film-special-effects-soft-ui-hover-tick-608625/ | | Soft UI Hover Tick |
| ui_confirm | 확인·성공 | https://pixabay.com/sound-effects/film-special-effects-confirm-tap-394001/ | | Confirm Tap (ExistentialTaco) |
| ui_cancel_fail | 취소·불가·실패 | https://pixabay.com/sound-effects/film-special-effects-ui-error-pop-515668/ | | UI Error Pop |
| ui_popup_open | 팝업 열림 | https://pixabay.com/sound-effects/film-special-effects-new-notification-010-352755/ | | New Notification 010 (2순위 ...new-notification-08-352461/) |
| ui_popup_close | 팝업 닫힘 | https://pixabay.com/sound-effects/film-special-effects-ui-interface-03-277552/ | | UI Interface 03. 원본 2.2초라 앞 0.1~1.0초만 재생 |
| ui_scan_tick | 시설 이름표 스캔선 틱 | https://pixabay.com/sound-effects/film-special-effects-sci-fi-door-14782/ | | Sci-Fi Door. 들어보고 유지/제거 결정 |
| ui_cctv_on | 코어 CCTV 켜짐 | https://pixabay.com/sound-effects/film-special-effects-tv-shutdown-386167/ | | TV Shutdown |
| ui_mine_reset_whoosh | 광산 초기화 실행 | https://pixabay.com/sound-effects/technology-epic-whoosh-450462/ | | Epic Whoosh. 원본 7.3초라 0.55초부터 1.6초만 재생 |
| world_holo_open | 엘리베이터 홀로그램 펼침 | https://pixabay.com/sound-effects/technology-futuristic-holographic-interface-menu-opening-566063/ | | 원본 2.0초라 앞 1.2초만 재생 |
| world_holo_close | 엘리베이터 홀로그램 수축 | https://pixabay.com/sound-effects/technology-futuristic-hologram-menu-close-ui-614155/ | | |
| world_facility_tag_beep | 시설 근접 라벨 등장 | https://pixabay.com/sound-effects/film-special-effects-short-beep-tone-47916/ | | Short Beep Tone |
| alarm_mine_wail | 위험도 상승 경보 | https://pixabay.com/sound-effects/film-special-effects-factory-alarm-95712/ | | Factory Alarm. 웽 한 번(약 0.4~0.6초). 단계별 반복·높이는 코드가 조절 |
| alert_risk_tick | 위험도 하강 틱 | https://pixabay.com/sound-effects/film-special-effects-ui-ai-system-notification-537631/ | | UI AI System Notification |
| ui_slot_select | 메인 메뉴에서 세이브 슬롯을 고를 때 쇠 프레임 "딸깍" | https://pixabay.com/sound-effects/film-special-effects-steampunk-mechanical-gadget-188052/ | 2026-11-02 | Steampunk Mechanical Gadget (DavidDumaisAudio). 원본 0.020~0.320초, 끝 0.12초 페이드(1.27→0.30초, 모노, 최고점 -1dBFS). UI 폴더 |
| sell_confirm | 판매 확정 | https://pixabay.com/sound-effects/film-special-effects-cash-register-kaching-376867/ | 2026-10-23 | 앞뒤 무음 정리(1.10→0.99초) |
| storage_box_rise | 보관함 상자 올라옴 | https://pixabay.com/sound-effects/film-special-effects-sci-fi-door-unlock-and-hydraulic-open-2-546619/ | 2026-10-23 | 원본 0.80~2.60초만 남김(5.11→1.80초), 페이드 인·아웃 |
| storage_lid_open | 보관함 뚜껑 열림 | https://pixabay.com/sound-effects/film-special-effects-box-open-90674/ | 2026-10-23 | 앞 무음 정리(0.48→0.31초), 끝 짧은 페이드 |
| storage_ore_pop | 보관함 광물 튀어나옴 | https://pixabay.com/sound-effects/film-special-effects-gem-release-384932/ | 2026-10-23 | 꼬리 무음 정리(1.02→0.70초) |
| storage_take_all | 전체 보관·꺼내기 | https://pixabay.com/sound-effects/film-special-effects-heavy-rock-rolling-515254/ | 2026-10-23 | 굴러가는 꼬리 자르고 페이드(2.11→1.34초) |
| guide_page_flip_x3 | 게임 가이드 첫 등장(세 장 넘김) | https://pixabay.com/sound-effects/film-special-effects-flipping-book-page-499646/ | 2026-10-23 | 넘김 시작 SF 부분 + 넘김 1번을 0.4초 간격 3번 합침(1.70초). B-161에서 앞 SF 부분 약 +9.5dB |
| guide_page_flip_loop | 게임 가이드 다시 열기(한 장 넘김) | https://pixabay.com/sound-effects/film-special-effects-flipping-book-page-499646/ | 2026-10-23 | 원본 0.64~0.92초 넘김 1번(0.28초) |
| timer_tick | 3시간 만료 시계 연출 시침 회전 | https://pixabay.com/sound-effects/film-special-effects-tick-tock-94356/ | 2026-10-23 | 앞뒤 정리(1.04→0.98초). 앞 0.6초만 재생. B-161에서 +10dB 후 리미터 |
| timer_tick_single | 광산 초기화 시계 막판 1초 째깍 | https://pixabay.com/sound-effects/film-special-effects-tick-tock-94356/ | 2026-10-23 | 첫 째깍 1번만(0.23초). B-161에서 +10dB 후 리미터 |
| timer_end | 3시간 만료 시계 흔들림 벨 | https://pixabay.com/sound-effects/film-special-effects-generic-alarm-clock-86759/ | 2026-10-23 | 벨 3번까지만, 끝 페이드(4.56→1.43초) |
| minimap_beep | 미니맵 M 단계 전환 | https://pixabay.com/sound-effects/film-special-effects-digital-beep-151921/ | 2026-10-23 | 다듬지 않은 원본 mp3(1.72초). 앞 0.3초만 재생 |
| keycap_pop | 키 조작 창 키캡 튀어나옴 | https://pixabay.com/sound-effects/film-special-effects-keyboard-click-327728/ | 2026-10-23 | 잔향 꼬리 정리(1.03→0.43초) |
| portal_activate | 긴급 탈출 포탈 창 열림 | https://pixabay.com/sound-effects/technology-energy-charge-1-482503/ | 2026-10-23 | 고조 뒤 감쇠 페이드(3.02→2.42초). 앞 1.3초만 재생 |
| portal_switch | 긴급 탈출 목적지 변경 | https://pixabay.com/sound-effects/film-special-effects-tuning-in-blip-201632/ | 2026-10-23 | 앞 무음 정리, 음량 키움(0.41→0.37초) |
| portal_warp | 긴급 탈출 이동 | https://pixabay.com/sound-effects/film-special-effects-sci-fi-portal-jump-05-416165/ | 2026-10-23 | 잔향 꼬리 페이드(3.50→1.93초) |
| gold_lever | 골드 팝업 레버 | https://pixabay.com/sound-effects/film-special-effects-clank1-91862/ | 2026-10-23 | 꼬리 정리(0.71→0.62초) |
| gold_reel_stop | 골드 팝업 숫자 착지 | https://pixabay.com/sound-effects/film-special-effects-money-counting-machine-sfx-406495/ | 2026-10-23 | 원본 0.84~1.92초만(2.23→1.09초). 앞 0.6초만 재생 |
| gold_coin_pop | 골드 팝업 금화 분출 | https://pixabay.com/sound-effects/film-special-effects-coins-drop-1-404409/ | 2026-10-23 | 앞 무음 제거, 쏟아지는 부분만(2.22→0.89초) |
| run_fail_collapse_glitch | 탐사 실패 창 등장 글리치 | https://pixabay.com/sound-effects/film-special-effects-digital-glitch-sfx-438248/ | 2026-10-23 | 앞 무음 정리, 리미터 약 +3dB(1.23→1.17초) |
| run_fail_blackout | 탐사 실패 후 화면 암전 | https://pixabay.com/sound-effects/film-special-effects-power-off-386180/ | 2026-10-23 | 앞 무음 정리, 끝 잡음 꼬리 자르고 페이드(1.28→0.83초) |
| run_fail_row_tick | 탐사 실패 창 잃은 자원 줄 등장 | https://pixabay.com/sound-effects/film-special-effects-beep-313342/ | 2026-10-23 | 원본이 작아 약 +6~8dB(0.19초) |
| escape_arrive | 긴급 탈출 도착(워프 0.35초 뒤) | https://pixabay.com/sound-effects/technology-sci-fi-power-down-blip-608638/ | 2026-10-23 | 앞 무음 정리, +2dB(0.43→0.46초) |
| briefing_glitch_tick | 시작 브리핑 창 등장 글리치 | https://pixabay.com/sound-effects/film-special-effects-glitch-sound-effect-hd-379466/ | 2026-10-24 | 원본 안 두 번째 지직(1.63~2.11초)만, +8dB 후 리미터(3.10→0.47초). 이전 원본 glitch-sound-2-589408에서 교체 |
| briefing_glitch_tick_short | 시작 브리핑 표시 중 짧은 글리치 | https://pixabay.com/sound-effects/film-special-effects-glitch-sound-effect-hd-379466/ | 2026-10-24 | briefing_glitch_tick과 같은 파일(같은 바이트, 0.47초). 이전 원본 glitch-sound-2-589408에서 교체 |
| briefing_close | 시작 브리핑 창 닫힘 | https://pixabay.com/sound-effects/film-special-effects-digital-glitch-sfx-438248/ | 2026-10-24 | 받은 mp3를 다듬지 않고 진짜 PCM wav로 바꿈(2026-10-25, 1.23초, 소리·길이·음량 그대로). run_fail_collapse_glitch와 같은 원본. 칸 값: 앞 1.0초만 재생, 끝 0.3초 페이드. 이전 원본 glitch-and-distortion-sound-effects-547046에서 교체 |
| sell_open_coin_stack | 판매 창 열림 금화 쌓임(4번) | https://pixabay.com/sound-effects/film-special-effects-drop-coin-384921/ | 2026-10-23 | 울림 0.3초까지, 리미터 약 +3dB(1.10→0.30초). 피치 1.00→1.12 |
| sell_open_coin_burst | 판매 창 열림 금화 터짐 | https://pixabay.com/sound-effects/film-special-effects-spinning-coin-on-table-352448/ | 2026-10-23 | 원본 0.185~1.61초, 리미터 약 +5dB(2.09→1.42초). 끝까지 재생 |
| portal_idle_loop | 긴급 탈출 포탈 근처 대기음(반복) | https://pixabay.com/sound-effects/film-special-effects-black-hole-55468/ | 2026-10-23 | 원본 0.74~10.74초 정방향+역방향 이음(82→20.01초, 모노). 압축된 채 메모리 |
| storage_close | 보관함 닫힘(뚜껑 닫힘·상자 내려감) | https://pixabay.com/sound-effects/film-special-effects-futuristic-hydraulic-sci-fi-door-opening-1-614165/ | 2026-10-25 | 수압 문 열림 소리 앞 0.9초를 거꾸로 뒤집음("쉬이익" 후 "척" 잠김), 앞 0.12초 페이드인(2.18→0.90초). 상자 올라옴(546619)과 같은 제작자. 칸 값 음량 0.35. 이전 원본 close-big-military-case-47806에서 교체 |
| storage_partial_notice | 보관함 전체 꺼내기가 일부만 꺼내졌을 때 | https://pixabay.com/sound-effects/film-special-effects-soft-ui-warning-alert-1-614153/ | 2026-10-24 | 앞 무음 정리, 끝 페이드(0.94→0.80초) |
| timer_5min_alert | 광산 남은 시간 5분 알림 | https://pixabay.com/sound-effects/film-special-effects-digital-alarm-clock-151927/ | 2026-10-24 | 반복 알람 중 첫 "삐삐삐삐" 묶음만, 직류 성분 제거(7.60→0.80초) |
| keys_holo_open | 키 조작 창 열림(홀로그램 펼침) | https://pixabay.com/sound-effects/technology-futuristic-holographic-interface-menu-opening-566063/ | 2026-10-24 | 앞 0.9초만, 끝 0.3초 페이드(2.04→0.90초) |
| keys_page_turn | 키 조작 창 이전/다음 넘김 | https://pixabay.com/sound-effects/film-special-effects-ui-swipe-navigation-soft-523625/ | 2026-10-24 | 앞뒤 무음 정리, 끝 페이드(1.38→0.62초) |
| portal_close | 긴급 탈출 포탈 창을 이동 없이 닫음 | https://pixabay.com/sound-effects/technology-futuristic-hologram-menu-close-ui-614155/ | 2026-10-24 | 앞뒤 무음 정리, 끝 페이드(0.89→0.71초) |
| footstep | 걷기 한 걸음 | https://pixabay.com/sound-effects/film-special-effects-st1-footstep-sfx-323053/ | 2026-10-25 | 한 걸음, 약 +5dB 리미터(0.42→0.39초). World 폴더 |
| jump | 점프 도약 | https://pixabay.com/sound-effects/film-special-effects-whoosh-end-384629/ | 2026-10-25 | Whoosh End (SoundReality). 본체 앞 0.5초만, 끝 페이드(8.04→0.50초). 이전 원본 jump-615208에서 교체(마리오 느낌). World 폴더 |
| land | 보통 착지 | https://pixabay.com/sound-effects/film-special-effects-character-fall-impact-250069/ | 2026-10-25 | 앞 0.6초만, 끝 페이드(1.27→0.55초). World 폴더 |
| land_heavy | 세게 떨어짐(다침) | https://pixabay.com/sound-effects/film-special-effects-heavy-body-fall-352446/ | 2026-10-25 | 앞 무음 정리, 본체 약 1초 + 꼬리 페이드(2.40→1.01초). World 폴더. 2026-10-25 저음 줄이고 중음 +4dB, 약 +5dB 리미터 |
| ladder_grab | 사다리 잡기·놓기 | https://pixabay.com/sound-effects/film-special-effects-metal-clang-sound-81634/ | 2026-10-25 | "챙"만, 약 +5dB 리미터(1.44→0.20초). World 폴더 |
| ladder_climb | 사다리 한 칸 오르기/내리기 | https://pixabay.com/sound-effects/film-special-effects-footsteps-on-wood-397989/ | 2026-10-25 | 나무 발걸음 중 첫 걸음만(4.34→0.50초). 변형 ladder_climb_b는 두 번째 걸음. World 폴더 |
| ladder_climb_b | 사다리 한 칸 오르기/내리기(ladder_climb과 번갈아) | https://pixabay.com/sound-effects/film-special-effects-footsteps-on-wood-397989/ | 2026-10-25 | 같은 원본의 두 번째 걸음만(4.34→0.50초). World 폴더 |
| elevator_door | 엘리베이터 문 열림·닫힘 | https://pixabay.com/sound-effects/technology-elevator-door-opening-2-sounds-included-462112/ | 2026-10-25 | 첫 번째 문 소리 앞 1.6초만, 열림·닫힘 공용(9.40→1.58초). World 폴더 |
| elevator_move_loop | 엘리베이터 이동 중(반복) | https://pixabay.com/sound-effects/city-elevator-ride-137245/ | 2026-10-25 | 원본 14~20초를 0.5초 겹쳐 이음, 한 바퀴 5.5초. World 폴더 |
| elevator_arrive_ding | 엘리베이터 도착 | https://pixabay.com/sound-effects/film-special-effects-lift-bell-107838/ | 2026-10-25 | 울림 1.35초까지, 끝 페이드(3.67→1.35초). World 폴더 |
| drill_loop | 채굴 드릴(반복) | https://pixabay.com/sound-effects/city-jack-hammer-breaking-up-concrete-short-burst-103896/ | 2026-10-25 | 원본 2~4초를 0.15초 겹쳐 이음, 한 바퀴 1.85초. 비교용 정방향+역방향 2.0초 버전 있음. World 폴더 |
| block_break | 블록 부서짐 | https://pixabay.com/sound-effects/film-special-effects-rock-destroy-6409/ | 2026-10-25 | 부스러기까지, 끝 페이드(2.98→1.06초). World 폴더 |
| pickup_common | 구리·철·리튬 획득 | https://pixabay.com/sound-effects/film-special-effects-item-pickup-3-540193/ | 2026-10-25 | 앞 0.7초만, 끝 페이드(1.54→0.68초). World 폴더. 2026-10-25 180Hz 아래 저음 제거, 약 +5dB 리미터 |
| pickup_rare | 엔진 연료(희귀) 획득 | https://pixabay.com/sound-effects/film-special-effects-diamond-found-190255/ | 2026-10-25 | 첫 반짝임만, 자연 페이드(5.72→0.81초). World 폴더 |
| cargo_heavy_warning | 화물 80% 넘음 경고 | https://pixabay.com/sound-effects/film-special-effects-warning-sound-6686/ | 2026-10-25 | 2번 반복 중 첫 번째만(1.03→0.35초). World 폴더 |
| gas_pulse_loop | 가스 구역 안에 있는 동안 맥박(반복, 초록 화면 깜빡임과 맞춤) | https://pixabay.com/sound-effects/film-special-effects-alien-heartbeat-throb-98672/ | 2026-10-26 | Alien_Heartbeat_Throb (freesound_community). 원본 0.015~1.245초 한 주기만(11.08→1.23초), 모노. 박자 사이가 무음이라 이음새 없이 반복됨. 위험 구역에서 빨라지는 건 칸 값(피치)으로. World 폴더 |
| player_hurt | 플레이어 피격(낙하·떨어지는 돌·가스) | https://pixabay.com/sound-effects/film-special-effects-big-hit-sound-effect-241416/ + https://pixabay.com/sound-effects/film-special-effects-metal-crack-electrical-circuit-brake-606771/ | 2026-10-26 | Big Hit Sound Effect (11325622)의 첫 충격 앞 0.35초 + Metal Crack Electrical Circuit Brake (Tutmozis)의 금속 "퉁" 뒤 "지지직" 부분(원본 1.00~1.58초, 600Hz 아래 제거)을 0.10초부터 겹쳐 합침(→0.68초, 모노). 같은 방식 변형 B·C 있음(README). World 폴더 |
| low_health_warning | 체력 30% 아래로 처음 떨어질 때 1번 | https://pixabay.com/sound-effects/film-special-effects-warning-alarm-loop-1-279206/ | 2026-10-26 | Warning Alarm Loop #1 (Audley_Fergine). 반복 경보 중 두 번째·세 번째 주기(원본 0.520~1.486초) 2번 "부-" 만, 끝 0.12초 페이드(3.89→0.97초, 모노). 반복 재생하지 않음. 1주기(0.48초) 버전 있음. 광산 위험 경보(Factory Alarm)와 달리 음 높이가 오르내리지 않는 낮은 버즈음. World 폴더 |
| ceiling_collapse | 천장 무너짐(돌 떨어짐) | https://pixabay.com/sound-effects/horror-boulder-impact-487673/ | 2026-10-26 | Boulder Impact (DRAGON-STUDIO). 앞 1.4초만, 끝 0.3초 페이드(2.11→1.40초, 모노). World 폴더 |
| rescue_holo_open | 전력 0 뒤 머리 위 구조 요청 홀로그램 펼침 | https://pixabay.com/sound-effects/film-special-effects-glitch-sound-4-589418/ | 2026-10-26 | Glitch Sound 4 (asproductionmusic). 앞 무음 0.25초 제거, 뒤 무음 정리, 끝 0.15초 페이드(2.66→1.63초, 모노). World 폴더. B-168-2: +5dB 후 리미터(피크 -1dBFS) |
| build_place_small | 작은 시설 설치 | https://pixabay.com/sound-effects/film-special-effects-ui-button-heavy-button-press-metallic-333826/ | 2026-10-26 | UI Button Heavy Button Press Metallic (Epic_Stock_Media). 통째로, 뒤 무음 정리, 끝 0.05초 페이드(0.60→0.30초, 모노). World 폴더 |
| build_place_heavy | 큰 시설 설치 | https://pixabay.com/sound-effects/film-special-effects-heavy-door-unlocking-515258/ | 2026-10-26 | Heavy Door Unlocking (DRAGON-STUDIO). 앞 1.4초만, 끝 0.3초 페이드(2.11→1.37초, 모노). World 폴더 |
| build_fail_resource | 시설 설치 실패: 자원 부족 | https://pixabay.com/sound-effects/film-special-effects-error-notification-352286/ | 2026-10-26 | Error Notification (Universfield). 앞 0.72초만, 끝 0.2초 페이드(1.08→0.64초, 모노). UI 폴더 |
| build_fail_blocked | 시설 설치 실패: 놓을 수 없는 자리 | https://pixabay.com/sound-effects/technology-low-ui-error-buzz-608634/ | 2026-10-26 | Low UI Error Buzz (Turning_Pages). 통째로, 뒤 무음 정리(0.46→0.42초, 모노). UI 폴더 |
| upgrade_levelup | 업그레이드 레벨업(구매 성공) | https://pixabay.com/sound-effects/musical-digital-success-chime-futuristic-ui-notification-sfx-562086/ | 2026-10-26 | Digital Success Chime. 앞 소리 부분만, 끝 0.15초 페이드(1.75→0.56초, 모노). UI 폴더 |
| unlock_rattle | 업그레이드 해금 1단계: 자물쇠 흔들림 | https://pixabay.com/sound-effects/household-metal-drawer-88595/ | 2026-10-26 | Metal drawer (freesound_community). 원본 2.25~2.92초만(4.06→0.67초, 모노). UI 폴더 |
| unlock_click | 업그레이드 해금 2단계: 자물쇠 딸깍 | https://pixabay.com/sound-effects/film-special-effects-steampunk-gadget-lock-and-unlock-188053/ | 2026-10-26 | Steampunk Gadget Lock and Unlock (DavidDumaisAudio). +6dB 후 -1dB 리미터(0.58→0.44초, 모노). UI 폴더 |
| unlock_glow | 업그레이드 해금 3단계: 자물쇠 떨어진 뒤 빛남 | https://pixabay.com/sound-effects/film-special-effects-shimmer-synth-1-47675/ | 2026-10-26 | shimmer_synth_1 (freesound_community). 앞 1.05초만, 끝 0.4초 페이드(3.46→1.00초, 모노). 같은 원본 1.80초 버전(unlock_glow_long) 있음. UI 폴더 |
| window_tv_open | 창 열기(TV 켜짐): 인벤토리·건설창·퀘스트 상세 (업그레이드 창은 모션 감소일 때만) | https://pixabay.com/sound-effects/technology-retro-computer-startup-1-614161/ | 2026-10-26 | Retro Computer Startup 1 (Vadim_Makes_Sound). 앞 0.75초만, 끝 0.2초 페이드(1.61→0.73초, 모노). UI 폴더 |
| window_tv_close | 창 닫기(TV 꺼짐): 인벤토리·건설창·퀘스트 상세 (업그레이드 창은 모션 감소일 때만) | https://pixabay.com/sound-effects/film-special-effects-ui-modal-close-soft-tap-523151/ | 2026-10-26 | UI Modal Close Soft Tap (SoundShelfStudio). 앞 0.58초만, 끝 0.12초 페이드(1.38→0.56초, 모노). UI 폴더 |
| upgrade_lock_crack | 업그레이드 창 처음 열기: 잠금 해제 딸깍(unlock_click) 밑에 작게 깔리는 금 가는 소리 | https://pixabay.com/sound-effects/film-special-effects-glass-cracking-504028/ | 2026-10-26 | Glass Cracking (DRAGON-STUDIO). 앞 0.6초만, 끝 0.2초 페이드(1.70→0.60초, 모노). UI 폴더 |
| upgrade_lock_shatter | 업그레이드 창 열기: 큰 자물쇠가 부서질 때 | https://pixabay.com/sound-effects/film-special-effects-glass-break-3-102271/ | 2026-10-26 | glass break 3 (freesound_community). 원본 0.07~0.85초, 끝 0.25초 페이드(0.96→0.78초, 모노). UI 폴더 |
| upgrade_window_suck_in | 업그레이드 창 닫기 시작: 창이 가운데로 빨려 들어감 | https://pixabay.com/sound-effects/film-special-effects-spooky-steel-reverse-89390/ | 2026-10-26 | Spooky steel reverse (freesound_community). 원본 0.95~1.33초(차오르는 끝부분), 앞 0.05초·끝 0.03초 페이드(1.90→0.38초, 모노). UI 폴더 |
| upgrade_lock_regather | 업그레이드 창 닫기: 조각이 다시 모여 자물쇠가 됨 | https://pixabay.com/sound-effects/film-special-effects-glass-break-3-102271/ | 2026-10-26 | upgrade_lock_shatter와 같은 원본을 거꾸로. 원본 0.08~0.33초를 뒤집고 앞 0.06초 페이드(0.25초, 끝에 "착"). UI 폴더 |
| main_menu_boot | 메인 화면 부팅 인트로(켜짐) | https://pixabay.com/sound-effects/film-special-effects-sci-fi-os-495230/ + https://pixabay.com/sound-effects/film-special-effects-tvon-108126/ | 2026-10-28 | Sci-Fi OS 원본 0~1.9초 + TV On 원본 0.25~1.35초를 -8dB로 1.15초 지점부터 겹침, 끝 0.25초 페이드(→2.3초, 모노, 최고점 -1dBFS). 건너뛰면 코드가 0.15초 페이드. UI 폴더 |
| main_menu_type_tick | 메인 화면 부팅 문구 타이핑 틱(0.06초 간격 제한) | https://pixabay.com/sound-effects/film-special-effects-ui-processing-data-menu-modern-interface-text-sequence-01-230489/ | 2026-10-28 | UI Processing Data Menu Text Sequence 01. 원본 0.17~0.30초 틱 한 번(→0.13초, 모노, 최고점 -1dBFS). UI 폴더 |
| quest_reward | 퀘스트 보상 지급(보상이 실제로 들어올 때 한 번) | https://pixabay.com/sound-effects/film-special-effects-success-221935/ | 2026-10-31 | Success (UpdatePelgo). 원본 뒷부분 0.885~1.985초만(두 번째 "띠-링"과 마무리), 끝 0.30초 페이드(2.12→1.10초, 모노, 최고점 -1dBFS). UI 폴더 |
| glitch_popup_open | 작은 글리치 창 열림: 퀘스트 클리어 창·심층 구역 해금 창 | https://pixabay.com/sound-effects/film-special-effects-glitch-sound-2-589408/ | 2026-10-31 | Glitch Sound 2 (asproductionmusic). 원본 0.10~1.00초, 끝 0.20초 페이드(1.57→0.90초, 모노, 최고점 -1dBFS). 예전 브리핑 글리치 원본(지금은 379466로 바뀜). 최종은 150Hz 아래를 깎은 가벼운 버전(저음 원본은 _heavy 비교본). UI 폴더 |
| glitch_popup_close | 작은 글리치 창 닫힘: 퀘스트 클리어 창·심층 구역 해금 창 | https://pixabay.com/sound-effects/film-special-effects-glitch-sound-2-589408/ | 2026-10-31 | glitch_popup_open과 같은 원본 0.10~0.80초를 거꾸로, 앞 0.01초·끝 0.15초 페이드(→0.70초, 모노, 최고점 -1dBFS). 최종은 150Hz 아래를 깎은 가벼운 버전(_heavy 비교본 있음). UI 폴더 |
| drone_scan_ping | 드론 30초 스캔 링이 퍼지기 시작할 때 | https://pixabay.com/sound-effects/film-special-effects-submarine-sonar-386154/ | 2026-10-31 | Submarine Sonar. 앞 무음 0.057초 제거, 0.9초까지만, 끝 0.35초 페이드(1.10→0.90초, 모노, 최고점 -1dBFS). World 폴더 |
| settings_slider_drag | 설정 음량 슬라이더가 방향키·스크롤 등으로 한 번 바뀔 때(짧게 한 번) | https://pixabay.com/sound-effects/film-special-effects-sci-fi-door-14782/ | 2026-10-31 | ui_scan_tick(Sci-Fi Door)을 늘린 B-179 소리(0.88초)를 B-179-1에서 앞 0~0.544초 + 끝 0.714초~를 10ms 교차 페이드로 붙여 0.70초로(모노, 최고점 -1dBFS). UI 폴더 |
| settings_slider_drag_head | 설정 음량 슬라이더를 잡고 끌기 시작할 때(시작 "탁"+첫 웅웅) | https://pixabay.com/sound-effects/film-special-effects-sci-fi-door-14782/ | 2026-11-02 | B-179 settings_slider_drag의 0~0.544초(떨림이 작은 곳의 0 교차점에서 자름, 0.544초, 모노, 최고점 -1dBFS). UI 폴더, Normalize 끔 |
| settings_slider_drag_loop | 설정 음량 슬라이더를 잡고 있는 동안 반복 | https://pixabay.com/sound-effects/film-special-effects-sci-fi-door-14782/ | 2026-11-02 | B-179 settings_slider_drag의 0.544~0.714초 "웅" 한 번(0.1696초, 7481샘플). 앞 10ms에 끝 다음 10ms를 섞어 이음새 없이 반복. UI 폴더, Normalize 끔 |
| settings_slider_drag_tail | 설정 음량 슬라이더에서 손을 뗄 때 끝 꼬리 | https://pixabay.com/sound-effects/film-special-effects-sci-fi-door-14782/ | 2026-11-02 | B-179 settings_slider_drag의 0.714초~끝(0.164초). 반복 조각 끝과 샘플이 그대로 이어짐. UI 폴더, Normalize 끔 |
| empty_slot_noise_loop | 메인 메뉴 빈 슬롯을 고르거나 마우스를 올린 동안만 TV 지직 노이즈(반복) | https://pixabay.com/sound-effects/film-special-effects-tv-static-noise-152056/ | 2026-11-02 | TV Static Noise (Universfield). 원본 10.1초부터 2.0초, 0.25초 교차 페이드로 이음새 없는 반복(15.05→2.00초, 모노, RMS -24dBFS). UI 폴더, Normalize 끔 |
| drone_priority_alert | Tab 드론 분석 창이 PRIORITY로 바뀌는 순간 경고음 한 번 | https://pixabay.com/sound-effects/film-special-effects-ui-warning-beep-515666/ | 2026-11-02 | UI Warning Beep (SoundShelfStudio). 원본 0~0.60초, 끝 0.08초 페이드(1.23→0.60초, 모노, 최고점 -1dBFS). UI 폴더 |
| drone_bubble_urgent | 드론 머리 위 말풍선의 급한 말(단순 알림, 예: 전력 부족) "삐빅" | https://pixabay.com/sound-effects/musical-ui-double-digital-beep-491835/ | 2026-11-02 | UI - double digital beep (YUSUF_SFX). 원본 0.080~0.310초, 끝 0.02초 페이드(1.23→0.23초, 모노, 최고점 -1dBFS). World 폴더 |
| drone_bubble_urgent_serious | 드론 머리 위 말풍선의 심각한 급한 말(비상·붕괴 위험·가스) 낮은 "삐빅" | https://pixabay.com/sound-effects/musical-ui-double-digital-beep-491835/ | 2026-11-02 | drone_bubble_urgent와 같은 원본·같은 자리. 두 음을 각각 7반음 낮춰 원래 박자에 다시 놓음(약 1975→1318Hz, 0.23초, 모노, 최고점 -1dBFS). World 폴더 |
| scan_mark_click | 드론 스캔 표시가 하나씩 나타날 때 작은 "찰칵"(가까운 것부터, 한 번에 몇 개만) | https://pixabay.com/sound-effects/film-special-effects-camera-click-569825/ | 2026-11-02 | camera-click (sTeVeMotion). 원본 0.088~0.188초, 끝 0.03초 페이드(0.50→0.10초, 모노, 최고점 -1dBFS). World 폴더 |
| gas_flow_loop | 가스가 있는 동안 "치익"(퍼지는 동안 0→최대, 사라지기 약 2초 전부터 작아짐, 반복) | https://pixabay.com/sound-effects/film-special-effects-gas-flow-411772/ | 2026-11-02 | Gas flow (spinopel). 원본 2.0초부터 4.0초, 0.5초 교차 페이드로 이음새 없는 반복(8.72→4.00초, 모노, 원래 크기 RMS -22.3dBFS). World 폴더, Normalize 끔 |
| unstable_block_shake_loop | 무너질 블록이 흔들리는 동안 우르르 반복 | https://pixabay.com/sound-effects/nature-earthquake-rumble-amp-cracking-379298/ | 2026-11-02 | Earthquake Rumble & Cracking (TheMediaGuy). 원본 1.7초부터 1.5초, 0.25초 교차 페이드로 이음새 없는 반복(7.11→1.50초, 모노, RMS -22dBFS). World 폴더, Normalize 끔 |
| power_on_static | 시설(충전기·보건소·정산 콘솔)에 전력이 들어올 때 짧은 정전기 "지직"(여러 개 켜져도 한 번) | https://pixabay.com/sound-effects/film-special-effects-short-electric-zap-561890/ | 2026-11-05 | Short electric zap. Pixabay 소재 ID 561890에서 작성자 biww 확인. [출처](https://pixabay.com/el/sound-effects/%CF%84%CE%B1%CE%B9%CE%BD%CE%AF%CE%B1-%CE%B5%CE%B9%CE%B4%CE%B9%CE%BA%CE%AC-%CE%B5%CF%86%CE%AD-short-electric-zap-561890/). 길이 약 0.82초, World 폴더, 음량 0.8. 파일 내용은 MP3 데이터에 .wav 확장자(Unity는 정상 import) |
