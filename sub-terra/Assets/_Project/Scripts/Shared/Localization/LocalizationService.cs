using System;
using System.Collections.Generic;

namespace SubTerra.Shared.Localization
{
    /// <summary>
    /// 간단 키-기반 로컬라이제이션.
    /// 현재 한국어 본문을 채우고, 동일 키에 영어를 추가할 수 있도록 구조를 둔다.
    /// </summary>
    public static class LocalizationService
    {
        private static GameLanguage current = GameLanguage.Korean;
        private static readonly Dictionary<string, string> Korean = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> English = new Dictionary<string, string>(StringComparer.Ordinal);
        private static bool tablesReady;

        public static GameLanguage Current
        {
            get
            {
                EnsureTables();
                return current;
            }
        }

        public static event Action LanguageChanged;

        public static void SetLanguage(GameLanguage language)
        {
            EnsureTables();
            if (current == language)
            {
                return;
            }

            current = language;
            LanguageChanged?.Invoke();
        }

        public static void SetLanguageCode(string code)
        {
            SetLanguage(GameLanguageCodes.FromCode(code));
        }

        public static string Get(string key, string fallback = null)
        {
            EnsureTables();
            if (string.IsNullOrEmpty(key))
            {
                return fallback ?? string.Empty;
            }

            Dictionary<string, string> primary = current == GameLanguage.English ? English : Korean;
            if (primary.TryGetValue(key, out string value) && !string.IsNullOrEmpty(value))
            {
                return value;
            }

            // 영어 미번역 키는 한국어로 폴백한다.
            if (Korean.TryGetValue(key, out value) && !string.IsNullOrEmpty(value))
            {
                return value;
            }

            return fallback ?? key;
        }

        public static string FormatMasterVolume(float volume01)
        {
            int percent = (int)Math.Round(Math.Max(0f, Math.Min(1f, volume01)) * 100f);
            return Get("settings.master_volume", "마스터 음량") + ": " + percent + "%";
        }

        public static string FormatResolution(int width, int height)
        {
            return Get("settings.resolution", "해상도") + ": " + width + " x " + height;
        }

        /// <summary>해상도 드롭다운 옵션 라벨 (예: 1920 x 1080).</summary>
        public static string FormatResolutionOption(int width, int height)
        {
            return width + " x " + height;
        }

        public static string FormatLanguage(GameLanguage language)
        {
            return language == GameLanguage.English
                ? Get("settings.language.en", "English")
                : Get("settings.language.ko", "한국어");
        }

        private static void EnsureTables()
        {
            if (tablesReady)
            {
                return;
            }

            tablesReady = true;
            Add("settings.title", "설정", "Settings");
            Add("settings.master_volume", "마스터 음량", "Master Volume");
            Add("settings.resolution", "해상도", "Resolution");
            Add("settings.reduce_animation_effects", "애니메이션 연출 감소", "Reduce Animation Effects");
            Add("settings.language", "언어", "Language");
            Add("settings.language.ko", "한국어", "Korean");
            Add("settings.language.en", "English", "English");
            Add("settings.frame_rate", "프레임", "Frame Rate");
            Add("settings.frame.auto", "자동(기본값)", "Auto (Default)");
            Add("settings.frame.30", "30", "30");
            Add("settings.frame.60", "60", "60");
            Add("settings.frame.120", "120", "120");
            Add("settings.frame.144", "144", "144");
            Add("settings.frame.165", "165", "165");
            Add("settings.frame.180", "180", "180");
            Add("settings.frame.240", "240", "240");
            Add("settings.frame.unlimited", "제한없음", "Unlimited");
            Add("settings.resolution.auto", "자동(기본값)", "Auto (Default)");
            Add("settings.apply", "적용", "Apply");
            Add("settings.cancel", "취소", "Cancel");
            Add("settings.defaults", "기본값", "Defaults");
            Add("settings.bgm_volume", "배경음", "Music");
            Add("settings.sfx_volume", "효과음", "Sound Effects");
            Add("settings.bgm_hint", "배경음은 배경음 슬라이더로 조절됩니다.", "Music is adjusted with the Music slider.");
            // B-209 새 게임 전 광부 선택 화면.
            Add("miner_select.ops", "SUB-TERRA OPS", "SUB-TERRA OPS");
            Add("miner_select.title", "광부 선택", "Select Miner");
            Add("miner_select.registration", "MINER REGISTRATION", "MINER REGISTRATION");
            Add("miner_select.subtitle", "탐사를 시작할 광부를 선택하세요.", "Choose the miner who will lead the expedition.");
            Add("miner_select.male", "남자", "Male");
            Add("miner_select.female", "여자", "Female");
            Add("miner_select.hint", "광부를 선택해 주세요", "Select a miner");
            Add("miner_select.start", "탐사 시작", "Start Expedition");
            Add("miner_select.back", "돌아가기", "Back");
            Add("economy.sell.title", "광물 판매", "Sell Minerals");
            Add("economy.sell.owned", "보유 {0}", "Owned {0}");
            Add("economy.sell.unit_price", "단가 {0}G", "Unit {0}G");
            Add("economy.sell.preview", "예상 골드 +{0}", "Preview +{0}G");
            Add("economy.sell.selected", "선택 판매", "Sell Selected");
            Add("economy.sell.all", "전체 판매 · +{0}G", "Sell All · +{0}G");
            Add("economy.sell.empty", "판매할 광물이 없습니다. 탐사 후 귀환하세요.", "No minerals to sell. Return from exploration.");
            Add("economy.sell.denied", "Surface Base에서만 판매할 수 있습니다.", "Sell only at Surface Base.");
            Add("economy.sell.qty_max", "최대", "Max");
            Add("economy.sell.partial", "부분 판매: {0}/{1} 성공 · +{2}G", "Partial sell: {0}/{1} ok · +{2}G");
            Add("economy.sell.all_ok", "{0}종 판매 · +{1}G", "Sold {0} kinds · +{1}G");
            Add("economy.sell.credits", "골드 {0}", "Credits {0}");
            Add("mine_reset.button", "새 광산 초기화 ({0}G)", "New Mine ({0}G)");
            Add("mine_reset.confirm.title", "새 광산 구역", "New Mine Area");
            Add(
                "mine_reset.confirm.desc",
                "기존 광산을 초기화하고 새로운 구역을 생성합니다.",
                "Resets the current mine and generates a new area.");
            Add("mine_reset.confirm.cost", "{0:N0} G", "{0:N0} G");
            Add("mine_reset.confirm.balance", "보유 {0:N0} G → 이용 후 {1:N0} G", "Owned {0:N0} G → After {1:N0} G");
            Add("mine_reset.confirm.shortage", "보유 {0:N0} G · {1:N0} G 부족", "Owned {0:N0} G · {1:N0} G short");
            Add("mine_reset.confirm.reset.title", "초기화", "Reset");
            Add(
                "mine_reset.confirm.reset.desc",
                "채굴한 타일 · 지하 시설 · 가스",
                "Mined tiles · Facilities · Gas");
            Add("mine_reset.confirm.keep.title", "유지", "Kept");
            Add(
                "mine_reset.confirm.keep.desc",
                "업그레이드 · 심층 해금 · 보유 광물",
                "Upgrades · Deep access · Minerals");
            Add("mine_reset.confirm.timer.title", "탐사 시간", "Timer");
            Add("mine_reset.confirm.timer.desc", "{0}시간으로 다시 시작", "Restarts at {0} hours");
            Add("mine_reset.confirm.create", "새 광산 생성 · {0:N0} G", "Create New Mine · {0:N0} G");
            Add("mine_reset.confirm.no", "취소", "Cancel");
            Add("mine_reset.success", "새 광산이 배치되었습니다. 이용료 {0}G.", "New mine laid out. Fee {0}G.");
            Add("mine_reset.fail.gold", "골드가 부족합니다. {0}G 필요 (보유 {1}G).", "Not enough gold. Need {0}G (have {1}G).");
            Add("mine_reset.fail.busy", "지금은 새 광산을 열 수 없습니다.", "Cannot open a new mine right now.");
            Add("mine_reset.fail.surface", "지상 기지에서만 새 광산을 열 수 있습니다.", "New mines can only be opened at Surface Base.");
            Add("mine_reset.clock.label", "광산 초기화까지", "Mine Reset In");
            Add("guide.build.close", "B 또는 ESC로 창을 닫으면 선택이 취소됩니다.",
                "Press B or Esc to close Build and clear the selection.");
            Add("guide.upgrade.close", "ESC 또는 오른쪽 위 X 버튼으로 닫습니다.",
                "Press Esc or use the X button in the upper right.");
            Add("dialogue.drone.oxygen.warning", "산소가 부족합니다. 위로 올라가거나 긴급 탈출(구출 요청)을 쓰세요.",
                "Low oxygen. Climb higher or select Request Rescue.");
            // 드론 분석 창(추천 행동·근거 줄).
            Add("drone.action.prefix", "AI 추천 // ", "AI Recommends // ");
            Add("drone.action.return_to_base", "기지로 귀환", "Return to base");
            Add("drone.action.install_support", "완충판 설치", "Install cushion plate");
            Add("drone.action.leave_gas_zone", "가스 구역 이탈", "Leave gas zone");
            Add("drone.action.mine_nearby_mineral", "인근 광물 채굴", "Mine nearby mineral");
            Add("drone.action.build_outpost", "전진기지 설치", "Build outpost");
            Add("drone.action.recharge", "충전", "Recharge");
            Add("drone.action.continue_descending", "하강 계속", "Keep descending");
            Add("drone.reason.empty", "추가 위험 근거 없음", "No additional risk factors");
            Add("drone.reason.integrity", "무결성 {0}", "Integrity {0}");
            Add("drone.reason.gas_risk", "가스 위험 {0}", "Gas risk {0}");
            Add("drone.reason.structural", "주변을 살피고 안전한 쪽으로 이동하세요.", "Check your surroundings and move to safety.");
            Add("drone.reason.energy", "현재 전력 {0}, 귀환 예상 {1}", "Power {0}, estimated return cost {1}");
            Add("drone.reason.energy_no_path", "현재 전력 {0}, 귀환 예상 {1}, 귀환 경로 없음",
                "Power {0}, estimated return cost {1}, no return path");
            Add("drone.reason.base_nearby", "가장 가까운 기지 {0}m", "Nearest base {0}m");
            Add("drone.reason.valuable_cargo", "미정산 가치 {0}", "Unsettled value {0}");
            Add("drone.reason.inventory_full", "화물 {0}/{1}", "Cargo {0}/{1}");
            Add("drone.reason.rare_signal", "희귀 신호 / 엔진 연료 후보", "Rare signal / engine fuel candidate");
            Add("drone.reason.nearby_mineral", "인근 광물 {0}", "Nearby mineral {0}");
            Add("drone.reason.outpost_gap", "심도 {0}, 기지 거리 {1}m", "Depth {0}, base distance {1}m");
            Add("drone.reason.no_return_path", "현재 귀환 경로를 사용할 수 없습니다.", "The return path is currently unavailable.");
            Add("drone.reason.context_incomplete", "핵심 안전 상태가 불완전해 추가 탐사를 보류합니다.",
                "Key safety data is incomplete, so further exploration is on hold.");
            Add("drone.reason.depth", "현재 심도 {0}", "Current depth {0}");
            Add("drone.reason.no_immediate_risk", "확인된 즉시 위험 없음", "No immediate risk detected");
            Add("drone.reason.context_unavailable", "드론 상태를 확인할 수 없어 추가 탐사를 보류합니다.",
                "Drone status is unavailable, so further exploration is on hold.");
            Add("mine_reset.timed.title", "탐사 시간 종료", "Exploration Time Over");
            Add(
                "mine_reset.timed.highlight",
                "새로운 광산 구역이 생성되었습니다.",
                "A new mine area has been generated.");
            // {0}은 MineResetService.CycleDurationSeconds에서 계산한 시간 수다.
            Add(
                "mine_reset.timed.body.mine",
                "탐사 시간 {0}시간이 만료되어 지상 기지로 이동했습니다.\n채굴한 타일과 설치한 지하 시설이 초기화되었습니다.",
                "The {0}-hour exploration time expired and you were moved to Surface Base.\nMined tiles and placed underground facilities were reset.");
            Add(
                "mine_reset.timed.body.surface",
                "탐사 시간 {0}시간이 만료되어 광산이 초기화되었습니다.\n채굴한 타일과 설치한 지하 시설이 초기화되었습니다.",
                "The {0}-hour exploration time expired and the mine was reset.\nMined tiles and placed underground facilities were reset.");
            // {0}은 다음 유료 초기화 비용(G)이다.
            Add(
                "mine_reset.timed.footer",
                "다음 유료 초기화 비용: {0:N0} G",
                "Next paid reset cost: {0:N0} G");
            Add("mine_reset.timed.ok", "확인", "OK");
        }

        public static string FormatFrameRateOption(int optionIndex)
        {
            switch (optionIndex)
            {
                case 1:
                    return Get("settings.frame.30", "30");
                case 2:
                    return Get("settings.frame.60", "60");
                case 3:
                    return Get("settings.frame.120", "120");
                case 4:
                    return Get("settings.frame.144", "144");
                case 5:
                    return Get("settings.frame.165", "165");
                case 6:
                    return Get("settings.frame.180", "180");
                case 7:
                    return Get("settings.frame.240", "240");
                case 8:
                    return Get("settings.frame.unlimited", "제한없음");
                default:
                    return Get("settings.frame.auto", "자동(기본값)");
            }
        }

        private static void Add(string key, string ko, string en)
        {
            Korean[key] = ko;
            English[key] = en;
        }
    }
}
