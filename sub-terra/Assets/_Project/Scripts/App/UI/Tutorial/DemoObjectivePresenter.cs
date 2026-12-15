using System;
using SubTerra.App.Audio;
using SubTerra.App.Tutorial;
using SubTerra.Shared.Audio;
using SubTerra.Shared.Localization;

namespace SubTerra.App.UI.Tutorial
{
    /// <summary>
    /// 목표 State 읽기 전용 표시 + dismiss 가능한 안내.
    /// 장시간 입력 잠금을 걸지 않으며, 위험 중에는 안내 입력을 양보한다.
    /// </summary>
    public sealed class DemoObjectivePresenter : IDisposable
    {
        private readonly IDemoObjectiveView view;
        private DemoObjectiveDirector director;
        private QuestRewardService rewards;
        private bool hazardActive;
        private bool guidanceOpen;
        private bool detailsOpen;
        private bool capacityOpen;
        private bool dumpOpen;
        private bool claimOpen;
        private bool inputLocked;
        private int viewedIndex;
        // 닫은 시작 브리핑이 같은 바인딩 안에서 진행 이벤트마다 다시 뜨지 않게 한다.
        private string dismissedGuidanceObjectiveId = string.Empty;

        public bool IsBound => director != null;
        public bool IsGuidanceOpen => guidanceOpen;
        public bool IsDetailsOpen => detailsOpen;
        public bool IsCapacityOpen => capacityOpen;
        public bool IsDumpOpen => dumpOpen;
        public bool IsClaimOpen => claimOpen;
        public bool IsInputLocked => inputLocked;
        public bool HazardActive => hazardActive;
        public int ViewedIndex => viewedIndex;

        public DemoObjectivePresenter(IDemoObjectiveView objectiveView)
        {
            view = objectiveView;
        }

        public void Bind(DemoObjectiveDirector objectiveDirector)
        {
            Bind(objectiveDirector, null);
        }

        public void Bind(DemoObjectiveDirector objectiveDirector, QuestRewardService rewardService)
        {
            Unbind();
            director = objectiveDirector;
            rewards = rewardService;
            if (director != null)
            {
                director.ProgressChanged += OnProgressChanged;
                LocalizationService.LanguageChanged += RefreshLocalizedText;
            }

            if (rewards != null)
            {
                rewards.CapacityBlocked += OnCapacityBlocked;
                rewards.GrantResolved += OnGrantResolved;
                rewards.ClaimOffered += OnClaimOffered;
            }

            inputLocked = false;
            viewedIndex = 0;
            view?.SetInputLocked(false);
            try
            {
                Render(director?.ReadModel ?? default);
                rewards?.SyncFromProgress();
            }
            finally
            {
                if (view is DemoObjectiveView questView) questView.SetCargoSfxQuiet(false);
            }
        }

        public void Unbind()
        {
            LocalizationService.LanguageChanged -= RefreshLocalizedText;
            if (view is DemoObjectiveView questView) questView.SetCargoSfxQuiet(true);
            if (director != null)
            {
                director.ProgressChanged -= OnProgressChanged;
                director = null;
            }

            if (rewards != null)
            {
                rewards.CapacityBlocked -= OnCapacityBlocked;
                rewards.GrantResolved -= OnGrantResolved;
                rewards.ClaimOffered -= OnClaimOffered;
                rewards = null;
            }

            guidanceOpen = false;
            detailsOpen = false;
            capacityOpen = false;
            dumpOpen = false;
            claimOpen = false;
            inputLocked = false;
            viewedIndex = 0;
            dismissedGuidanceObjectiveId = string.Empty;
            view?.SetGuidanceVisible(false);
            view?.SetDetailsVisible(false);
            view?.SetCapacityChoiceVisible(false);
            view?.SetDumpPanelVisible(false);
            view?.SetClaimVisible(false);
            view?.SetInputLocked(false);
            view?.SetDemoCompleteVisible(false, string.Empty);
        }

        public void Dispose()
        {
            Unbind();
        }

        /// <summary>구조·가스 긴급 상태가 켜지면 튜토리얼이 가리지 않도록 양보한다.</summary>
        public void SetHazardActive(bool active)
        {
            hazardActive = active;
            ApplyHazardYield();
        }

        public void OpenDetails()
        {
            if (director == null)
            {
                return;
            }

            viewedIndex = ResolveCurrentIndex();
            detailsOpen = true;
            RenderDetails();
            view?.SetDetailsVisible(true);
        }

        public void CloseDetails()
        {
            detailsOpen = false;
            view?.SetDetailsVisible(false);
        }

        /// <summary>B-180 ★: 퀘스트 상세창 이전/다음으로 실제로 넘어갔을 때 소리.</summary>
        public const SfxId QuestPageTurnSfx = SfxId.KeysPageTurn;

        public void ShowPreviousQuest()
        {
            if (!detailsOpen || viewedIndex <= 0)
            {
                return;
            }

            viewedIndex--;
            RenderDetails();
            SfxPlayer.Play(QuestPageTurnSfx);
        }

        public void ShowNextQuest()
        {
            if (!detailsOpen || viewedIndex >= DemoObjectiveIds.RequiredCount - 1)
            {
                return;
            }

            viewedIndex++;
            RenderDetails();
            SfxPlayer.Play(QuestPageTurnSfx);
        }

        public void ChooseDumpInventory()
        {
            // 화물 부족 창이 닫힌 뒤 늦게 들어온 클릭은 버린다(연타 중복 방지).
            if (!capacityOpen || rewards == null || !rewards.HasPending)
            {
                return;
            }

            capacityOpen = false;
            dumpOpen = true;
            view?.SetCapacityChoiceVisible(false);
            RenderDump();
            view?.SetDumpPanelVisible(true);
        }

        public void ChooseForfeitReward()
        {
            // 한 번 포기한 뒤 같은 연타가 다음 보상까지 포기하지 않게 한다.
            if (!capacityOpen)
            {
                return;
            }

            if (rewards == null || !rewards.HasPending)
            {
                CloseOverflow();
                return;
            }

            var result = rewards.ForfeitPending();
            if (result.NeedsPlayerChoice)
            {
                ShowCapacity(result);
                return;
            }

            CloseOverflow();
            if (result.IsAwaitingClaim)
            {
                ShowClaim(result);
            }
        }

        /// <summary>클리어 보상 팝업을 닫으면 그때 보상을 지급한다.</summary>
        public void ConfirmClaim()
        {
            if (rewards == null || !rewards.HasPending)
            {
                CloseClaim();
                return;
            }

            CloseClaim();
            var result = rewards.ClaimPending();
            if (result.NeedsPlayerChoice)
            {
                ShowCapacity(result);
                return;
            }

            if (result.IsAwaitingClaim)
            {
                ShowClaim(result);
            }
        }

        public void DumpMineral(string mineralId, int quantity)
        {
            if (rewards == null || !dumpOpen || string.IsNullOrEmpty(mineralId))
            {
                return;
            }

            // 5개·10개·필요·전부(int.MaxValue) 모두 보유 수로 자른다. TryReduceMineral은 보유보다 많으면 실패한다.
            var dumpQuantity = CargoDiscardMath.Clamp(quantity, QuantityOf(mineralId));
            if (dumpQuantity <= 0)
            {
                return;
            }

            rewards.Dump(mineralId, dumpQuantity);
            if (rewards.CanFitPending())
            {
                // 지급 직전 값(부족 0)을 한 번 그려 '공간 확보 완료'를 보여 준다. 표시만 하고 흐름은 그대로다.
                RenderDump();
                var retry = rewards.RetryPending();
                if (retry.NeedsPlayerChoice)
                {
                    RenderDump();
                    return;
                }

                CloseOverflow();
                return;
            }

            RenderDump();
        }

        public void CloseDumpPanel()
        {
            dumpOpen = false;
            view?.SetDumpPanelVisible(false);
            if (rewards == null)
            {
                CloseOverflow();
                return;
            }

            var retry = rewards.RetryPending();
            if (retry.NeedsPlayerChoice)
            {
                ShowCapacity(retry);
                return;
            }

            CloseOverflow();
            if (retry.IsAwaitingClaim)
            {
                ShowClaim(retry);
            }
        }

        public bool DismissGuidance()
        {
            if (director == null || !guidanceOpen)
            {
                return false;
            }

            var model = director.ReadModel;
            bool persistDismissal = director.TryDismissStartBriefing();
            guidanceOpen = false;
            dismissedGuidanceObjectiveId = model.ObjectiveId ?? string.Empty;
            view?.SetGuidanceVisible(false);
            // dismiss 직후 입력 잠금이 남지 않게 한다.
            SetInputLocked(false);

            if (model.ObjectiveId == DemoObjectiveIds.DemoEnd
                || model.IsDemoComplete)
            {
                director.NotifyDemoEndAcknowledged();
            }

            return persistDismissal;
        }

        public void Refresh()
        {
            Render(director?.ReadModel ?? default);
        }

        private void RefreshLocalizedText()
        {
            if (director == null) return;
            var model = director.ReadModel;
            view?.SetObjective(model);
            if (detailsOpen) RenderDetails();
            else view?.SetDetailsText(model.Title, model.Description, model.NextActionHint);
            if (guidanceOpen) view?.SetGuidanceText(model.GuidanceTitle, model.GuidanceBody);
            if (rewards == null) return;
            if (claimOpen) RenderClaimText(rewards.PendingObjectiveId, rewards.PendingReward);
            if (capacityOpen)
            {
                view?.SetCapacityChoiceText(CargoFullPopupText.Title, CargoFullPopupText.Guide);
                view?.SetCapacityChoice(rewards.DescribeCargoShortfall(), rewards.PendingReward);
            }
            if (dumpOpen) RenderDump();
        }

        private void OnProgressChanged(DemoObjectiveReadModel model)
        {
            Render(model);
        }

        private void OnCapacityBlocked(QuestRewardGrantResult result)
        {
            if (!result.NeedsPlayerChoice)
            {
                return;
            }

            ShowCapacity(result);
        }

        private void OnClaimOffered(QuestRewardGrantResult result)
        {
            if (!result.IsAwaitingClaim)
            {
                return;
            }

            ShowClaim(result);
        }

        private void OnGrantResolved(QuestRewardGrantResult result)
        {
            if (result.NeedsPlayerChoice)
            {
                return;
            }

            // B-180-1: 완료음(QuestReward)은 지급 시점이 아니라 완료 창의 체크가 나타날 때 QuestClearPopupMotion이 낸다.
            // 지급 규칙과 시점은 그대로이고 여기서는 소리를 내지 않는다.
            if (!rewards.HasPending)
            {
                CloseOverflow();
                CloseClaim();
            }

            if (detailsOpen)
            {
                RenderDetails();
            }
        }

        private void ShowClaim(QuestRewardGrantResult result)
        {
            dumpOpen = false;
            capacityOpen = false;
            claimOpen = true;
            view?.SetDumpPanelVisible(false);
            view?.SetCapacityChoiceVisible(false);
            RenderClaimText(result.ObjectiveId, result.Reward);
            view?.SetClaimVisible(true);
        }

        private void RenderClaimText(string objectiveId, QuestReward reward)
            => RenderClaimText(view, objectiveId, reward);

        internal static void RenderClaimText(IDemoObjectiveView view, string objectiveId, QuestReward reward)
        {
            var questTitle = DemoObjectiveCatalog.TryGet(objectiveId, out var definition)
                ? definition.Title
                : objectiveId;
            view?.SetClaimText(
                LocalizationService.Get("quest.claim_title"),
                questTitle,
                reward.FormatLocalized(),
                LocalizationService.Get("quest.claim_hint"));
            if (view is DemoObjectiveView questView)
            {
                questView.SetClaimProgress(
                    DemoObjectiveCatalog.IndexOf(objectiveId) + 1,
                    DemoObjectiveIds.RequiredCount);
                questView.SetClaimRewards(reward);
            }
        }

        private void CloseClaim()
        {
            claimOpen = false;
            view?.SetClaimVisible(false);
        }

        private void ShowCapacity(QuestRewardGrantResult result)
        {
            dumpOpen = false;
            claimOpen = false;
            capacityOpen = true;
            view?.SetDumpPanelVisible(false);
            view?.SetClaimVisible(false);
            view?.SetCapacityChoiceText(CargoFullPopupText.Title, CargoFullPopupText.Guide);
            var shortfall = rewards != null
                ? rewards.DescribeCargoShortfall()
                : CargoShortfallModel.From(0f, 0f, 0f);
            view?.SetCapacityChoice(shortfall, result.Reward);
            view?.SetCapacityChoiceVisible(true);
        }

        private void CloseOverflow()
        {
            capacityOpen = false;
            dumpOpen = false;
            view?.SetCapacityChoiceVisible(false);
            view?.SetDumpPanelVisible(false);
        }

        private void RenderDetails()
        {
            if (viewedIndex < 0)
            {
                viewedIndex = 0;
            }

            if (viewedIndex >= DemoObjectiveCatalog.All.Count)
            {
                viewedIndex = DemoObjectiveCatalog.All.Count - 1;
            }

            var definition = DemoObjectiveCatalog.All[viewedIndex];
            var completed = director?.CompletedCount ?? 0;
            var isDemoComplete = director != null && director.IsDemoComplete;
            var isCleared = viewedIndex < completed || isDemoComplete;
            var isCurrent = !isDemoComplete && viewedIndex == completed;
            var status = LocalizationService.Get(isCleared ? "quest.cleared" : isCurrent ? "quest.in_progress" : "quest.incomplete");
            var nextAction = isCleared ? string.Empty : definition.NextActionHint;
            view?.SetDetailsText(definition.Title, definition.Description, nextAction);
            view?.SetDetailsStatus(status);
            view?.SetDetailsReward(LocalizationService.Get("quest.reward_header") + ": " + definition.Reward.FormatLocalized());
            view?.SetDetailsIndex((viewedIndex + 1) + "/" + DemoObjectiveIds.RequiredCount);
            view?.SetDetailsNavInteractable(
                viewedIndex > 0,
                viewedIndex < DemoObjectiveIds.RequiredCount - 1);
            if (view is DemoObjectiveView questView)
            {
                questView.ApplyQuestDetailsVisual(
                    definition.Id,
                    definition.Reward,
                    isCleared,
                    isCurrent,
                    viewedIndex + 1,
                    DemoObjectiveIds.RequiredCount,
                    isDemoComplete || completed >= DemoObjectiveIds.RequiredCount);
            }
        }

        private void RenderDump()
        {
            view?.SetDumpSummary(rewards != null ? rewards.FormatDumpSummary() : string.Empty);
            view?.SetDumpChoice(
                rewards != null ? rewards.DescribeCargoShortfall() : CargoShortfallModel.From(0f, 0f, 0f),
                rewards != null ? rewards.PendingReward : QuestReward.None);
            view?.SetDumpRows(rewards != null ? rewards.GetDumpRowsForDisplay() : null);
        }

        private int ResolveCurrentIndex()
        {
            if (director == null)
            {
                return 0;
            }

            if (director.IsDemoComplete)
            {
                return DemoObjectiveIds.RequiredCount - 1;
            }

            var index = DemoObjectiveCatalog.IndexOf(director.CurrentObjectiveId);
            return index < 0 ? 0 : index;
        }

        private int QuantityOf(string mineralId)
        {
            var rows = rewards?.GetDumpRows();
            if (rows == null)
            {
                return 0;
            }

            for (var i = 0; i < rows.Count; i++)
            {
                if (rows[i].MineralId == mineralId)
                {
                    return rows[i].Quantity;
                }
            }

            return 0;
        }

        private void Render(DemoObjectiveReadModel model)
        {
            view?.SetObjective(model);
            if (detailsOpen)
            {
                viewedIndex = ResolveCurrentIndex();
                RenderDetails();
            }
            else
            {
                view?.SetDetailsText(model.Title, model.Description, model.NextActionHint);
            }

            if (model.ShowsDismissibleGuidance
                && model.ObjectiveId != dismissedGuidanceObjectiveId
                && (model.ObjectiveId != DemoObjectiveIds.MineBlock || director?.HasDismissedStartBriefing != true))
            {
                guidanceOpen = true;
                view?.SetGuidanceText(model.GuidanceTitle, model.GuidanceBody);
                // 닫기형 안내는 위험 중에도 켠다. 숨기면 경로 안내가 닫히지 못한다.
                view?.SetGuidanceVisible(true);
                view?.SetDemoCompleteVisible(false, string.Empty);
            }
            else
            {
                guidanceOpen = false;
                view?.SetGuidanceVisible(false);
                view?.SetDemoCompleteVisible(false, string.Empty);
            }

            // 안내는 닫기 가능. 전역 입력을 장시간 잠그지 않는다.
            SetInputLocked(false);
            ApplyHazardYield();
        }

        private void ApplyHazardYield()
        {
            var yield = UiLayerPriority.ShouldYieldTutorialInput(hazardActive);
            view?.SetHazardYield(yield);
            if (!guidanceOpen)
            {
                return;
            }

            // 닫기형 안내는 위험 HUD보다 아래 정렬만 하고 패널은 유지한다.
            if (yield && !ShouldKeepGuidanceVisibleDuringHazard())
            {
                view?.SetGuidanceVisible(false);
                return;
            }

            view?.SetGuidanceVisible(true);
        }

        private bool ShouldKeepGuidanceVisibleDuringHazard()
        {
            return director != null && director.ReadModel.ShowsDismissibleGuidance;
        }

        private void SetInputLocked(bool locked)
        {
            inputLocked = locked;
            view?.SetInputLocked(locked);
        }
    }
}
