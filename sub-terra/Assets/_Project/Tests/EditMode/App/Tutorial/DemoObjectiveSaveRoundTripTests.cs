using System.Collections.Generic;
using NUnit.Framework;
using SubTerra.App.Inventory;
using SubTerra.App.Progression;
using SubTerra.App.Save;
using SubTerra.App.State;
using SubTerra.App.Tutorial;
using SubTerra.App.UI.Tutorial;
using SubTerra.Shared.Localization;

namespace SubTerra.App.Tests.Tutorial
{
    public sealed class DemoObjectiveSaveRoundTripTests
    {
        [Test]
        public void PromptB60_SaveMapperRoundTripsCurrentQuest()
        {
            var game = GameState.FromParts(
                new PlayerState(80, 100, 12, 1f, 5f, 0f),
                new ProgressState(10, true, DemoObjectiveIds.InstallOutpostCore, false),
                new RunState(10, true));
            var catalog = new InMemoryMineralCatalog();
            catalog.Register("mineral.copper", 1f, 5);
            var inventory = new InventoryService(catalog, 50f, game);
            var upgrades = new UpgradeState();
            Assert.That(upgrades.TryRestore(new List<UpgradeLevelState>()), Is.True);
            Assert.That(upgrades.TryRestoreUnlockedZones(new List<string>()), Is.True);

            var mapper = new SaveDataMapper(new FixedClock(1000));
            var data = mapper.Capture(new SaveCaptureContext(
                game,
                inventory.State,
                upgrades,
                null,
                null,
                "Mine_Demo_Integration",
                "1.0.0"));

            Assert.That(data.progress.currentObjectiveId, Is.EqualTo(DemoObjectiveIds.InstallOutpostCore));
            Assert.That(data.progress.completedObjectives, Is.EqualTo(10));
            Assert.That(mapper.TryRestore(data, out var restored), Is.True);

            var director = new DemoObjectiveDirector();
            director.BindGameState(restored.GameState);
            director.RestoreFromProgress(restored.GameState.Progress);
            Assert.That(director.CurrentObjectiveId, Is.EqualTo(DemoObjectiveIds.InstallOutpostCore));
            Assert.That(director.CompletedCount, Is.EqualTo(10));
            LocalizationService.PreviewLanguage(GameLanguageCodes.Korean, () =>
            {
                var objective = director.ReadModel;
                Assert.That(objective.ObjectiveId, Is.EqualTo("demo.quest.install_outpost_core"));
                Assert.That(objective.Title, Is.EqualTo("전진기지 설치"));
                Assert.That(objective.Description, Is.EqualTo("전진기지를 설치해 체크포인트를 활성화하세요."));
                Assert.That(objective.NextActionHint, Is.EqualTo("건설 메뉴에서 전진기지 배치"));
            });
            LocalizationService.PreviewLanguage(GameLanguageCodes.English, () =>
            {
                var objective = director.ReadModel;
                Assert.That(objective.ObjectiveId, Is.EqualTo("demo.quest.install_outpost_core"));
                Assert.That(objective.Title, Is.EqualTo("Install an Outpost"));
                Assert.That(objective.Description, Is.EqualTo("Install an outpost to activate a checkpoint."));
                Assert.That(objective.NextActionHint, Is.EqualTo("Place an outpost from the build menu."));
            });
        }

        [Test]
        public void PromptB60_LegacyOrMismatchedIdUsesNewSequenceCount()
        {
            Assert.That(
                DemoObjectiveCatalog.ResolveObjectiveId(string.Empty, 3),
                Is.EqualTo(DemoObjectiveIds.TravelToSurface));
            Assert.That(
                DemoObjectiveCatalog.ResolveObjectiveId(DemoObjectiveIds.MineLithium, 3),
                Is.EqualTo(DemoObjectiveIds.TravelToSurface));
            Assert.That(
                DemoObjectiveCatalog.ResolveObjectiveId("demo.unknown.legacy", 0),
                Is.EqualTo(DemoObjectiveIds.MineBlock));

            var engine = new DemoObjectiveTransitionEngine();
            engine.Restore(DemoObjectiveIds.PlaceSupportInDanger, 6);
            Assert.That(engine.CurrentObjectiveId, Is.EqualTo(DemoObjectiveIds.PlaceSupportInDanger));
            Assert.That(engine.CompletedCount, Is.EqualTo(6));
        }

        [Test]
        public void StartBriefingDismissal_SurvivesRebindingAndSaveRestore_WithoutCompletingFirstQuest()
        {
            var game = GameState.CreateNew();
            var director = new DemoObjectiveDirector();
            director.BindGameState(game);
            director.ResetNewGame();
            using var presenter = new DemoObjectivePresenter(null);
            presenter.Bind(director);
            Assert.That(presenter.IsGuidanceOpen, Is.True);
            Assert.That(presenter.DismissGuidance(), Is.True);
            Assert.That(presenter.DismissGuidance(), Is.False);
            Assert.That(game.Progress.HasDismissedStartBriefing, Is.True);
            Assert.That(game.Progress.CompletedObjectives, Is.Zero);
            Assert.That(game.Progress.CurrentObjectiveId, Is.EqualTo(DemoObjectiveIds.MineBlock));
            presenter.Bind(director);
            Assert.That(presenter.IsGuidanceOpen, Is.False);

            var mapper = new SaveDataMapper(new FixedClock(1000));
            var data = mapper.Capture(new SaveCaptureContext(game, new InventoryState(), new UpgradeState(),
                null, null, "Mine_Demo_Integration", "1.0.0"));
            Assert.That(data.progress.hasDismissedStartBriefing, Is.True);
            Assert.That(mapper.TryRestore(data, out var restored), Is.True);
            director.BindGameState(restored.GameState);
            director.RestoreFromProgress(restored.GameState.Progress);
            presenter.Bind(director);
            Assert.That(presenter.IsGuidanceOpen, Is.False);
            Assert.That(director.CurrentObjectiveId, Is.EqualTo(DemoObjectiveIds.MineBlock));

            director.BindGameState(GameState.CreateNew());
            director.ResetNewGame();
            presenter.Bind(director);
            Assert.That(presenter.IsGuidanceOpen, Is.True, "A new slot must still get the briefing.");
        }

        private sealed class FixedClock : ISaveClock
        {
            private readonly long seconds;

            public FixedClock(long utcSeconds)
            {
                seconds = utcSeconds;
            }

            public long UtcNowSeconds => seconds;
        }
    }
}
