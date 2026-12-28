using System.Collections.Generic;
using NUnit.Framework;
using SubTerra.App.UI.ControlTerminal;
using SubTerra.App.UI.Guide;
using SubTerra.Shared;
using UnityEngine;

namespace SubTerra.App.Tests.UI
{
    /// <summary>가이드와 조작 단말 영상의 파일 규칙, 폴백, 화면 비율을 검증한다.</summary>
    public sealed class GuideVideoPolicyTests
    {
        private static System.Func<string, bool> Has(params string[] files)
        {
            var set = new HashSet<string>(files);
            return path => set.Contains(path);
        }

        [Test]
        public void FileNames_FollowDemoIdWithFemaleSuffix()
        {
            Assert.That(GuideVideoPolicy.MaleRelativePath("move"), Is.EqualTo("Video/guide-ctrl-move.mp4"));
            Assert.That(GuideVideoPolicy.FemaleRelativePath("move"), Is.EqualTo("Video/guide-ctrl-move-female.mp4"));
        }

        [TestCase(ControlKeyFunction.MoveLeft, "move-left")]
        [TestCase(ControlKeyFunction.MoveRight, "move-right")]
        [TestCase(ControlKeyFunction.MoveUp, "ladder-up")]
        [TestCase(ControlKeyFunction.MoveDown, "ladder-down")]
        [TestCase(ControlKeyFunction.Jump, "jump")]
        [TestCase(ControlKeyFunction.MineLeft, "mine-left")]
        [TestCase(ControlKeyFunction.MineRight, "mine-right")]
        [TestCase(ControlKeyFunction.MineUp, "mine-up")]
        [TestCase(ControlKeyFunction.MineDown, "mine-down")]
        [TestCase(ControlKeyFunction.MineFacing, "mine-facing")]
        [TestCase(ControlKeyFunction.MineMouse, "mine-mouse")]
        public void TerminalFiles_FollowControlFunction(ControlKeyFunction function, string fileName)
        {
            var id = ControlTerminalDemoClips.Get(function).Id;
            var male = $"Video/controls-{fileName}.mp4";
            var female = $"Video/controls-{fileName}-female.mp4";
            Assert.That(GuideVideoPolicy.MaleRelativePath(id), Is.EqualTo(male));
            Assert.That(GuideVideoPolicy.FemaleRelativePath(id), Is.EqualTo(female));
            Assert.That(GuideVideoPolicy.ExistsInStreamingAssets(male), Is.True, male);
            Assert.That(GuideVideoPolicy.ExistsInStreamingAssets(female), Is.True, female);
        }

        [Test]
        public void Resolve_TerminalUsesFemaleThenMaleThenCodeDemo()
        {
            const string id = "terminal.Jump";
            const string male = "Video/controls-jump.mp4";
            const string female = "Video/controls-jump-female.mp4";
            Assert.That(GuideVideoPolicy.Resolve(id, PlayerGender.Female, Has(male, female), out var fellBack), Is.EqualTo(female));
            Assert.That(fellBack, Is.False);
            Assert.That(GuideVideoPolicy.Resolve(id, PlayerGender.Female, Has(male), out fellBack), Is.EqualTo(male));
            Assert.That(fellBack, Is.True);
            Assert.That(GuideVideoPolicy.Resolve(id, PlayerGender.Female, Has(), out _), Is.Null);
        }

        [Test]
        public void VideoDemoIds_AreTheElevenControlCards()
        {
            Assert.That(GuideVideoPolicy.DemoIds.Length, Is.EqualTo(11));
            foreach (var id in GuideVideoPolicy.DemoIds)
            {
                Assert.That(GuideVideoPolicy.IsVideoDemo(id), Is.True, id);
                Assert.That(GameGuideCatalog.TryGet("ctrl." + id, out var def), Is.True, id);
                Assert.That(def.DemoId, Is.EqualTo(id));
            }

            Assert.That(GuideVideoPolicy.IsVideoDemo("res.copper"), Is.False);
            Assert.That(GuideVideoPolicy.IsVideoDemo(""), Is.False);
            Assert.That(GuideVideoPolicy.IsVideoDemo(null), Is.False);
        }

        [Test]
        public void VideoDemoIds_CoverEveryMechanicCardAndFirstStep()
        {
            var mechanics = new List<string>();
            foreach (var def in GameGuideCatalog.ForTab(GuideTabKind.Mechanics)) mechanics.Add(def.DemoId);
            Assert.That(GuideVideoPolicy.MechanicIds, Is.EquivalentTo(mechanics));

            var steps = new List<string>();
            foreach (var step in GameGuideCatalog.FirstSteps) steps.Add(step.DemoId);
            Assert.That(GuideVideoPolicy.FirstStepIds, Is.EquivalentTo(steps));
        }

        [Test]
        public void FileNames_SeparateMechanicsAndFirstStepsFromControls()
        {
            Assert.That(GuideVideoPolicy.MaleRelativePath("gas"), Is.EqualTo("Video/guide-mech-gas.mp4"));
            Assert.That(GuideVideoPolicy.FemaleRelativePath("structure"), Is.EqualTo("Video/guide-mech-oxygen-female.mp4"));
            Assert.That(GuideVideoPolicy.MaleRelativePath("first.mine"), Is.EqualTo("Video/guide-first-mine.mp4"));
        }

        [Test]
        public void Resolve_FemaleUsesFemaleFileWhenPresent()
        {
            var path = GuideVideoPolicy.Resolve("mine", PlayerGender.Female,
                Has("Video/guide-ctrl-mine.mp4", "Video/guide-ctrl-mine-female.mp4"), out var fellBack);
            Assert.That(path, Is.EqualTo("Video/guide-ctrl-mine-female.mp4"));
            Assert.That(fellBack, Is.False);
        }

        [Test]
        public void Resolve_FemaleFallsBackToMaleWhenFemaleFileMissing()
        {
            var path = GuideVideoPolicy.Resolve("mine", PlayerGender.Female, Has("Video/guide-ctrl-mine.mp4"), out var fellBack);
            Assert.That(path, Is.EqualTo("Video/guide-ctrl-mine.mp4"));
            Assert.That(fellBack, Is.True);
        }

        [Test]
        public void Resolve_MaleIgnoresFemaleFile()
        {
            var path = GuideVideoPolicy.Resolve("mine", PlayerGender.Male,
                Has("Video/guide-ctrl-mine.mp4", "Video/guide-ctrl-mine-female.mp4"), out var fellBack);
            Assert.That(path, Is.EqualTo("Video/guide-ctrl-mine.mp4"));
            Assert.That(fellBack, Is.False);
        }

        [Test]
        public void Resolve_NoFilesMeansCodeDemo()
        {
            Assert.That(GuideVideoPolicy.Resolve("mine", PlayerGender.Male, Has(), out _), Is.Null);
            Assert.That(GuideVideoPolicy.Resolve("mine", PlayerGender.Female, Has("Video/guide-ctrl-mine-female.mp4"), out _), Is.EqualTo("Video/guide-ctrl-mine-female.mp4"));
            Assert.That(GuideVideoPolicy.Resolve("mine", PlayerGender.Female, Has(), out var fellBack), Is.Null);
            Assert.That(fellBack, Is.True);
        }

        [Test]
        public void Resolve_OneCardMissingDoesNotAffectOthers()
        {
            var exists = Has("Video/guide-ctrl-move.mp4");
            Assert.That(GuideVideoPolicy.Resolve("move", PlayerGender.Male, exists, out _), Is.Not.Null);
            Assert.That(GuideVideoPolicy.Resolve("ladder", PlayerGender.Male, exists, out _), Is.Null);
        }

        [Test]
        public void Resolve_ResourceDemoNeverUsesVideo()
        {
            Assert.That(GuideVideoPolicy.Resolve("res.copper", PlayerGender.Male, _ => true, out _), Is.Null);
        }

        [Test]
        public void HasPicture_RejectsUndrawnBlackAndAcceptsAnyDrawnPixel()
        {
            var pixels = new Color32[96];
            for (var i = 0; i < pixels.Length; i++) pixels[i] = new Color32(0, 0, 0, 255);
            Assert.That(GuideVideoPolicy.HasPicture(null), Is.False);
            Assert.That(GuideVideoPolicy.HasPicture(pixels), Is.False, "아직 안 그려진 검은 칸");
            pixels[40] = new Color32(0, 60, 70, 255);
            Assert.That(GuideVideoPolicy.HasPicture(pixels), Is.True);
        }

        [Test]
        public void CoverUv_KeepsExactRatioUncropped()
        {
            Assert.That(GuideVideoPolicy.CoverUvRect(1280f, 480f, GuideVideoPolicy.StageAspect), Is.EqualTo(new Rect(0f, 0f, 1f, 1f)));
        }

        [Test]
        public void CoverUv_WideVideoCropsSidesAroundCenter()
        {
            var uv = GuideVideoPolicy.CoverUvRect(1920f, 540f, GuideVideoPolicy.StageAspect);
            Assert.That(uv.height, Is.EqualTo(1f));
            Assert.That(uv.width, Is.EqualTo((8f / 3f) / (1920f / 540f)).Within(0.0001f));
            Assert.That(uv.x + uv.width * 0.5f, Is.EqualTo(0.5f).Within(0.0001f));
        }

        [Test]
        public void CoverUv_TallVideoCropsTopAndBottomAroundCenter()
        {
            var uv = GuideVideoPolicy.CoverUvRect(1920f, 1080f, GuideVideoPolicy.StageAspect);
            Assert.That(uv.width, Is.EqualTo(1f));
            Assert.That(uv.height, Is.EqualTo((16f / 9f) / (8f / 3f)).Within(0.0001f));
            Assert.That(uv.y + uv.height * 0.5f, Is.EqualTo(0.5f).Within(0.0001f));
        }

        [Test]
        public void TextureSize_ScalesDownKeepingAspect()
        {
            Assert.That(GuideVideoPolicy.TextureSize(1280, 480, 512), Is.EqualTo(new Vector2Int(512, 192)));
            Assert.That(GuideVideoPolicy.TextureSize(320, 120, 512), Is.EqualTo(new Vector2Int(320, 120)));
            Assert.That(GuideVideoPolicy.TextureSize(0, 0, 512).x, Is.GreaterThan(1));
        }

        [Test]
        public void StreamingAssets_HasMaleAndFemaleVideoForEveryCard()
        {
            var ids = new List<string>(GuideVideoPolicy.DemoIds);
            ids.AddRange(GuideVideoPolicy.MechanicIds);
            ids.AddRange(GuideVideoPolicy.FirstStepIds);
            foreach (var id in ids)
            {
                Assert.That(GuideVideoPolicy.ExistsInStreamingAssets(GuideVideoPolicy.MaleRelativePath(id)), Is.True, id);
                Assert.That(GuideVideoPolicy.ExistsInStreamingAssets(GuideVideoPolicy.FemaleRelativePath(id)), Is.True, id + " female");
            }
        }

        [Test]
        public void FacilityIds_AreTheElevenFacilityCards()
        {
            Assert.That(GuideVideoPolicy.FacilityIds.Length, Is.EqualTo(11));
            foreach (var id in GuideVideoPolicy.FacilityIds)
            {
                Assert.That(GuideVideoPolicy.IsVideoDemo(id), Is.True, id);
                Assert.That(GameGuideCatalog.TryGet(id, out var def), Is.True, id);
                Assert.That(def.DemoId, Is.EqualTo(id));
            }

            var facilities = new List<string>();
            foreach (var def in GameGuideCatalog.ForTab(GuideTabKind.Resources))
            {
                if (def.Kind == GuideCardKind.Facility) facilities.Add(def.DemoId);
            }

            Assert.That(GuideVideoPolicy.FacilityIds, Is.EquivalentTo(facilities));
            Assert.That(GuideVideoPolicy.IsVideoDemo("res.copper"), Is.False);
        }

        [Test]
        public void FileNames_FacilityUsesGuideFacPrefix()
        {
            Assert.That(GuideVideoPolicy.MaleRelativePath("fac.storage"), Is.EqualTo("Video/guide-fac-storage.mp4"));
            Assert.That(GuideVideoPolicy.FemaleRelativePath("fac.storage"), Is.EqualTo("Video/guide-fac-storage-female.mp4"));
            Assert.That(GuideVideoPolicy.MaleRelativePath("fac.elevator"), Is.EqualTo("Video/guide-fac-elevator.mp4"));
        }

        [TestCase("support")]
        [TestCase("light")]
        public void Resolve_FacilityUsesSelectedGender(string name)
        {
            string male = $"Video/guide-fac-{name}.mp4";
            string female = $"Video/guide-fac-{name}-female.mp4";
            var exists = Has(male, female);
            Assert.That(GuideVideoPolicy.Resolve("fac." + name, PlayerGender.Female, exists, out var fallback), Is.EqualTo(female));
            Assert.That(fallback, Is.False);
            Assert.That(GuideVideoPolicy.Resolve("fac." + name, PlayerGender.Male, exists, out _), Is.EqualTo(male));
        }

        [Test]
        public void Resolve_FacilityFemaleFallsBackToMale()
        {
            var path = GuideVideoPolicy.Resolve("fac.light", PlayerGender.Female, Has("Video/guide-fac-light.mp4"), out var fellBack);
            Assert.That(path, Is.EqualTo("Video/guide-fac-light.mp4"));
            Assert.That(fellBack, Is.True);
            Assert.That(GuideVideoPolicy.Resolve("res.copper", PlayerGender.Female, _ => true, out _), Is.Null);
        }

        [Test]
        public void StreamingAssets_HasFacilityVideos_ForBothGenders()
        {
            foreach (var id in GuideVideoPolicy.FacilityIds)
            {
                Assert.That(GuideVideoPolicy.ExistsInStreamingAssets(GuideVideoPolicy.MaleRelativePath(id)), Is.True, id);
                Assert.That(GuideVideoPolicy.ExistsInStreamingAssets(GuideVideoPolicy.FemaleRelativePath(id)), Is.True, id + " female");
            }
        }

        [Test]
        public void Disabled_ResolvesNothingEvenWhenFilesExist()
        {
            var was = GuideVideoPolicy.Enabled;
            GuideVideoPolicy.Enabled = false;
            try
            {
                Assert.That(GuideVideoPolicy.Resolve("move", PlayerGender.Female, out var fellBack), Is.Null);
                Assert.That(fellBack, Is.False);
            }
            finally
            {
                GuideVideoPolicy.Enabled = was;
            }

            Assert.That(GuideVideoPolicy.Resolve("move", PlayerGender.Female, out _), Is.EqualTo(GuideVideoPolicy.FemaleRelativePath("move")));
        }
    }
}
