using System;
using System.Collections.Generic;
using SubTerra.Shared;

namespace SubTerra.App.Save
{
    [Serializable]
    public sealed class GameSaveData
    {
        public int saveVersion = SaveVersions.Current;
        public string gameVersion = string.Empty;
        public long savedAtUtc;
        public string targetSceneName = string.Empty;
        public PlayerSaveData player = new PlayerSaveData();
        public ProgressSaveData progress = new ProgressSaveData();
        public RunSaveData run = new RunSaveData();
        public InventorySaveData inventory = new InventorySaveData();
        public UpgradeSaveData upgrades = new UpgradeSaveData();
        public OutpostSaveData outpost = new OutpostSaveData();
        public DroneSaveData drone = new DroneSaveData();
        public WorldSnapshotDto world = new WorldSnapshotDto();
        public PlayerPositionSaveData resumePosition;
        /// <summary>산소 0과 산소 항목이 없는 구세이브를 구분한다.</summary>
        public bool hasResumeOxygen;
        public float resumeOxygen;
        public bool hasResumeHealth;
        public float resumeHealth;
        /// <summary>마지막 광산 초기화 이후 누적 플레이 초. 3시간(10800)에 도달하면 자동 초기화.</summary>
        public double mineResetElapsedSeconds;
        /// <summary>연속 유료 초기화 횟수. 비용은 500G × 2^count. 시간 초기화 시 0.</summary>
        public int mineResetPaidCount;
        /// <summary>상단 전자시계 표시. 구세이브 마이그레이션에서 true로 채운다.</summary>
        public bool mineResetClockVisible = true;
    }

    [Serializable]
    public sealed class PlayerSaveData
    {
        public int energy;
        public int maxEnergy;
        public int gold;
        public float cargoWeight;
        public float unsettledValue;
        public float progress;
        /// <summary>B-208: PlayerGender 정수값. 항목이 없는 옛 저장은 0(남자)으로 읽힌다.</summary>
        public int gender;
    }

    [Serializable]
    public sealed class ProgressSaveData
    {
        public int completedObjectives;
        public bool hasSeenOutpostTutorial;
        public bool hasDismissedStartBriefing;
        /// <summary>현재 데모 목표 ID. 구버전 세이브는 빈 문자열 → 완료 개수로 폴백.</summary>
        public string currentObjectiveId = string.Empty;
        public bool isDemoComplete;
        public string pendingQuestRewardId = string.Empty;
        public int questRewardSettledCount;
        /// <summary>B-230 대화 기록이 있는 저장인지. 항목이 없는 옛 저장은 false로 읽힌다.</summary>
        public bool hasTutorialDialogueRecord;
        public List<string> seenTutorialDialogues = new List<string>();
        public List<string> pendingTutorialDialogues = new List<string>();
    }

    [Serializable]
    public sealed class RunSaveData
    {
        public int depth;
        public int maximumDepth;
        public bool isSafe;
        public int structuralRisk;
        public int gasExposure;
        public int lifecyclePhase;
    }

    [Serializable]
    public sealed class InventorySaveData
    {
        public float maxCapacity;
        public float currentWeight;
        public float unsettledValue;
        public List<QuantitySaveEntry> quantities = new List<QuantitySaveEntry>();
    }

    [Serializable]
    public sealed class QuantitySaveEntry
    {
        public string id = string.Empty;
        public int quantity;
    }

    [Serializable]
    public sealed class UpgradeSaveData
    {
        public List<UpgradeLevelSaveEntry> levels = new List<UpgradeLevelSaveEntry>();
        public List<string> unlockedZoneIds = new List<string>();
    }

    [Serializable]
    public sealed class UpgradeLevelSaveEntry
    {
        public string upgradeId = string.Empty;
        public int level;
    }

    [Serializable]
    public sealed class OutpostSaveData
    {
        public string checkpointId = string.Empty;
        public int checkpointX;
        public int checkpointY;
        public List<QuantitySaveEntry> storage = new List<QuantitySaveEntry>();
        public List<string> installedOutpostIds = new List<string>();
        /// <summary>충전소/보건소 인스턴스별 남은 재사용 초. 구세이브는 빈 목록.</summary>
        public List<FacilityCooldownSaveEntry> facilityCooldowns =
            new List<FacilityCooldownSaveEntry>();
    }

    [Serializable]
    public sealed class FacilityCooldownSaveEntry
    {
        public string instanceId = string.Empty;
        public double remainingSeconds;
    }

    [Serializable]
    public sealed class DroneSaveData
    {
        public List<DroneCooldownSaveEntry> dialogueCooldowns =
            new List<DroneCooldownSaveEntry>();
    }

    [Serializable]
    public sealed class DroneCooldownSaveEntry
    {
        public string templateId = string.Empty;
        public double lastShownAt;
    }
}
