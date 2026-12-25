using System;
using SubTerra.App.Outpost;
using SubTerra.Shared;

namespace SubTerra.App.State
{
    /// <summary>구조 안정도 표시 등급. A 계산 결과 수신용이며 UI에서 재계산하지 않는다.</summary>
    public enum StructuralRiskLevel
    {
        Safe = 0,
        Caution = 1,
        Critical = 2,
        Imminent = 3
    }

    /// <summary>가스 노출 표시 등급. A 계산 결과 수신용이며 UI에서 재계산하지 않는다.</summary>
    public enum GasRiskLevel
    {
        Safe = 0,
        Elevated = 1,
        Hazard = 2
    }

    /// <summary>Run의 명시적 진행 단계. 장면 전환 중에는 Returning으로 잠가 중복 귀환을 막는다.</summary>
    public enum RunLifecyclePhase
    {
        Ready = 0,
        Active = 1,
        Returning = 2,
        Completed = 3
    }

    /// <summary>전력 현재/최대 읽기 모델. HUD 이벤트 payload.</summary>
    public readonly struct EnergyReadModel
    {
        public int Current { get; }
        public int Max { get; }

        public EnergyReadModel(int current, int max)
        {
            Current = current;
            Max = max;
        }
    }

    /// <summary>화물 중량·미정산 가치 읽기 모델. HUD 이벤트 payload.</summary>
    public readonly struct InventoryReadModel
    {
        public float CargoWeight { get; }
        public float UnsettledValue { get; }

        public InventoryReadModel(float cargoWeight, float unsettledValue)
        {
            CargoWeight = cargoWeight;
            UnsettledValue = unsettledValue;
        }
    }

    /// <summary>건설 선택 읽기 모델. 빈 ID는 미선택.</summary>
    public readonly struct BuildingSelectionReadModel
    {
        public string BuildingId { get; }
        public string DisplayName { get; }

        public BuildingSelectionReadModel(string buildingId, string displayName)
        {
            BuildingId = buildingId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
        }

        public bool HasSelection => !string.IsNullOrEmpty(BuildingId);
    }

    /// <summary>
    /// 플레이어 런타임 수치. Unity Object 참조를 두지 않는다.
    /// </summary>
    [Serializable]
    public sealed class PlayerState
    {
        public int Energy { get; private set; }
        public int MaxEnergy { get; private set; }
        public int Gold { get; private set; }
        public float Cargo { get; private set; }
        public float UnsettledValue { get; private set; }
        public float Progress { get; private set; }
        /// <summary>B-208: 캐릭터 성별. 새 게임·옛 저장의 기본은 남자다.</summary>
        public PlayerGender Gender { get; private set; }

        private PlayerState() { }

        // 세이브 복원·테스트 대역에서 값 조립용. 외부에서 소유 GameState 교체는 FromParts로만 한다.
        public PlayerState(int energy, int gold, float cargo, float progress)
            : this(energy, 100, gold, cargo, 0f, progress)
        {
        }

        public PlayerState(int energy, int maxEnergy, int gold, float cargo, float unsettledValue, float progress)
        {
            Energy = energy;
            MaxEnergy = maxEnergy < 0 ? 0 : maxEnergy;
            Gold = gold;
            Cargo = cargo;
            UnsettledValue = unsettledValue;
            Progress = progress;
        }

        /// <summary>의도 기반 골드 변경. 음수는 차감으로 처리하되 0 미만으로 내려가지 않는다.</summary>
        public void AddGold(int amount)
        {
            var next = Gold + amount;
            Gold = next < 0 ? 0 : next;
        }

        internal void ApplyEnergy(int current, int max)
        {
            Energy = current < 0 ? 0 : current;
            MaxEnergy = max < 0 ? 0 : max;
            if (Energy > MaxEnergy)
            {
                Energy = MaxEnergy;
            }
        }

        internal void ApplyGold(int gold)
        {
            Gold = gold < 0 ? 0 : gold;
        }

        internal void ApplyCargo(float cargo)
        {
            Cargo = cargo < 0f ? 0f : cargo;
        }

        internal void ApplyUnsettledValue(float value)
        {
            UnsettledValue = value < 0f ? 0f : value;
        }

        internal void ApplyGender(PlayerGender gender)
        {
            Gender = gender == PlayerGender.Female ? PlayerGender.Female : PlayerGender.Male;
        }
    }

    /// <summary>진행 목표 카운트·현재 데모 목표 ID. 하위 시스템 교체 없이 GameState가 소유한다.</summary>
    [Serializable]
    public sealed class ProgressState
    {
        public int CompletedObjectives { get; private set; }
        public bool HasSeenOutpostTutorial { get; private set; }
        public bool HasDismissedStartBriefing { get; private set; }
        /// <summary>현재 데모 목표 영구 ID. 비어 있으면 복원 시 완료 개수로 폴백한다.</summary>
        public string CurrentObjectiveId { get; private set; }
        public bool IsDemoComplete { get; private set; }
        /// <summary>화물 부족으로 지급을 보류 중인 퀘스트 ID. 없으면 빈 문자열.</summary>
        public string PendingQuestRewardId { get; private set; }
        /// <summary>보상을 수령했거나 포기한 퀘스트 개수. 완료 개수보다 클 수 없다.</summary>
        public int QuestRewardSettledCount { get; private set; }
        /// <summary>B-230 본 튜토리얼 대화 기록.</summary>
        public TutorialDialogueRecord Dialogues { get; private set; } = new TutorialDialogueRecord();

        private ProgressState() { }

        public ProgressState(
            int completedObjectives,
            bool hasSeenOutpostTutorial = false,
            string currentObjectiveId = null,
            bool isDemoComplete = false,
            string pendingQuestRewardId = null,
            int questRewardSettledCount = 0,
            bool hasDismissedStartBriefing = false,
            TutorialDialogueRecord dialogues = null)
        {
            Dialogues = dialogues ?? new TutorialDialogueRecord();
            CompletedObjectives = completedObjectives < 0 ? 0 : completedObjectives;
            HasSeenOutpostTutorial = hasSeenOutpostTutorial;
            HasDismissedStartBriefing = hasDismissedStartBriefing;
            CurrentObjectiveId = currentObjectiveId ?? string.Empty;
            IsDemoComplete = isDemoComplete;
            PendingQuestRewardId = pendingQuestRewardId ?? string.Empty;
            QuestRewardSettledCount = questRewardSettledCount < 0 ? 0 : questRewardSettledCount;
        }

        internal bool TryDismissStartBriefing()
        {
            if (HasDismissedStartBriefing) return false;
            HasDismissedStartBriefing = true;
            return true;
        }

        internal void MarkOutpostTutorialSeen()
        {
            HasSeenOutpostTutorial = true;
        }

        internal void ApplyDemoProgress(string objectiveId, int completedCount, bool isDemoComplete)
        {
            CurrentObjectiveId = objectiveId ?? string.Empty;
            CompletedObjectives = completedCount < 0 ? 0 : completedCount;
            IsDemoComplete = isDemoComplete;
        }

        internal void ApplyQuestRewardSettlement(string pendingQuestRewardId, int settledCount)
        {
            PendingQuestRewardId = pendingQuestRewardId ?? string.Empty;
            QuestRewardSettledCount = settledCount < 0 ? 0 : settledCount;
        }
    }

    /// <summary>현재 Run(깊이·위험) 상태. 직렬화 가능한 값만 보관한다.</summary>
    [Serializable]
    public sealed class RunState
    {
        public int Depth { get; private set; }
        public int MaximumDepth { get; private set; }
        public bool IsSafe { get; private set; }
        public StructuralRiskLevel StructuralRisk { get; private set; }
        public GasRiskLevel GasExposure { get; private set; }
        public RunLifecyclePhase LifecyclePhase { get; private set; }

        private RunState() { }

        public RunState(int depth, bool safe)
            : this(depth, safe, StructuralRiskLevel.Safe, GasRiskLevel.Safe)
        {
        }

        public RunState(int depth, bool safe, StructuralRiskLevel structuralRisk, GasRiskLevel gasExposure)
            : this(depth, depth, safe, structuralRisk, gasExposure, RunLifecyclePhase.Ready)
        {
        }

        public RunState(
            int depth,
            int maximumDepth,
            bool safe,
            StructuralRiskLevel structuralRisk,
            GasRiskLevel gasExposure,
            RunLifecyclePhase lifecyclePhase)
        {
            Depth = depth < 0 ? 0 : depth;
            MaximumDepth = maximumDepth < Depth ? Depth : maximumDepth;
            IsSafe = safe;
            StructuralRisk = structuralRisk;
            GasExposure = gasExposure;
            LifecyclePhase = lifecyclePhase;
        }

        internal void ApplyDepth(int depth)
        {
            Depth = depth < 0 ? 0 : depth;
            if (Depth > MaximumDepth)
            {
                MaximumDepth = Depth;
            }
        }

        internal void ResetForNewRun()
        {
            Depth = 0;
            MaximumDepth = 0;
            IsSafe = true;
            StructuralRisk = StructuralRiskLevel.Safe;
            GasExposure = GasRiskLevel.Safe;
            LifecyclePhase = RunLifecyclePhase.Active;
        }

        internal void ApplyLifecyclePhase(RunLifecyclePhase phase)
        {
            LifecyclePhase = phase;
        }

        internal void ApplyStructuralRisk(StructuralRiskLevel level)
        {
            StructuralRisk = level;
        }

        internal void ApplyGasExposure(GasRiskLevel level)
        {
            GasExposure = level;
        }

        internal void ApplyIsSafe(bool safe)
        {
            IsSafe = safe;
        }
    }

    /// <summary>
    /// 전역 게임 상태 루트. Player/Progress/Run을 소유하며
    /// 외부에서 하위 State 인스턴스를 임의 교체하지 못하게 한다.
    /// HUD 변경 이벤트는 의도 메서드 경로에서만 발행하고 동일 값 재설정은 억제한다.
    /// </summary>
    [Serializable]
    public sealed class GameState
    {
        public PlayerState Player { get; private set; }
        public ProgressState Progress { get; private set; }
        public RunState Run { get; private set; }
        public OutpostState Outpost { get; private set; }
        public MineResetCycleState MineResetCycle { get; private set; }

        public string SelectedBuildingId { get; private set; }
        public string SelectedBuildingDisplayName { get; private set; }
        public string InteractionPrompt { get; private set; }

        public event Action<EnergyReadModel> EnergyChanged;
        public event Action<int> CreditsChanged;
        public event Action<InventoryReadModel> InventoryChanged;
        public event Action<int> DepthChanged;
        public event Action<StructuralRiskLevel> StructuralRiskChanged;
        public event Action<GasRiskLevel> GasExposureChanged;
        public event Action<BuildingSelectionReadModel> BuildingSelectionChanged;
        public event Action<string> InteractionPromptChanged;
        public event Action DemoProgressChanged;
        public event Action MineResetCycleChanged;
        public event Action<PlayerGender> PlayerGenderChanged;

        private GameState() { }

        /// <summary>새 게임용 안전 기본값. 골드·화물 0, 전력 100/100, 안전 Run, 선택 없음.</summary>
        public static GameState CreateNew()
        {
            return new GameState
            {
                Player = new PlayerState(100, 100, 0, 0f, 0f, 0f),
                Progress = new ProgressState(0),
                Run = new RunState(0, true, StructuralRiskLevel.Safe, GasRiskLevel.Safe),
                Outpost = new OutpostState(),
                MineResetCycle = new MineResetCycleState(),
                SelectedBuildingId = string.Empty,
                SelectedBuildingDisplayName = string.Empty,
                InteractionPrompt = string.Empty
            };
        }

        /// <summary>
        /// 세이브 복원용 팩터리. 하위 상태가 하나라도 없으면 null을 반환해
        /// 불완전한 상태로 MainMenu에 진입하지 않게 한다.
        /// </summary>
        public static GameState FromParts(
            PlayerState player,
            ProgressState progress,
            RunState run,
            OutpostState outpost = null,
            MineResetCycleState mineResetCycle = null)
        {
            if (player == null || progress == null || run == null)
            {
                return null;
            }

            return new GameState
            {
                Player = player,
                Progress = progress,
                Run = run,
                Outpost = outpost ?? new OutpostState(),
                MineResetCycle = mineResetCycle ?? new MineResetCycleState(),
                SelectedBuildingId = string.Empty,
                SelectedBuildingDisplayName = string.Empty,
                InteractionPrompt = string.Empty
            };
        }

        /// <summary>부트스트랩·세이브 경로에서 사용 가능한 완전 상태인지 검사한다.</summary>
        public static bool IsComplete(GameState state)
        {
            return state != null
                && state.Player != null
                && state.Progress != null
                && state.Run != null
                && state.Outpost != null
                && state.MineResetCycle != null;
        }

        public EnergyReadModel GetEnergy()
        {
            return new EnergyReadModel(Player.Energy, Player.MaxEnergy);
        }

        public InventoryReadModel GetInventory()
        {
            return new InventoryReadModel(Player.Cargo, Player.UnsettledValue);
        }

        public BuildingSelectionReadModel GetBuildingSelection()
        {
            return new BuildingSelectionReadModel(SelectedBuildingId, SelectedBuildingDisplayName);
        }

        /// <summary>전력 현재/최대 설정. 동일 값이면 이벤트를 발행하지 않는다.</summary>
        public void SetEnergy(int current, int max)
        {
            if (Player.Energy == current && Player.MaxEnergy == max)
            {
                return;
            }

            Player.ApplyEnergy(current, max);
            EnergyChanged?.Invoke(GetEnergy());
        }

        /// <summary>현재 전력만 변경. 최대는 유지한다.</summary>
        public void SetCurrentEnergy(int current)
        {
            SetEnergy(current, Player.MaxEnergy);
        }

        /// <summary>골드 절대값 설정. 동일 값이면 이벤트 없음.</summary>
        public void SetGold(int gold)
        {
            var clamped = gold < 0 ? 0 : gold;
            if (Player.Gold == clamped)
            {
                return;
            }

            Player.ApplyGold(clamped);
            CreditsChanged?.Invoke(Player.Gold);
        }

        /// <summary>의도 기반 골드 증감. 실제 값이 바뀔 때만 CreditsChanged를 발행한다.</summary>
        public void AddGold(int amount)
        {
            var before = Player.Gold;
            Player.AddGold(amount);
            if (Player.Gold == before)
            {
                return;
            }

            CreditsChanged?.Invoke(Player.Gold);
        }

        /// <summary>화물 중량 설정. 동일 값이면 이벤트 없음.</summary>
        public void SetCargoWeight(float weight)
        {
            var clamped = weight < 0f ? 0f : weight;
            if (Approximately(Player.Cargo, clamped))
            {
                return;
            }

            Player.ApplyCargo(clamped);
            InventoryChanged?.Invoke(GetInventory());
        }

        /// <summary>미정산 가치 설정. 동일 값이면 이벤트 없음.</summary>
        public void SetUnsettledValue(float value)
        {
            var clamped = value < 0f ? 0f : value;
            if (Approximately(Player.UnsettledValue, clamped))
            {
                return;
            }

            Player.ApplyUnsettledValue(clamped);
            InventoryChanged?.Invoke(GetInventory());
        }

        /// <summary>화물·가치를 한 번에 갱신. 둘 다 같으면 이벤트 없음.</summary>
        public void SetInventory(float cargoWeight, float unsettledValue)
        {
            var cargo = cargoWeight < 0f ? 0f : cargoWeight;
            var value = unsettledValue < 0f ? 0f : unsettledValue;
            if (Approximately(Player.Cargo, cargo) && Approximately(Player.UnsettledValue, value))
            {
                return;
            }

            Player.ApplyCargo(cargo);
            Player.ApplyUnsettledValue(value);
            InventoryChanged?.Invoke(GetInventory());
        }

        /// <summary>B-208: 캐릭터 성별 설정. 정의되지 않은 값은 남자로 본다. 동일 값이면 이벤트 없음.</summary>
        public void SetPlayerGender(PlayerGender gender)
        {
            var before = Player.Gender;
            Player.ApplyGender(gender);
            if (Player.Gender == before)
            {
                return;
            }

            PlayerGenderChanged?.Invoke(Player.Gender);
        }

        /// <summary>깊이 설정. 동일 값이면 이벤트 없음.</summary>
        public void SetDepth(int depth)
        {
            var clamped = depth < 0 ? 0 : depth;
            if (Run.Depth == clamped)
            {
                return;
            }

            Run.ApplyDepth(clamped);
            DepthChanged?.Invoke(Run.Depth);
        }

        /// <summary>새 탐사 Run을 시작하며 이전 Run의 깊이·위험 상태를 초기화한다.</summary>
        public void BeginRun()
        {
            var wasAtZero = Run.Depth == 0;
            Run.ResetForNewRun();
            if (!wasAtZero)
            {
                DepthChanged?.Invoke(Run.Depth);
            }
            StructuralRiskChanged?.Invoke(Run.StructuralRisk);
            GasExposureChanged?.Invoke(Run.GasExposure);
        }

        public void SetRunLifecyclePhase(RunLifecyclePhase phase)
        {
            Run.ApplyLifecyclePhase(phase);
        }

        /// <summary>구조 안정도 표시 등급 설정. 동일 값이면 이벤트 없음.</summary>
        public void SetStructuralRisk(StructuralRiskLevel level)
        {
            if (Run.StructuralRisk == level)
            {
                return;
            }

            Run.ApplyStructuralRisk(level);
            StructuralRiskChanged?.Invoke(Run.StructuralRisk);
        }

        /// <summary>가스 노출 표시 등급 설정. 동일 값이면 이벤트 없음.</summary>
        public void SetGasExposure(GasRiskLevel level)
        {
            if (Run.GasExposure == level)
            {
                return;
            }

            Run.ApplyGasExposure(level);
            GasExposureChanged?.Invoke(Run.GasExposure);
        }

        /// <summary>건설 선택 설정. 빈 ID는 미선택. 동일 값이면 이벤트 없음.</summary>
        public void SetBuildingSelection(string buildingId, string displayName = null)
        {
            var id = buildingId ?? string.Empty;
            var name = displayName ?? string.Empty;
            if (SelectedBuildingId == id && SelectedBuildingDisplayName == name)
            {
                return;
            }

            SelectedBuildingId = id;
            SelectedBuildingDisplayName = name;
            BuildingSelectionChanged?.Invoke(GetBuildingSelection());
        }

        /// <summary>상호작용 안내 문구 설정. 동일 값이면 이벤트 없음.</summary>
        public void SetInteractionPrompt(string prompt)
        {
            var text = prompt ?? string.Empty;
            if (InteractionPrompt == text)
            {
                return;
            }

            InteractionPrompt = text;
            InteractionPromptChanged?.Invoke(InteractionPrompt);
        }

        /// <summary>첫 전진기지 튜토리얼 표시 여부를 저장 가능한 진행 상태에 기록한다.</summary>
        public void MarkOutpostTutorialSeen()
        {
            Progress?.MarkOutpostTutorialSeen();
        }

        /// <summary>
        /// 데모 목표 ID·완료 개수를 진행 State에 반영한다.
        /// TutorialDirector만 호출하며, 자원·위험 수치는 건드리지 않는다.
        /// </summary>
        public void SetDemoProgress(string objectiveId, int completedCount, bool isDemoComplete)
        {
            if (Progress == null)
            {
                return;
            }

            var id = objectiveId ?? string.Empty;
            var count = completedCount < 0 ? 0 : completedCount;
            if (Progress.CurrentObjectiveId == id
                && Progress.CompletedObjectives == count
                && Progress.IsDemoComplete == isDemoComplete)
            {
                return;
            }

            Progress.ApplyDemoProgress(id, count, isDemoComplete);
            DemoProgressChanged?.Invoke();
        }

        /// <summary>광산 초기화 주기와 충전소/보건소 재사용 대기를 같은 플레이 경과로 줄인다.</summary>
        public void AddMineResetElapsed(double deltaSeconds)
        {
            MineResetCycle?.AddElapsed(deltaSeconds);
            Outpost?.AddElapsed(deltaSeconds);
        }

        /// <summary>상단 전자시계 표시 여부. 동일 값이면 이벤트를 발행하지 않는다.</summary>
        public void SetMineResetClockVisible(bool visible)
        {
            if (MineResetCycle == null || MineResetCycle.ClockVisible == visible)
            {
                return;
            }

            MineResetCycle.SetClockVisible(visible);
            MineResetCycleChanged?.Invoke();
        }

        /// <summary>유료/시간 초기화 직후 HUD·지상 버튼이 새 비용과 남은 시간을 읽게 한다.</summary>
        internal void NotifyMineResetCycleChanged()
        {
            MineResetCycleChanged?.Invoke();
        }

#if UNITY_EDITOR || SUBTERRA_BUILD_DEVELOPMENT
        private bool hasNextPaidResetFeeOverride;
        private int nextPaidResetFeeOverride;

        internal void SetNextPaidResetFeeOverride(int feeGold)
        {
            hasNextPaidResetFeeOverride = true;
            nextPaidResetFeeOverride = feeGold < 0 ? 0 : feeGold;
        }

        internal bool TryPeekNextPaidResetFeeOverride(out int feeGold)
        {
            feeGold = nextPaidResetFeeOverride;
            return hasNextPaidResetFeeOverride;
        }

        internal void ConsumeNextPaidResetFeeOverride()
        {
            hasNextPaidResetFeeOverride = false;
            nextPaidResetFeeOverride = 0;
        }
#endif

        /// <summary>퀘스트 보상 수령/포기/보류 상태를 저장 가능한 진행 State에 기록한다.</summary>
        public void SetQuestRewardSettlement(string pendingQuestRewardId, int settledCount)
        {
            if (Progress == null)
            {
                return;
            }

            var pending = pendingQuestRewardId ?? string.Empty;
            var count = settledCount < 0 ? 0 : settledCount;
            if (Progress.PendingQuestRewardId == pending
                && Progress.QuestRewardSettledCount == count)
            {
                return;
            }

            Progress.ApplyQuestRewardSettlement(pending, count);
        }

        private static bool Approximately(float a, float b)
        {
            return Math.Abs(a - b) < 0.0001f;
        }
    }
}
