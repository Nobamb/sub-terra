using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using SubTerra.App.Core;
using SubTerra.App.Core.Data;
using SubTerra.App.Drone.Dialogue;
using SubTerra.App.Inventory;
using SubTerra.App.Outpost;
using SubTerra.App.Progression;
using SubTerra.App.Save;
using SubTerra.App.State;
using SubTerra.Shared;
using UnityEngine;

namespace SubTerra.App.Tests.Save
{
    public sealed class SaveServiceTests
    {
        private readonly List<UnityEngine.Object> created =
            new List<UnityEngine.Object>();
        private string testRoot;
        private SavePathPolicy paths;
        private PhysicalSaveFileSystem physical;
        private SaveDataMapper mapper;
        private SaveJsonCodec json;

        [SetUp]
        public void SetUp()
        {
            testRoot = Path.Combine(
                Path.GetTempPath(),
                "subterra-k-" + Guid.NewGuid().ToString("N"));
            paths = new SavePathPolicy(testRoot);
            physical = new PhysicalSaveFileSystem();
            mapper = new SaveDataMapper(new FixedSaveClock());
            json = new SaveJsonCodec(new SaveMigrationService());
        }

        [TearDown]
        public void TearDown()
        {
            for (var i = created.Count - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(created[i]);
            }

            created.Clear();
            if (Directory.Exists(testRoot))
            {
                Directory.Delete(testRoot, true);
            }
        }

        [Test]
        public void ResumePosition_RoundTripsJsonAndMapper_WithoutSharingMutableData()
        {
            var original = CreateContext(350);
            var position = new PlayerPositionSaveData { hasPosition = true, x = 12.25f, y = -37.6f };
            var context = new SaveCaptureContext(original.GameState, original.Inventory, original.Upgrades,
                original.DialogueGenerator, original.WorldProvider, original.TargetSceneName,
                original.GameVersion, resumePosition: position);
            var save = CreateSaveService(physical);
            Assert.That(save.Save(1, context).IsSuccess, Is.True);
            position.x = 99f;

            var loaded = CreateLoadService(physical).Load(1);

            Assert.That(loaded.IsSuccess, Is.True);
            Assert.That(loaded.State.ResumePosition.IsValid, Is.True);
            Assert.That(loaded.State.ResumePosition.x, Is.EqualTo(12.25f));
            Assert.That(loaded.State.ResumePosition.y, Is.EqualTo(-37.6f));
            Assert.That(loaded.State.GameState.Player.Gold, Is.EqualTo(350));
        }

        [TestCase(1)]
        [TestCase(5)]
        [TestCase(SaveVersions.Current)]
        public void SaveWithoutPosition_KeepsLegacySpawnAfterJsonRoundTrip(int version)
        {
            var data = mapper.Capture(CreateContext(90));
            data.saveVersion = version;
            Assert.That(json.TryDeserialize(json.Serialize(data), out var decoded),
                Is.EqualTo(SaveMigrationStatus.Current).Or.EqualTo(SaveMigrationStatus.Migrated));
            Assert.That(mapper.TryRestore(decoded, out var restored), Is.True);
            Assert.That(restored.ResumePosition, Is.Null);
        }

        [Test]
        public void NonFiniteResumePosition_DoesNotDiscardOtherwiseValidSave()
        {
            var data = mapper.Capture(CreateContext(91));
            data.resumePosition = new PlayerPositionSaveData { hasPosition = true, x = float.NaN, y = -10f };
            Assert.That(mapper.TryRestore(data, out var restored), Is.True);
            Assert.That(restored.ResumePosition, Is.Null);
            Assert.That(restored.GameState.Player.Gold, Is.EqualTo(91));
        }

        [TestCase(62.5f)]
        [TestCase(100f)]
        public void MineHealth_RoundTripsAlongsideOxygen(float health)
        {
            Assert.That(CreateSaveService(physical).Save(1, CreateContext(90, 37.5f, health)).IsSuccess, Is.True);
            var loaded = CreateLoadService(physical).Load(1);
            Assert.That(loaded.State.ResumeHealth, Is.EqualTo(health));
            Assert.That(loaded.State.ResumeOxygen, Is.EqualTo(37.5f));
        }

        [TestCase(false, 60f)]
        [TestCase(true, 0f)]
        [TestCase(true, -1f)]
        [TestCase(true, float.NaN)]
        [TestCase(true, float.PositiveInfinity)]
        public void AbsentOrInvalidHealth_LeavesSceneDefault(bool present, float health)
        {
            var data = mapper.Capture(CreateContext(90));
            data.hasResumeHealth = present;
            data.resumeHealth = health;
            Assert.That(mapper.TryRestore(data, out var restored), Is.True);
            Assert.That(restored.ResumeHealth, Is.Null);
        }

        [TestCase(37.5f)]
        [TestCase(0f)]
        public void MineOxygen_RoundTripsIncludingDepletedOxygen(float remaining)
        {
            Assert.That(CreateSaveService(physical).Save(1, CreateContext(90, remaining)).IsSuccess, Is.True);
            var loaded = CreateLoadService(physical).Load(1);
            Assert.That(loaded.IsSuccess, Is.True);
            Assert.That(loaded.State.ResumeOxygen, Is.EqualTo(remaining));
        }

        [Test]
        public void LegacySaveWithoutOxygen_LeavesOxygenUnspecified()
        {
            var data = mapper.Capture(CreateContext(90));
            string legacyJson = System.Text.RegularExpressions.Regex.Replace(json.Serialize(data),
                "(?m)^\\s*\"(?:hasResumeOxygen|resumeOxygen)\": [^,]+,\\r?\\n", "");
            Assert.That(legacyJson, Does.Not.Contain("hasResumeOxygen").And.Not.Contain("resumeOxygen"));
            Assert.That(json.TryDeserialize(legacyJson, out var decoded), Is.EqualTo(SaveMigrationStatus.Current));
            Assert.That(mapper.TryRestore(decoded, out var restored), Is.True);
            Assert.That(restored.ResumeOxygen, Is.Null);
        }

        [TestCase(SceneNames.SurfaceBase, 37.5f)]
        [TestCase(SceneNames.Integration, float.NaN)]
        [TestCase(SceneNames.Integration, -1f)]
        public void UnexpectedOxygen_DoesNotDiscardOtherwiseValidSave(string sceneName, float remaining)
        {
            var data = mapper.Capture(CreateContext(90));
            data.targetSceneName = sceneName;
            data.hasResumeOxygen = true;
            data.resumeOxygen = remaining;
            Assert.That(mapper.TryRestore(data, out var restored), Is.True);
            Assert.That(restored.ResumeOxygen, Is.Null);
        }

        [Test]
        public void K_F01_AllBStateAndWorldSnapshot_RoundTrip()
        {
            var context = CreateContext(350);
            var save = CreateSaveService(physical);
            var load = CreateLoadService(physical);

            var saved = save.Save(2, context);
            var loaded = load.Load(2);

            Assert.That(saved.Status, Is.EqualTo(SaveStatus.Success));
            Assert.That(loaded.Status, Is.EqualTo(LoadStatus.Success));
            Assert.That(loaded.State.GameState.Player.Gold, Is.EqualTo(350));
            Assert.That(loaded.State.GameState.Player.Energy, Is.EqualTo(70));
            Assert.That(loaded.State.GameState.Progress.CompletedObjectives, Is.EqualTo(3));
            Assert.That(loaded.State.GameState.Progress.HasSeenOutpostTutorial, Is.True);
            Assert.That(loaded.State.GameState.Run.Depth, Is.EqualTo(40));
            Assert.That(loaded.State.GameState.Run.MaximumDepth, Is.EqualTo(64));
            Assert.That(
                loaded.State.GameState.Run.LifecyclePhase,
                Is.EqualTo(RunLifecyclePhase.Active));
            Assert.That(
                loaded.State.GameState.Run.StructuralRisk,
                Is.EqualTo(StructuralRiskLevel.Caution));
            Assert.That(loaded.State.Inventory.GetQuantity("mineral.copper"), Is.EqualTo(3));
            Assert.That(loaded.State.Inventory.CurrentWeight, Is.EqualTo(6f));
            Assert.That(loaded.State.Upgrades.GetLevel("upgrade.drill.speed"), Is.EqualTo(1));
            Assert.That(loaded.State.Upgrades.IsZoneUnlocked("zone.deep.1"), Is.True);
            Assert.That(
                loaded.State.GameState.Outpost.GetStorageQuantity("mineral.copper"),
                Is.EqualTo(7));
            Assert.That(
                loaded.State.GameState.Outpost.InstalledOutpostIds,
                Is.EqualTo(new[] { "outpost.1" }));
            Assert.That(loaded.State.GameState.Outpost.CheckpointId, Is.EqualTo("checkpoint.1"));
            Assert.That(loaded.State.Drone.dialogueCooldowns.Single().templateId, Is.EqualTo("dialogue.test"));
            Assert.That(loaded.State.World.worldSeed, Is.EqualTo(777));
            Assert.That(loaded.State.World.miningChanges.Single().isDestroyed, Is.True);
            Assert.That(loaded.State.World.buildings.Single().instanceId, Is.EqualTo("building.1"));
            Assert.That(
                loaded.State.World.powerState.cableConnections.Single().nodeAInstanceId,
                Is.EqualTo("node.a"));
            Assert.That(loaded.State.TargetSceneName, Is.EqualTo(SceneNames.Integration));

            Assert.That(paths.TryGetPaths(2, out var slotPaths), Is.True);
            Assert.That(File.Exists(slotPaths.Normal), Is.True);
            Assert.That(File.Exists(slotPaths.Temporary), Is.False);
            var metadata = load.GetSlotMetadata(2);
            Assert.That(metadata.SaveVersion, Is.EqualTo(SaveVersions.Current));
            Assert.That(metadata.Gold, Is.EqualTo(350));
        }

        [Test]
        public void Prompt103_ThumbnailUpdatesOnlyAfterSuccessfulSave_AndIsIndependentOfLoad()
        {
            var thumbnails = new SaveThumbnailService(paths);
            var texture = new Texture2D(SaveThumbnailService.Width, SaveThumbnailService.Height);
            created.Add(texture);
            var png = texture.EncodeToPNG();
            var save = CreateSaveService(physical);
            var callbacks = 0;
            save.Saved += slot =>
            {
                Assert.That(CreateLoadService(physical).Load(slot).IsSuccess, Is.True);
                callbacks++;
                Assert.That(thumbnails.Write(slot, png), Is.True);
            };
            Assert.That(save.Save(1, CreateContext(20)).IsSuccess, Is.True);
            Assert.That(callbacks, Is.EqualTo(1));
            var decoded = thumbnails.Load(1);
            Assert.That(decoded, Is.Not.Null);
            created.Add(decoded);
            Assert.That(decoded.width, Is.EqualTo(512));
            Assert.That(decoded.height, Is.EqualTo(288));
            Assert.That(thumbnails.Load(2), Is.Null);

            var failing = CreateSaveService(new FaultingFileSystem(physical, FaultStage.TemporaryWrite));
            failing.Saved += slot => thumbnails.Write(slot, new byte[] { 1, 2, 3 });
            Assert.That(failing.Save(1, CreateContext(30)).IsSuccess, Is.False);
            Assert.That(File.ReadAllBytes(thumbnails.GetPath(1)), Is.EqualTo(png));

            File.WriteAllBytes(thumbnails.GetPath(1), new byte[] { 1, 2, 3 });
            Assert.That(thumbnails.Load(1), Is.Null);
            Assert.That(CreateLoadService(physical).GetSlotMetadata(1).CanContinue, Is.True);
            thumbnails.Delete(1);
            Assert.That(thumbnails.Load(1), Is.Null);
            Assert.That(CreateLoadService(physical).Load(1).IsSuccess, Is.True);
            Assert.That(thumbnails.Write(0, png), Is.False);
        }

        [Test]
        public void Prompt103_FailedThumbnailCallback_DoesNotChangeSaveSuccess()
        {
            var save = CreateSaveService(physical);
            save.Saved += _ => throw new IOException("Preview write failed");
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning,
                "Save completed; optional save preview could not be updated.");
            Assert.That(save.Save(3, CreateContext(42)).IsSuccess, Is.True);
            Assert.That(CreateLoadService(physical).Load(3).State.GameState.Player.Gold, Is.EqualTo(42));
        }

        [Test]
        public void Prompt103_CameraCapture_UpdatesPerSlotAndRestoresRenderState()
        {
            var cameraObject = new GameObject("ThumbnailTestCamera", typeof(Camera));
            created.Add(cameraObject);
            var camera = cameraObject.GetComponent<Camera>();
            camera.enabled = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.cullingMask = 0;
            camera.backgroundColor = Color.red;
            camera.aspect = 2;
            var previous = RenderTexture.active;
            var thumbnails = new SaveThumbnailService(paths);
            Assert.That(thumbnails.Capture(1, camera), Is.True);
            Assert.That(camera.targetTexture, Is.Null);
            Assert.That(camera.aspect, Is.EqualTo(2));
            Assert.That(RenderTexture.active, Is.SameAs(previous));
            var first = File.ReadAllBytes(thumbnails.GetPath(1));
            camera.backgroundColor = Color.blue;
            Assert.That(thumbnails.Capture(2, camera), Is.True);
            var second = File.ReadAllBytes(thumbnails.GetPath(2));
            Assert.That(second, Is.Not.EqualTo(first));
            Assert.That(thumbnails.Capture(1, camera), Is.True);
            Assert.That(File.ReadAllBytes(thumbnails.GetPath(1)), Is.EqualTo(second));
            Assert.That(File.ReadAllBytes(thumbnails.GetPath(2)), Is.EqualTo(second));
            Assert.That(thumbnails.Capture(1, null), Is.False);
            Assert.That(File.ReadAllBytes(thumbnails.GetPath(1)), Is.EqualTo(second));
        }

        [Test]
        public void K_F02_CorruptNormal_LoadsValidBackupWithoutOverwritingCorruptSource()
        {
            var save = CreateSaveService(physical);
            var load = CreateLoadService(physical);
            Assert.That(save.Save(1, CreateContext(100)).IsSuccess, Is.True);
            Assert.That(save.Save(1, CreateContext(200)).IsSuccess, Is.True);
            paths.TryGetPaths(1, out var slotPaths);
            const string corrupt = "{ broken normal";
            File.WriteAllText(slotPaths.Normal, corrupt);

            var result = load.Load(1);

            Assert.That(result.Status, Is.EqualTo(LoadStatus.RecoveredFromBackup));
            Assert.That(result.State.GameState.Player.Gold, Is.EqualTo(100));
            Assert.That(File.ReadAllText(slotPaths.Normal), Is.EqualTo(corrupt));
            Assert.That(load.GetSlotMetadata(1).IsRecoverableFromBackup, Is.True);
        }

        [Test]
        public void K_F03_BothCopiesCorrupt_ReturnsRecoveryChoicesAndPreservesFiles()
        {
            Directory.CreateDirectory(testRoot);
            paths.TryGetPaths(1, out var slotPaths);
            File.WriteAllText(slotPaths.Normal, "bad-normal");
            File.WriteAllText(slotPaths.Backup, "bad-backup");
            var beforeNormal = File.ReadAllText(slotPaths.Normal);
            var beforeBackup = File.ReadAllText(slotPaths.Backup);

            var result = CreateLoadService(physical).Load(1);

            Assert.That(result.Status, Is.EqualTo(LoadStatus.BothCopiesInvalid));
            Assert.That(
                result.RecoveryChoices,
                Is.EqualTo(SaveRecoveryChoice.Retry | SaveRecoveryChoice.StartNewGame));
            Assert.That(File.ReadAllText(slotPaths.Normal), Is.EqualTo(beforeNormal));
            Assert.That(File.ReadAllText(slotPaths.Backup), Is.EqualTo(beforeBackup));
        }

        [TestCase(FaultStage.TemporaryWrite, SaveStatus.TemporaryWriteFailed)]
        [TestCase(FaultStage.TemporaryValidation, SaveStatus.TemporaryValidationFailed)]
        public void K_F04_TemporaryFailures_DoNotCreateNormalSave(
            FaultStage stage,
            SaveStatus expected)
        {
            var faulting = new FaultingFileSystem(physical, stage);
            var result = CreateSaveService(faulting).Save(1, CreateContext(10));
            paths.TryGetPaths(1, out var slotPaths);

            Assert.That(result.Status, Is.EqualTo(expected));
            Assert.That(File.Exists(slotPaths.Normal), Is.False);
            Assert.That(File.Exists(slotPaths.Temporary), Is.False);
        }

        [TestCase(FaultStage.BackupMove, SaveStatus.BackupFailed)]
        [TestCase(FaultStage.PromoteMove, SaveStatus.PromoteFailed)]
        public void K_F04_MoveFailures_PreserveRecoverablePreviousSave(
            FaultStage stage,
            SaveStatus expected)
        {
            Assert.That(
                CreateSaveService(physical).Save(1, CreateContext(111)).IsSuccess,
                Is.True);
            var faulting = new FaultingFileSystem(physical, stage);

            var result = CreateSaveService(faulting).Save(1, CreateContext(222));
            var loaded = CreateLoadService(physical).Load(1);

            Assert.That(result.Status, Is.EqualTo(expected));
            Assert.That(loaded.IsSuccess, Is.True);
            Assert.That(loaded.State.GameState.Player.Gold, Is.EqualTo(111));
        }

        [Test]
        public void K_F05_OldVersionMigratesInMemory_FutureVersionIsPreservedAndRejected()
        {
            Directory.CreateDirectory(testRoot);
            paths.TryGetPaths(1, out var slotPaths);
            var old = mapper.Capture(CreateContext(90));
            old.saveVersion = 1;
            old.targetSceneName = string.Empty;
            old.outpost = null;
            old.drone = null;
            var oldJson = JsonUtility.ToJson(old, true);
            File.WriteAllText(slotPaths.Normal, oldJson);

            var migrated = CreateLoadService(physical).Load(1);

            Assert.That(migrated.Status, Is.EqualTo(LoadStatus.Success));
            Assert.That(migrated.State.TargetSceneName, Is.EqualTo(SceneNames.Integration));
            Assert.That(migrated.State.Drone, Is.Not.Null);
            Assert.That(File.ReadAllText(slotPaths.Normal), Is.EqualTo(oldJson));
            Assert.That(
                CreateLoadService(physical).GetSlotMetadata(1).SaveVersion,
                Is.EqualTo(SaveVersions.Current));

            var future = mapper.Capture(CreateContext(91));
            future.saveVersion = 99;
            var futureJson = JsonUtility.ToJson(future, true);
            File.WriteAllText(slotPaths.Normal, futureJson);
            var rejected = CreateLoadService(physical).Load(1);

            Assert.That(rejected.Status, Is.EqualTo(LoadStatus.FutureVersion));
            Assert.That(File.ReadAllText(slotPaths.Normal), Is.EqualTo(futureJson));
        }

        [Test]
        public void K_F05_DuplicateIdsAndNegativeLevels_AreRejected()
        {
            var data = mapper.Capture(CreateContext(91));
            data.inventory.quantities.Add(
                new QuantitySaveEntry { id = "mineral.copper", quantity = 1 });

            Assert.That(SaveDataValidator.TryValidate(data, out _), Is.False);

            data = mapper.Capture(CreateContext(92));
            data.upgrades.levels[0].level = -1;

            Assert.That(SaveDataValidator.TryValidate(data, out _), Is.False);
        }

        [Test]
        public void DeleteSlot_WhenAnyDeleteFails_ReturnsFalse()
        {
            Assert.That(
                CreateSaveService(physical).Save(1, CreateContext(93)).IsSuccess,
                Is.True);

            var faulting = new FaultingFileSystem(physical, FaultStage.Delete);

            Assert.That(CreateSaveService(faulting).DeleteSlot(1), Is.False);
        }

        [Test]
        public void K_S02_SaveDtos_DoNotContainUnityObjects()
        {
            AssertNoUnityObject(typeof(GameSaveData), new HashSet<Type>());
        }

        [Test]
        public void K_S05_OnlyIntegerSlotsOneThroughThreeCanResolvePaths()
        {
            Assert.That(paths.TryGetPaths(0, out _), Is.False);
            Assert.That(paths.TryGetPaths(1, out var first), Is.True);
            Assert.That(paths.TryGetPaths(3, out _), Is.True);
            Assert.That(paths.TryGetPaths(4, out _), Is.False);
            Assert.That(Path.GetDirectoryName(first.Normal), Is.EqualTo(Path.GetFullPath(testRoot)));
            Assert.That(first.Normal, Does.EndWith("save_slot_1.json"));
        }

        [Test]
        public async Task K_F06_AutoSaveRequests_AreSerializedAndMergedToLatestDirtyState()
        {
            var writer = new SlowRecordingWriter();
            var captureCount = 0;
            using var coordinator = new AutoSaveCoordinator(
                writer,
                () => new SaveCaptureContext(
                    null,
                    null,
                    null,
                    null,
                    null,
                    string.Empty,
                    "capture-" + (++captureCount)),
                1);

            var run = coordinator.RequestAsync(AutoSaveReason.SurfaceReturn);
            await writer.FirstStarted.Task;
            var sameRun1 = coordinator.RequestAsync(AutoSaveReason.UpgradePurchased);
            var sameRun2 = coordinator.RequestAsync(AutoSaveReason.OutpostInstalled);
            writer.ReleaseFirst.TrySetResult(true);
            var result = await run;

            Assert.That(sameRun1, Is.SameAs(run));
            Assert.That(sameRun2, Is.SameAs(run));
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(writer.CallCount, Is.EqualTo(2));
            Assert.That(writer.MaximumConcurrent, Is.EqualTo(1));
            Assert.That(writer.CapturedVersions, Is.EqualTo(new[] { "capture-1", "capture-2" }));
            Assert.That(coordinator.LatestReason, Is.EqualTo(AutoSaveReason.OutpostInstalled));
            Assert.That(await coordinator.FlushAsync(TimeSpan.FromMilliseconds(10)), Is.True);
        }

        [Test]
        public void MovedFacilities_MapperPreservesStorageAndCooldownIdentity()
        {
            var context = CreateMovedFacilityContext(SceneNames.Integration);
            var stateMapper = new SaveDataMapper(new FixedSaveClock());
            var captured = stateMapper.Capture(context);
            Assert.That(stateMapper.TryRestore(captured, out var restored), Is.True);
            AssertMovedFacilityState(restored);
            Assert.That(restored.GameState.Outpost, Is.Not.SameAs(context.GameState.Outpost));
            restored.GameState.AddMineResetElapsed(5d);
            Assert.That(restored.GameState.Outpost.TryGetFacilityCooldownRemaining("charger.moved", out var remaining), Is.True);
            Assert.That(remaining, Is.EqualTo(115d));
            Assert.That(context.GameState.Outpost.TryGetFacilityCooldownRemaining("charger.moved", out var original), Is.True);
            Assert.That(original, Is.EqualTo(120d));
        }

        [TestCase(SceneNames.Integration)]
        [TestCase(SceneNames.SurfaceBase)]
        public void MovedFacilities_FileSaveAndFreshLoadPreserveState(string sceneName)
        {
            var context = CreateMovedFacilityContext(sceneName);
            Assert.That(CreateSaveService(physical).Save(2, context).IsSuccess, Is.True);
            Assert.That(paths.TryGetPaths(2, out var slotPaths), Is.True);
            Assert.That(File.Exists(slotPaths.Normal), Is.True);
            Assert.That(File.Exists(slotPaths.Temporary), Is.False);
            // Read the actual file through fresh services, not the original in-memory state.
            var freshLoad = new LoadService(new PhysicalSaveFileSystem(), paths,
                new SaveDataMapper(new FixedSaveClock()), new SaveJsonCodec(new SaveMigrationService()));
            var loaded = freshLoad.Load(2);
            Assert.That(loaded.IsSuccess, Is.True);
            Assert.That(loaded.State.TargetSceneName, Is.EqualTo(sceneName));
            AssertMovedFacilityState(loaded.State);
        }

        private static SaveCaptureContext CreateMovedFacilityContext(string sceneName)
        {
            var game = GameState.CreateNew();
            game.SetGold(350);
            Assert.That(game.Outpost.TryRestore(
                new[] { new OutpostStorageEntryState("mineral.copper", 7), new OutpostStorageEntryState("mineral.iron", 4) },
                new[] { "outpost.1" }, "checkpoint.1", 12, -4,
                new[] { new FacilityCooldownState("charger.moved", 120d), new FacilityCooldownState("clinic.moved", 240d) }), Is.True);
            var world = new FixedWorldProvider().CaptureSnapshot();
            world.buildings = new List<BuildingSnapshotDto>
            {
                new BuildingSnapshotDto { instanceId = "storage.moved", buildingTypeId = "building.storage.basic", x = 3, y = -5, footprintWidth = 1, footprintHeight = 1, level = 2, health = 0.75f },
                new BuildingSnapshotDto { instanceId = "charger.moved", buildingTypeId = "building.charger.basic", x = 7, y = -5, footprintWidth = 2, footprintHeight = 2, level = 3, health = 0.8f },
                new BuildingSnapshotDto { instanceId = "clinic.moved", buildingTypeId = "building.clinic.basic", x = 11, y = -5, footprintWidth = 2, footprintHeight = 2, level = 4, health = 0.9f }
            };
            return new SaveCaptureContext(game, new InventoryState(100f), new UpgradeState(), null,
                sceneName == SceneNames.Integration ? new FixedWorldProvider { SnapshotOverride = world } : null,
                sceneName, "0.1-move-save-test", world);
        }

        private static void AssertMovedFacilityState(RestoredSaveState restored)
        {
            Assert.That(restored.GameState.Player.Gold, Is.EqualTo(350));
            Assert.That(restored.GameState.Outpost.GetStorageQuantity("mineral.copper"), Is.EqualTo(7));
            Assert.That(restored.GameState.Outpost.GetStorageQuantity("mineral.iron"), Is.EqualTo(4));
            Assert.That(restored.GameState.Outpost.TryGetFacilityCooldownRemaining("charger.moved", out var charge), Is.True);
            Assert.That(restored.GameState.Outpost.TryGetFacilityCooldownRemaining("clinic.moved", out var heal), Is.True);
            Assert.That(charge, Is.EqualTo(120d));
            Assert.That(heal, Is.EqualTo(240d));
            Assert.That(restored.World.buildings, Has.Count.EqualTo(3));
            var expected = CreateMovedFacilityContext(SceneNames.Integration).WorldProvider.CaptureSnapshot().buildings;
            foreach (var before in expected)
            {
                var after = restored.World.buildings.Single(entry => entry.instanceId == before.instanceId);
                Assert.That(after.buildingTypeId, Is.EqualTo(before.buildingTypeId));
                Assert.That(after.x, Is.EqualTo(before.x));
                Assert.That(after.y, Is.EqualTo(before.y));
                Assert.That(after.footprintWidth, Is.EqualTo(before.footprintWidth));
                Assert.That(after.footprintHeight, Is.EqualTo(before.footprintHeight));
                Assert.That(after.level, Is.EqualTo(before.level));
                Assert.That(after.health, Is.EqualTo(before.health));
            }
        }

        private SaveService CreateSaveService(ISaveFileSystem fileSystem)
        {
            return new SaveService(fileSystem, paths, mapper, json);
        }

        private LoadService CreateLoadService(ISaveFileSystem fileSystem)
        {
            return new LoadService(fileSystem, paths, mapper, json);
        }

        private SaveCaptureContext CreateContext(int gold, float? resumeOxygen = null, float? resumeHealth = null)
        {
            var outpost = new OutpostState();
            Assert.That(
                outpost.TryRestore(
                    new[] { new OutpostStorageEntryState("mineral.copper", 7) },
                    new[] { "outpost.1" },
                    "checkpoint.1",
                    12,
                    -4),
                Is.True);
            var game = GameState.FromParts(
                new PlayerState(70, 120, gold, 6f, 30f, 0.5f),
                new ProgressState(3, true),
                new RunState(
                    40,
                    64,
                    false,
                    StructuralRiskLevel.Caution,
                    GasRiskLevel.Elevated,
                    RunLifecyclePhase.Active),
                outpost);

            var catalog = new InMemoryMineralCatalog();
            catalog.Register("mineral.copper", 2f, 10);
            var inventory = new InventoryService(catalog, 100f, game);
            Assert.That(
                inventory.TryAddMineral("mineral.copper", 3).Status,
                Is.EqualTo(InventoryMutationStatus.Success));

            var upgrades = new UpgradeState();
            Assert.That(
                upgrades.TryRestore(
                    new[] { new UpgradeLevelState("upgrade.drill.speed", 1) }),
                Is.True);
            Assert.That(
                upgrades.TryRestoreUnlockedZones(new[] { "zone.deep.1" }),
                Is.True);

            var settings = Track(ScriptableObject.CreateInstance<SubTerra.App.Drone.DroneAnalysisSettings>());
            settings.EditorSetDefaults();
            var dialogue = new TemplateDialogueGenerator(
                Array.Empty<DialogueTemplateData>(),
                new FixedDroneClock(),
                settings);
            Assert.That(
                dialogue.TryRestoreCooldowns(
                    new[] { new DroneDialogueCooldownState("dialogue.test", 12.5d) }),
                Is.True);

            return new SaveCaptureContext(
                game,
                inventory.State,
                upgrades,
                dialogue,
                new FixedWorldProvider(),
                SceneNames.Integration,
                "0.1-test",
                resumeOxygen: resumeOxygen, resumeHealth: resumeHealth);
        }

        private T Track<T>(T value) where T : UnityEngine.Object
        {
            created.Add(value);
            return value;
        }

        private static void AssertNoUnityObject(Type type, HashSet<Type> visited)
        {
            if (!visited.Add(type))
            {
                return;
            }

            Assert.That(
                typeof(UnityEngine.Object).IsAssignableFrom(type),
                Is.False,
                type.FullName);
            if (type.IsPrimitive || type == typeof(string) || type.IsEnum)
            {
                return;
            }

            if (type.IsArray)
            {
                AssertNoUnityObject(type.GetElementType(), visited);
                return;
            }

            if (type.IsGenericType)
            {
                foreach (var argument in type.GetGenericArguments())
                {
                    AssertNoUnityObject(argument, visited);
                }
            }

            foreach (var field in type.GetFields(
                BindingFlags.Public | BindingFlags.Instance))
            {
                AssertNoUnityObject(field.FieldType, visited);
            }
        }

        private sealed class FixedSaveClock : ISaveClock
        {
            public long UtcNowSeconds => 123456789;
        }

        private sealed class FixedDroneClock : IDroneClock
        {
            public double Now => 20d;
        }

        private sealed class FixedWorldProvider : IWorldSnapshotProvider
        {
            public WorldSnapshotDto SnapshotOverride { get; set; }
            public WorldSnapshotDto CaptureSnapshot()
            {
                if (SnapshotOverride != null) return SnapshotOverride;
                return new WorldSnapshotDto
                {
                    timestamp = 123,
                    worldSeed = 777,
                    miningChanges = new List<MiningSnapshotDto>
                    {
                        new MiningSnapshotDto { x = 1, y = 2, isDestroyed = true }
                    },
                    changedTiles = new List<ChangedTileSnapshotDto>
                    {
                        new ChangedTileSnapshotDto { x = 2, y = 3, tileId = "tile.changed" }
                    },
                    collapseChanges = new List<CollapseSnapshotDto>
                    {
                        new CollapseSnapshotDto { x = 3, y = 4, isCollapsed = true }
                    },
                    buildings = new List<BuildingSnapshotDto>
                    {
                        new BuildingSnapshotDto
                        {
                            instanceId = "building.1",
                            buildingTypeId = "building.support.basic",
                            level = 1,
                            health = 1f
                        }
                    },
                    gasChanges = new List<GasSnapshotDto>
                    {
                        new GasSnapshotDto
                        {
                            gasZoneId = "gas.1",
                            gasTypeId = "basic",
                            concentrationLevel = 0.4f,
                            remainingDuration = 8f
                        }
                    },
                    discoveredChunkIds = new List<string> { "chunk.1" },
                    powerState = new PowerSnapshotDto
                    {
                        cableConnections = new List<PowerConnectionSnapshotDto>
                        {
                            new PowerConnectionSnapshotDto
                            {
                                nodeAInstanceId = "node.a",
                                nodeBInstanceId = "node.b"
                            }
                        }
                    }
                };
            }

            public bool RestoreSnapshot(WorldSnapshotDto snapshot) => true;
        }

        public enum FaultStage
        {
            TemporaryWrite,
            TemporaryValidation,
            BackupMove,
            PromoteMove,
            Delete
        }

        private sealed class FaultingFileSystem : ISaveFileSystem
        {
            private readonly ISaveFileSystem inner;
            private readonly FaultStage stage;

            public FaultingFileSystem(ISaveFileSystem fileSystem, FaultStage faultStage)
            {
                inner = fileSystem;
                stage = faultStage;
            }

            public bool FileExists(string path) => inner.FileExists(path);
            public void CreateDirectory(string path) => inner.CreateDirectory(path);

            public void WriteAllText(string path, string contents)
            {
                if (stage == FaultStage.TemporaryWrite && path.EndsWith(".tmp"))
                {
                    throw new IOException();
                }

                inner.WriteAllText(path, contents);
            }

            public string ReadAllText(string path)
            {
                if (stage == FaultStage.TemporaryValidation && path.EndsWith(".tmp"))
                {
                    return "{}";
                }

                return inner.ReadAllText(path);
            }

            public void DeleteFile(string path)
            {
                if (stage == FaultStage.Delete)
                {
                    throw new IOException();
                }

                inner.DeleteFile(path);
            }

            public void MoveFile(string sourcePath, string destinationPath)
            {
                if (stage == FaultStage.BackupMove
                    && sourcePath.EndsWith(".json")
                    && !sourcePath.EndsWith(".backup.json"))
                {
                    throw new IOException();
                }

                if (stage == FaultStage.PromoteMove && sourcePath.EndsWith(".tmp"))
                {
                    throw new IOException();
                }

                inner.MoveFile(sourcePath, destinationPath);
            }
        }

        private sealed class SlowRecordingWriter : ISaveWriter
        {
            private int concurrent;

            public int CallCount { get; private set; }
            public int MaximumConcurrent { get; private set; }
            public List<string> CapturedVersions { get; } = new List<string>();
            public TaskCompletionSource<bool> FirstStarted { get; } =
                new TaskCompletionSource<bool>();
            public TaskCompletionSource<bool> ReleaseFirst { get; } =
                new TaskCompletionSource<bool>();

            public async Task<SaveResult> SaveAsync(
                int slotId,
                SaveCaptureContext context,
                CancellationToken cancellationToken)
            {
                CallCount++;
                concurrent++;
                MaximumConcurrent = Math.Max(MaximumConcurrent, concurrent);
                CapturedVersions.Add(context.GameVersion);
                if (CallCount == 1)
                {
                    FirstStarted.TrySetResult(true);
                    await ReleaseFirst.Task;
                }

                concurrent--;
                return new SaveResult(SaveStatus.Success, slotId);
            }
        }
    }
}
