using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SubTerra.App.Core.Data;
using SubTerra.App.Outpost;
using SubTerra.App.Progression;
using SubTerra.App.Run;
using SubTerra.App.Save;
using SubTerra.Shared.Localization;

namespace SubTerra.App.UI.Guide
{
    /// <summary>
    /// 게임 가이드 콘텐츠 정의. 표시 코드와 분리된 순수 데이터이며 카드 ID로만 서로를 가리킨다.
    /// 숫자(비용·대기 시간·타이머)는 게임 코드의 상수/카탈로그에서 읽어 문구를 만든다.
    /// 문구의 근거 코드는 work_process/MVP2/guide-ui/prompt-b140-result.md에 정리한다.
    /// </summary>
    public static class GameGuideCatalog
    {
        public static string FirstExploreTitle => LocalizationService.Get("guide.first.title");
        public static string FirstExploreHint => LocalizationService.Get("guide.first.hint");

        /// <summary>미니맵 단축키. ExplorationMinimap은 M 하나로 닫힘 → 가로형 → 정사각형을 순환한다.</summary>
        public const string MinimapKeys = "M";

        private static List<GuideCardDef> cards;
        private static Dictionary<string, GuideCardDef> byId;
        private static List<GuideFirstStep> firstSteps;
        private static string catalogLanguage;

        public static IReadOnlyList<GuideCardDef> All
        {
            get
            {
                Ensure();
                return cards;
            }
        }

        public static IReadOnlyList<GuideFirstStep> FirstSteps
        {
            get
            {
                Ensure();
                return firstSteps;
            }
        }

        public static bool TryGet(string id, out GuideCardDef card)
        {
            Ensure();
            card = null;
            return !string.IsNullOrEmpty(id) && byId.TryGetValue(id, out card);
        }

        public static GuideCardDef Get(string id)
        {
            return TryGet(id, out var card) ? card : null;
        }

        public static List<GuideCardDef> ForTab(GuideTabKind tab)
        {
            Ensure();
            var list = new List<GuideCardDef>();
            for (var i = 0; i < cards.Count; i++)
            {
                if (cards[i].Tab == tab)
                {
                    list.Add(cards[i]);
                }
            }

            return list;
        }

        public static string TabTitle(GuideTabKind tab)
        {
            switch (tab)
            {
                case GuideTabKind.Controls: return LocalizationService.Get("guide.tab.controls");
                case GuideTabKind.Mechanics: return LocalizationService.Get("guide.tab.mechanics");
                default: return LocalizationService.Get("guide.tab.resources");
            }
        }

        /// <summary>플레인 텍스트 요약(접근성·구형 빌더 호환용).</summary>
        public static string PlainText(GuideTabKind tab)
        {
            Ensure();
            var builder = new System.Text.StringBuilder();
            builder.Append(TabTitle(tab)).Append('\n');
            for (var i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                if (card.Tab != tab)
                {
                    continue;
                }

                builder.Append("· ").Append(card.Title);
                if (!string.IsNullOrEmpty(card.Keys))
                {
                    builder.Append(" [").Append(card.Keys).Append(']');
                }

                builder.Append(" - ").Append(card.Summary).Append('\n');
            }

            return builder.ToString();
        }

        private static void Ensure()
        {
            var language = LocalizationService.CurrentCode;
            if (cards != null && catalogLanguage == language)
            {
                return;
            }

            catalogLanguage = language;
            cards = new List<GuideCardDef>();
            Build();
            byId = new Dictionary<string, GuideCardDef>(StringComparer.Ordinal);
            for (var i = 0; i < cards.Count; i++)
            {
                byId[cards[i].Id] = cards[i];
            }
        }

        private static string N(string buildingId) => ItemDisplayNames.LocalizedBuilding(buildingId);

        private static GuideCardDef Add(GuideCardDef card)
        {
            cards.Add(card);
            return card;
        }

        private static GuideCardDef Control(string id, string title, string summary, string keys, string demo)
        {
            return Add(new GuideCardDef(id, GuideTabKind.Controls, GuideCardKind.Control, title, summary, keys, demo));
        }

        private static GuideCardDef Mechanic(string id, string title, string summary, string demo)
        {
            return Add(new GuideCardDef(id, GuideTabKind.Mechanics, GuideCardKind.Mechanic, title, summary, string.Empty, demo));
        }

        private static GuideCardDef Resource(string id, string title, string summary, string sourceId)
        {
            return Add(new GuideCardDef(id, GuideTabKind.Resources, GuideCardKind.Resource, title, summary, string.Empty, id, sourceId));
        }

        private static GuideCardDef Facility(string id, string title, string summary, string keys, string sourceId)
        {
            return Add(new GuideCardDef(id, GuideTabKind.Resources, GuideCardKind.Facility, title, summary, keys, id, sourceId));
        }

        private static string Hours(double seconds)
        {
            return (seconds / 3600d).ToString("0.##", CultureInfo.InvariantCulture) + LocalizationService.Get("guide.hours");
        }

        private static string Minutes(double seconds)
        {
            return Math.Round(seconds / 60d).ToString("0", CultureInfo.InvariantCulture) + LocalizationService.Get("guide.minutes");
        }

        private static void Build()
        {
            var charger = N(DataIds.Buildings.ChargerBasic);
            var clinic = N(DataIds.Buildings.ClinicBasic);
            var oxygenRefiller = N(DataIds.Buildings.OxygenRefillerBasic);
            var storage = N(DataIds.Buildings.StorageBasic);
            var settlement = N(DataIds.Buildings.SettlementBasic);
            var core = N(DataIds.Buildings.OutpostCoreBasic);
            var portal = N(DataIds.Buildings.EmergencyEscapePortal);
            var ladder = N(DataIds.Buildings.LadderBasic);
            var support = N(DataIds.Buildings.SupportBasic);
            var light = N(DataIds.Buildings.LightBasic);
            var cooldown = Minutes(OutpostService.FacilityUseCooldownSeconds);
            var resetHours = Hours(MineResetService.CycleDurationSeconds);
            var elevatorEnergy = SaveRuntimeController.MineElevatorEnergyCost;
            var elevatorEnergyText = elevatorEnergy > 0
                ? string.Format(LocalizationService.Get("guide.elevator.energy"), elevatorEnergy)
                : LocalizationService.Get("guide.elevator.free");

            var requirements = string.Join(" · ", DeepZoneUnlockRule.Mvp.UpgradeRequirements.Select(requirement => ItemDisplayNames.LocalizedUpgrade(requirement.UpgradeId) + " Lv." + requirement.RequiredLevel));
            var regen = ItemDisplayNames.LocalizedUpgrade(DataIds.Upgrades.HealthRegeneration);
            var rescue = ItemDisplayNames.LocalizedUpgrade(DataIds.Upgrades.DroneRescue);
            var gasResistance = ItemDisplayNames.LocalizedUpgrade(DataIds.Upgrades.GasResistance);

            // ---------------------------------------------------------------- 기본 조작
            Control("ctrl.move", LocalizationService.Get("guide.ctrl.move.title"), LocalizationService.Get("guide.ctrl.move.summary"), "A D / ← →", "move")
                .Data(LocalizationService.Get("guide.label.availability"), LocalizationService.Get("guide.ctrl.move.works_above_and_below_ground_heavy_cargo"))
                .Step(LocalizationService.Get("guide.label.move_9"), LocalizationService.Get("guide.ctrl.move.hold_a_d_or_left_right_to"))
                .Step(LocalizationService.Get("guide.label.jump"), LocalizationService.Get("guide.label.press_space_to_jump"))
                .Tip(LocalizationService.Get("guide.ctrl.move.the_movement_keys_depend_on_the_control"))
                .Link("ctrl.ladder", "ctrl.mine");

            Control("ctrl.ladder", LocalizationService.Get("guide.ctrl.ladder.title"), LocalizationService.Get("guide.ctrl.ladder.summary"), "W S / ↑ ↓", "ladder")
                .Data(LocalizationService.Get("guide.label.requirements"), LocalizationService.Get("guide.ctrl.ladder.while_touching_a_ladder_press_an_up"))
                .Step(LocalizationService.Get("guide.label.approach"), LocalizationService.Get("guide.label.move_into_the_ladder_tile"))
                .Step(LocalizationService.Get("guide.label.climb"), LocalizationService.Get("guide.label.use_w_s_or_up_down_to"))
                .Step(LocalizationService.Get("guide.label.get_off"), LocalizationService.Get("guide.label.press_space_to_jump_away"))
                .Tip(LocalizationService.Get("guide.ctrl.ladder.grabbing_a_ladder_during_a_long_fall"))
                .Link("fac.ladder");

            Control("ctrl.elevator", LocalizationService.Get("guide.ctrl.elevator.title"), LocalizationService.Get("guide.ctrl.elevator.summary"), "E", "elevator")
                .Data(LocalizationService.Get("guide.label.requirements"), LocalizationService.Get("guide.ctrl.elevator.stand_inside_the_mine_elevator_and_press"))
                .Data(LocalizationService.Get("guide.label.result"), string.Format(LocalizationService.Get("guide.ctrl.elevator.returns_you_to_the_surface_base"), elevatorEnergyText))
                .Tip(LocalizationService.Get("guide.ctrl.elevator.at_the_surface_base_select_start_expedition"))
                .Link("mech.base", "fac.elevator");

            Control("ctrl.interact", LocalizationService.Get("guide.ctrl.interact.title"), LocalizationService.Get("guide.ctrl.interact.summary"), "E", "interact")
                .Data(LocalizationService.Get("guide.label.requirements"), string.Format(LocalizationService.Get("guide.ctrl.interact.approach_a_storage_chest_charger_clinic_settlement"), storage, charger, clinic, settlement, core, portal, support))
                .Data(LocalizationService.Get("guide.label.result"), string.Format(LocalizationService.Get("guide.ctrl.interact.the_facility_opens_a_window_or_applies"), charger, clinic, settlement))
                .Tip(string.Format(LocalizationService.Get("guide.ctrl.interact.chargers_and_clinics_have_a_cooldown_it"), charger, clinic, cooldown))
                .Link("fac.storage", "fac.charger", "fac.clinic", "mech.grid");

            Control("ctrl.mine", LocalizationService.Get("guide.ctrl.mine.title"), LocalizationService.Get("guide.ctrl.mine.summary"), "MOUSE / Enter", "mine")
                .Data(LocalizationService.Get("guide.label.requirements"), LocalizationService.Get("guide.ctrl.mine.you_can_mine_adjacent_blocks_each_block"))
                .Step(LocalizationService.Get("guide.label.left_click"), LocalizationService.Get("guide.label.mine_the_selected_block"))
                .Step(LocalizationService.Get("guide.label.enter"), LocalizationService.Get("guide.ctrl.mine.mine_the_block_in_the_direction_you"))
                .Step(LocalizationService.Get("guide.label.directional_mining"), LocalizationService.Get("guide.ctrl.mine.in_directional_mode_use_wasd_or_the"))
                .Warning(LocalizationService.Get("guide.ctrl.mine.mining_stops_when_your_cargo_is_full"))
                .Tip(LocalizationService.Get("guide.ctrl.mine.clicks_on_open_windows_do_not_mine"))
                .Link("mech.cargo", "mech.power", "mech.landing");

            Control("ctrl.build", LocalizationService.Get("guide.ctrl.build.title"), LocalizationService.Get("guide.ctrl.build.summary"), "B -> C", "build")
                .Step(LocalizationService.Get("guide.label.open_build"), LocalizationService.Get("guide.ctrl.build.press_b_and_select_a_facility"))
                .Step(LocalizationService.Get("guide.label.place"), LocalizationService.Get("guide.ctrl.build.press_c_or_left_click_to_build"))
                .Step(LocalizationService.Get("guide.label.cancel"), LocalizationService.Get("guide.build.close"))
                .Data(LocalizationService.Get("guide.label.requirements"), LocalizationService.Get("guide.ctrl.build.each_facility_needs_specific_minerals_you_need"))
                .Link("fac.support", "fac.ladder", "fac.light");

            Control("ctrl.inventory", LocalizationService.Get("guide.ctrl.inventory.title"), LocalizationService.Get("guide.ctrl.inventory.summary"), "I", "inventory")
                .Data(LocalizationService.Get("guide.label.shown_here"), LocalizationService.Get("guide.ctrl.inventory.see_resource_types_quantities_and_cargo_weight"))
                .Tip(LocalizationService.Get("guide.ctrl.inventory.press_i_again_or_use_the_close"))
                .Link("mech.cargo");

            Control("ctrl.drone", LocalizationService.Get("guide.ctrl.drone.title"), LocalizationService.Get("guide.ctrl.drone.summary"), "Tab", "drone")
                .Step(LocalizationService.Get("guide.label.open_close"), LocalizationService.Get("guide.ctrl.drone.press_tab_or_click_digger_bot_in"))
                .Text(LocalizationService.Get("guide.ctrl.drone.digger_bot_checks_your_survival_gas_power"))
                .Tip(LocalizationService.Get("guide.ctrl.drone.digger_bot_keeps_analyzing_and_showing_warning"))
                .Link("mech.oxygen", "mech.gas");

            Control("ctrl.minimap", LocalizationService.Get("guide.ctrl.minimap.title"), LocalizationService.Get("guide.ctrl.minimap.summary"), MinimapKeys, "minimap")
                .Step(LocalizationService.Get("guide.label.m"), LocalizationService.Get("guide.ctrl.minimap.press_m_to_cycle_from_hidden_to"))
                .Step(LocalizationService.Get("guide.label.ctrl_m"), LocalizationService.Get("guide.ctrl.minimap.the_minimap_starts_at_50_opacity_ctrl"))
                .Data(LocalizationService.Get("guide.label.map_contents"), LocalizationService.Get("guide.ctrl.minimap.shows_blocks_mined_spaces_your_flashing_red"))
                .Tip(LocalizationService.Get("guide.ctrl.minimap.the_icons_below_the_map_identify_facilities"));

            Control("ctrl.clock", LocalizationService.Get("guide.ctrl.clock.title"), LocalizationService.Get("guide.ctrl.clock.summary"), "T", "clock")
                .Step(LocalizationService.Get("guide.label.t"), LocalizationService.Get("guide.ctrl.clock.toggle_the_clock_at_the_top_center"))
                .Data(LocalizationService.Get("guide.label.when_shown"), LocalizationService.Get("guide.ctrl.clock.shown_and_counting_down_underground_paused_at"))
                .Data(LocalizationService.Get("guide.label.result"), LocalizationService.Get("guide.ctrl.clock.at_zero_the_mine_resets_automatically_and"))
                .Link("mech.reset");

            Control("ctrl.guide", LocalizationService.Get("guide.ctrl.guide.title"), LocalizationService.Get("guide.ctrl.guide.summary"), "G", "guide")
                .Step(LocalizationService.Get("guide.label.g"), LocalizationService.Get("guide.label.press_g_to_toggle_the_guide"))
                .Step(LocalizationService.Get("guide.label.right_hand_menu"), LocalizationService.Get("guide.ctrl.guide.press_to_toggle_the_menu_and_select"))
                .Step(LocalizationService.Get("guide.label.close"), LocalizationService.Get("guide.upgrade.close"))
                .Tip(LocalizationService.Get("guide.ctrl.guide.opening_the_guide_in_the_mine_pauses"));

            // ---------------------------------------------------------------- 핵심 메커니즘
            Mechanic("mech.base", LocalizationService.Get("guide.mech.base.title"), LocalizationService.Get("guide.mech.base.summary"), "base")
                .Data(LocalizationService.Get("guide.label.available_actions"), LocalizationService.Get("guide.mech.base.start_an_expedition_sell_resources_buy_upgrades"))
                .Data(LocalizationService.Get("guide.label.deep_zone_access"), string.Format(LocalizationService.Get("guide.mech.base.meet_all_requirements_to_unlock_the_deep"), requirements))
                .Data(LocalizationService.Get("guide.label.on_arrival"), LocalizationService.Get("guide.mech.base.your_power_is_fully_recharged"))
                .Text(LocalizationService.Get("guide.mech.base.gold_from_sales_pays_for_mine_resets"))
                .Tip(LocalizationService.Get("guide.mech.base.the_mine_reset_timer_stops_at_the"))
                .Link("mech.reset", "fac.settlement");

            Mechanic("mech.health", LocalizationService.Get("guide.mech.health.title"), LocalizationService.Get("guide.mech.health.summary"), "health")
                .Data(LocalizationService.Get("guide.label.damage_sources"), LocalizationService.Get("guide.mech.health.falling_rocks_long_falls_and_prolonged_gas"))
                .Data(LocalizationService.Get("guide.label.healing"), string.Format(LocalizationService.Get("guide.mech.health.press_e_at_a_powered_clinic_cooldown"), clinic, cooldown, ItemDisplayNames.Upgrade(DataIds.Upgrades.HealthRegeneration), regen))
                .Warning(LocalizationService.Get("guide.mech.health.at_zero_health_the_expedition_fails_you"))
                .Tip(string.Format(LocalizationService.Get("guide.mech.health.the_upgrade_reduces_cargo_losses"), ItemDisplayNames.Upgrade(DataIds.Upgrades.DroneRescue), rescue))
                .Link("fac.clinic", "mech.oxygen", "mech.landing", "mech.gas");

            Mechanic("mech.power", LocalizationService.Get("guide.mech.power.title"), LocalizationService.Get("guide.mech.power.summary"), "power")
                .Data(LocalizationService.Get("guide.label.mining_power"), LocalizationService.Get("guide.mech.power.every_block_costs_power_to_mine_the"))
                .Data(LocalizationService.Get("guide.label.recharging"), string.Format(LocalizationService.Get("guide.mech.power.power_refills_at_the_surface_base_underground"), charger, cooldown))
                .Step(LocalizationService.Get("guide.label.check_the_rescue_prompt"), LocalizationService.Get("guide.mech.power.a_rescue_button_appears_above_you_at"))
                .Step(LocalizationService.Get("guide.label.return_on_foot"), LocalizationService.Get("guide.mech.power.you_can_walk_jump_and_climb_to"))
                .Step(LocalizationService.Get("guide.label.request_help"), LocalizationService.Get("guide.mech.power.use_the_button_or_press_r_to"))
                .Step(LocalizationService.Get("guide.label.confirm_rescue"), LocalizationService.Get("guide.mech.power.check_the_cost_and_choose_rescue_to"))
                .Data(LocalizationService.Get("guide.label.rescue_cost"), string.Format(LocalizationService.Get("guide.mech.power.rescue_costs_up_to_g_from_your"), EmergencyRescueService.MaximumGoldCost, EmergencyRescueService.MineralLossPercent))
                .Tip(LocalizationService.Get("guide.mech.power.walking_jumping_and_climbing_still_work_at"))
                .Link("fac.charger", "mech.cargo", "ctrl.elevator", "mech.oxygen");

            Mechanic("mech.cargo", LocalizationService.Get("guide.mech.cargo.title"), LocalizationService.Get("guide.mech.cargo.summary"), "cargo")
                .Data(LocalizationService.Get("guide.label.cargo_limit"), LocalizationService.Get("guide.mech.cargo.resources_have_different_weights_you_cannot_carry"))
                .Warning(LocalizationService.Get("guide.mech.cargo.if_there_is_no_room_mining_stops"))
                .Data(LocalizationService.Get("guide.label.heavy_cargo"), LocalizationService.Get("guide.mech.cargo.heavy_cargo_reduces_movement_speed_and_jump"))
                .Data(LocalizationService.Get("guide.label.free_up_space"), string.Format(LocalizationService.Get("guide.mech.cargo.store_resources_in_a_chest_or_sell"), storage, settlement))
                .Tip(LocalizationService.Get("guide.mech.cargo.only_carried_cargo_is_lost_on_failure"))
                .Link("fac.storage", "fac.settlement", "ctrl.inventory", "mech.oxygen", "mech.landing");

            Mechanic("mech.grid", LocalizationService.Get("guide.mech.grid.title"), LocalizationService.Get("guide.mech.grid.summary"), "grid")
                .Data(LocalizationService.Get("guide.label.power_sources"), string.Format(LocalizationService.Get("guide.mech.grid.the_elevator_and_outposts_supply_power_nearby"), core))
                .Data(LocalizationService.Get("guide.label.facilities_that_need_power"), string.Format(LocalizationService.Get("guide.mech.grid.chargers_clinics_and_settlement_terminals_work_within"), charger, clinic, settlement))
                .Tip(string.Format(LocalizationService.Get("guide.mech.grid.see_the_cctv_list_at_the_outpost"), core))
                .Link("mech.core", "fac.light");

            Mechanic("mech.core", LocalizationService.Get("building.outpost_core.basic.name"), LocalizationService.Get("guide.mech.core.summary"), "core")
                .Step(LocalizationService.Get("guide.label.open_cctv"), string.Format(LocalizationService.Get("guide.mech.core.press_e_near_the_outpost_to_open"), core))
                .Step(LocalizationService.Get("guide.label.check_the_list"), string.Format(LocalizationService.Get("guide.mech.core.the_list_shows_powered_chargers_clinics_and"), charger, clinic, settlement))
                .Step(LocalizationService.Get("guide.label.select_a_facility"), LocalizationService.Get("guide.mech.core.click_an_entry_or_use_up_down"))
                .Data(string.Format(LocalizationService.Get("guide.label.outpost_functions"), core), LocalizationService.Get("guide.mech.core.provides_power_creates_a_gas_purification_zone"))
                .Tip(string.Format(LocalizationService.Get("guide.mech.core.the_cctv_window_closes_when_you_leave"), core))
                .Link("fac.core", "mech.grid", "mech.gas");

            Mechanic("mech.oxygen", LocalizationService.Get("guide.mech.oxygen.title"), LocalizationService.Get("guide.mech.oxygen.summary"), "structure")
                .Data(LocalizationService.Get("guide.label.recovery"), LocalizationService.Get("guide.mech.oxygen.at_0_10_m_oxygen_refills_to"))
                .Data(oxygenRefiller, string.Format(LocalizationService.Get("guide.mech.oxygen.press_e_at_a_powered_oxygen_refiller"), oxygenRefiller, cooldown))
                .Data(LocalizationService.Get("guide.label.oxygen_use"), LocalizationService.Get("guide.mech.oxygen.below_10_m_oxygen_drains_faster_at"))
                .Data(LocalizationService.Get("guide.label.gas_zones"), LocalizationService.Get("guide.mech.oxygen.unpurified_gas_below_10_m_doubles_the"))
                .Data(LocalizationService.Get("guide.label.oxygen_status"), LocalizationService.Get("guide.mech.oxygen.the_hud_shows_safe_caution_or_critical"))
                .Data(LocalizationService.Get("guide.label.request_rescue"), LocalizationService.Get("guide.mech.oxygen.the_rescue_marker_appears_above_you_when"))
                .Tip(LocalizationService.Get("guide.mech.oxygen.when_climbing_with_heavy_cargo_ladders_cap"))
                .Link("fac.oxygen_refiller", "fac.ladder", "mech.power", "mech.gas");

            Mechanic("mech.landing", LocalizationService.Get("guide.mech.landing.title"), LocalizationService.Get("guide.mech.landing.summary"), "landing")
                .Data(LocalizationService.Get("guide.label.on_landing"),
                    LocalizationService.Get("guide.mech.landing.longer_falls_and_heavier_cargo_increase_fall"))
                .Tip(LocalizationService.Get("guide.mech.landing.unload_cargo_use_a_ladder_or_land"))
                .Link("fac.support", "mech.cargo");

            Mechanic("mech.gas", LocalizationService.Get("guide.mech.gas.title"), LocalizationService.Get("guide.mech.gas.summary"), "gas")
                .Data(LocalizationService.Get("guide.label.inside_gas"), LocalizationService.Get("guide.mech.gas.movement_slows_and_visibility_drops"))
                .Data(LocalizationService.Get("guide.label.oxygen_use"), LocalizationService.Get("guide.mech.gas.unpurified_gas_below_10_m_doubles_the_default_oxygen_drain_rate"))
                .Warning(LocalizationService.Get("guide.mech.gas.prolonged_exposure_causes_health_damage_or_incapacitates"))
                .Data(LocalizationService.Get("guide.label.protection"), string.Format(LocalizationService.Get("guide.mech.gas.outposts_provide_gas_purification_zones_the_upgrade"), core, ItemDisplayNames.Upgrade(DataIds.Upgrades.GasResistance), gasResistance))
                .Tip(LocalizationService.Get("guide.mech.gas.leave_as_soon_as_digger_bot_warns"))
                .Link("mech.core", "ctrl.drone", "mech.oxygen");

            var resetNow = LocalizationService.Get("mine_reset.confirm.reset.desc", "채굴한 타일 · 지하 시설 · 가스");
            var keepNow = LocalizationService.Get("mine_reset.confirm.keep.desc", "업그레이드 · 심층 해금 · 보유 광물");
            Mechanic("mech.reset", LocalizationService.Get("guide.mech.reset.title"), LocalizationService.Get("guide.mech.reset.summary"), "reset")
                .Data(LocalizationService.Get("guide.label.automatic_reset"), string.Format(LocalizationService.Get("guide.mech.reset.after_underground_a_fresh_mine_is_generated"), resetHours))
                .Data(LocalizationService.Get("guide.label.manual_reset"), string.Format(LocalizationService.Get("guide.mech.reset.choose_reset_mine_at_the_surface_base"), MineResetService.BaseFeeGold))
                .Data(LocalizationService.Get("guide.label.reset"), resetNow)
                .Data(LocalizationService.Get("guide.label.kept"), keepNow)
                .Tip(string.Format(LocalizationService.Get("guide.mech.reset.press_t_to_see_the_remaining_time"), resetHours))
                .Link("ctrl.clock", "mech.base");

            // ---------------------------------------------------------------- 자원
            Resource("res.copper", ItemDisplayNames.LocalizedMineral(DataIds.Minerals.Copper), LocalizationService.Get("guide.mineral.summary"), DataIds.Minerals.Copper)
                .Link("mech.cargo", "fac.storage");
            Resource("res.iron", ItemDisplayNames.LocalizedMineral(DataIds.Minerals.Iron), LocalizationService.Get("guide.mineral.summary"), DataIds.Minerals.Iron)
                .Link("mech.cargo", "fac.storage");
            Resource("res.lithium", ItemDisplayNames.LocalizedMineral(DataIds.Minerals.Lithium), LocalizationService.Get("guide.mineral.summary"), DataIds.Minerals.Lithium)
                .Data(LocalizationService.Get("guide.label.deep_zone"), string.Format(LocalizationService.Get("guide.lithium.unlock"), requirements))
                .Link("mech.cargo", "fac.storage");
            Resource("res.fuel", ItemDisplayNames.LocalizedMineral(DataIds.RareItems.EngineFuel), LocalizationService.Get("guide.fuel.summary"), DataIds.RareItems.EngineFuel)
                .Link("fac.storage", "fac.settlement");
            Resource("res.gold", LocalizationService.Get("guide.gold.title"), LocalizationService.Get("guide.gold.summary"), DataIds.Currency.Gold)
                .Data(LocalizationService.Get("guide.label.obtain"), LocalizationService.Get("guide.gold.obtain"))
                .Data(LocalizationService.Get("guide.label.gold_uses"), string.Format(LocalizationService.Get("guide.gold.uses"), portal))
                .Tip(LocalizationService.Get("guide.gold.tip"))
                .Link("mech.reset", "mech.power", "fac.settlement");

            // ---------------------------------------------------------------- 시설
            Facility("fac.storage", storage, LocalizationService.Get("guide.storage.summary"), "E", DataIds.Buildings.StorageBasic)
                .Step(LocalizationService.Get("guide.label.open"), LocalizationService.Get("guide.storage.open"))
                .Step(LocalizationService.Get("guide.label.transfer"), LocalizationService.Get("guide.storage.transfer"))
                .Data(LocalizationService.Get("guide.label.connection"), LocalizationService.Get("guide.storage.power"))
                .Data(LocalizationService.Get("guide.label.quantity"), LocalizationService.Get("guide.storage.quantity"))
                .Tip(LocalizationService.Get("guide.storage.tip"))
                .Data(LocalizationService.Get("guide.label.minimap"), LocalizationService.Get("guide.storage.minimap"))
                .Link("mech.cargo", "ctrl.interact");

            Facility("fac.charger", charger, LocalizationService.Get("guide.charger.summary"), "E", DataIds.Buildings.ChargerBasic)
                .Data(LocalizationService.Get("guide.label.effect"), LocalizationService.Get("guide.charger.effect"))
                .Data(LocalizationService.Get("guide.label.connection"), string.Format(LocalizationService.Get("guide.powered.range"), core))
                .Data(LocalizationService.Get("guide.label.cooldown"), string.Format(LocalizationService.Get("guide.powered.cooldown"), cooldown))
                .Data(LocalizationService.Get("guide.label.minimap"), LocalizationService.Get("guide.charger.minimap"))
                .Link("ctrl.interact", "mech.grid", "mech.power");

            Facility("fac.clinic", clinic, LocalizationService.Get("guide.clinic.summary"), "E", DataIds.Buildings.ClinicBasic)
                .Data(LocalizationService.Get("guide.label.effect"), LocalizationService.Get("guide.clinic.effect"))
                .Data(LocalizationService.Get("guide.label.connection"), string.Format(LocalizationService.Get("guide.powered.range"), core))
                .Data(LocalizationService.Get("guide.label.cooldown"), string.Format(LocalizationService.Get("guide.powered.cooldown"), cooldown))
                .Data(LocalizationService.Get("guide.label.minimap"), LocalizationService.Get("guide.clinic.minimap"))
                .Link("ctrl.interact", "mech.grid", "mech.health");

            Facility("fac.oxygen_refiller", oxygenRefiller, LocalizationService.Get("guide.oxygen_refiller.summary"), "E", DataIds.Buildings.OxygenRefillerBasic)
                .Data(LocalizationService.Get("guide.label.effect"), LocalizationService.Get("guide.oxygen_refiller.effect"))
                .Data(LocalizationService.Get("guide.label.connection"), string.Format(LocalizationService.Get("guide.powered.range"), core))
                .Data(LocalizationService.Get("guide.label.cooldown"), string.Format(LocalizationService.Get("guide.powered.cooldown"), cooldown))
                .Data(LocalizationService.Get("guide.label.minimap"), LocalizationService.Get("guide.oxygen_refiller.minimap"))
                .Link("ctrl.interact", "mech.grid", "mech.oxygen");

            Facility("fac.settlement", settlement, LocalizationService.Get("guide.settlement.summary"), "E", DataIds.Buildings.SettlementBasic)
                .Data(LocalizationService.Get("guide.label.effect"), LocalizationService.Get("guide.settlement.effect"))
                .Data(LocalizationService.Get("guide.label.connection"), string.Format(LocalizationService.Get("guide.powered.range"), core))
                .Data(LocalizationService.Get("guide.label.exceptions"), string.Format(LocalizationService.Get("guide.settlement.exceptions"), ItemDisplayNames.LocalizedMineral(DataIds.RareItems.EngineFuel)))
                .Data(LocalizationService.Get("guide.label.minimap"), LocalizationService.Get("guide.settlement.minimap"))
                .Link("ctrl.interact", "res.fuel", "mech.grid");

            Facility("fac.core", core, LocalizationService.Get("guide.core.summary"), "E", DataIds.Buildings.OutpostCoreBasic)
                .Data(LocalizationService.Get("guide.label.effect"), LocalizationService.Get("guide.core.effect"))
                .Data(LocalizationService.Get("guide.label.use"), LocalizationService.Get("guide.core.use"))
                .Data(LocalizationService.Get("guide.label.minimap"), LocalizationService.Get("guide.core.minimap"))
                .Link("mech.core", "mech.grid", "mech.gas");

            Facility("fac.ladder", ladder, LocalizationService.Get("guide.ladder.summary"), "W S", DataIds.Buildings.LadderBasic)
                .Data(LocalizationService.Get("guide.label.use"), LocalizationService.Get("guide.ladder.use"))
                .Tip(LocalizationService.Get("guide.ladder.tip"))
                .Link("ctrl.ladder", "ctrl.build", "mech.oxygen");

            Facility("fac.support", support, LocalizationService.Get("guide.support.summary"), string.Empty, DataIds.Buildings.SupportBasic)
                .Data(LocalizationService.Get("guide.label.effect"), string.Format(LocalizationService.Get("guide.support.effect"), support))
                .Data(LocalizationService.Get("guide.label.height"), string.Format(LocalizationService.Get("guide.support.height"), support))
                .Link("mech.landing", "ctrl.build");

            Facility("fac.light", light, LocalizationService.Get("guide.light.summary"), string.Empty, DataIds.Buildings.LightBasic)
                .Data(LocalizationService.Get("guide.label.effect"), LocalizationService.Get("guide.light.effect"))
                .Data(LocalizationService.Get("guide.label.minimap"), LocalizationService.Get("guide.light.minimap"))
                .Link("ctrl.build", "mech.grid");

            Facility("fac.portal", portal, LocalizationService.Get("guide.portal.summary"), "E", DataIds.Buildings.EmergencyEscapePortal)
                .Step(LocalizationService.Get("guide.label.open"), LocalizationService.Get("guide.portal.open"))
                .Step(LocalizationService.Get("guide.label.destination"), string.Format(LocalizationService.Get("guide.portal.destination"), core))
                .Step(LocalizationService.Get("guide.label.travel"), LocalizationService.Get("guide.portal.travel"))
                .Data(LocalizationService.Get("guide.label.cost"), string.Format(LocalizationService.Get("guide.portal.cost"), EmergencyEscapeService.GoldCost, Math.Round(EmergencyEscapeService.MaximumEnergyCostRatio * 100d).ToString("0", CultureInfo.InvariantCulture)))
                .Data(LocalizationService.Get("guide.label.minimap"), LocalizationService.Get("guide.portal.minimap"))
                .Link("ctrl.interact", "mech.core");

            Add(new GuideCardDef("fac.elevator", GuideTabKind.Resources, GuideCardKind.Facility, LocalizationService.Get("guide.elevator.title"), LocalizationService.Get("guide.elevator.summary"), "E", "fac.elevator"))
                .Data(LocalizationService.Get("guide.label.use"), string.Format(LocalizationService.Get("guide.elevator.use"), elevatorEnergyText))
                .Data(LocalizationService.Get("guide.label.supply"), string.Format(LocalizationService.Get("guide.elevator.supply"), charger, clinic, settlement))
                .Data(LocalizationService.Get("guide.label.minimap"), LocalizationService.Get("guide.elevator.minimap"))
                .Link("ctrl.elevator", "mech.grid");

            // ---------------------------------------------------------------- 첫 탐사 안내
            firstSteps = new List<GuideFirstStep>
            {
                new GuideFirstStep("01", LocalizationService.Get("guide.first.enter.title"), LocalizationService.Get("guide.first.enter.caption"), "first.enter", "icon.mine", "mech.base"),
                new GuideFirstStep("02", LocalizationService.Get("guide.first.mine.title"), LocalizationService.Get("guide.first.mine.caption"), "first.mine", "icon.copper", "ctrl.mine"),
                new GuideFirstStep("03", LocalizationService.Get("guide.first.status.title"), LocalizationService.Get("guide.first.status.caption"), "first.status", "icon.cargo", "mech.health"),
                new GuideFirstStep("04", LocalizationService.Get("guide.first.return.title"), LocalizationService.Get("guide.first.return.caption"), "first.return", "icon.elevator", "ctrl.elevator"),
                new GuideFirstStep("05", LocalizationService.Get("guide.first.sell.title"), LocalizationService.Get("guide.first.sell.caption"), "first.sell", "icon.sell", "mech.base")
            };
        }
    }
}
