using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SubTerra.App.Core;
using SubTerra.App.Core.Data;
using SubTerra.App.Editor.DataValidation;
using SubTerra.App.Integration;
using SubTerra.App.Inventory;
using SubTerra.App.Outpost;
using SubTerra.App.Save;
using SubTerra.App.State;
using SubTerra.App.Tutorial;
using SubTerra.App.UI.Building;
using SubTerra.App.UI.Guide;
using SubTerra.App.UI.Outpost;
using SubTerra.Gameplay.Building;
using SubTerra.Shared;
using SubTerra.Shared.Localization;
using UnityEditor;
using UnityEngine;

namespace SubTerra.App.Tests
{
    /// <summary>B-229(#530) 산소보충기: 데이터·건설창 순서, 전력 연결 사용, 퀘스트 19개, 예전 세이브, 가이드.</summary>
    public sealed class PromptB229OxygenRefillerTests
    {
        private const string Id = DataIds.Buildings.OxygenRefillerBasic;

        // ── 데이터·건설창 ──

        [Test]
        public void Catalog_PlacesRefillerBetweenClinicAndStorage_ForThreeCopper()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<GameDataCatalog>("Assets/_Project/Data/Catalog/GameDataCatalog.asset");
            var ids = catalog.Buildings.Select(b => b.Id).ToList();
            AssertBetween(ids);

            Assert.That(catalog.TryGetBuilding(Id, out var data), Is.True);
            Assert.That(data.BuildCosts.Select(c => (c.ItemId, c.Quantity)), Is.EqualTo(new[] { (DataIds.Minerals.Copper, 3) }));
            Assert.That(catalog.TryGetBuilding(DataIds.Buildings.ClinicBasic, out var clinic), Is.True);
            Assert.That(data.PowerDraw, Is.EqualTo(clinic.PowerDraw));
            Assert.That(AssetDatabase.GetAssetPath(data.Icon), Is.EqualTo(PromptB229OxygenRefillerBuilder.ArtworkPath));
            Assert.That(AssetDatabase.GetAssetPath(data.RuntimePrefab), Is.EqualTo(PromptB229OxygenRefillerBuilder.PrefabPath));

            var placement = AssetDatabase.LoadAssetAtPath<BuildingPlacementDefinition>(PromptB229OxygenRefillerBuilder.PlacementPath);
            Assert.That(placement.BuildingId, Is.EqualTo(Id));
            Assert.That(placement.Footprint, Is.EqualTo(new Vector2Int(2, 2)));
            Assert.That(ItemDisplayNames.LocalizedBuilding(Id), Is.EqualTo("산소보충기"));
        }

        [Test]
        public void BuildingMenu_RailAndList_KeepOrder_WithoutOverlap()
        {
            var menu = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/BuildingMenu.prefab");
            var view = new SerializedObject(menu.GetComponent<BuildingMenuView>());
            var entries = References<BuildingMenuEntryVisual>(view.FindProperty("entries"));
            var rows = References<BuildingMenuCatalogRowView>(view.FindProperty("catalogRows"));
            Assert.That(entries.Count, Is.EqualTo(10));
            AssertBetween(entries.Select(e => e.BuildingId).ToList());
            Assert.That(rows.Select(r => r.BuildingId), Is.EqualTo(entries.Select(e => e.BuildingId)));
            Assert.That(view.FindProperty("railHolograms").arraySize, Is.EqualTo(entries.Count));
            Assert.That(menu.GetComponent<BuildingMenuView>().HasBuildingModeReferences(), Is.True);

            for (var i = 1; i < entries.Count; i++)
            {
                var above = (RectTransform)entries[i - 1].transform;
                var below = (RectTransform)entries[i].transform;
                Assert.That(above.anchoredPosition.y - above.sizeDelta.y, Is.GreaterThanOrEqualTo(below.anchoredPosition.y), entries[i].BuildingId);
                Assert.That(rows[i].transform.GetSiblingIndex(), Is.EqualTo(rows[i - 1].transform.GetSiblingIndex() + 1));
            }

            var last = (RectTransform)entries[entries.Count - 1].transform;
            var rail = (RectTransform)last.parent;
            var expand = (RectTransform)rail.Find("ExpandButton");
            Assert.That(last.anchoredPosition.y - last.sizeDelta.y, Is.GreaterThan(expand.anchoredPosition.y));
            Assert.That(rail.sizeDelta.y, Is.GreaterThanOrEqualTo(-expand.anchoredPosition.y + expand.sizeDelta.y));
            Assert.That(BuildingMenuDisplayFormatter.RequiresOutpostArea(Id), Is.True);
        }

        // ── 사용 ──

        [Test]
        public void Disconnected_RefusesWithSharedPowerMessage_AndKeepsOxygen()
        {
            var oxygen = new FakeOxygen(20f);
            var service = CreateService(oxygen);
            service.ApplyRuntimeStatus(Status(false));

            Assert.That(service.TryGetPowerDisconnectedInteractionMessage(out var message), Is.True);
            Assert.That(message, Does.StartWith("산소보충기 사용불가, 전력망 미연결"));
            Assert.That(service.TryRefillOxygen().Status, Is.EqualTo(OutpostOperationStatus.FacilityUnavailable));
            Assert.That(oxygen.OxygenRemaining, Is.EqualTo(20f));
        }

        [Test]
        public void Connected_RefillsToMaximum_ThenWaitsFiveMinutes()
        {
            var oxygen = new FakeOxygen(20f);
            var service = CreateService(oxygen);
            service.ApplyRuntimeStatus(Status(true));

            var result = service.TryRefillOxygen();
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Kind, Is.EqualTo(OutpostOperationKind.RefillOxygen));
            Assert.That(result.Message, Is.EqualTo("산소 보충이 완료되었습니다."));
            Assert.That(oxygen.OxygenRemaining, Is.EqualTo(oxygen.OxygenMaximum));

            oxygen.OxygenRemaining = 10f;
            Assert.That(service.TryRefillOxygen().IsSuccess, Is.False);
            Assert.That(oxygen.OxygenRemaining, Is.EqualTo(10f));
            Assert.That(service.TryGetFacilityCooldownMessage(out var wait), Is.True);
            Assert.That(wait, Is.EqualTo(OutpostService.FormatFacilityCooldownMessage(Id, OutpostService.FacilityUseCooldownSeconds)));
            Assert.That(wait, Does.Contain("산소보충기").And.Not.Contain("충전기 "));
        }

        [Test]
        public void MissingOxygenState_FailsWithoutStartingCooldown()
        {
            var service = CreateService(null);
            service.ApplyRuntimeStatus(Status(true));
            Assert.That(service.TryRefillOxygen().Status, Is.EqualTo(OutpostOperationStatus.DependencyMissing));
            Assert.That(service.TryGetFacilityCooldownMessage(out _), Is.False);
        }

        [Test]
        public void SharedFacilityLists_IncludeRefiller()
        {
            Assert.That(ItemDisplayNames.ShowsProximityName(Id), Is.True);
            Assert.That(MinimapFacilityRegistry.Classify(Id), Is.EqualTo(MinimapFacilityKind.OxygenRefiller));
            Assert.That(ExplorationMinimap.LegendKinds, Does.Contain(MinimapFacilityKind.OxygenRefiller));
            Assert.That(FacilityServicePopupTimeline.IsServiceMode(OutpostPanelMode.OxygenRefiller), Is.True);
            var panel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/OutpostPanel.prefab");
            var popup = new SerializedObject(panel.GetComponentInChildren<FacilityServicePopupView>(true));
            Assert.That(popup.FindProperty("oxygenSprite").objectReferenceValue, Is.Not.Null);
            Assert.That(popup.FindProperty("oxygenFillSprite").objectReferenceValue, Is.Not.Null);
        }

        // ── 퀘스트 ──

        [Test]
        public void Quest_SitsBetweenHealAndDeepZone()
        {
            Assert.That(DemoObjectiveIds.Ordered.Length, Is.EqualTo(19));
            Assert.That(DemoObjectiveCatalog.All.Select(d => d.Id), Is.EqualTo(DemoObjectiveIds.Ordered));
            var index = DemoObjectiveCatalog.IndexOf(DemoObjectiveIds.OxygenNearOutpost);
            Assert.That(DemoObjectiveIds.Ordered[index - 1], Is.EqualTo(DemoObjectiveIds.HealNearOutpost));
            Assert.That(DemoObjectiveIds.Ordered[index + 1], Is.EqualTo(DemoObjectiveIds.UnlockDeepZone));
            Assert.That(DemoObjectiveCatalog.GetRequired(DemoObjectiveIds.OxygenNearOutpost).Title, Is.EqualTo("전진기지에서의 호흡"));
        }

        [Test]
        public void Quest_NeedsRefillerNearCore_AndRealUse()
        {
            var director = new DemoObjectiveDirector();
            director.BindGameState(GameState.CreateNew());
            director.RestoreFromProgress(new ProgressState(10, false, DemoObjectiveIds.InstallOutpostCore));
            director.OnGameplayEvent(Placed(DataIds.Buildings.OutpostCoreBasic, 0));
            director.HandleSignal(DemoProgressSignal.ChargedNearOutpost);
            director.HandleSignal(DemoProgressSignal.HealedNearOutpost);
            Assert.That(director.CurrentObjectiveId, Is.EqualTo(DemoObjectiveIds.OxygenNearOutpost));

            director.OnOutpostOperationCompleted(Refilled());
            director.OnGameplayEvent(Placed(Id, 11));
            director.OnOutpostOperationCompleted(Refilled());
            Assert.That(director.CurrentObjectiveId, Is.EqualTo(DemoObjectiveIds.OxygenNearOutpost), "먼 곳 설치는 인정하지 않는다");
            Assert.That(director.IsQuestFacilityPlaced, Is.False);

            director.OnGameplayEvent(Placed(Id, 10));
            Assert.That(director.IsQuestFacilityPlaced, Is.True);
            Assert.That(director.CurrentObjectiveId, Is.EqualTo(DemoObjectiveIds.OxygenNearOutpost), "설치만으로 끝나지 않는다");
            director.OnOutpostOperationCompleted(Refilled());
            Assert.That(director.CurrentObjectiveId, Is.EqualTo(DemoObjectiveIds.UnlockDeepZone));
        }

        [TestCase(DemoObjectiveIds.ChargeNearOutpost, 11, 11)]
        [TestCase(DemoObjectiveIds.HealNearOutpost, 12, 12)]
        [TestCase(DemoObjectiveIds.UnlockDeepZone, 13, 14)]
        [TestCase(DemoObjectiveIds.EmergencyEscapeReturn, 17, 18)]
        public void Version6Save_KeepsCurrentQuest_AndSettledRewards(string objectiveId, int completed, int expected)
        {
            var data = Version6Save(objectiveId, completed, false);
            Assert.That(new SaveMigrationService().TryMigrate(data), Is.EqualTo(SaveMigrationStatus.Migrated));
            Assert.That(data.progress.completedObjectives, Is.EqualTo(expected));
            Assert.That(data.progress.questRewardSettledCount, Is.EqualTo(expected), "지난 보상을 다시 주지 않는다");

            var engine = new DemoObjectiveTransitionEngine();
            engine.Restore(data.progress.currentObjectiveId, data.progress.completedObjectives);
            Assert.That(engine.CurrentObjectiveId, Is.EqualTo(objectiveId));
            Assert.That(engine.CompletedCount, Is.EqualTo(expected));
        }

        [Test]
        public void Version6Save_FinishedDemo_StaysFinished()
        {
            var data = Version6Save(DemoObjectiveIds.DemoEnd, 18, true);
            Assert.That(new SaveMigrationService().TryMigrate(data), Is.EqualTo(SaveMigrationStatus.Migrated));
            Assert.That(data.progress.isDemoComplete, Is.True);
            Assert.That(data.progress.completedObjectives, Is.EqualTo(DemoObjectiveIds.RequiredCount));
            Assert.That(data.progress.questRewardSettledCount, Is.EqualTo(DemoObjectiveIds.RequiredCount));
        }

        // ── 가이드·안내 ──

        [Test]
        public void Guide_OxygenCardLinksToRefillerCard_WithGenderVideoPaths()
        {
            var oxygen = GameGuideCatalog.Get("mech.oxygen");
            Assert.That(oxygen.Related, Does.Contain("fac.oxygen_refiller"));
            Assert.That(GuideDetailBuilder.ToPlainText(GuideDetailBuilder.Build(oxygen, null)), Does.Contain("산소보충기에서 E"));

            var cards = GameGuideCatalog.ForTab(GuideTabKind.Resources).Select(c => c.Id).ToList();
            Assert.That(cards.IndexOf("fac.oxygen_refiller"), Is.EqualTo(cards.IndexOf("fac.clinic") + 1));
            Assert.That(GuideVideoPolicy.MaleRelativePath("fac.oxygen_refiller"), Is.EqualTo("Video/guide-fac-oxygen_refiller.mp4"));
            Assert.That(GuideVideoPolicy.FemaleRelativePath("fac.oxygen_refiller"), Is.EqualTo("Video/guide-fac-oxygen_refiller-female.mp4"));
            Assert.That(GuideSprites.SceneKeyFor(Id), Is.EqualTo("fac.oxygen_refiller"));
        }

        [Test]
        public void TutorialHint_HighlightsRefillerUntilPlaced()
        {
            Assert.That(TutorialHintCatalog.TryGet(DemoObjectiveIds.OxygenNearOutpost, out var hint), Is.True);
            Assert.That(TutorialHintCatalog.ResolveHighlight(hint, TutorialHintState.BuildMenuOpen), Is.EqualTo(Id));
            Assert.That(TutorialHintCatalog.ResolveHighlight(hint, TutorialHintState.FacilityReady), Is.Empty);
        }

        [TestCase("ko")]
        [TestCase("en")]
        public void NewLanguageKeys_ExistInBothLanguages(string language)
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Resources/Localization/" + language + ".json").text;
            foreach (var key in new[]
                     {
                         "building.oxygen_refiller.basic.name", "building.oxygen_refiller.basic.description",
                         "facility.oxygen.success", "facility.oxygen.already_full", "facility.oxygen.unavailable",
                         "facility.service.oxygen_refiller_description", "guide.oxygen_refiller.summary",
                         "guide.oxygen_refiller.effect", "guide.oxygen_refiller.minimap",
                         "guide.mech.oxygen.press_e_at_a_powered_oxygen_refiller",
                         "demo.quest.oxygen_near_outpost.title", "demo.quest.oxygen_near_outpost.description",
                         "demo.quest.oxygen_near_outpost.hint"
                     })
            {
                Assert.That(json, Does.Contain("\"key\":\"" + key + "\""), key);
            }
        }

        /// <summary>동적 글꼴에 저장되지 않은 글자는 빈칸으로 나온다(제목의 '흡'이 빠졌던 문제).</summary>
        [Test]
        public void NewKoreanTexts_HaveEveryGlyphStoredInTheUiFont()
        {
            var text = string.Empty;
            LocalizationService.PreviewLanguage(GameLanguageCodes.Korean, () =>
            {
                var quest = DemoObjectiveCatalog.GetRequired(DemoObjectiveIds.OxygenNearOutpost);
                text = quest.Title + quest.Description + quest.NextActionHint
                    + LocalizationService.Get("building.oxygen_refiller.basic.name")
                    + LocalizationService.Get("building.oxygen_refiller.basic.description")
                    + LocalizationService.Get("facility.oxygen.success")
                    + LocalizationService.Get("facility.oxygen.already_full")
                    + LocalizationService.Get("facility.oxygen.unavailable")
                    + LocalizationService.Get("facility.service.oxygen_refiller_description");
            });
            Assert.That(text, Does.Contain("호흡"));
            Assert.That(GameGuideFontGlyphBuilder.FindMissingStoredGlyphs(GameGuideFontGlyphBuilder.LoadGuideFont(), text), Is.Empty);
        }

        /// <summary>언어 파일에 있는 한국어 글자가 모두 UI 글꼴에 저장돼 있어야 빈칸이 생기지 않는다.</summary>
        [Test]
        public void KoreanLanguageFile_HangulIsAllStoredInTheUiFont()
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Resources/Localization/ko.json").text;
            var hangul = new string(json.Where(c => c >= '가' && c <= '힣').Distinct().ToArray());
            Assert.That(GameGuideFontGlyphBuilder.FindMissingStoredGlyphs(GameGuideFontGlyphBuilder.LoadGuideFont(), hangul), Is.Empty);
        }

        private static void AssertBetween(List<string> ids)
        {
            var index = ids.IndexOf(Id);
            Assert.That(index, Is.GreaterThan(0));
            Assert.That(ids[index - 1], Is.EqualTo(DataIds.Buildings.ClinicBasic));
            Assert.That(ids[index + 1], Is.EqualTo(DataIds.Buildings.StorageBasic));
        }

        private static List<T> References<T>(SerializedProperty array) where T : Object
        {
            return Enumerable.Range(0, array.arraySize)
                .Select(i => array.GetArrayElementAtIndex(i).objectReferenceValue as T).ToList();
        }

        private static OutpostService CreateService(IPlayerOxygenCommand oxygen)
        {
            var catalog = new InMemoryMineralCatalog();
            var state = GameState.CreateNew();
            return new OutpostService(new InventoryService(catalog, 100f, state), catalog, state, oxygenCommand: oxygen);
        }

        private static OutpostStatusDto Status(bool active)
        {
            return new OutpostStatusDto
            {
                isInInteractionRange = true,
                interactionFacilityInstanceId = "oxygen.1",
                interactionFacilityBuildingId = Id,
                connectedFacilities = new List<ConnectedFacilityStatusDto>
                {
                    new ConnectedFacilityStatusDto
                    {
                        instanceId = "oxygen.1",
                        buildingId = Id,
                        isActive = active,
                        inactiveReasonId = active ? string.Empty : "power_disconnected"
                    }
                }
            };
        }

        private static GameplayEventDto Placed(string buildingId, int x)
        {
            return new GameplayEventDto { type = GameplayEventType.BuildingPlaced, entityId = buildingId, x = x, y = -15 };
        }

        private static OutpostOperationResult Refilled()
        {
            return new OutpostOperationResult(
                OutpostOperationStatus.Success, OutpostOperationKind.RefillOxygen, string.Empty, 0, 0, string.Empty);
        }

        private static GameSaveData Version6Save(string objectiveId, int completed, bool complete)
        {
            var data = new GameSaveData { saveVersion = 6, targetSceneName = SceneNames.Integration };
            data.progress.currentObjectiveId = objectiveId;
            data.progress.completedObjectives = completed;
            data.progress.questRewardSettledCount = completed;
            data.progress.isDemoComplete = complete;
            SaveDataValidator.NormalizeMissingCollections(data);
            return data;
        }

        private sealed class FakeOxygen : IPlayerOxygenCommand
        {
            public FakeOxygen(float remaining) => OxygenRemaining = remaining;
            public float OxygenRemaining { get; set; }
            public float OxygenMaximum => 100f;

            public bool RefillOxygenToMaximum()
            {
                if (OxygenRemaining >= OxygenMaximum) return false;
                OxygenRemaining = OxygenMaximum;
                return true;
            }
        }
    }
}
