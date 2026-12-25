using System.Collections.Generic;

namespace SubTerra.App.State
{
    /// <summary>B-230 본 튜토리얼 대화와, 조건은 생겼지만 아직 못 보여 준 특수 대화. 저장·이어하기 대상이다.</summary>
    public sealed class TutorialDialogueRecord
    {
        private readonly List<string> seen = new List<string>();
        private readonly List<string> pending = new List<string>();

        public TutorialDialogueRecord(IEnumerable<string> seenIds = null, IEnumerable<string> pendingIds = null)
        {
            if (seenIds != null)
                foreach (var id in seenIds) MarkSeen(id);
            if (pendingIds != null)
                foreach (var id in pendingIds) Queue(id);
        }

        public IReadOnlyList<string> Seen => seen;
        public IReadOnlyList<string> Pending => pending;

        public bool IsSeen(string id) => seen.Contains(id);

        /// <summary>처음 조건이 생긴 특수 대화를 줄 세운다. 이미 봤거나 대기 중이면 false.</summary>
        public bool Queue(string id)
        {
            if (string.IsNullOrEmpty(id) || seen.Contains(id) || pending.Contains(id)) return false;
            pending.Add(id);
            return true;
        }

        public bool MarkSeen(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            pending.Remove(id);
            if (seen.Contains(id)) return false;
            seen.Add(id);
            return true;
        }
    }
}
