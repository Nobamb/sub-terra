using System;
using System.Collections.Generic;
using SubTerra.App.Drone.Dialogue;
using SubTerra.App.Core;
using SubTerra.Shared;

namespace SubTerra.App.Save
{
    public interface IRestoredStateReceiver
    {
        bool RestoreBState(RestoredSaveState state);
    }

    public interface IWorldSnapshotResolver
    {
        IWorldSnapshotProvider Resolve();
    }

    public interface IDerivedStateRecalculator
    {
        bool Recalculate();
    }

    public interface ILoadedUiGate
    {
        void SetReady(bool ready);
    }

    /// <summary>
    /// 이어하기 월드 복원·파생 재계산 완료를 Integration binder 등에 알린다.
    /// App 어셈블리가 GameplayIntegration을 참조하지 않도록 계약만 둔다.
    /// </summary>
    public interface IIntegrationRestoreListener
    {
        void NotifyWorldRestored();
        void NotifyDerivedRecalculated();
    }

    public enum ContinueStatus
    {
        Success = 0,
        LoadFailed = 1,
        StateRestoreFailed = 2,
        SceneLoadFailed = 3,
        WorldProviderMissing = 4,
        WorldRestoreFailed = 5,
        RecalculationFailed = 6,
        PlayerPositionRestoreFailed = 7,
        PlayerOxygenRestoreFailed = 8,
        PlayerHealthRestoreFailed = 9
    }

    public sealed class ContinueResult
    {
        public ContinueStatus Status { get; }
        public LoadResult Load { get; }
        public bool IsSuccess => Status == ContinueStatus.Success;

        public ContinueResult(ContinueStatus status, LoadResult load)
        {
            Status = status;
            Load = load;
        }
    }

    /// <summary>B State → Scene → A World → 파생 재계산 → UI 순서를 고정한다.</summary>
    public sealed class ContinueService
    {
        private readonly LoadService loadService;
        private readonly IRestoredStateReceiver stateReceiver;
        private readonly ISceneLoader scenes;
        private readonly IWorldSnapshotResolver worldResolver;
        private readonly IDerivedStateRecalculator recalculator;
        private readonly ILoadedUiGate uiGate;
        private readonly IPlayerPositionPersistence playerPosition;
        private readonly IPlayerOxygenPersistence playerOxygen;
        private readonly IPlayerHealthPersistence playerHealth;

        public ContinueService(
            LoadService loader,
            IRestoredStateReceiver restoredStateReceiver,
            ISceneLoader sceneLoader,
            IWorldSnapshotResolver snapshotResolver,
            IDerivedStateRecalculator derivedStateRecalculator,
            ILoadedUiGate loadedUiGate,
            IPlayerPositionPersistence positionPersistence = null,
            IPlayerOxygenPersistence oxygenPersistence = null,
            IPlayerHealthPersistence healthPersistence = null)
        {
            loadService = loader ?? throw new ArgumentNullException(nameof(loader));
            stateReceiver = restoredStateReceiver
                ?? throw new ArgumentNullException(nameof(restoredStateReceiver));
            scenes = sceneLoader ?? throw new ArgumentNullException(nameof(sceneLoader));
            worldResolver = snapshotResolver
                ?? throw new ArgumentNullException(nameof(snapshotResolver));
            recalculator = derivedStateRecalculator
                ?? throw new ArgumentNullException(nameof(derivedStateRecalculator));
            uiGate = loadedUiGate ?? throw new ArgumentNullException(nameof(loadedUiGate));
            playerPosition = positionPersistence;
            playerOxygen = oxygenPersistence;
            playerHealth = healthPersistence;
        }

        public ContinueResult Continue(int slotId)
        {
            uiGate.SetReady(false);
            var load = loadService.Load(slotId);
            if (!load.IsSuccess || load.State == null)
            {
                return new ContinueResult(ContinueStatus.LoadFailed, load);
            }

            if (!stateReceiver.RestoreBState(load.State))
            {
                return new ContinueResult(ContinueStatus.StateRestoreFailed, load);
            }

            if (!scenes.Load(load.State.TargetSceneName))
            {
                return new ContinueResult(ContinueStatus.SceneLoadFailed, load);
            }

            if (RequiresWorldRestore(load.State.TargetSceneName))
            {
                var world = worldResolver.Resolve();
                if (world == null)
                {
                    return new ContinueResult(ContinueStatus.WorldProviderMissing, load);
                }

                try
                {
                    // generatorVersion 불일치 등 기본 월드 재생성 실패 시 명시적으로 실패한다.
                    if (!world.RestoreSnapshot(load.State.World))
                    {
                        return new ContinueResult(ContinueStatus.WorldRestoreFailed, load);
                    }
                }
                catch
                {
                    return new ContinueResult(ContinueStatus.WorldRestoreFailed, load);
                }

                if (!recalculator.Recalculate())
                {
                    return new ContinueResult(ContinueStatus.RecalculationFailed, load);
                }
            }

            if (RequiresWorldRestore(load.State.TargetSceneName)
                && load.State.ResumePosition != null
                && (playerPosition == null || !playerPosition.TryRestorePlayerPosition(load.State.ResumePosition)))
            {
                return new ContinueResult(ContinueStatus.PlayerPositionRestoreFailed, load);
            }

            if (!TryRestoreOxygen(load.State, playerOxygen))
            {
                return new ContinueResult(ContinueStatus.PlayerOxygenRestoreFailed, load);
            }

            if (!TryRestoreHealth(load.State, playerHealth))
            {
                return new ContinueResult(ContinueStatus.PlayerHealthRestoreFailed, load);
            }

            uiGate.SetReady(true);
            return new ContinueResult(ContinueStatus.Success, load);
        }

        internal static bool RequiresWorldRestore(string sceneName)
        {
            return sceneName != SceneNames.SurfaceBase;
        }

        internal static bool TryRestoreHealth(RestoredSaveState state, IPlayerHealthPersistence persistence)
        {
            return state.ResumeHealth is not float health
                || (persistence != null && persistence.TryRestorePlayerHealth(health));
        }

        internal static bool TryRestoreOxygen(RestoredSaveState state, IPlayerOxygenPersistence persistence)
        {
            return state.ResumeOxygen is not float remaining
                || (persistence != null && persistence.TryRestorePlayerOxygen(remaining));
        }
    }

    public static class DroneSaveRestorer
    {
        public static bool TryRestore(
            DroneSaveData data,
            TemplateDialogueGenerator generator)
        {
            if (data?.dialogueCooldowns == null || generator == null)
            {
                return false;
            }

            var entries = new List<DroneDialogueCooldownState>(
                data.dialogueCooldowns.Count);
            for (var i = 0; i < data.dialogueCooldowns.Count; i++)
            {
                entries.Add(new DroneDialogueCooldownState(
                    data.dialogueCooldowns[i].templateId,
                    data.dialogueCooldowns[i].lastShownAt));
            }

            return generator.TryRestoreCooldowns(entries);
        }
    }
}
