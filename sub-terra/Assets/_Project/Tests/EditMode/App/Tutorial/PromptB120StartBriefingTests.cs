using System;
using System.Reflection;
using Random = System.Random;
using NUnit.Framework;
using SubTerra.App.Tutorial;
using SubTerra.App.UI;
using SubTerra.App.UI.Tutorial;
using SubTerra.Shared.Localization;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using SubTerra.App.UI.SurfaceBase;
using SubTerra.Gameplay.Mining;

namespace SubTerra.App.Tests.UI
{
    public sealed class PromptB120StartBriefingTests
    {
        private const string ExpectedBody =
            "지상에는 더 이상 자원이 남지 않았습니다.\n"
            + "배양시설에는 인류의 유전 정보가 보존되어 있습니다.\n"
            + "유전자 개량에 성공하면, 인류를 다시 태어나게 할 수 있습니다.\n"
            + "시설을 가동할 자원은 이제 땅 아래에 있습니다.\n"
            + "\n"
            + "내려가십시오. 캐고, 버티고, 살아서 돌아오십시오.";

        [Test]
        public void GuidanceBodyIsExactlyTheConfirmedText()
        {
            Assert.That(DemoObjectiveCatalog.IntroductionGuidanceBody, Is.EqualTo(ExpectedBody));
            Assert.That(DemoObjectiveCatalog.IntroductionGuidanceConfirmLabel, Is.EqualTo("작업 시작"));
        }

        [Test]
        public void Issue127_PreviewDoesNotApplyLanguageAndAllObjectivesHaveEnglishText()
        {
            var originalLanguage = LocalizationService.Current;
            LocalizationService.SetLanguage(GameLanguage.Korean);
            var changes = 0;
            Action count = () => changes++;
            LocalizationService.LanguageChanged += count;
            try
            {
                var koreanBriefing = DemoObjectiveCatalog.ToReadModel(DemoObjectiveIds.MineBlock, 0, false);
                LocalizationService.PreviewLanguage("en", () =>
                {
                    var englishBriefing = DemoObjectiveCatalog.ToReadModel(DemoObjectiveIds.MineBlock, 0, false);
                    Assert.That(englishBriefing.ObjectiveId, Is.EqualTo(koreanBriefing.ObjectiveId));
                    Assert.That(englishBriefing.GuidanceTitle, Is.EqualTo("Survivor Briefing"));
                    Assert.That(englishBriefing.GuidanceBody, Does.StartWith("No resources remain"));
                    foreach (var objective in DemoObjectiveCatalog.All)
                    {
                        Assert.That(objective.Title, Does.Not.Match("[가-힣]"), objective.Id);
                        Assert.That(objective.Description, Does.Not.Match("[가-힣]"), objective.Id);
                        Assert.That(objective.NextActionHint, Does.Not.Match("[가-힣]"), objective.Id);
                    }
                });
                Assert.That(changes, Is.Zero);
                Assert.That(LocalizationService.Current, Is.EqualTo(GameLanguage.Korean));
                Assert.That(DemoObjectiveCatalog.ToReadModel(DemoObjectiveIds.MineBlock, 0, false).GuidanceBody,
                    Is.EqualTo(koreanBriefing.GuidanceBody));
            }
            finally
            {
                LocalizationService.LanguageChanged -= count;
                LocalizationService.SetLanguage(originalLanguage);
            }
        }

        [Test]
        public void BriefingFontHasVisibleGlyphsForEveryPrintedCharacter()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/_Project/Fonts/StartBriefingNotoSansKR_SDF.asset");
            Assert.That(font, Is.Not.Null);
            Assert.That(font.atlasPopulationMode, Is.EqualTo(AtlasPopulationMode.Static));
            var atlas = font.atlasTextures[0];
            var pixels = atlas.GetPixels32();
            var characters = DemoObjectiveCatalog.IntroductionGuidanceTitle
                + ExpectedBody + DemoObjectiveCatalog.IntroductionGuidanceConfirmLabel;
            foreach (var c in new System.Collections.Generic.HashSet<char>(characters))
            {
                if (char.IsWhiteSpace(c)) continue;
                Assert.That(font.characterLookupTable.ContainsKey(c), Is.True, c.ToString());
                var glyph = font.characterLookupTable[c].glyph;
                Assert.That(glyph.atlasIndex, Is.EqualTo(0), c.ToString());
                var rect = glyph.glyphRect;
                var visible = false;
                for (var y = rect.y; y < rect.y + rect.height && !visible; y++)
                {
                    for (var x = rect.x; x < rect.x + rect.width; x++)
                    {
                        if (pixels[y * atlas.width + x].a <= 25) continue;
                        visible = true;
                        break;
                    }
                }

                Assert.That(visible, Is.True, "빈 글리프: " + c);
            }
        }

        [Test]
        public void IntroRunsAboutOneToOnePointFiveSecondsWithTwoOrThreeScreenGlitches()
        {
            Assert.That(StartBriefingTimeline.IntroDuration, Is.InRange(1.0f, 1.5f));
            Assert.That(StartBriefingTimeline.BurstCount, Is.InRange(2, 3));
            for (var i = 0; i < StartBriefingTimeline.BurstCount; i++)
            {
                var middle = StartBriefingTimeline.BurstStarts[i] + StartBriefingTimeline.BurstLength * 0.5f;
                Assert.That(StartBriefingTimeline.ActiveBurst(middle), Is.EqualTo(i));
            }

            Assert.That(StartBriefingTimeline.ActiveBurst(StartBriefingTimeline.GatherStart), Is.EqualTo(-1));
        }

        [Test]
        public void IntroOrderIsGlitchThenGatherThenSpreadThenFrameThenContent()
        {
            var lastBurstEnd = StartBriefingTimeline.BurstStarts[StartBriefingTimeline.BurstCount - 1]
                + StartBriefingTimeline.BurstLength;
            Assert.That(StartBriefingTimeline.GatherStart, Is.GreaterThanOrEqualTo(lastBurstEnd));
            Assert.That(StartBriefingTimeline.GatherEnd, Is.GreaterThan(StartBriefingTimeline.GatherStart));
            Assert.That(StartBriefingTimeline.SpreadEnd, Is.GreaterThan(StartBriefingTimeline.GatherEnd));
            Assert.That(StartBriefingTimeline.FrameOpenStart, Is.GreaterThanOrEqualTo(StartBriefingTimeline.SpreadEnd));
            Assert.That(StartBriefingTimeline.FrameOpenEnd, Is.GreaterThan(StartBriefingTimeline.FrameOpenStart));
            Assert.That(StartBriefingTimeline.ContentFadeEnd, Is.GreaterThan(StartBriefingTimeline.FrameOpenEnd));

            // 본문은 프레임이 다 열리기 전에는 보이지 않는다.
            Assert.That(StartBriefingTimeline.ContentAlphaIntro(StartBriefingTimeline.FrameOpenEnd), Is.EqualTo(0f));
            Assert.That(StartBriefingTimeline.ContentAlphaIntro(StartBriefingTimeline.IntroDuration), Is.EqualTo(1f));
            Assert.That(StartBriefingTimeline.FrameOpen(StartBriefingTimeline.FrameOpenStart), Is.EqualTo(0f));
            Assert.That(StartBriefingTimeline.FrameOpen(StartBriefingTimeline.FrameOpenEnd), Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void GlitchIsStrongOnEntranceAndWeakWhileReading()
        {
            Assert.That(StartBriefingTimeline.IntroIntensity(0.9f), Is.GreaterThan(0.8f));
            Assert.That(
                StartBriefingTimeline.IntroIntensity(StartBriefingTimeline.IntroDuration),
                Is.EqualTo(StartBriefingTimeline.SustainIntensity).Within(1e-4f));
            Assert.That(StartBriefingTimeline.SustainIntensity, Is.InRange(0.1f, 0.35f));
        }

        [Test]
        public void CloseTakesPointThreeToPointFiveSecondsAndFadesBodyBeforeScreenGlitch()
        {
            Assert.That(StartBriefingTimeline.CloseDuration, Is.InRange(0.3f, 0.5f));
            var d = StartBriefingTimeline.CloseDuration;
            Assert.That(StartBriefingTimeline.CloseIntensity(0f), Is.EqualTo(StartBriefingTimeline.SustainIntensity).Within(1e-4f));
            Assert.That(StartBriefingTimeline.CloseIntensity(d), Is.EqualTo(0f).Within(1e-4f));
            Assert.That(
                StartBriefingTimeline.CloseIntensity(d * 0.5f),
                Is.GreaterThan(StartBriefingTimeline.SustainIntensity));
            Assert.That(StartBriefingTimeline.ContentAlphaClose(0f), Is.EqualTo(1f));
            Assert.That(StartBriefingTimeline.ContentAlphaClose(d), Is.EqualTo(0f));
            Assert.That(StartBriefingTimeline.CloseLight(0f), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(StartBriefingTimeline.CloseLight(d), Is.EqualTo(0f).Within(1e-4f));
            Assert.That(StartBriefingTimeline.CloseOverallAlpha(d), Is.EqualTo(0f));
            Assert.That(StartBriefingTimeline.ContentAlphaClose(StartBriefingTimeline.CloseGlitchStart), Is.EqualTo(0f));
        }

        [Test]
        public void CloseCollapsesFrameThenSignalAndReplaysAllEntranceBursts()
        {
            Assert.That(StartBriefingTimeline.CloseFrameOpen(0f), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(StartBriefingTimeline.CloseFrameOpen(StartBriefingTimeline.CloseFrameEnd), Is.EqualTo(0f));
            var previous = 1f;
            for (var i = 0; i <= 48; i++)
            {
                var open = StartBriefingTimeline.CloseFrameOpen(i * 0.01f);
                Assert.That(open, Is.InRange(0f, previous));
                previous = open;
            }

            Assert.That(StartBriefingTimeline.Spread(StartBriefingTimeline.CloseSignalTime(StartBriefingTimeline.CloseFrameEnd)), Is.EqualTo(1f));
            Assert.That(StartBriefingTimeline.Spread(StartBriefingTimeline.CloseSignalTime(StartBriefingTimeline.CloseSignalEnd)), Is.EqualTo(0f));
            for (var i = 0; i < StartBriefingTimeline.BurstCount; i++)
            {
                var introTime = StartBriefingTimeline.BurstStarts[i] + StartBriefingTimeline.BurstLength * 0.5f;
                var closeTime = StartBriefingTimeline.CloseGlitchStart
                    + introTime / StartBriefingTimeline.GatherStart
                    * (StartBriefingTimeline.CloseDuration - StartBriefingTimeline.CloseGlitchStart);
                Assert.That(StartBriefingTimeline.ActiveBurst(StartBriefingTimeline.CloseScreenTime(closeTime)), Is.EqualTo(i));
            }

            Assert.That(StartBriefingTimeline.ActiveBurst(StartBriefingTimeline.CloseScreenTime(StartBriefingTimeline.CloseDuration)), Is.EqualTo(-1));
        }

        [Test]
        public void PlannerSpacesGlitchesFartherApartAsIntensityDrops()
        {
            var high = Average(1f, 400);
            var sustain = Average(StartBriefingTimeline.SustainIntensity, 400);
            var faint = Average(0.05f, 400);
            Assert.That(high, Is.LessThan(sustain));
            Assert.That(sustain, Is.LessThan(faint));
            Assert.That(new BriefingGlitchPlanner(() => 0.5f).NextDelay(0f), Is.EqualTo(float.PositiveInfinity));
        }

        [Test]
        public void PlannerDelaysAreIrregularAndNeverZero()
        {
            var random = new Random(7);
            var planner = new BriefingGlitchPlanner(() => (float)random.NextDouble());
            var distinct = new System.Collections.Generic.HashSet<int>();
            for (var i = 0; i < 200; i++)
            {
                var delay = planner.NextDelay(StartBriefingTimeline.SustainIntensity);
                Assert.That(delay, Is.GreaterThan(0.05f));
                distinct.Add((int)(delay * 20f));
            }

            Assert.That(distinct.Count, Is.GreaterThan(8));
        }

        [Test]
        public void PlannerUsesEveryGlitchKind()
        {
            var random = new Random(3);
            var planner = new BriefingGlitchPlanner(() => (float)random.NextDouble());
            var seen = new System.Collections.Generic.HashSet<BriefingGlitchKind>();
            for (var i = 0; i < 200; i++)
            {
                seen.Add(planner.PickKind());
            }

            Assert.That(seen.Count, Is.EqualTo(3));
        }

        [Test]
        public void LifecycleClosesOnlyOnceAndOnlyFromShown()
        {
            var life = new BriefingLifecycle();
            Assert.That(life.TryBeginClose(), Is.False, "숨김 상태에서는 닫기를 받지 않는다.");
            life.Begin();
            Assert.That(life.TryBeginClose(), Is.False, "대기 중에는 닫기를 받지 않는다.");
            Assert.That(life.TryStartIntro(), Is.True);
            Assert.That(life.TryStartIntro(), Is.False);
            Assert.That(life.BlocksBackground, Is.True);
            Assert.That(life.TryBeginClose(), Is.False, "등장 연출 중에는 닫기를 받지 않는다.");
            Assert.That(life.TryFinishIntro(), Is.True);

            Assert.That(life.TryBeginClose(), Is.True);
            Assert.That(life.TryBeginClose(), Is.False, "연속 클릭은 한 번만 인정한다.");
            Assert.That(life.BlocksBackground, Is.True);
            Assert.That(life.TryCompleteClose(), Is.True);
            Assert.That(life.TryCompleteClose(), Is.False, "종료 처리는 한 번만 인정한다.");
            Assert.That(life.BlocksBackground, Is.False);
        }

        [Test]
        public void LifecycleResetAllowsReopenFromCleanState()
        {
            var life = new BriefingLifecycle();
            life.Begin();
            life.TryStartIntro();
            life.TryFinishIntro();
            life.TryBeginClose();
            life.Reset();
            Assert.That(life.Phase, Is.EqualTo(BriefingPhase.Hidden));
            life.Begin();
            Assert.That(life.TryStartIntro(), Is.True);
            Assert.That(life.TryFinishIntro(), Is.True);
            Assert.That(life.TryBeginClose(), Is.True);
        }

        [Test]
        public void PauseOwnershipFreezesAndRestoresOwnFreeze()
        {
            var scale = 1f;
            var pause = new PauseOwnership(() => scale, value => scale = value);
            Assert.That(pause.Acquire("start-briefing"), Is.True);
            Assert.That(scale, Is.EqualTo(0f));
            Assert.That(pause.IsHeld, Is.True);
            Assert.That(pause.Acquire("start-briefing"), Is.False, "같은 소유자는 한 번만 잡힌다.");
            Assert.That(pause.Release("start-briefing"), Is.True);
            Assert.That(scale, Is.EqualTo(1f));
            Assert.That(pause.IsHeld, Is.False);
            Assert.That(pause.Release("start-briefing"), Is.False);
        }

        [Test]
        public void PauseOwnershipKeepsAnotherSystemsPause()
        {
            var scale = 0f; // 다른 시스템이 이미 정지
            var pause = new PauseOwnership(() => scale, value => scale = value);
            pause.Acquire("start-briefing");
            pause.Release("start-briefing");
            Assert.That(scale, Is.EqualTo(0f), "브리핑이 적용하지 않은 정지는 풀지 않는다.");
        }

        [Test]
        public void PauseOwnershipDoesNotOverwriteScaleChangedByOthers()
        {
            var scale = 1f;
            var pause = new PauseOwnership(() => scale, value => scale = value);
            pause.Acquire("start-briefing");
            scale = 0.5f; // 연출 중 다른 시스템이 배속을 바꿈
            pause.Release("start-briefing");
            Assert.That(scale, Is.EqualTo(0.5f));
        }

        [Test]
        public void PauseOwnershipWaitsForEveryOwnerAndRestoresPreviousSpeed()
        {
            var scale = 2f;
            var pause = new PauseOwnership(() => scale, value => scale = value);
            var changed = 0;
            pause.Changed += () => changed++;
            pause.Acquire("start-briefing");
            pause.Acquire("other");
            pause.Release("start-briefing");
            Assert.That(scale, Is.EqualTo(0f));
            Assert.That(pause.IsHeldBy("other"), Is.True);
            pause.Release("other");
            Assert.That(scale, Is.EqualTo(2f));
            Assert.That(changed, Is.EqualTo(4));
        }

        [Test]
        public void PauseOwnershipReleaseAllClearsEverything()
        {
            var scale = 1f;
            var pause = new PauseOwnership(() => scale, value => scale = value);
            pause.Acquire("a");
            pause.Acquire("b");
            pause.ReleaseAll();
            Assert.That(pause.IsHeld, Is.False);
            Assert.That(scale, Is.EqualTo(1f));
        }

        [Test]
        public void BriefingKeyboardClose_PulsesWithoutSelectingAndKeepsInputBlockedUntilDismissal()
        {
            var root = new GameObject("Briefing", typeof(RectTransform));
            var content = new GameObject("Content", typeof(RectTransform), typeof(CanvasGroup));
            content.transform.SetParent(root.transform, false);
            var dismiss = new GameObject("DismissButton", typeof(RectTransform), typeof(Image), typeof(Button));
            dismiss.transform.SetParent(content.transform, false);
            var feedback = dismiss.AddComponent<SurfaceBaseButtonFeedback>();
            var motion = root.AddComponent<StartBriefingPopupMotion>();
            SetField(motion, "content", content.GetComponent<CanvasGroup>());
            try
            {
                Invoke(motion, "OnEnable");
                Assert.That(UiPauseGate.IsInputBlocked, Is.True);
                Assert.That((bool)Invoke(motion, "RequestKeyboardClose", new object[] { null }), Is.False, "Waiting input must not close.");
                var lifecycle = (BriefingLifecycle)typeof(StartBriefingPopupMotion)
                    .GetField("lifecycle", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(motion);
                lifecycle.TryStartIntro();
                Assert.That((bool)Invoke(motion, "RequestKeyboardClose", new object[] { null }), Is.False, "Intro input must not close.");
                Invoke(motion, "FinishIntro");
                Assert.That(feedback.IsHighlighted, Is.False);
                feedback.OnPointerEnter(null);
                Assert.That(feedback.IsHighlighted, Is.True);
                feedback.OnPointerExit(null);
                Assert.That(feedback.IsHighlighted, Is.False);

                int closes = 0;
                Assert.That((bool)Invoke(motion, "RequestKeyboardClose", (Action)(() =>
                {
                    Assert.That(UiPauseGate.IsInputBlocked, Is.True);
                    closes++;
                })), Is.True);
                Assert.That(feedback.IsHighlighted, Is.True);
                Assert.That((bool)Invoke(motion, "RequestKeyboardClose", (Action)(() => closes += 10)), Is.False);
                Invoke(motion, "Tick", .2f);
                Assert.That(motion.Phase, Is.EqualTo(BriefingPhase.Closing));
                Invoke(motion, "CompleteClose");
                Assert.That(closes, Is.EqualTo(1));
                Assert.That(feedback.IsHighlighted, Is.False);
                Assert.That(UiPauseGate.IsInputBlocked, Is.False);
            }
            finally
            {
                Invoke(motion, "OnDisable");
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void BriefingEnterGuard_AlsoBlocksAnEnterBoundAttackAction()
        {
            var host = new GameObject("GuardedMining");
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                var actionGuard = typeof(PlayerMiningController).GetMethod("IsGuardedEnterAction",
                    BindingFlags.Static | BindingFlags.NonPublic);
                Assert.That(actionGuard, Is.Not.Null);
                Assert.That(actionGuard.Invoke(null, new object[] { keyboard.enterKey, keyboard, true, true }), Is.True);
                Assert.That(actionGuard.Invoke(null, new object[] { keyboard.numpadEnterKey, keyboard, true, true }), Is.True);
                Assert.That(actionGuard.Invoke(null, new object[] { mouse.leftButton, keyboard, true, true }), Is.False);
                Assert.That(actionGuard.Invoke(null, new object[] { keyboard.enterKey, keyboard, true, false }), Is.False);

                var mining = host.AddComponent<PlayerMiningController>();
                keyboard.MakeCurrent();
                mining.GuardBriefingSubmit();
                InputState.Change(keyboard, new KeyboardState(Key.Enter));
                Assert.That(keyboard.enterKey.isPressed, Is.True);
                Assert.That((bool)Invoke(mining, "IsMiningInputPressed"), Is.False);

                SetField(mining, "enterGuardUntil", 0f);
                InputState.Change(keyboard, new KeyboardState());
                Assert.That((bool)Invoke(mining, "IsMiningInputPressed"), Is.False);
                InputState.Change(keyboard, new KeyboardState(Key.Enter));
                Assert.That((bool)Invoke(mining, "IsMiningInputPressed"), Is.True);

                InputState.Change(keyboard, new KeyboardState());
                mining.GuardBriefingSubmit();
                SetField(mining, "enterGuardUntil", 0f);
                mouse.MakeCurrent();
                InputState.Change(mouse, new MouseState().WithButton(MouseButton.Left));
                Assert.That((bool)Invoke(mining, "IsBriefingMiningBlocked"), Is.True);
                Assert.That((bool)Invoke(mining, "IsMiningInputPressed"), Is.False);
                InputState.Change(mouse, new MouseState());
                Assert.That((bool)Invoke(mining, "IsBriefingMiningBlocked"), Is.False);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [Test]
        public void OpenModal_DropsPendingMiningEvenIfControllerIsEnabled()
        {
            var host = new GameObject("Actor");
            var systemHost = new GameObject("MiningSystem");
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                var mining = host.AddComponent<PlayerMiningController>();
                var system = systemHost.AddComponent<MiningSystem>();
                SetField(mining, "miningSystem", system);
                SetField(mining, "startPending", true);
                mining.SetGameplayInputBlocker(() => true);
                int presses = 0, failures = 0;
                mining.MiningPressed += () => presses++;
                system.ProgressChanged += state => { if (state.Phase == MiningPhase.Failed) failures++; };
                keyboard.MakeCurrent();
                InputState.Change(keyboard, new KeyboardState(Key.Enter));
                Invoke(mining, "Update");
                Assert.That(presses, Is.Zero);
                Assert.That(failures, Is.Zero);
                Assert.That(mining.IsMining, Is.False);
                Assert.That(typeof(PlayerMiningController).GetField("startPending", BindingFlags.Instance |
                    BindingFlags.NonPublic).GetValue(mining), Is.False);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                UnityEngine.Object.DestroyImmediate(host);
                UnityEngine.Object.DestroyImmediate(systemHost);
            }
        }

        private static object Invoke(object target, string method, params object[] args) =>
            target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, args);

        private static void SetField(object target, string field, object value) =>
            target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

        private static float Average(float intensity, int samples)
        {
            var random = new Random(11);
            var planner = new BriefingGlitchPlanner(() => (float)random.NextDouble());
            var total = 0f;
            for (var i = 0; i < samples; i++)
            {
                total += planner.NextDelay(intensity);
            }

            return total / samples;
        }
    }
}
