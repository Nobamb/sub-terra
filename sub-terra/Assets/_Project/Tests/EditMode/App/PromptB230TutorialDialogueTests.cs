using System.Linq;
using System.Text;
using NUnit.Framework;
using SubTerra.App.Editor.DataValidation;
using SubTerra.App.Save;
using SubTerra.App.State;
using SubTerra.App.Tutorial;
using SubTerra.App.UI;
using SubTerra.App.UI.Tutorial;
using SubTerra.Shared;
using SubTerra.Shared.Localization;
using UnityEngine;

namespace SubTerra.App.Tests
{
    /// <summary>B-230(#540) 튜토리얼 대화: 대본·순서·기록·예전 세이브·멈춤 해제·글꼴.</summary>
    public sealed class PromptB230TutorialDialogueTests
    {
        private GameObject host;
        private PlayerGender gender;
        private bool hints;
        private string language;

        [SetUp]
        public void SetUp()
        {
            gender = PlayerGenderPresentation.Current;
            hints = AccessibilityPreferences.ShowTutorialHints;
            language = LocalizationService.CurrentCode;
            AccessibilityPreferences.ShowTutorialHints = true;
            LocalizationService.SetLanguageCode(GameLanguageCodes.Korean);
        }

        [TearDown]
        public void TearDown()
        {
            if (host != null) Object.DestroyImmediate(host);
            UiPauseGate.Release(TutorialDialogueController.PauseOwner);
            PlayerGenderPresentation.Set(gender);
            AccessibilityPreferences.ShowTutorialHints = hints;
            LocalizationService.SetLanguageCode(language);
        }

        // ── 대본 ──

        [Test]
        public void Catalog_Has27Sequences_With116Lines()
        {
            Assert.That(TutorialDialogueCatalog.SequenceIds.Count, Is.EqualTo(27));
            Assert.That(TutorialDialogueCatalog.SequenceIds.Sum(id => TutorialDialogueCatalog.Lines(id).Count),
                Is.EqualTo(116));
        }

        [TestCase(DemoObjectiveIds.MineBlock, "q01")]
        [TestCase(DemoObjectiveIds.MineCopper, "q02")]
        [TestCase(DemoObjectiveIds.UpgradeDrillSpeed, "q03")]
        [TestCase(DemoObjectiveIds.TravelToSurface, "q04")]
        [TestCase(DemoObjectiveIds.ReturnToMine, "q05")]
        [TestCase(DemoObjectiveIds.MineIron, "q06")]
        [TestCase(DemoObjectiveIds.PlaceSupportInDanger, "q07")]
        [TestCase(DemoObjectiveIds.PlaceLadder, "q08")]
        [TestCase(DemoObjectiveIds.PlaceLightAtDepth, "q09")]
        [TestCase(DemoObjectiveIds.StoreMineral, "q10")]
        [TestCase(DemoObjectiveIds.InstallOutpostCore, "q11")]
        [TestCase(DemoObjectiveIds.ChargeNearOutpost, "q12")]
        [TestCase(DemoObjectiveIds.HealNearOutpost, "q13")]
        [TestCase(DemoObjectiveIds.OxygenNearOutpost, "q14")]
        [TestCase(DemoObjectiveIds.UnlockDeepZone, "q15")]
        [TestCase(DemoObjectiveIds.MineLithium, "q16")]
        [TestCase(DemoObjectiveIds.PurifyGasWithOutpost, "q17")]
        [TestCase(DemoObjectiveIds.SellAtSettlement, "q18")]
        [TestCase(DemoObjectiveIds.EmergencyEscapeReturn, "q19")]
        public void Quest_MapsToIssueScript(string objectiveId, string sequenceId)
        {
            Assert.That(TutorialDialogueCatalog.ForObjective(objectiveId), Is.EqualTo(sequenceId));
            Assert.That(TutorialDialogueCatalog.Lines(sequenceId), Is.Not.Empty);
        }

        [Test]
        public void EveryKey_ExistsInBothLanguages_AndEnglishHasNoHangul()
        {
            var keys = TutorialDialogueCatalog.SequenceIds
                .SelectMany(id => TutorialDialogueCatalog.Lines(id)).Select(line => line.Key)
                .Concat(new[] { "speaker.drone", "speaker.miner", "skip", "next" }
                    .Select(key => TutorialDialogueCatalog.KeyPrefix + key))
                .ToArray();
            foreach (var code in new[] { GameLanguageCodes.Korean, GameLanguageCodes.English })
            {
                LocalizationService.SetLanguageCode(code);
                foreach (var key in keys)
                {
                    var value = LocalizationService.Get(key);
                    Assert.That(value, Is.Not.EqualTo(key).And.Not.Empty, code + " " + key);
                    if (code == GameLanguageCodes.English)
                        Assert.That(value.Any(c => c >= '가' && c <= '힣'), Is.False, key);
                }
            }
        }

        [Test]
        public void Korean_KeepsConfirmedScriptText()
        {
            Assert.That(LocalizationService.Get("tutorial.dialogue.prologue.1"),
                Is.EqualTo("광부님? 광부님! 제 목소리가 들리시나요?"));
            Assert.That(LocalizationService.Get("tutorial.dialogue.q05.3"),
                Is.EqualTo("물론이죠! 인류 재건이 조금 늦어질 뿐이에요!"));
            Assert.That(LocalizationService.Get("tutorial.dialogue.e6.2"),
                Is.EqualTo("그러게요. 저도 처음 보는데, 일단 가지고 있으면 분명 도움이 될 거예요."));
        }

        [Test]
        public void Glyphs_AreStoredInKoreanFont()
        {
            var text = new StringBuilder();
            foreach (var id in TutorialDialogueCatalog.SequenceIds)
                foreach (var line in TutorialDialogueCatalog.Lines(id))
                    text.Append(LocalizationService.Get(line.Key));
            text.Append("드론광부건너뛰기다음");

            var font = GameGuideFontGlyphBuilder.LoadGuideFont();
            // Play·도메인 리로드 직후에는 글자표와 글리프가 아직 연결되지 않아 먼저 읽는다.
            font.ReadFontAssetDefinition();
            Assert.That(GameGuideFontGlyphBuilder.FindMissingStoredGlyphs(font, text.ToString()), Is.Empty);
        }

        // ── 순서·기록 ──

        [Test]
        public void Schedule_WaitsForBriefing_ThenPrologueThenFirstQuest()
        {
            var progress = Progress(DemoObjectiveIds.MineBlock, briefingDismissed: false);
            progress.Dialogues.Queue(TutorialDialogueCatalog.PowerEmpty);
            Assert.That(TutorialDialogueSchedule.Next(progress, true), Is.Null);

            progress = Progress(DemoObjectiveIds.MineBlock);
            Assert.That(TutorialDialogueSchedule.Next(progress, true), Is.EqualTo("prologue"));
            progress.Dialogues.MarkSeen("prologue");
            Assert.That(TutorialDialogueSchedule.Next(progress, true), Is.EqualTo("q01"));
        }

        [Test]
        public void Schedule_PlaysQuestBeforeSpecial_AndEachSpecialOnce()
        {
            var progress = Progress(DemoObjectiveIds.MineIron);
            Assert.That(progress.Dialogues.Queue(TutorialDialogueCatalog.OxygenEmpty), Is.True);
            Assert.That(progress.Dialogues.Queue(TutorialDialogueCatalog.OxygenEmpty), Is.False);

            Assert.That(TutorialDialogueSchedule.Next(progress, true), Is.EqualTo("q06"));
            progress.Dialogues.MarkSeen("q06");
            Assert.That(TutorialDialogueSchedule.Next(progress, true), Is.EqualTo("e1"));
            progress.Dialogues.MarkSeen("e1");
            Assert.That(TutorialDialogueSchedule.Next(progress, true), Is.Null);
            Assert.That(progress.Dialogues.Queue(TutorialDialogueCatalog.OxygenEmpty), Is.False);
        }

        [Test]
        public void Schedule_PlaysCompleteBeforeSpecial()
        {
            var progress = Progress(DemoObjectiveIds.DemoEnd, demoComplete: true);
            progress.Dialogues.Queue(TutorialDialogueCatalog.FuelDetected);

            Assert.That(TutorialDialogueSchedule.Next(progress, true), Is.EqualTo("complete"));
            progress.Dialogues.MarkSeen("complete");
            Assert.That(TutorialDialogueSchedule.Next(progress, true), Is.EqualTo("e5"));
        }

        [Test]
        public void HintsOff_ShowsNothing_AndRecordsDueDialogues()
        {
            var progress = Progress(DemoObjectiveIds.MineBlock);
            progress.Dialogues.Queue(TutorialDialogueCatalog.HealthRecovered);

            Assert.That(TutorialDialogueSchedule.Next(progress, false), Is.Null);
            Assert.That(progress.Dialogues.Seen, Is.EquivalentTo(new[] { "prologue", "q01", "e4" }));
            Assert.That(TutorialDialogueSchedule.Next(progress, true), Is.Null);
        }

        [Test]
        public void OldSave_InProgress_ShowsOnlyCurrentQuest()
        {
            var record = TutorialDialogueSchedule.RecordForOldSave(5, DemoObjectiveIds.MineIron, false);
            var progress = Progress(DemoObjectiveIds.MineIron, record: record);

            Assert.That(record.Seen, Is.EquivalentTo(new[] { "prologue", "q01", "q02", "q03", "q04", "q05" }));
            Assert.That(TutorialDialogueSchedule.Next(progress, true), Is.EqualTo("q06"));
        }

        [Test]
        public void OldSave_DemoComplete_ShowsNothing()
        {
            var record = TutorialDialogueSchedule.RecordForOldSave(19, DemoObjectiveIds.DemoEnd, true);

            Assert.That(record.Seen.Count, Is.EqualTo(21));
            Assert.That(TutorialDialogueSchedule.Next(
                Progress(DemoObjectiveIds.DemoEnd, demoComplete: true, record: record), true), Is.Null);
        }

        [Test]
        public void SaveRoundTrip_KeepsRecord_AndMissingFlagUsesOldSaveRule()
        {
            var game = GameState.CreateNew();
            game.SetDemoProgress(DemoObjectiveIds.MineIron, 5, false);
            game.Progress.Dialogues.MarkSeen("q06");
            game.Progress.Dialogues.Queue(TutorialDialogueCatalog.MineReset);
            var mapper = new SaveDataMapper(new SystemSaveClock());
            var data = mapper.Capture(new SaveCaptureContext(
                game, new SubTerra.App.Inventory.InventoryState(), new SubTerra.App.Progression.UpgradeState(),
                null, null, SubTerra.App.Core.SceneNames.SurfaceBase, "test"));
            var loaded = JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(data));

            Assert.That(mapper.TryRestore(loaded, out var restored), Is.True);
            Assert.That(restored.GameState.Progress.Dialogues.Seen, Is.EqualTo(new[] { "q06" }));
            Assert.That(restored.GameState.Progress.Dialogues.Pending, Is.EqualTo(new[] { "e3" }));

            loaded.progress.hasTutorialDialogueRecord = false;
            Assert.That(mapper.TryRestore(loaded, out restored), Is.True);
            Assert.That(restored.GameState.Progress.Dialogues.Seen,
                Is.EquivalentTo(new[] { "prologue", "q01", "q02", "q03", "q04", "q05" }));
            Assert.That(restored.GameState.Progress.Dialogues.Pending, Is.Empty);
        }

        // ── 대화창 ──

        [Test]
        public void Controller_PausesWhileOpen_AndReleasesAfterKeysAreUp()
        {
            var saved = 0;
            var held = true;
            var controller = Open(DemoObjectiveIds.MineCopper, () => saved++);
            controller.AdvanceInputHeld = () => held;
            Assert.That(controller.SequenceId, Is.EqualTo("q02"));
            Assert.That(UiPauseGate.IsHeldBy(TutorialDialogueController.PauseOwner), Is.True);
            Assert.That(UiPauseGate.IsInputBlocked, Is.True);

            controller.Advance(); // 나오는 중이면 전부 보이기
            Assert.That(controller.View.IsRevealing, Is.False);
            Assert.That(controller.LineIndex, Is.EqualTo(0));
            controller.Advance();
            Assert.That(controller.LineIndex, Is.EqualTo(1));
            controller.Advance();
            controller.Advance();

            Assert.That(controller.SequenceId, Is.Null);
            Assert.That(saved, Is.EqualTo(1));
            Assert.That(controller.View.IsShown, Is.False);
            controller.Tick(0.1f);
            Assert.That(TutorialDialogueController.IsBlocking, Is.True, "키를 누른 동안은 잠금 유지");
            held = false;
            controller.Tick(0.1f);
            Assert.That(TutorialDialogueController.IsBlocking, Is.False);
        }

        [Test]
        public void Controller_Skip_ChainsPrologueIntoFirstQuest()
        {
            var controller = Open(DemoObjectiveIds.MineBlock, null);
            Assert.That(controller.SequenceId, Is.EqualTo("prologue"));

            controller.Skip();

            Assert.That(controller.SequenceId, Is.EqualTo("q01"));
            Assert.That(TutorialDialogueController.IsBlocking, Is.True);
        }

        [Test]
        public void Controller_Disabled_ReleasesWithoutRecording()
        {
            var controller = Open(DemoObjectiveIds.MineCopper, null);
            var state = currentState;

            controller.enabled = false;
            // EditMode는 OnDisable을 부르지 않으므로 다시 연결해 같은 정리 경로를 확인한다.
            controller.Bind(null, null, null, null);

            Assert.That(TutorialDialogueController.IsBlocking, Is.False);
            Assert.That(state.Progress.Dialogues.Seen, Is.Empty);
        }

        [Test]
        public void Controller_DoesNotOpen_WhileAnotherScreenHoldsInput()
        {
            UiPauseGate.AcquireInput("b230-test");
            try
            {
                var controller = Open(DemoObjectiveIds.MineCopper, null);
                Assert.That(controller.SequenceId, Is.Null);
            }
            finally
            {
                UiPauseGate.ReleaseInput("b230-test");
            }
        }

        [Test]
        public void View_FollowsGenderAndLanguage_WhileOpen()
        {
            PlayerGenderPresentation.Set(PlayerGender.Male);
            var controller = Open(DemoObjectiveIds.MineCopper, null);
            var view = controller.View;
            Assert.That(view.MinerPortrait.name, Is.EqualTo("portrait_miner_male"));
            Assert.That(view.SpeakerName, Is.EqualTo("드론"));

            PlayerGenderPresentation.Set(PlayerGender.Female);
            LocalizationService.SetLanguageCode(GameLanguageCodes.English);
            // EditMode에서는 OnEnable 구독이 걸리지 않아 다시 그려 확인한다.
            view.Show(TutorialDialogueCatalog.Lines("q02")[1]);

            Assert.That(view.MinerPortrait.name, Is.EqualTo("portrait_miner_female"));
            Assert.That(view.SpeakerName, Is.EqualTo("Miner"));
            Assert.That(view.SkipText, Is.EqualTo("Skip  Esc"));
        }

        private GameState currentState;

        private TutorialDialogueController Open(string objectiveId, System.Action changed)
        {
            currentState = GameState.CreateNew();
            currentState.SetDemoProgress(objectiveId,
                System.Array.IndexOf(DemoObjectiveIds.Ordered, objectiveId), false);
            if (objectiveId == DemoObjectiveIds.MineBlock) currentState = DismissBriefing(currentState);
            host = new GameObject("b230-dialogue");
            var controller = host.AddComponent<TutorialDialogueController>();
            controller.Bind(currentState, null, null, changed);
            controller.AdvanceInputHeld = () => false;
            controller.Tick(0.1f);
            return controller;
        }

        // 브리핑 닫음은 저장 복원 경로로 만든다.
        private static GameState DismissBriefing(GameState game)
        {
            var mapper = new SaveDataMapper(new SystemSaveClock());
            var data = mapper.Capture(new SaveCaptureContext(
                game, new SubTerra.App.Inventory.InventoryState(), new SubTerra.App.Progression.UpgradeState(),
                null, null, SubTerra.App.Core.SceneNames.SurfaceBase, "test"));
            data.progress.hasDismissedStartBriefing = true;
            Assert.That(mapper.TryRestore(data, out var restored), Is.True);
            return restored.GameState;
        }

        private static ProgressState Progress(string objectiveId, bool demoComplete = false,
            bool briefingDismissed = true, TutorialDialogueRecord record = null) =>
            new ProgressState(
                System.Array.IndexOf(DemoObjectiveIds.Ordered, objectiveId),
                currentObjectiveId: objectiveId,
                isDemoComplete: demoComplete,
                hasDismissedStartBriefing: briefingDismissed,
                dialogues: record);
    }
}
