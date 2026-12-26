using System.Linq;
using System.Text;
using NUnit.Framework;
using SubTerra.App.Editor.DataValidation;
using SubTerra.App.Save;
using SubTerra.App.State;
using SubTerra.App.Tutorial;
using SubTerra.App.UI;
using SubTerra.App.UI.MainMenu;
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
        private DialogueTextSpeed speed;
        private bool auto;
        private bool reduceMotion;
        private bool hadAutoPref;
        private int autoPref;

        [SetUp]
        public void SetUp()
        {
            gender = PlayerGenderPresentation.Current;
            hints = AccessibilityPreferences.ShowTutorialHints;
            language = LocalizationService.CurrentCode;
            speed = TutorialDialoguePreferences.TextSpeed;
            auto = TutorialDialoguePreferences.AutoAdvance;
            reduceMotion = AccessibilityPreferences.ReduceMotion;
            hadAutoPref = PlayerPrefs.HasKey(SettingsRuntimeApplier.PrefDialogueAutoAdvance);
            autoPref = PlayerPrefs.GetInt(SettingsRuntimeApplier.PrefDialogueAutoAdvance, 1);
            TutorialDialoguePreferences.TextSpeed = DialogueTextSpeed.Fast;
            TutorialDialoguePreferences.AutoAdvance = true;
            AccessibilityPreferences.ReduceMotion = false;
            AccessibilityPreferences.ShowTutorialHints = true;
            LocalizationService.SetLanguageCode(GameLanguageCodes.Korean);
        }

        [TearDown]
        public void TearDown()
        {
            // EditMode는 컨트롤러의 OnDestroy를 부르지 않아 대화창이 씬에 남는다.
            if (host != null)
            {
                var view = host.GetComponent<TutorialDialogueController>().View;
                if (view != null) Object.DestroyImmediate(view.gameObject);
                Object.DestroyImmediate(host);
            }

            UiPauseGate.Release(TutorialDialogueController.PauseOwner);
            PlayerGenderPresentation.Set(gender);
            TutorialDialoguePreferences.TextSpeed = speed;
            TutorialDialoguePreferences.AutoAdvance = auto;
            AccessibilityPreferences.ReduceMotion = reduceMotion;
            if (hadAutoPref) PlayerPrefs.SetInt(SettingsRuntimeApplier.PrefDialogueAutoAdvance, autoPref);
            else PlayerPrefs.DeleteKey(SettingsRuntimeApplier.PrefDialogueAutoAdvance);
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
                .Concat(new[] { "speaker.drone", "speaker.miner", "skip", "next", "auto_on", "auto_off" }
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
            text.Append("드론광부건너뛰기다음AUTO ONOFF대사표시속도즉시빠름보통느림");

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
            Assert.That(view.Portrait.sprite.name, Is.EqualTo("portrait_drone"));
            Assert.That(view.SpeakerName, Is.EqualTo("드론"));
            view.Show(TutorialDialogueCatalog.Lines("q02")[1]);
            Assert.That(view.Portrait.sprite.name, Is.EqualTo("portrait_miner_male"));
            Assert.That(view.SpeakerName, Is.EqualTo("광부"));

            PlayerGenderPresentation.Set(PlayerGender.Female);
            LocalizationService.SetLanguageCode(GameLanguageCodes.English);
            // EditMode에서는 OnEnable 구독이 걸리지 않아 다시 그려 확인한다.
            view.Show(TutorialDialogueCatalog.Lines("q02")[1]);

            Assert.That(view.Portrait.sprite.name, Is.EqualTo("portrait_miner_female"));
            Assert.That(view.SpeakerName, Is.EqualTo("Miner"));
            Assert.That(view.SkipText, Is.EqualTo("Skip  Esc"));
        }

        [Test]
        public void Window_HoldsNameLineAndControls_PortraitStandsAbove()
        {
            var view = Open(DemoObjectiveIds.MineCopper, null).View;

            Assert.That(view.Window.GetComponentsInChildren<TMPro.TMP_Text>(true).Select(t => t.text),
                Is.EquivalentTo(new[] { "드론", LocalizationService.Get("tutorial.dialogue.q02.1"),
                    "다음  Enter", "건너뛰기  Esc", "AUTO ON" }));
            Assert.That(view.Portrait.transform.IsChildOf(view.Window), Is.False);
            Assert.That(view.SkipButton.transform.IsChildOf(view.Window), Is.True);
            var windowTop = view.Window.anchoredPosition.y + view.Window.sizeDelta.y * 0.5f;
            Assert.That(view.Portrait.rectTransform.anchoredPosition.x, Is.LessThan(0f), "드론은 왼쪽");
            view.Show(TutorialDialogueCatalog.Lines("q02")[1]);
            Assert.That(view.Portrait.rectTransform.anchoredPosition.x, Is.GreaterThan(0f), "광부는 오른쪽");
            Assert.That(view.Portrait.rectTransform.anchoredPosition.y, Is.EqualTo(windowTop).Within(20f));
            var frame = Resources.Load<Sprite>(TutorialDialogueView.PortraitRoot + TutorialDialogueView.FrameName);
            Assert.That(frame, Is.Not.Null);
            Assert.That(frame.border, Is.EqualTo(new Vector4(132f, 132f, 132f, 132f)), "9-slice 경계");
        }

        [Test]
        public void TvPowerOn_PlaysOnOpenAndSpeakerChange_ThenTextStarts()
        {
            var view = Open(DemoObjectiveIds.MineCopper, null).View;
            var drone = TutorialDialogueCatalog.Lines("prologue")[0];
            var miner = TutorialDialogueCatalog.Lines("q02")[1];
            Assert.That(TutorialDialogueMotion.Duration, Is.EqualTo(0.2f));
            Assert.That(view.IsAppearing, Is.True, "처음 열릴 때");
            Assert.That(view.Window.localScale.y, Is.LessThan(0.1f), "가로선에서 시작");

            view.Tick(0.19f);
            Assert.That(view.IsAppearing, Is.True);
            Assert.That(view.Body.maxVisibleCharacters, Is.Zero, "켜지는 동안 글자는 없다");
            view.Tick(0.02f);
            Assert.That(view.IsAppearing, Is.False);
            Assert.That(view.Window.localScale, Is.EqualTo(Vector3.one));
            view.Tick(0.05f);
            Assert.That(view.Body.maxVisibleCharacters, Is.EqualTo(3), "0.06초 = 빠름 세 글자");

            view.Show(drone);
            Assert.That(view.IsAppearing, Is.False, "말하는 쪽이 같으면 글자만 새로 나온다");
            Assert.That(view.Body.maxVisibleCharacters, Is.Zero);
            view.Show(miner);
            Assert.That(view.IsAppearing, Is.True, "말하는 쪽이 바뀌면 다시 켜진다");
            view.Show(miner, opening: true);
            Assert.That(view.IsAppearing, Is.True, "새 대화의 첫 줄");

            AccessibilityPreferences.ReduceMotion = true;
            view.Show(drone, opening: true);
            Assert.That(view.IsAppearing, Is.False, "연출 감소");
        }

        [TestCase(DialogueTextSpeed.Instant, 0f, 0.01f, 50)]
        [TestCase(DialogueTextSpeed.Fast, 0.02f, 0.2f, 10)]
        [TestCase(DialogueTextSpeed.Normal, 0.05f, 0.5f, 10)]
        [TestCase(DialogueTextSpeed.Slow, 0.08f, 0.8f, 10)]
        public void TextSpeed_UsesRequestedSecondsPerCharacter(
            DialogueTextSpeed value, float seconds, float elapsed, int visible)
        {
            Assert.That(TutorialDialoguePreferences.SecondsPerCharacter(value), Is.EqualTo(seconds));
            Assert.That(TutorialDialoguePreferences.VisibleCharacters(value, elapsed, 50), Is.EqualTo(visible));
            if (seconds > 0f)
                Assert.That(TutorialDialoguePreferences.VisibleCharacters(value, elapsed - 0.01f, 50),
                    Is.EqualTo(visible - 1), "경계 직전");
        }

        [Test]
        public void Auto_AdvancesFiveSecondsAfterTextEnds_AndFinishes()
        {
            var controller = Open(DemoObjectiveIds.MineCopper, null);
            controller.Advance();
            Assert.That(controller.View.IsRevealing, Is.False);

            controller.Tick(4.9f);
            Assert.That(controller.LineIndex, Is.EqualTo(0));
            controller.Tick(0.11f);
            Assert.That(controller.LineIndex, Is.EqualTo(1));

            controller.Tick(0.3f);
            Assert.That(controller.View.IsRevealing, Is.True);
            controller.Tick(0.01f);
            Assert.That(controller.LineIndex, Is.EqualTo(1), "글자가 나오는 동안은 세지 않는다");
            controller.Advance();
            controller.Tick(5f);
            Assert.That(controller.SequenceId, Is.Null, "마지막 줄 뒤에는 닫힌다");
        }

        [Test]
        public void AutoButton_TogglesSavesAndRestartsTheWait()
        {
            var controller = Open(DemoObjectiveIds.MineCopper, null);
            controller.Advance();
            controller.Tick(4.9f);

            controller.View.AutoButton.onClick.Invoke();
            Assert.That(TutorialDialoguePreferences.AutoAdvance, Is.False);
            Assert.That(PlayerPrefs.GetInt(SettingsRuntimeApplier.PrefDialogueAutoAdvance, 1), Is.Zero);
            Assert.That(controller.View.AutoText, Is.EqualTo("AUTO OFF"));
            controller.Tick(60f);
            Assert.That(controller.LineIndex, Is.EqualTo(0), "꺼지면 넘어가지 않는다");

            controller.View.AutoButton.onClick.Invoke();
            Assert.That(controller.View.AutoText, Is.EqualTo("AUTO ON"));
            controller.Tick(4.9f);
            Assert.That(controller.LineIndex, Is.EqualTo(0));
            controller.Tick(0.2f);
            Assert.That(controller.LineIndex, Is.EqualTo(1));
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
