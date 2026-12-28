using System;

namespace SubTerra.App.Tutorial
{
    /// <summary>대화창 글자가 나오는 빠르기. 번호를 저장하므로 순서를 바꾸지 않는다.</summary>
    public enum DialogueTextSpeed
    {
        Instant = 0,
        Fast = 1,
        Normal = 2,
        Slow = 3
    }

    /// <summary>튜토리얼 대화창의 플레이어 선택. 저장·복원은 SettingsRuntimeApplier가 한다.</summary>
    public static class TutorialDialoguePreferences
    {
        public const DialogueTextSpeed DefaultTextSpeed = DialogueTextSpeed.Fast;
        /// <summary>AUTO일 때 문장이 다 나온 뒤 다음 대사까지 기다리는 시간.</summary>
        public const float AutoAdvanceSeconds = 5f;

        public static DialogueTextSpeed TextSpeed { get; set; } = DefaultTextSpeed;
        public static bool AutoAdvance { get; set; } = true;

        public static DialogueTextSpeed FromSavedValue(int saved) =>
            Enum.IsDefined(typeof(DialogueTextSpeed), saved) ? (DialogueTextSpeed)saved : DefaultTextSpeed;

        /// <summary>한 글자가 나오는 데 드는 초. 즉시는 0이다.</summary>
        public static float SecondsPerCharacter(DialogueTextSpeed speed)
        {
            switch (speed)
            {
                case DialogueTextSpeed.Instant: return 0f;
                case DialogueTextSpeed.Normal: return 0.05f;
                case DialogueTextSpeed.Slow: return 0.08f;
                default: return 0.02f;
            }
        }

        /// <summary>글자가 나오기 시작한 뒤 elapsed초에 보이는 글자 수.</summary>
        public static int VisibleCharacters(DialogueTextSpeed speed, float elapsed, int total)
        {
            var seconds = SecondsPerCharacter(speed);
            if (seconds <= 0f) return total;
            // 0.02 × n 같은 경계에서 부동소수 오차로 한 글자 늦지 않게 한다.
            var count = (int)Math.Floor(elapsed / seconds + 0.001f);
            return Math.Max(0, Math.Min(total, count));
        }
    }
}
