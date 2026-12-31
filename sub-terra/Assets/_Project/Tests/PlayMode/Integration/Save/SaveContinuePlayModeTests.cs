using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SubTerra.App.Core;
using SubTerra.App.Inventory;
using SubTerra.App.Integration;
using SubTerra.App.Progression;
using SubTerra.App.Save;
using SubTerra.App.State;
using SubTerra.App.UI.HUD;
using SubTerra.App.UI.Save;
using SubTerra.Shared;
using SubTerra.Gameplay.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SubTerra.App.Tests.PlayMode.Save
{
    public sealed class SaveContinuePlayModeTests
    {
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameBootstrapper.ResetInstanceForTests();
            yield return null;
        }

        [UnityTest]
        public IEnumerator RuntimeSameSceneContinue_WaitsForReplacementScene()
        {
            var args = Environment.GetCommandLineArgs();
            var rootArgument = Array.IndexOf(args, "-subterra-save-root");
            if (rootArgument < 0 || rootArgument + 1 >= args.Length)
                Assert.Ignore("Requires an isolated -subterra-save-root under the project's Temp directory.");
            var root = Path.GetFullPath(args[rootArgument + 1]);
            var projectTemp = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp"));
            Assert.That(root.StartsWith(projectTemp + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase), Is.True);

            GameBootstrapper.ResetInstanceForTests();
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/Bootstrap/Bootstrap.unity");
            yield return WaitForRuntimeCondition(() => SceneManager.GetActiveScene().name == "MainMenu");
            var runtime = SaveRuntimeController.Instance;
            Assert.That(runtime, Is.Not.Null);
            try
            {
                Assert.That(runtime.StartNewGame(3, confirmOverwrite: true), Is.True);
                yield return WaitForRuntimeCondition(() => SceneManager.GetActiveScene().name == "SurfaceBase" && runtime.IsUiReady);
                Assert.That(runtime.SaveCurrent().IsSuccess, Is.True);
                var originalScene = SceneManager.GetActiveScene().handle;
                bool completed = false;
                bool succeeded = false;
                runtime.BeginContinue(3, result => { completed = true; succeeded = result.IsSuccess; });
                Assert.That(completed, Is.False, "Continue must not finish against the outgoing scene.");
                yield return WaitForRuntimeCondition(() => completed);
                Assert.That(succeeded, Is.True);
                Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("SurfaceBase"));
                Assert.That(SceneManager.GetActiveScene().handle, Is.Not.EqualTo(originalScene));
                Assert.That(runtime.IsUiReady, Is.True);
            }
            finally
            {
                if (runtime != null) UnityEngine.Object.Destroy(runtime.gameObject);
                GameBootstrapper.ResetInstanceForTests();
            }
            yield return null;
        }

        private static IEnumerator WaitForRuntimeCondition(Func<bool> condition)
        {
            var deadline = Time.realtimeSinceStartup + 25f;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(condition(), Is.True, "Runtime scene transition timed out.");
        }

        [UnityTest]
        public IEnumerator RuntimeMineContinue_RestoresLastPosition_InIsolatedSlot()
        {
            var args = Environment.GetCommandLineArgs();
            var rootArgument = Array.IndexOf(args, "-subterra-save-root");
            Assert.That(rootArgument, Is.GreaterThanOrEqualTo(0), "An isolated QA save root is required.");
            var root = Path.GetFullPath(args[rootArgument + 1]);
            var projectTemp = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp"));
            Assert.That(root.StartsWith(projectTemp + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase), Is.True);
            GameBootstrapper.ResetInstanceForTests();
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/Bootstrap/Bootstrap.unity");
            yield return WaitForRuntimeCondition(() => SceneManager.GetActiveScene().name == "MainMenu");
            var runtime = SaveRuntimeController.Instance;
            try
            {
                Assert.That(runtime.StartNewGame(2, true), Is.True);
                yield return WaitForRuntimeCondition(() => SceneManager.GetActiveScene().name == "SurfaceBase" && runtime.IsUiReady);
                Assert.That(runtime.TryStartExploration(out var reason), Is.True, reason);
                yield return WaitForRuntimeCondition(() => SceneManager.GetActiveScene().name == SceneNames.Integration && runtime.IsUiReady);
                yield return new WaitForSecondsRealtime(0.25f);
                var player = UnityEngine.Object.FindAnyObjectByType<PlayerMovement>();
                Assert.That(player, Is.Not.Null);
                // 시작점 아래가 비어 있으면 먼저 지지되는 위치를 찾고 그 위치를 저장한다.
                var binder = UnityEngine.Object.FindAnyObjectByType<IntegrationRuntimeBinder>();
                var target = PlayerResumePosition.Capture(player);
                target.x += 0.15f;
                Assert.That(binder.TryRestorePlayerPosition(target), Is.True);
                var saved = player.Position;
                var survival = UnityEngine.Object.FindAnyObjectByType<PlayerSurvivalController>();
                Assert.That(survival, Is.Not.Null);
                survival.RestoreSavedHealth(62.5f);
                GameBootstrapper.Instance.State.SetCurrentEnergy(42);
                survival.RestoreOxygen(37.5f);
                Assert.That(runtime.SaveCurrent().IsSuccess, Is.True);
                var loaded = new LoadService(new PhysicalSaveFileSystem(), new SavePathPolicy(root),
                    new SaveDataMapper(new FixedClock()), new SaveJsonCodec(new SaveMigrationService())).Load(2);
                Assert.That(loaded.State.ResumePosition, Is.Not.Null);
                Assert.That(loaded.State.ResumePosition.x, Is.EqualTo(saved.x));
                Assert.That(loaded.State.ResumePosition.y, Is.EqualTo(saved.y));
                Assert.That(loaded.State.ResumeOxygen, Is.EqualTo(37.5f));
                Assert.That(loaded.State.ResumeHealth, Is.EqualTo(62.5f));
                survival.RestoreFull();
                survival.RefillOxygen();
                player.GetComponent<Rigidbody2D>().position = saved + Vector2.right;
                bool completed = false;
                bool succeeded = false;
                float restoredHealth = -1f;
                float restoredOxygen = -1f;
                runtime.BeginContinue(2, result =>
                {
                    completed = true;
                    succeeded = result.IsSuccess;
                    if (succeeded)
                    {
                        var restored = UnityEngine.Object.FindAnyObjectByType<PlayerSurvivalController>();
                        restoredHealth = restored.GetHealth().Current;
                        restoredOxygen = restored.OxygenRemaining;
                    }
                });
                Assert.That(runtime.SaveCurrent().Status, Is.EqualTo(SaveStatus.CaptureFailed));
                yield return WaitForRuntimeCondition(() => completed);
                Assert.That(succeeded, Is.True);
                player = UnityEngine.Object.FindAnyObjectByType<PlayerMovement>();
                Assert.That(Vector2.Distance(player.Position, saved), Is.LessThan(0.1f),
                    "Saved " + saved + "; restored " + player.Position);
                Assert.That(runtime.IsUiReady, Is.True);
                Assert.That(restoredHealth, Is.EqualTo(62.5f));
                var hud = UnityEngine.Object.FindAnyObjectByType<HudBinder>().BasicHud;
                var health = UnityEngine.Object.FindAnyObjectByType<PlayerSurvivalController>().GetHealth();
                Assert.That(hud.HealthText.text, Is.EqualTo(HudFormatter.FormatHealthValue(62.5f, health.Maximum)));
                Assert.That(GameBootstrapper.Instance.State.Player.Energy, Is.EqualTo(42));
                Assert.That(restoredOxygen, Is.EqualTo(37.5f));
            }
            finally
            {
                if (runtime != null) UnityEngine.Object.Destroy(runtime.gameObject);
                GameBootstrapper.ResetInstanceForTests();
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator K_F07_NewSession_RestoresStateSceneWorldDerivedAndUiInOrder()
        {
            var root = Path.Combine(
                Path.GetTempPath(),
                "subterra-k-play-" + Guid.NewGuid().ToString("N"));
            try
            {
                var order = new List<string>();
                var fileSystem = new PhysicalSaveFileSystem();
                var paths = new SavePathPolicy(root);
                var mapper = new SaveDataMapper(new FixedClock());
                var json = new SaveJsonCodec(new SaveMigrationService());
                var save = new SaveService(fileSystem, paths, mapper, json);
                var load = new LoadService(fileSystem, paths, mapper, json);

                var original = GameState.CreateNew();
                original.SetGold(432);
                original.SetDepth(55);
                var inventory = new InventoryState();
                var upgrades = new UpgradeState();
                upgrades.TryRestore(Array.Empty<UpgradeLevelState>());
                upgrades.TryRestoreUnlockedZones(Array.Empty<string>());
                var captureWorld = new CaptureWorldProvider();
                var context = new SaveCaptureContext(
                    original,
                    inventory,
                    upgrades,
                    null,
                    captureWorld,
                    SceneNames.Integration,
                    "play-test",
                    resumePosition: new PlayerPositionSaveData { hasPosition = true, x = 2.25f, y = -20.6f });
                Assert.That(save.Save(1, context).IsSuccess, Is.True);

                var receiver = new RecordingStateReceiver(order);
                var restoreWorld = new RestoreWorldProvider(order);
                var continueService = new ContinueService(
                    load,
                    receiver,
                    new RecordingSceneLoader(order),
                    new RecordingWorldResolver(order, restoreWorld),
                    new RecordingRecalculator(order),
                    new RecordingUiGate(order),
                    new RecordingPlayerPosition(order));

                var result = continueService.Continue(1);
                yield return null;

                Assert.That(result.Status, Is.EqualTo(ContinueStatus.Success));
                Assert.That(receiver.Restored, Is.Not.SameAs(original));
                Assert.That(receiver.Restored.GameState.Player.Gold, Is.EqualTo(432));
                Assert.That(receiver.Restored.GameState.Run.Depth, Is.EqualTo(55));
                Assert.That(restoreWorld.Restored.worldSeed, Is.EqualTo(9876));
                Assert.That(
                    order,
                    Is.EqualTo(new[]
                    {
                        "ui:false",
                        "state",
                        "scene",
                        "resolve-world",
                        "world",
                        "derived",
                        "position",
                        "ui:true"
                    }));
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        [Test]
        public void K_F07_SurfaceBaseContinue_DoesNotRequireWorldProvider()
        {
            var root = Path.Combine(
                Path.GetTempPath(),
                "subterra-k-surface-" + Guid.NewGuid().ToString("N"));
            try
            {
                var order = new List<string>();
                var fileSystem = new PhysicalSaveFileSystem();
                var paths = new SavePathPolicy(root);
                var mapper = new SaveDataMapper(new FixedClock());
                var json = new SaveJsonCodec(new SaveMigrationService());
                var save = new SaveService(fileSystem, paths, mapper, json);
                var load = new LoadService(fileSystem, paths, mapper, json);
                var state = GameState.CreateNew();
                state.SetGold(321);
                state.SetDepth(12);

                Assert.That(
                    save.Save(
                        1,
                        new SaveCaptureContext(
                            state,
                            new InventoryState(),
                            new UpgradeState(),
                            null,
                            null,
                            SceneNames.SurfaceBase,
                            "play-test")).IsSuccess,
                    Is.True);

                var result = new ContinueService(
                    load,
                    new RecordingStateReceiver(order),
                    new RecordingSceneLoader(order, SceneNames.SurfaceBase),
                    new RecordingWorldResolver(order, null),
                    new RecordingRecalculator(order),
                    new RecordingUiGate(order)).Continue(1);

                Assert.That(result.Status, Is.EqualTo(ContinueStatus.Success));
                Assert.That(
                    order,
                    Is.EqualTo(new[] { "ui:false", "state", "scene", "ui:true" }));
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        [UnityTest]
        public IEnumerator K_F07_BootstrapLoadsInteractiveSaveMenu()
        {
            GameBootstrapper.ResetInstanceForTests();

            SceneManager.LoadScene(SceneNames.Bootstrap);
            yield return null;
            yield return null;

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(SceneNames.MainMenu));
            Assert.That(SaveRuntimeController.Instance, Is.Not.Null);
            Assert.That(
                UnityEngine.Object.FindFirstObjectByType<SaveSlotPanelBinder>(FindObjectsInactive.Include),
                Is.Not.Null);
            Assert.That(
                UnityEngine.Object.FindFirstObjectByType<EventSystem>(),
                Is.Not.Null);
        }

        private sealed class FixedClock : ISaveClock
        {
            public long UtcNowSeconds => 1000;
        }

        private sealed class RecordingPlayerPosition : IPlayerPositionPersistence
        {
            private readonly List<string> order;
            public RecordingPlayerPosition(List<string> order) { this.order = order; }
            public PlayerPositionSaveData CapturePlayerPosition() => null;
            public bool TryRestorePlayerPosition(PlayerPositionSaveData position)
            {
                Assert.That(position.x, Is.EqualTo(2.25f));
                Assert.That(position.y, Is.EqualTo(-20.6f));
                order.Add("position");
                return true;
            }
        }

        private sealed class CaptureWorldProvider : IWorldSnapshotProvider
        {
            public WorldSnapshotDto CaptureSnapshot()
            {
                return new WorldSnapshotDto { worldSeed = 9876 };
            }

            public bool RestoreSnapshot(WorldSnapshotDto snapshot) => true;
        }

        private sealed class RestoreWorldProvider : IWorldSnapshotProvider
        {
            private readonly List<string> order;
            public WorldSnapshotDto Restored { get; private set; }

            public RestoreWorldProvider(List<string> calls)
            {
                order = calls;
            }

            public WorldSnapshotDto CaptureSnapshot() => null;

            public bool RestoreSnapshot(WorldSnapshotDto snapshot)
            {
                order.Add("world");
                Restored = snapshot;
                return true;
            }
        }

        private sealed class RecordingStateReceiver : IRestoredStateReceiver
        {
            private readonly List<string> order;
            public RestoredSaveState Restored { get; private set; }

            public RecordingStateReceiver(List<string> calls)
            {
                order = calls;
            }

            public bool RestoreBState(RestoredSaveState state)
            {
                order.Add("state");
                Restored = state;
                return true;
            }
        }

        private sealed class RecordingSceneLoader : ISceneLoader
        {
            private readonly List<string> order;
            private readonly string expectedScene;

            public RecordingSceneLoader(
                List<string> calls,
                string expected = SceneNames.Integration)
            {
                order = calls;
                expectedScene = expected;
            }

            public bool Load(string sceneName)
            {
                order.Add("scene");
                return sceneName == expectedScene;
            }
        }

        private sealed class RecordingWorldResolver : IWorldSnapshotResolver
        {
            private readonly List<string> order;
            private readonly IWorldSnapshotProvider provider;

            public RecordingWorldResolver(
                List<string> calls,
                IWorldSnapshotProvider snapshotProvider)
            {
                order = calls;
                provider = snapshotProvider;
            }

            public IWorldSnapshotProvider Resolve()
            {
                order.Add("resolve-world");
                return provider;
            }
        }

        private sealed class RecordingRecalculator : IDerivedStateRecalculator
        {
            private readonly List<string> order;

            public RecordingRecalculator(List<string> calls)
            {
                order = calls;
            }

            public bool Recalculate()
            {
                order.Add("derived");
                return true;
            }
        }

        private sealed class RecordingUiGate : ILoadedUiGate
        {
            private readonly List<string> order;

            public RecordingUiGate(List<string> calls)
            {
                order = calls;
            }

            public void SetReady(bool ready)
            {
                order.Add("ui:" + ready.ToString().ToLowerInvariant());
            }
        }
    }
}
