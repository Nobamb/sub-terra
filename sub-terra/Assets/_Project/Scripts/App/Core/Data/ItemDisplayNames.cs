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
                DataIds.Buildings.StorageBasic => LocalizationService.Get("building.storage.basic.name"),
                DataIds.Buildings.SettlementBasic => LocalizationService.Get("building.settlement.basic.name"),
                DataIds.Buildings.OutpostCoreBasic => LocalizationService.Get("building.outpost_core.basic.name"),
                DataIds.Buildings.EmergencyEscapePortal => LocalizationService.Get("building.escape_portal.emergency.name"),
                _ => Building(buildingId)
            };
        }

        public static string LocalizedUpgrade(string upgradeId, string catalogDisplayName = null)
        {
            if (LocalizationService.Current != GameLanguage.English) return PreferDisplay(upgradeId, catalogDisplayName);
            return upgradeId switch
            {
                DataIds.Upgrades.DrillSpeed => "Drill Speed",
                DataIds.Upgrades.DrillEfficiency => "Drill Efficiency",
                DataIds.Upgrades.MaximumEnergy => "Max Power",
                DataIds.Upgrades.MaximumHealth => "Max Health",
                DataIds.Upgrades.HealthRegeneration => "Health Regeneration",
                DataIds.Upgrades.MaximumCargo => "Cargo Capacity",
                DataIds.Upgrades.CargoYield => "Mining Yield",
                DataIds.Upgrades.CargoGold => "Gold Yield",
                DataIds.Upgrades.DroneScan => "Drone Scan",
                DataIds.Upgrades.DroneRescue => "Drone Rescue",
                DataIds.Upgrades.GasResistance => "Gas Resistance",
                DataIds.Upgrades.MaximumOxygen => "Max Oxygen",
                DataIds.Upgrades.OxygenEfficiency => "Oxygen Efficiency",
                _ => PreferDisplay(upgradeId, catalogDisplayName)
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
            return name + LocalizationService.Text(" (희귀)", " (Rare)");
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
                return LocalizationService.Text("광물 판매·정산과 골드 블록 채굴로 받는 골드가 늘어납니다. 퀘스트 보상에는 적용되지 않습니다.",
                    "Earn more gold from sales, settlements and gold blocks. Quest rewards stay the same.");
            if (string.IsNullOrEmpty(upgradeId))
            {
                return string.Empty;
            }

            switch (upgradeId)
            {
                case DataIds.Upgrades.DrillSpeed:
                    return LocalizationService.Text("채굴에 걸리는 시간을 줄여 같은 구간을 더 빠르게 뚫습니다. 레벨이 오를수록 더 희귀한 자원을 채취할 수 있습니다.",
                        "Mine faster. Higher levels let you extract rarer resources.");
                case DataIds.Upgrades.DrillEfficiency:
                    return LocalizationService.Text("채굴 시 소모되는 전력을 줄여 더 오래 탐사할 수 있습니다.",
                        "Use less power when mining to explore longer.");
                case DataIds.Upgrades.MaximumEnergy:
                    return LocalizationService.Text("휴대 가능한 최대 전력량을 늘려 심층 탐사를 안정적으로 유지합니다.",
                        "Carry more power for deeper expeditions.");
                case DataIds.Upgrades.MaximumHealth:
                    return LocalizationService.Text("최대 체력을 늘려 산소 고갈·가스·낙하 피해를 더 오래 버팁니다.",
                        "Increase maximum health to survive oxygen depletion, gas and falls longer.");
                case DataIds.Upgrades.HealthRegeneration:
                    return LocalizationService.Text("시간이 지날수록 체력을 자동으로 회복합니다.",
                        "Recover health automatically over time.");
                case DataIds.Upgrades.MaximumCargo:
                    return LocalizationService.Text("한 번에 운반할 수 있는 화물 중량 한도를 늘립니다.",
                        "Increase the maximum cargo weight you can carry.");
                case DataIds.Upgrades.CargoYield:
                    return LocalizationService.Text("구리 칸을 캘 때 추가로 얻는 광물 수입니다. 추가분도 화물 무게에 포함됩니다.",
                        "Gain extra minerals from copper blocks. They still count toward cargo weight.");
                case DataIds.Upgrades.DroneScan:
                    return LocalizationService.Text("Digger-Bot이 주변 광물·위험을 감지하는 범위를 확장합니다.",
                        "Increase the range at which Digger-Bot detects minerals and hazards.");
                case DataIds.Upgrades.DroneRescue:
                    return LocalizationService.Text("탐사 실패 시 미정산 화물 손실을 줄이는 구조 보존 성능을 강화합니다.",
                        "Keep more unsold cargo if an expedition fails.");
                case DataIds.Upgrades.GasResistance:
                    return LocalizationService.Text("독성 가스 노출 피해와 이동 페널티를 줄여 위험 지대를 견딥니다.",
                        "Reduce toxic gas damage and its movement penalty.");
                case DataIds.Upgrades.MaximumOxygen:
                    return LocalizationService.Text("휴대 가능한 최대 산소량을 늘려 더 깊은 곳까지 오래 머뭅니다.",
                        "Carry more oxygen to stay longer at greater depths.");
                case DataIds.Upgrades.OxygenEfficiency:
                    return LocalizationService.Text("깊이·행동·화물·가스가 반영된 산소 소모를 일정 비율 줄입니다. 깊을수록 소모는 여전히 커집니다.",
                        "Reduce oxygen use from depth, activity, cargo and gas. Deeper areas still use more oxygen.");
                default:
                    return LocalizationService.Text("장비 성능을 한 단계 강화합니다.",
                        "Improve equipment performance.");
            }
        }

        /// <summary>현재 단계에서만 새로 해금되는 채취 자원을 안내한다.</summary>
        public static string UpgradeUnlockDescription(string upgradeId, int currentLevel)
        {
            return upgradeId == DataIds.Upgrades.DrillSpeed && currentLevel == 0
                ? LocalizationService.Text("Lv.1 업그레이드 시 철을 채취할 수 있습니다.", "Lv.1 unlocks iron mining.")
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
