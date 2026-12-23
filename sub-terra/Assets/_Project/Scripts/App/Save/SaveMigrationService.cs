using SubTerra.App.Core;
using SubTerra.App.Tutorial;

namespace SubTerra.App.Save
{
    public enum SaveMigrationStatus
    {
        Current = 0,
        Migrated = 1,
        InvalidOldVersion = 2,
        FutureVersion = 3,
        InvalidData = 4
    }

    public sealed class SaveMigrationService
    {
        public SaveMigrationStatus TryMigrate(GameSaveData data)
        {
            if (data == null || data.saveVersion < SaveVersions.First)
            {
                return SaveMigrationStatus.InvalidOldVersion;
            }

            if (data.saveVersion > SaveVersions.Current)
            {
                return SaveMigrationStatus.FutureVersion;
            }

            var migrated = false;
            while (data.saveVersion < SaveVersions.Current)
            {
                switch (data.saveVersion)
                {
                    case 1:
                        MigrateVersion1To2(data);
                        migrated = true;
                        break;
                    case 2:
                        MigrateVersion2To3(data);
                        migrated = true;
                        break;
                    case 3:
                        MigrateVersion3To4(data);
                        migrated = true;
                        break;
                    case 4:
                        MigrateVersion4To5(data);
                        migrated = true;
                        break;
                    case 5:
                        // 구세이브에는 종료 좌표가 없다. 원래 Scene 시작점을 유지한다.
                        data.resumePosition = null;
                        data.saveVersion = 6;
                        migrated = true;
                        break;
                    case 6:
                        MigrateVersion6To7(data);
                        migrated = true;
                        break;
                    default:
                        return SaveMigrationStatus.InvalidOldVersion;
                }
            }

            SaveDataValidator.NormalizeMissingCollections(data);
            return SaveDataValidator.TryValidate(data, out _)
                ? (migrated ? SaveMigrationStatus.Migrated : SaveMigrationStatus.Current)
                : SaveMigrationStatus.InvalidData;
        }

        private static void MigrateVersion1To2(GameSaveData data)
        {
            SaveDataValidator.NormalizeMissingCollections(data);
            if (string.IsNullOrWhiteSpace(data.targetSceneName))
            {
                data.targetSceneName = SceneNames.Integration;
            }

            // 구버전 월드 메타: Seed/생성기 버전 누락 시 안전한 기본값.
            if (data.world != null)
            {
                if (data.world.generatorVersion <= 0)
                {
                    data.world.generatorVersion = 1;
                }

                if (string.IsNullOrEmpty(data.world.version))
                {
                    data.world.version = "1.2";
                }
            }

            // 신규 Progress 필드 기본값(빈 목표 ID, 미완료 데모).
            if (data.progress != null && data.progress.currentObjectiveId == null)
            {
                data.progress.currentObjectiveId = string.Empty;
            }

            data.saveVersion = 2;
        }

        private static void MigrateVersion2To3(GameSaveData data)
        {
            SaveDataValidator.NormalizeMissingCollections(data);
            var progress = data.progress;
            if (progress == null)
            {
                data.saveVersion = 3;
                return;
            }

            if (progress.isDemoComplete)
            {
                progress.completedObjectives = DemoObjectiveIds.RequiredCount;
                progress.currentObjectiveId = DemoObjectiveIds.DemoEnd;
                data.saveVersion = 3;
                return;
            }

            var objectiveIndex = DemoObjectiveCatalog.IndexOf(progress.currentObjectiveId);
            var isAfterInsertedClinic = objectiveIndex
                > DemoObjectiveCatalog.IndexOf(DemoObjectiveIds.HealNearOutpost);
            var chargerWasAlreadyCompleted = progress.completedObjectives
                > DemoObjectiveCatalog.IndexOf(DemoObjectiveIds.ChargeNearOutpost);
            if (isAfterInsertedClinic || chargerWasAlreadyCompleted)
            {
                progress.completedObjectives = System.Math.Min(
                    DemoObjectiveIds.RequiredCount,
                    progress.completedObjectives + 1);
            }

            data.saveVersion = 3;
        }

        private static void MigrateVersion3To4(GameSaveData data)
        {
            SaveDataValidator.NormalizeMissingCollections(data);
            var progress = data.progress;
            if (progress != null)
            {
                // 구세이브는 보상을 이미 플레이한 것으로 보고 소급 지급하지 않는다.
                progress.pendingQuestRewardId ??= string.Empty;
                if (progress.questRewardSettledCount <= 0)
                {
                    progress.questRewardSettledCount = progress.completedObjectives;
                }
            }

            data.saveVersion = 4;
        }

        private static void MigrateVersion4To5(GameSaveData data)
        {
            SaveDataValidator.NormalizeMissingCollections(data);
            // 구세이브는 새 3시간 주기를 처음부터 시작한다. JsonUtility가 bool을 false로 둔 시계는 켠다.
            data.mineResetElapsedSeconds = 0d;
            data.mineResetPaidCount = 0;
            data.mineResetClockVisible = true;
            data.saveVersion = 5;
        }

        /// <summary>B-229: 회복 다음에 산소 퀘스트가 끼어들었다. 그 뒤를 하던 세이브는 산소 퀘스트를 끝낸 것으로 보고 한 칸 민다.</summary>
        private static void MigrateVersion6To7(GameSaveData data)
        {
            SaveDataValidator.NormalizeMissingCollections(data);
            var progress = data.progress;
            if (progress != null)
            {
                var insertedIndex = DemoObjectiveCatalog.IndexOf(DemoObjectiveIds.OxygenNearOutpost);
                if (progress.isDemoComplete)
                {
                    progress.completedObjectives = DemoObjectiveIds.RequiredCount;
                    progress.currentObjectiveId = DemoObjectiveIds.DemoEnd;
                }
                else
                {
                    progress.completedObjectives = ShiftAfterInserted(progress.completedObjectives, insertedIndex);
                }

                // 보상 정산 순번도 같은 만큼 밀어 뒤쪽 퀘스트 보상이 두 번 나오지 않게 한다.
                progress.questRewardSettledCount = ShiftAfterInserted(progress.questRewardSettledCount, insertedIndex);
            }

            data.saveVersion = 7;
        }

        // 옛 순서에서 회복까지 끝낸 개수가 새 퀘스트의 순번과 같다. 그 이상이면 새 퀘스트보다 뒤에 있던 세이브다.
        private static int ShiftAfterInserted(int count, int insertedIndex)
        {
            return count >= insertedIndex
                ? System.Math.Min(DemoObjectiveIds.RequiredCount, count + 1)
                : count;
        }
    }
}
