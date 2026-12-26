using SubTerra.Shared.Localization;

namespace SubTerra.App.Core.Data
{
    /// <summary>
    /// 영구 ID → 한국어 표시 이름. UI가 mineral.copper 같은 원문을 그대로 노출하지 않도록 한다.
    /// 카탈로그 DisplayName이 비어 있거나 영문일 때 폴백으로 사용한다.
    /// </summary>
    public static class ItemDisplayNames
    {
        public const string SettlementName = "자원 정산기";
        public const string OutpostName = "전진기지";

        public static string LocalizedMineral(string itemId, string koreanDisplayName) =>
            LocalizationService.Text(koreanDisplayName, LocalizedMineral(itemId));

        public static string LocalizedMineral(string itemId)
        {
            return itemId switch
            {
                DataIds.Minerals.Copper => LocalizationService.Get("quest.reward_copper"),
                DataIds.Minerals.Iron => LocalizationService.Get("quest.reward_iron"),
                DataIds.Minerals.Lithium => LocalizationService.Get("quest.reward_lithium"),
                DataIds.RareItems.EngineFuel => LocalizationService.Get("rescue.resource.item.rare.engine_fuel"),
                _ => Mineral(itemId)
            };
        }

        public static string LocalizedBuilding(string buildingId)
        {
            return buildingId switch
            {
                DataIds.Buildings.SupportBasic => LocalizationService.Get("building.support.basic.name"),
                DataIds.Buildings.LadderBasic => LocalizationService.Get("building.ladder.basic.name"),
                DataIds.Buildings.LightBasic => LocalizationService.Get("building.light.basic.name"),
                DataIds.Buildings.ChargerBasic => LocalizationService.Get("building.charger.basic.name"),
                DataIds.Buildings.ClinicBasic => LocalizationService.Get("building.clinic.basic.name"),
                DataIds.Buildings.OxygenRefillerBasic => LocalizationService.Get("building.oxygen_refiller.basic.name"),
                DataIds.Buildings.StorageBasic => LocalizationService.Get("building.storage.basic.name"),
                DataIds.Buildings.SettlementBasic => LocalizationService.Get("building.settlement.basic.name"),
                DataIds.Buildings.OutpostCoreBasic => LocalizationService.Get("building.outpost_core.basic.name"),
                DataIds.Buildings.EmergencyEscapePortal => LocalizationService.Get("building.escape_portal.emergency.name"),
                _ => Building(buildingId)
            };
        }

        public static string LocalizedUpgrade(string upgradeId, string catalogDisplayName = null)
        {
            var fallback = PreferDisplay(upgradeId, catalogDisplayName);
            // 한국어 카탈로그에 따로 지정한 이름은 유지한다.
            if (LocalizationService.Current == GameLanguage.Korean && fallback != Upgrade(upgradeId)) return fallback;
            return upgradeId switch
            {
                DataIds.Upgrades.DrillSpeed => LocalizationService.Get("upgrade.name.drill_speed", fallback),
                DataIds.Upgrades.DrillEfficiency => LocalizationService.Get("upgrade.name.drill_efficiency", fallback),
                DataIds.Upgrades.MaximumEnergy => LocalizationService.Get("upgrade.name.maximum_energy", fallback),
                DataIds.Upgrades.MaximumHealth => LocalizationService.Get("upgrade.name.maximum_health", fallback),
                DataIds.Upgrades.HealthRegeneration => LocalizationService.Get("upgrade.name.health_regeneration", fallback),
                DataIds.Upgrades.MaximumCargo => LocalizationService.Get("upgrade.name.maximum_cargo", fallback),
                DataIds.Upgrades.CargoYield => LocalizationService.Get("upgrade.name.cargo_yield", fallback),
                DataIds.Upgrades.CargoGold => LocalizationService.Get("upgrade.name.cargo_gold", fallback),
                DataIds.Upgrades.DroneScan => LocalizationService.Get("upgrade.name.drone_scan", fallback),
                DataIds.Upgrades.DroneRescue => LocalizationService.Get("upgrade.name.drone_rescue", fallback),
                DataIds.Upgrades.GasResistance => LocalizationService.Get("upgrade.name.gas_resistance", fallback),
                DataIds.Upgrades.MaximumOxygen => LocalizationService.Get("upgrade.name.maximum_oxygen", fallback),
                DataIds.Upgrades.OxygenEfficiency => LocalizationService.Get("upgrade.name.oxygen_efficiency", fallback),
                _ => fallback
            };
        }

        /// <summary>구형 카탈로그의 설명 문구도 현재 표시 명칭에 맞춘다. 영구 ID는 변경하지 않는다.</summary>
        public static string NormalizeFacilityText(string text)
        {
            return (text ?? string.Empty)
                .Replace("정산 콘솔을", SettlementName + "를")
                .Replace("정산 콘솔은", SettlementName + "는")
                .Replace("정산 콘솔과", SettlementName + "와")
                .Replace("정산 콘솔이", SettlementName + "가")
                .Replace("정산 콘솔", SettlementName)
                .Replace("전진기지 코어", OutpostName);
        }

        public static string Cost(string itemId, int quantity)
        {
            return itemId == DataIds.Currency.Gold ? quantity + "G" : Mineral(itemId) + " x" + quantity;
        }

        public static string Mineral(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return string.Empty;
            }

            switch (itemId)
            {
                case DataIds.Minerals.Copper:
                    return "구리";
                case DataIds.Minerals.Iron:
                    return "철";
                case DataIds.Minerals.Lithium:
                    return "리튬";
                case DataIds.RareItems.EngineFuel:
                    return "엔진 연료";
                default:
                    return itemId;
            }
        }

        /// <summary>인벤·판매 목록용. 희귀 품목은 희귀 라벨을 붙인다.</summary>
        public static string Inventory(string itemId)
        {
            var name = Mineral(itemId);
            return DataIds.RareItems.IsRare(itemId) ? name + " (희귀)" : name;
        }

        public static string LocalizedInventory(string itemId, string catalogDisplayName = null)
        {
            var name = LocalizedMineral(itemId);
            if ((string.IsNullOrEmpty(name) || name == itemId) && !string.IsNullOrEmpty(catalogDisplayName))
                name = catalogDisplayName;

            if (!DataIds.RareItems.IsRare(itemId)) return name;
            return name + LocalizationService.Get("inventory.ui.rare_suffix");
        }

        public static string Building(string buildingId)
        {
            if (string.IsNullOrEmpty(buildingId))
            {
                return string.Empty;
            }

            switch (buildingId)
            {
                case DataIds.Buildings.SupportBasic:
                    return "완충판";
                case DataIds.Buildings.LadderBasic:
                    return "사다리";
                case DataIds.Buildings.LightBasic:
                    return "조명";
                case DataIds.Buildings.ChargerBasic:
                    return "충전기";
                case DataIds.Buildings.ClinicBasic:
                    return "보건소";
                case DataIds.Buildings.OxygenRefillerBasic:
                    return "산소보충기";
                case DataIds.Buildings.StorageBasic:
                    return "보관함";
                case DataIds.Buildings.SettlementBasic:
                    return SettlementName;
                case DataIds.Buildings.OutpostCoreBasic:
                    return OutpostName;
                case DataIds.Buildings.EmergencyEscapePortal:
                    return "긴급 탈출 포탈";
                default:
                    return buildingId;
            }
        }

        /// <summary>
        /// 완충판·사다리는 근접 말풍선에서 제외한다. 나머지 설치 시설만 시설명을 띄운다.
        /// </summary>
        public static bool ShowsProximityName(string buildingId)
        {
            if (string.IsNullOrEmpty(buildingId))
            {
                return false;
            }

            return buildingId == DataIds.Buildings.LightBasic
                || buildingId == DataIds.Buildings.ChargerBasic
                || buildingId == DataIds.Buildings.ClinicBasic
                || buildingId == DataIds.Buildings.OxygenRefillerBasic
                || buildingId == DataIds.Buildings.StorageBasic
                || buildingId == DataIds.Buildings.SettlementBasic
                || buildingId == DataIds.Buildings.OutpostCoreBasic
                || buildingId == DataIds.Buildings.EmergencyEscapePortal;
        }

        public static string Upgrade(string upgradeId)
        {
            if (string.IsNullOrEmpty(upgradeId))
            {
                return string.Empty;
            }

            switch (upgradeId)
            {
                case DataIds.Upgrades.DrillSpeed:
                    return "드릴 속도";
                case DataIds.Upgrades.DrillEfficiency:
                    return "드릴 전력 효율";
                case DataIds.Upgrades.MaximumEnergy:
                    return "최대 전력";
                case DataIds.Upgrades.MaximumHealth:
                    return "최대 체력";
                case DataIds.Upgrades.HealthRegeneration:
                    return "초당 체력 재생";
                case DataIds.Upgrades.MaximumCargo:
                    return "최대 화물 중량";
                case DataIds.Upgrades.CargoYield:
                    return "채굴 수확량";
                case DataIds.Upgrades.CargoGold:
                    return "골드 획득";
                case DataIds.Upgrades.DroneScan:
                    return "드론 스캔 범위";
                case DataIds.Upgrades.DroneRescue:
                    return "드론 구조 보존";
                case DataIds.Upgrades.GasResistance:
                    return "가스 저항";
                case DataIds.Upgrades.MaximumOxygen:
                    return "최대 산소";
                case DataIds.Upgrades.OxygenEfficiency:
                    return "산소 소모 감소";
                default:
                    return upgradeId;
            }
        }

        /// <summary>
        /// prompt-B 33-4: 장비 업그레이드 상세 설명.
        /// 필요 재료 위에 표시해 각 장비가 무엇을 강화하는지 안내한다.
        /// </summary>
        public static string UpgradeDescription(string upgradeId)
        {
            if (upgradeId == DataIds.Upgrades.CargoGold)
                return LocalizationService.Get("upgrade.details.earn_more_gold_from_sales_settlements_gold_blocks");
            if (string.IsNullOrEmpty(upgradeId))
            {
                return string.Empty;
            }

            switch (upgradeId)
            {
                case DataIds.Upgrades.DrillSpeed:
                    return LocalizationService.Get("upgrade.details.mine_faster_higher_levels_let_you_extract_rarer");
                case DataIds.Upgrades.DrillEfficiency:
                    return LocalizationService.Get("upgrade.details.use_less_power_when_mining_explore_longer");
                case DataIds.Upgrades.MaximumEnergy:
                    return LocalizationService.Get("upgrade.details.carry_more_power_for_deeper_expeditions");
                case DataIds.Upgrades.MaximumHealth:
                    return LocalizationService.Get("upgrade.details.increase_maximum_health_survive_oxygen_depletion_gas_falls");
                case DataIds.Upgrades.HealthRegeneration:
                    return LocalizationService.Get("upgrade.details.recover_health_automatically_over_time");
                case DataIds.Upgrades.MaximumCargo:
                    return LocalizationService.Get("upgrade.details.increase_maximum_cargo_weight_you_can_carry");
                case DataIds.Upgrades.CargoYield:
                    return LocalizationService.Get("upgrade.details.gain_extra_minerals_from_copper_blocks_they_still");
                case DataIds.Upgrades.DroneScan:
                    return LocalizationService.Get("upgrade.details.increase_range_at_which_digger_bot_detects_minerals");
                case DataIds.Upgrades.DroneRescue:
                    return LocalizationService.Get("upgrade.details.keep_more_unsold_cargo_if_expedition_fails");
                case DataIds.Upgrades.GasResistance:
                    return LocalizationService.Get("upgrade.details.reduce_toxic_gas_damage_its_movement_penalty");
                case DataIds.Upgrades.MaximumOxygen:
                    return LocalizationService.Get("upgrade.details.carry_more_oxygen_stay_longer_at_greater_depths");
                case DataIds.Upgrades.OxygenEfficiency:
                    return LocalizationService.Get("upgrade.details.reduce_oxygen_use_from_depth_activity_cargo_gas");
                default:
                    return LocalizationService.Get("upgrade.details.improve_equipment_performance");
            }
        }

        /// <summary>현재 단계에서만 새로 해금되는 채취 자원을 안내한다.</summary>
        public static string UpgradeUnlockDescription(string upgradeId, int currentLevel)
        {
            return upgradeId == DataIds.Upgrades.DrillSpeed && currentLevel == 0
                ? LocalizationService.Get("upgrade.details.lv_1_unlocks_iron_mining")
                : string.Empty;
        }

        /// <summary>표시용 이름. 카탈로그 이름이 비어 있거나 ID와 같으면 한국어 폴백.</summary>
        public static string PreferDisplay(string permanentId, string catalogDisplayName)
        {
            if (permanentId == DataIds.Buildings.SettlementBasic || permanentId == DataIds.Buildings.OutpostCoreBasic)
            {
                return Building(permanentId);
            }

            if (!string.IsNullOrEmpty(catalogDisplayName)
                && catalogDisplayName != permanentId
                && catalogDisplayName.IndexOf('.') < 0)
            {
                // 영문 Copper/Iron 등도 한국어로 통일한다.
                if (catalogDisplayName == "Copper")
                {
                    return "구리";
                }

                if (catalogDisplayName == "Iron")
                {
                    return "철";
                }

                if (catalogDisplayName == "Lithium")
                {
                    return "리튬";
                }

                return catalogDisplayName;
            }

            if (permanentId != null
                && (permanentId.StartsWith("mineral.") || permanentId.StartsWith("item.")))
            {
                return Mineral(permanentId);
            }

            if (permanentId != null && permanentId.StartsWith("upgrade."))
            {
                return Upgrade(permanentId);
            }

            if (permanentId != null && permanentId.StartsWith("building."))
            {
                return Building(permanentId);
            }

            return catalogDisplayName ?? permanentId ?? string.Empty;
        }
    }
}
