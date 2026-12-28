using System;
using SubTerra.App.State;

namespace SubTerra.App.Tutorial
{
    /// <summary>
    /// B-230 지금 보여 줄 대화를 진행 State에서 고른다. 순서는 프롤로그 → 퀘스트 → 완료 → 특수다.
    /// 지난 퀘스트의 대화는 쌓아 두지 않아 현재 퀘스트 것만 나온다.
    /// </summary>
    public static class TutorialDialogueSchedule
    {
        /// <summary>튜토리얼 안내를 끈 상태면 나올 차례인 대화를 본 것으로 기록하고 null을 돌려준다.</summary>
        public static string Next(ProgressState progress, bool enabled)
        {
            while (true)
            {
                var due = Due(progress);
                if (due == null || enabled) return due;
                progress.Dialogues.MarkSeen(due);
            }
        }

        /// <summary>대화 기록이 생기기 전 저장: 프롤로그와 이미 끝낸 퀘스트의 대화는 본 것으로 본다.</summary>
        public static TutorialDialogueRecord RecordForOldSave(
            int completedObjectives, string currentObjectiveId, bool isDemoComplete)
        {
            var record = new TutorialDialogueRecord();
            record.MarkSeen(TutorialDialogueCatalog.Prologue);
            var current = Array.IndexOf(DemoObjectiveIds.Ordered, currentObjectiveId);
            var cleared = isDemoComplete ? DemoObjectiveIds.RequiredCount
                : current >= 0 ? current : completedObjectives;
            for (var i = 0; i < cleared && i < DemoObjectiveIds.RequiredCount; i++)
                record.MarkSeen(TutorialDialogueCatalog.ForQuestIndex(i));
            if (isDemoComplete) record.MarkSeen(TutorialDialogueCatalog.Complete);
            return record;
        }

        private static string Due(ProgressState progress)
        {
            if (progress == null) return null;
            var record = progress.Dialogues;
            if (progress.IsDemoComplete)
            {
                if (!record.IsSeen(TutorialDialogueCatalog.Complete)) return TutorialDialogueCatalog.Complete;
            }
            else
            {
                var isFirst = progress.CurrentObjectiveId == DemoObjectiveIds.MineBlock;
                // 생존자 브리핑을 닫기 전에는 아무 대화도 띄우지 않는다.
                if (isFirst && !progress.HasDismissedStartBriefing) return null;
                if (isFirst && !record.IsSeen(TutorialDialogueCatalog.Prologue)) return TutorialDialogueCatalog.Prologue;
                var quest = TutorialDialogueCatalog.ForObjective(progress.CurrentObjectiveId);
                if (quest != null && !record.IsSeen(quest)) return quest;
            }

            return record.Pending.Count > 0 ? record.Pending[0] : null;
        }
    }
}
