using System.Collections.Generic;
using NUnit.Framework;
using SubTerra.App.Core.Data;
using SubTerra.App.Inventory;
using SubTerra.App.Progression;
using SubTerra.App.State;
using SubTerra.Shared;
using SubTerra.Shared.Localization;
using UnityEngine;

namespace SubTerra.App.Tests.Progression
{
    /// <summary>F-F01~F-F05 구매·효과·잠금 기능 검증.</summary>
    public sealed class ProgressionServiceTests
    {
        private sealed class Catalog : IUpgradeCatalog
        {
            private readonly List<UpgradeData> upgrades;

            public Catalog(params UpgradeData[] upgrades)
            {
                this.upgrades = new List<UpgradeData>(upgrades);
            }

            public IReadOnlyList<UpgradeData> Upgrades => upgrades;

            public bool TryGetUpgrade(string upgradeId, out UpgradeData data)
            {
                for (var i = 0; i < upgrades.Count; i++)
                {
                    if (upgrades[i] != null && upgrades[i].Id == upgradeId)
                    {
                        data = upgrades[i];
                        return true;
                    }
                }

                data = null;
                return false;
            }
        }

        private sealed class Wallet : IResourceWallet
        {
            private readonly Dictionary<string, int> amounts = new Dictionary<string, int>();

            public int CanAffordCalls { get; private set; }
            public int SpendCalls { get; private set; }

            public void Set(string itemId, int quantity)
            {
                amounts[itemId] = quantity;
            }

            public int Get(string itemId)
            {
                return amounts.TryGetValue(itemId, out var quantity) ? quantity : 0;
            }

            public bool CanAfford(IReadOnlyList<ItemCostDto> costs)
            {
                CanAffordCalls++;
                if (costs == null)
                {
                    return false;
                }

                for (var i = 0; i < costs.Count; i++)
                {
                    if (costs[i].Quantity <= 0 || Get(costs[i].ItemId) < costs[i].Quantity)
                    {
                        return false;
                    }
                }

                return true;
            }

            public bool TrySpend(IReadOnlyList<ItemCostDto> costs)
            {
                SpendCalls++;
                if (!CanAffordWithoutCounting(costs))
                {
                    return false;
                }

                for (var i = 0; i < costs.Count; i++)
                {
                    amounts[costs[i].ItemId] = Get(costs[i].ItemId) - costs[i].Quantity;
                }

                return true;
            }

            private bool CanAffordWithoutCounting(IReadOnlyList<ItemCostDto> costs)
            {
                if (costs == null)
                {
                    return false;
                }

                for (var i = 0; i < costs.Count; i++)
                {
                    if (costs[i].Quantity <= 0 || Get(costs[i].ItemId) < costs[i].Quantity)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (var i = created.Count - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(created[i]);
            }

            created.Clear();
        }

        [Test]
        public void F_F01_Purchase_SpendsOnce_RaisesLevel_AndProviderReadsEffect()
        {
            var data = CreateUpgrade(DataIds.Upgrades.DrillSpeed, 2, 0.1f);
            var wallet = new Wallet();
            wallet.Set(DataIds.Minerals.Copper, 10);
            var state = new UpgradeState();
            var service = new ProgressionService(state, new Catalog(data), wallet);
            var purchaseEvents = 0;
            var saveEvents = 0;
            service.PurchaseCompleted += result =>
            {
                if (result.IsSuccess)
                {
                    purchaseEvents++;
                }
            };
            service.AutoSaveRequested += _ => saveEvents++;

            var result = service.TryPurchase(DataIds.Upgrades.DrillSpeed);

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.PreviousLevel, Is.Zero);
            Assert.That(result.CurrentLevel, Is.EqualTo(1));
            Assert.That(wallet.Get(DataIds.Minerals.Copper), Is.EqualTo(9));
            Assert.That(wallet.SpendCalls, Is.EqualTo(1));
            Assert.That(state.GetLevel(DataIds.Upgrades.DrillSpeed), Is.EqualTo(1));
            Assert.That(service.Effects.GetDrillSpeedMultiplier(), Is.EqualTo(1.1f).Within(0.0001f));
            Assert.That(purchaseEvents, Is.EqualTo(1));
            Assert.That(saveEvents, Is.EqualTo(1));
        }

        [Test]
        public void F_F02_MaximumLevel_DoesNotSpendOrRaiseSuccessEvents()
        {
            var data = CreateUpgrade(DataIds.Upgrades.DrillSpeed, 1, 0.1f);
            var wallet = new Wallet();
            wallet.Set(DataIds.Minerals.Copper, 10);
            var state = new UpgradeState();
            Assert.That(
                state.TryRestore(new[] { new UpgradeLevelState(DataIds.Upgrades.DrillSpeed, 1) }),
                Is.True);
            var service = new ProgressionService(state, new Catalog(data), wallet);
            var saveEvents = 0;
            service.AutoSaveRequested += _ => saveEvents++;

            var result = service.TryPurchase(DataIds.Upgrades.DrillSpeed);

            Assert.That(result.Status, Is.EqualTo(ProgressionPurchaseStatus.MaximumLevel));
            Assert.That(wallet.CanAffordCalls, Is.Zero);
            Assert.That(wallet.SpendCalls, Is.Zero);
            Assert.That(wallet.Get(DataIds.Minerals.Copper), Is.EqualTo(10));
            Assert.That(state.GetLevel(DataIds.Upgrades.DrillSpeed), Is.EqualTo(1));
            Assert.That(saveEvents, Is.Zero);
        }

        [Test]
        public void F_F03_MissingNextLevelCost_FailsBeforeWallet()
        {
            var data = ScriptableObject.CreateInstance<UpgradeData>();
            created.Add(data);
            data.EditorSet(
                DataIds.Upgrades.DrillSpeed,
                "Broken",
                1,
                new List<UpgradeLevelDefinition>
                {
                    new UpgradeLevelDefinition(1, 0.1f, new List<ItemCostEntry>())
                });
            var wallet = new Wallet();
            wallet.Set(DataIds.Minerals.Copper, 10);
            var state = new UpgradeState();
            var service = new ProgressionService(state, new Catalog(data), wallet);

            var result = service.TryPurchase(DataIds.Upgrades.DrillSpeed);

            Assert.That(result.Status, Is.EqualTo(ProgressionPurchaseStatus.InvalidDefinition));
            Assert.That(wallet.CanAffordCalls, Is.Zero);
            Assert.That(wallet.SpendCalls, Is.Zero);
            Assert.That(state.GetLevel(DataIds.Upgrades.DrillSpeed), Is.Zero);
        }

        [Test]
        public void F_F04_AllElevenEffects_UseCurrentLevelData_AndInvalidLevelUsesBase()
        {
            var yield = CreateYieldUpgrade();
            var upgrades = new[]
            {
                CreateUpgrade(DataIds.Upgrades.DrillSpeed, 1, 0.2f),
                CreateUpgrade(DataIds.Upgrades.DrillEfficiency, 1, 0.1f),
                CreateUpgrade(DataIds.Upgrades.MaximumEnergy, 1, 25f),
                CreateUpgrade(DataIds.Upgrades.MaximumHealth, 1, 30f),
                CreateUpgrade(DataIds.Upgrades.HealthRegeneration, 1, 0.3f),
                CreateUpgrade(DataIds.Upgrades.MaximumCargo, 1, 15f),
                yield,
                CreateUpgrade(DataIds.Upgrades.CargoGold, 1, 50f),
                CreateUpgrade(DataIds.Upgrades.DroneScan, 1, 3f),
                CreateUpgrade(DataIds.Upgrades.DroneRescue, 1, 0.2f),
                CreateUpgrade(DataIds.Upgrades.GasResistance, 1, 0.3f)
            };
            var entries = new List<UpgradeLevelState>();
            for (var i = 0; i < upgrades.Length; i++)
            {
                entries.Add(new UpgradeLevelState(upgrades[i].Id, 1));
            }

            var state = new UpgradeState();
            Assert.That(state.TryRestore(entries), Is.True);
            var provider = new UpgradeEffectProvider(state, new Catalog(upgrades));

            Assert.That(provider.GetDrillLevel(), Is.EqualTo(1));
            Assert.That(provider.GetGoldGainBonusPercent(), Is.EqualTo(50));
            Assert.That(provider.GetDrillSpeedMultiplier(), Is.EqualTo(1.2f).Within(0.0001f));
            Assert.That(provider.GetEnergyEfficiencyMultiplier(), Is.EqualTo(1f / 0.9f).Within(0.0001f));
            Assert.That(provider.GetMaximumEnergy(100), Is.EqualTo(125));
            Assert.That(provider.GetMaximumHealth(100), Is.EqualTo(130));
            Assert.That(provider.GetHealthRegenerationPerSecond(), Is.EqualTo(0.3f).Within(0.0001f));
            Assert.That(provider.GetMaximumCargoWeight(50f), Is.EqualTo(65f).Within(0.0001f));
            Assert.That(provider.GetDroneScanRadius(4f), Is.EqualTo(3f).Within(0.0001f));
            Assert.That(provider.GetDroneScanRadius(0f), Is.EqualTo(3f).Within(0.0001f));
            Assert.That(provider.GetDroneRescuePreservation(0.1f), Is.EqualTo(0.3f).Within(0.0001f));
            Assert.That(provider.GetGasResistance(), Is.EqualTo(0.3f).Within(0.0001f));
            Assert.That(provider.GetMiningYieldBonus(DataIds.Minerals.Copper), Is.EqualTo(1));
            Assert.That(provider.GetMiningYieldBonus(DataIds.Minerals.Iron), Is.Zero);
            Assert.That(provider.GetMiningYieldBonus(string.Empty), Is.Zero);

            var invalidState = new UpgradeState();
            invalidState.TryRestore(new[] { new UpgradeLevelState(DataIds.Upgrades.DrillSpeed, 99) });
            var invalidProvider = new UpgradeEffectProvider(invalidState, new Catalog(upgrades));
            Assert.That(invalidProvider.GetDrillSpeedMultiplier(), Is.EqualTo(1f));
        }

        [Test]
        public void DroneScanRadius_UsesAbsoluteZeroThreeSevenValues()
        {
            var scan = ScriptableObject.CreateInstance<UpgradeData>();
            created.Add(scan);
            scan.EditorSet(
                DataIds.Upgrades.DroneScan,
                "드론 스캔 범위",
                2,
                new List<UpgradeLevelDefinition>
                {
                    new UpgradeLevelDefinition(1, 3f, new List<ItemCostEntry>()),
                    new UpgradeLevelDefinition(2, 7f, new List<ItemCostEntry>())
                });
            var state = new UpgradeState();
            var provider = new UpgradeEffectProvider(state, new Catalog(scan));

            Assert.That(provider.GetDroneScanRadius(4f), Is.Zero);
            Assert.That(state.TryRestore(new[] { new UpgradeLevelState(DataIds.Upgrades.DroneScan, 1) }), Is.True);
            Assert.That(provider.GetDroneScanRadius(4f), Is.EqualTo(3f));
            Assert.That(state.TryRestore(new[] { new UpgradeLevelState(DataIds.Upgrades.DroneScan, 2) }), Is.True);
            Assert.That(provider.GetDroneScanRadius(4f), Is.EqualTo(7f));
        }

        [Test]
        public void F_F05_DeepZone_UnlocksAtBoundary_AndStateIsJsonSerializable()
        {
            var state = new UpgradeState();
            Assert.That(
                state.TryRestore(
                    new[]
                    {
                        new UpgradeLevelState(DataIds.Upgrades.DrillSpeed, 2),
                        new UpgradeLevelState(DataIds.Upgrades.DroneScan, 1),
                        new UpgradeLevelState(DataIds.Upgrades.GasResistance, 1)
                    }),
                Is.True);
            var service = new ProgressionService(state, new Catalog(), new Wallet());

            var before = service.GetDeepZoneAccess(18);
            state.TryRestore(new[]
            {
                new UpgradeLevelState(DataIds.Upgrades.DrillSpeed, 2),
                new UpgradeLevelState(DataIds.Upgrades.DroneScan, 2),
                new UpgradeLevelState(DataIds.Upgrades.GasResistance, 1)
            });
            var boundary = service.GetDeepZoneAccess(0);
            var unlocked = service.TryUnlockDeepZone(0);

            Assert.That(before.IsUnlocked, Is.False);
            Assert.That(before.Reason, Does.Contain("드론 스캔"));
            Assert.That(boundary.IsUnlocked, Is.True);
            Assert.That(unlocked.DidUnlockNow, Is.True);
            Assert.That(state.IsZoneUnlocked(DataIds.Zones.Deep), Is.True);

            var json = JsonUtility.ToJson(state);
            Assert.That(json, Does.Contain(DataIds.Upgrades.DrillSpeed));
            Assert.That(json, Does.Contain(DataIds.Zones.Deep));
        }

        [TestCase(1, 2, 1, "드릴 속도")]
        [TestCase(2, 1, 1, "드론 스캔 범위")]
        [TestCase(2, 2, 0, "가스 저항")]
        public void DeepZone_MissingAnyRequiredUpgrade_RemainsLocked(int drill, int scan, int gas, string reason)
        {
            var state = new UpgradeState();
            state.TryRestore(new[]
            {
                new UpgradeLevelState(DataIds.Upgrades.DrillSpeed, drill),
                new UpgradeLevelState(DataIds.Upgrades.DroneScan, scan),
                new UpgradeLevelState(DataIds.Upgrades.GasResistance, gas)
            });
            var service = new ProgressionService(state, null, null);
            var events = 0;
            service.DeepZoneAccessChanged += _ => events++;
            var result = service.TryUnlockDeepZone(18);
            Assert.That(result.IsUnlocked, Is.False);
            Assert.That(result.Reason, Does.Contain(reason));
            Assert.That(state.IsZoneUnlocked(DataIds.Zones.Deep), Is.False);
            Assert.That(events, Is.Zero);
        }

        [Test]
        public void DeepZone_AllRequiredUpgrades_UnlocksOnceWithoutObjectiveGate()
        {
            var state = new UpgradeState();
            state.TryRestore(new[]
            {
                new UpgradeLevelState(DataIds.Upgrades.DrillSpeed, 2),
                new UpgradeLevelState(DataIds.Upgrades.DroneScan, 2),
                new UpgradeLevelState(DataIds.Upgrades.GasResistance, 1)
            });
            var service = new ProgressionService(state, null, null);
            var events = 0;
            service.DeepZoneAccessChanged += _ => events++;
            Assert.That(service.TryUnlockDeepZone(0).DidUnlockNow, Is.True);
            Assert.That(service.TryUnlockDeepZone(0).DidUnlockNow, Is.False);
            Assert.That(events, Is.EqualTo(1));

            var loaded = new UpgradeState();
            loaded.TryRestoreUnlockedZones(state.UnlockedZoneIds);
            Assert.That(new ProgressionService(loaded, null, null).GetDeepZoneAccess(0).IsUnlocked, Is.True,
                "기존에 해금한 저장은 새 장비 조건으로 다시 잠그지 않는다.");
        }

        [Test]
        public void FacilityDisplayNames_OldCatalogNamesUseCurrentNamesWithoutChangingIds()
        {
            Assert.That(ItemDisplayNames.PreferDisplay(DataIds.Buildings.SettlementBasic, "정산 콘솔"), Is.EqualTo("자원 정산기"));
            Assert.That(ItemDisplayNames.PreferDisplay(DataIds.Buildings.OutpostCoreBasic, "전진기지 코어"), Is.EqualTo("전진기지"));
            Assert.That(ItemDisplayNames.NormalizeFacilityText("전진기지 코어 근처의 정산 콘솔"), Is.EqualTo("전진기지 근처의 자원 정산기"));
            Assert.That(DataIds.Buildings.SettlementBasic, Is.EqualTo("building.settlement.basic"));
            Assert.That(DataIds.Buildings.OutpostCoreBasic, Is.EqualTo("building.outpost_core.basic"));
            var previousLanguage = LocalizationService.Current;
            try
            {
                LocalizationService.SetLanguage(GameLanguage.Korean);
                var item = new SubTerra.App.UI.Building.BuildingMenuItemReadModel(
                    DataIds.Buildings.SettlementBasic, "정산 콘솔", "전진기지 코어 영역", null, 0, null);
                Assert.That(item.DisplayName, Is.EqualTo("자원 정산기"));
                Assert.That(item.Description, Is.EqualTo("들고 있는 광물을 판매해 골드를 얻습니다."));
                Assert.That(SubTerra.App.UI.Guide.GameGuideCatalog.Get("fac.settlement").Title, Is.EqualTo("자원 정산기"));
                Assert.That(SubTerra.App.UI.Guide.GameGuideCatalog.Get("fac.core").Title, Is.EqualTo("전진기지"));
            }
            finally
            {
                LocalizationService.SetLanguage(previousLanguage);
            }
        }

        [Test]
        public void MaximumEnergyAndCargoPurchase_RefreshExistingStateEventsImmediately()
        {
            var energy = CreateUpgrade(DataIds.Upgrades.MaximumEnergy, 1, 20f);
            var cargo = CreateUpgrade(DataIds.Upgrades.MaximumCargo, 1, 10f);
            var wallet = new Wallet();
            wallet.Set(DataIds.Minerals.Copper, 10);
            var upgradeState = new UpgradeState();
            var service = new ProgressionService(upgradeState, new Catalog(energy, cargo), wallet);
            var gameState = GameState.CreateNew();
            var minerals = new InMemoryMineralCatalog();
            minerals.Register(DataIds.Minerals.Copper, 1f, 1, "Copper");
            var inventory = new InventoryService(minerals, 50f, gameState);
            var synchronizer = new ProgressionDerivedStateSynchronizer(gameState, inventory);
            var energyEvents = 0;
            var inventoryEvents = 0;
            gameState.EnergyChanged += _ => energyEvents++;
            inventory.InventoryChanged += _ => inventoryEvents++;
            synchronizer.Bind(service);

            var energyResult = service.TryPurchase(DataIds.Upgrades.MaximumEnergy);
            var cargoResult = service.TryPurchase(DataIds.Upgrades.MaximumCargo);

            Assert.That(energyResult.IsSuccess, Is.True);
            Assert.That(cargoResult.IsSuccess, Is.True);
            Assert.That(gameState.Player.MaxEnergy, Is.EqualTo(120));
            Assert.That(inventory.MaxCapacity, Is.EqualTo(60f).Within(0.0001f));
            Assert.That(energyEvents, Is.EqualTo(1));
            Assert.That(inventoryEvents, Is.EqualTo(1));
            synchronizer.Dispose();
        }

        [Test]
        public void Issue211_SurfacePrefabPurchaseUpdatesVisibleLevelAndEnergyWithoutSceneChange()
        {
            var data = CreateUpgrade(DataIds.Upgrades.MaximumEnergy, 2, 20f);
            var wallet = new Wallet();
            wallet.Set(DataIds.Minerals.Copper, 10);
            var service = new ProgressionService(new UpgradeState(), new Catalog(data), wallet);
            var gameState = GameState.CreateNew();
            var inventory = new InventoryService(new InMemoryMineralCatalog(), 50f, gameState);
            using var synchronizer = new ProgressionDerivedStateSynchronizer(gameState, inventory);
            synchronizer.Bind(service);
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Prefabs/UI/SurfaceBasePanel.prefab");
            var instance = Object.Instantiate(prefab);
            try
            {
                var binder = instance.GetComponentInChildren<SubTerra.App.UI.Progression.ProgressionPanelBinder>(true);
                binder.BindTo(service);
                instance.GetComponent<SubTerra.App.UI.SurfaceBase.SurfaceBaseView>().SetUpgradeVisible(true);
                Assert.That(binder.SelectUpgrade(data.Id), Is.True);
                var node = binder.GetComponent<SubTerra.App.UI.Progression.ProgressionPanelView>().TreeView.FindNode(data.Id);
                var label = (TMPro.TMP_Text)typeof(SubTerra.App.UI.Progression.UpgradeTreeNodeView)
                    .GetField("levelLabel", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(node);
                Assert.That(label.text, Is.EqualTo("Lv.0/2"));
                binder.PurchaseSelected();
                Assert.That(service.LastPurchaseResult.IsSuccess, Is.True);
                Assert.That(label.text, Is.EqualTo("Lv.1/2"));
                Assert.That(gameState.Player.MaxEnergy, Is.EqualTo(120));
                Assert.That(wallet.Get(DataIds.Minerals.Copper), Is.EqualTo(9));
            }
            finally { Object.DestroyImmediate(instance); }
        }

        [TestCase(DataIds.Upgrades.MaximumEnergy)]
        [TestCase(DataIds.Upgrades.MaximumCargo)]
        public void PurchaseCompleted_ObservesUpdatedDerivedState_BeforeAutoSave(string upgradeId)
        {
            var data = CreateUpgrade(upgradeId, 1, 20f);
            var wallet = new Wallet();
            wallet.Set(DataIds.Minerals.Copper, 10);
            var service = new ProgressionService(new UpgradeState(), new Catalog(data), wallet);
            var gameState = GameState.CreateNew();
            var inventory = new InventoryService(new InMemoryMineralCatalog(), 50f, gameState);
            var events = new List<string>();
            var maximumAtCompletion = 0f;

            // 성공 알림 구독 순서와 관계없이 파생 상태가 먼저 확정되어야 한다.
            service.PurchaseCompleted += result =>
            {
                Assert.That(result.IsSuccess, Is.True);
                maximumAtCompletion = upgradeId == DataIds.Upgrades.MaximumEnergy
                    ? gameState.Player.MaxEnergy
                    : inventory.MaxCapacity;
                events.Add("completed");
            };
            using (var synchronizer = new ProgressionDerivedStateSynchronizer(gameState, inventory))
            {
                synchronizer.Bind(service);
                service.UpgradeChanged += _ => events.Add("changed");
                service.AutoSaveRequested += _ => events.Add("save");

                var result = service.TryPurchase(upgradeId);

                Assert.That(result.IsSuccess, Is.True);
                Assert.That(maximumAtCompletion, Is.EqualTo(
                    upgradeId == DataIds.Upgrades.MaximumEnergy ? 120f : 70f));
                Assert.That(events, Is.EqualTo(new[] { "changed", "completed", "save" }));
                Assert.That(wallet.SpendCalls, Is.EqualTo(1));
            }
        }

        [Test]
        public void Restore_InvalidEntries_IsAtomic()
        {
            var state = new UpgradeState();
            Assert.That(
                state.TryRestore(new[] { new UpgradeLevelState(DataIds.Upgrades.DrillSpeed, 1) }),
                Is.True);

            var result = state.TryRestore(
                new[]
                {
                    new UpgradeLevelState(DataIds.Upgrades.DroneScan, 1),
                    new UpgradeLevelState(DataIds.Upgrades.DroneScan, 2)
                });

            Assert.That(result, Is.False);
            Assert.That(state.GetLevel(DataIds.Upgrades.DrillSpeed), Is.EqualTo(1));
            Assert.That(state.GetLevel(DataIds.Upgrades.DroneScan), Is.Zero);
        }

        private UpgradeData CreateYieldUpgrade()
        {
            var data = ScriptableObject.CreateInstance<UpgradeData>();
            created.Add(data);
            data.EditorSet(
                DataIds.Upgrades.CargoYield,
                "채굴 수확량",
                1,
                new List<UpgradeLevelDefinition>
                {
                    new UpgradeLevelDefinition(
                        1,
                        1f,
                        new List<ItemCostEntry>
                        {
                            new ItemCostEntry(DataIds.Minerals.Copper, 10)
                        },
                        new List<MineralBonusEntry>
                        {
                            new MineralBonusEntry(DataIds.Minerals.Copper, 1)
                        })
                });
            return data;
        }

        private UpgradeData CreateUpgrade(string id, int maximumLevel, float effectPerLevel)
        {
            var levels = new List<UpgradeLevelDefinition>();
            for (var level = 1; level <= maximumLevel; level++)
            {
                levels.Add(
                    new UpgradeLevelDefinition(
                        level,
                        effectPerLevel * level,
                        new List<ItemCostEntry>
                        {
                            new ItemCostEntry(DataIds.Minerals.Copper, level)
                        }));
            }

            var data = ScriptableObject.CreateInstance<UpgradeData>();
            created.Add(data);
            data.EditorSet(id, id, maximumLevel, levels);
            return data;
        }
    }
}
