using System;
using System.Collections.Generic;

namespace SubTerra.App.Tutorial
{
    public enum TutorialSpeaker
    {
        Drone = 0,
        Miner = 1
    }

    public readonly struct TutorialDialogueLine
    {
        public TutorialDialogueLine(TutorialSpeaker speaker, string key)
        {
            Speaker = speaker;
            Key = key;
        }

        public TutorialSpeaker Speaker { get; }
        public string Key { get; }
    }

    /// <summary>
    /// B-230 튜토리얼 대화 27개(#492 확정 대본). 문장은 언어 파일에 있고 여기에는 말하는 순서만 둔다.
    /// </summary>
    public static class TutorialDialogueCatalog
    {
        public const string KeyPrefix = "tutorial.dialogue.";
        public const string Prologue = "prologue";
        public const string Complete = "complete";
        public const string OxygenEmpty = "e1";
        public const string PowerEmpty = "e2";
        public const string MineReset = "e3";
        public const string HealthRecovered = "e4";
        public const string FuelDetected = "e5";
        public const string FuelObtained = "e6";

        private static readonly List<string> Ids = new List<string>();
        private static readonly Dictionary<string, TutorialDialogueLine[]> Sequences =
            new Dictionary<string, TutorialDialogueLine[]>();

        // D=드론, M=광부. 한 글자가 대사 한 줄이고 번역 키는 tutorial.dialogue.<시퀀스>.<줄번호>다.
        static TutorialDialogueCatalog()
        {
            Add(Prologue, "DMDMDMDMMDDDDDMDDDDMMMMMDDMDMD");
            Add("q01", "DMDM");
            Add("q02", "DM");
            Add("q03", "DMM");
            Add("q04", "DM");
            Add("q05", "DMD");
            Add("q06", "DM");
            Add("q07", "DDDM");
            Add("q08", "DDMM");
            Add("q09", "DMD");
            Add("q10", "DM");
            Add("q11", "DDMM");
            Add("q12", "DMDM");
            Add("q13", "DMDMD");
            Add("q14", "DM");
            Add("q15", "DMD");
            Add("q16", "DM");
            Add("q17", "DM");
            Add("q18", "DMD");
            Add("q19", "DMD");
            Add(Complete, "DMDMDMDM");
            Add(OxygenEmpty, "MDDM");
            Add(PowerEmpty, "MDDMD");
            Add(MineReset, "MDDMM");
            Add(HealthRecovered, "MDM");
            Add(FuelDetected, "MD");
            Add(FuelObtained, "MD");
        }

        public static IReadOnlyList<string> SequenceIds => Ids;

        public static IReadOnlyList<TutorialDialogueLine> Lines(string sequenceId) =>
            sequenceId != null && Sequences.TryGetValue(sequenceId, out var lines)
                ? lines
                : Array.Empty<TutorialDialogueLine>();

        /// <summary>진행 순서 index(0부터)의 퀘스트 대화 id.</summary>
        public static string ForQuestIndex(int index) =>
            index < 0 || index >= DemoObjectiveIds.Ordered.Length ? null : "q" + (index + 1).ToString("00");

        public static string ForObjective(string objectiveId) =>
            ForQuestIndex(Array.IndexOf(DemoObjectiveIds.Ordered, objectiveId));

        private static void Add(string id, string speakers)
        {
            var lines = new TutorialDialogueLine[speakers.Length];
            for (var i = 0; i < speakers.Length; i++)
            {
                lines[i] = new TutorialDialogueLine(
                    speakers[i] == 'D' ? TutorialSpeaker.Drone : TutorialSpeaker.Miner,
                    KeyPrefix + id + "." + (i + 1));
            }

            Ids.Add(id);
            Sequences.Add(id, lines);
        }
    }
}
