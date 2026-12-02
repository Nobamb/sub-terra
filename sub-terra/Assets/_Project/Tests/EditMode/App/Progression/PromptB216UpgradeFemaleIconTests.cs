using System.IO;
using NUnit.Framework;
using SubTerra.App.Core.Data;
using SubTerra.App.Editor.DataValidation;
using SubTerra.App.Progression;
using SubTerra.App.State;
using SubTerra.App.UI.Progression;
using SubTerra.Shared;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SubTerra.App.Tests.Progression
{
    /// <summary>
    /// prompt-B 216: 업그레이드 창의 가스 저항·산소 소모 감소 아이콘이 광부 성별을 따른다.
    /// 여자 그림이 없으면 남자 그림으로 넘어가고, 다른 아이콘은 건드리지 않는다.
    /// </summary>
    public sealed class PromptB216UpgradeFemaleIconTests
    {
        private const string SurfacePrefabPath = "Assets/_Project/Prefabs/UI/SurfaceBasePanel.prefab";
        private const string PanelPath = "SurfaceBaseContent/UpgradeModal/ProgressionPanel";
        private const string IconFolder = "Assets/_Project/Art/UI/Upgrade/Icons/";

        private PlayerGender previousGender;

        [SetUp]
        public void SetUp()
        {
            previousGender = PlayerGenderPresentation.Current;
        }

        [TearDown]
        public void TearDown()
        {
            PlayerGenderPresentation.Set(previousGender);
        }

        // ------------------------------------------------------------------ 그림 파일

        [Test]
        public void FemaleIcons_ExistWithSameNamesAndExpectedSizes()
        {
            AssertSprite(IconFolder + "Female/upgrade-icon-gas.png", 300, 300);
            for (var i = 1; i <= 4; i++)
            {
                var name = "upgrade-icon-miner-breath-0" + i + ".png";
                Assert.That(File.Exists(IconFolder + name), Is.True, "남자 그림과 같은 이름: " + name);
                AssertSprite(IconFolder + "Female/" + name, 512, 512);
            }

            Assert.That(AssetDatabase.LoadAssetAtPath<Texture2D>(IconFolder + "Female/upgrade-icon-gas-hand.png"), Is.Null,
                "주먹은 성별과 무관해서 여자 파일을 만들지 않는다");
        }

        private static void AssertSprite(string path, int width, int height)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            Assert.That(importer, Is.Not.Null, path);
            Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite), path);
            Assert.That(importer.spritePixelsPerUnit, Is.EqualTo(100f), path);
            Assert.That(importer.alphaIsTransparency, Is.True, path);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            Assert.That(texture, Is.Not.Null, path);
            Assert.That(texture.width, Is.EqualTo(width), path);
            Assert.That(texture.height, Is.EqualTo(height), path);
            Assert.That(AssetDatabase.LoadAssetAtPath<Sprite>(path), Is.Not.Null, path);
        }

        // ------------------------------------------------------------------ 고르기 규칙

        [Test]
        public void Pick_FemaleUsesFemaleSprite_MaleUsesMale_MissingFemaleFallsBackToMale()
        {
            var male = NewSprite("male");
            var female = NewSprite("female");
            try
            {
                Assert.That(UpgradeGenderIcons.Pick(male, female, PlayerGender.Female), Is.SameAs(female));
                Assert.That(UpgradeGenderIcons.Pick(male, female, PlayerGender.Male), Is.SameAs(male));
                Assert.That(UpgradeGenderIcons.Pick(male, null, PlayerGender.Female), Is.SameAs(male), "여자 칸이 비면 남자 그림");
            }
            finally
            {
                Cleanup(male, female);
            }
        }

        [Test]
        public void PickFrames_NeedsAllFourFemaleFrames_OtherwiseUsesMaleFrames()
        {
            var male = new[] { NewSprite("m1"), NewSprite("m2"), NewSprite("m3"), NewSprite("m4") };
            var female = new[] { NewSprite("f1"), NewSprite("f2"), NewSprite("f3"), NewSprite("f4") };
            var partial = new[] { female[0], female[1], null, female[3] };
            try
            {
                Assert.That(UpgradeGenderIcons.PickFrames(male, female, PlayerGender.Female), Is.SameAs(female));
                Assert.That(UpgradeGenderIcons.PickFrames(male, female, PlayerGender.Male), Is.SameAs(male));
                Assert.That(UpgradeGenderIcons.PickFrames(male, partial, PlayerGender.Female), Is.SameAs(male),
                    "한 장이라도 비면 남자 프레임 전체");
                Assert.That(UpgradeGenderIcons.PickFrames(male, new Sprite[0], PlayerGender.Female), Is.SameAs(male));
                Assert.That(UpgradeGenderIcons.PickFrames(male, null, PlayerGender.Female), Is.SameAs(male));
            }
            finally
            {
                Cleanup(male);
                Cleanup(female);
            }
        }

        // ------------------------------------------------------------------ 프리팹 직렬화

        [Test]
        public void Builder_FillsFemaleIconsOnlyForGasAndOxygenEfficiency()
        {
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(SurfacePrefabPath));
            try
            {
                var tree = OpenModal(instance).GetComponentInChildren<UpgradeTreeView>(true);
                var gas = tree.FindNode(DataIds.Upgrades.GasResistance);
                var miner = tree.FindNode(DataIds.Upgrades.OxygenEfficiency);
                Assert.That(gas.HasFemaleIcon, Is.True);
                Assert.That(miner.HasFemaleIcon, Is.True);
                Assert.That(tree.FindNode(DataIds.Upgrades.MaximumHealth).HasFemaleIcon, Is.False, "하트 등 다른 아이콘은 그대로");
                Assert.That(tree.FindNode(DataIds.Upgrades.MaximumOxygen).HasFemaleIcon, Is.False);
                Assert.That(tree.FindNode(DataIds.Upgrades.DrillSpeed).HasFemaleIcon, Is.False);
                PlayerGenderPresentation.Set(PlayerGender.Female);
                Assert.That(miner.GetComponent<UpgradeNodeHoverFx>().ActiveFrameSprites.Length,
                    Is.EqualTo(UpgradeIconFx.MinerBreathFrames));
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        // ------------------------------------------------------------------ 목록·상세·호버

        [Test]
        public void Node_FemaleShowsFemaleMiner_MaleShowsMale_AndFollowsGenderChange()
        {
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(SurfacePrefabPath));
            try
            {
                var tree = OpenModal(instance).GetComponentInChildren<UpgradeTreeView>(true);
                var gas = tree.FindNode(DataIds.Upgrades.GasResistance);
                var miner = tree.FindNode(DataIds.Upgrades.OxygenEfficiency);
                var health = tree.FindNode(DataIds.Upgrades.MaximumHealth);
                var healthBefore = health.IconSprite;

                PlayerGenderPresentation.Set(PlayerGender.Female);
                gas.ApplyGenderIcon();
                miner.ApplyGenderIcon();
                Assert.That(AssetDatabase.GetAssetPath(gas.IconSprite), Is.EqualTo(IconFolder + "Female/upgrade-icon-gas.png"));
                Assert.That(AssetDatabase.GetAssetPath(miner.IconSprite),
                    Is.EqualTo(IconFolder + "Female/upgrade-icon-miner-breath-01.png"));

                PlayerGenderPresentation.Set(PlayerGender.Male);
                gas.ApplyGenderIcon();
                miner.ApplyGenderIcon();
                Assert.That(AssetDatabase.GetAssetPath(gas.IconSprite), Is.EqualTo(IconFolder + "upgrade-icon-gas.png"),
                    "남자는 기존 그림");
                Assert.That(AssetDatabase.GetAssetPath(miner.IconSprite),
                    Is.EqualTo(IconFolder + "upgrade-icon-miner-breath-01.png"));

                health.ApplyGenderIcon();
                Assert.That(health.IconSprite, Is.SameAs(healthBefore), "다른 아이콘은 성별과 무관");
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void Detail_FollowsGenderWhileWindowIsOpen()
        {
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(SurfacePrefabPath));
            try
            {
                var tree = OpenModal(instance).GetComponentInChildren<UpgradeTreeView>(true);
                tree.ManualTick = true;
                PlayerGenderPresentation.Set(PlayerGender.Female);
                var gas = tree.FindNode(DataIds.Upgrades.GasResistance);
                gas.ApplyGenderIcon();
                tree.ShowDetail(Snapshot(DataIds.Upgrades.GasResistance));
                var detail = DetailIcon(tree);
                Assert.That(AssetDatabase.GetAssetPath(detail.sprite), Is.EqualTo(IconFolder + "Female/upgrade-icon-gas.png"));

                PlayerGenderPresentation.Set(PlayerGender.Male);
                tree.SyncGenderIcons();
                Assert.That(AssetDatabase.GetAssetPath(detail.sprite), Is.EqualTo(IconFolder + "upgrade-icon-gas.png"),
                    "창이 열린 채 gender male이 되면 상세도 바로 남자");
                Assert.That(AssetDatabase.GetAssetPath(gas.IconSprite), Is.EqualTo(IconFolder + "upgrade-icon-gas.png"));

                PlayerGenderPresentation.Set(PlayerGender.Female);
                tree.SyncGenderIcons();
                Assert.That(AssetDatabase.GetAssetPath(detail.sprite), Is.EqualTo(IconFolder + "Female/upgrade-icon-gas.png"));
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void Hover_OxygenEfficiencyBreathFramesFollowGender_GasFistStaysTheSame()
        {
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(SurfacePrefabPath));
            try
            {
                var tree = OpenModal(instance).GetComponentInChildren<UpgradeTreeView>(true);
                var miner = tree.FindNode(DataIds.Upgrades.OxygenEfficiency);
                miner.Apply(Snapshot(DataIds.Upgrades.OxygenEfficiency));
                var fx = miner.GetComponent<UpgradeNodeHoverFx>();
                var now = miner.transform.Find("Body/FxFront/MinerBreathA").GetComponent<Image>();

                PlayerGenderPresentation.Set(PlayerGender.Female);
                fx.BeginHover();
                Step(fx, UpgradeIconFx.MinerBreathCycle * 0.5f);
                Assert.That(AssetDatabase.GetAssetPath(now.sprite),
                    Does.StartWith(IconFolder + "Female/upgrade-icon-miner-breath-"));

                PlayerGenderPresentation.Set(PlayerGender.Male);
                Step(fx, 1f / 30f);
                Assert.That(AssetDatabase.GetAssetPath(now.sprite), Does.StartWith(IconFolder + "upgrade-icon-miner-breath-"));
                Assert.That(AssetDatabase.GetAssetPath(now.sprite), Does.Not.Contain("/Female/"),
                    "호버 중 성별이 바뀌어도 바로 따라간다");
                fx.EndHover();

                var gas = tree.FindNode(DataIds.Upgrades.GasResistance);
                var fist = gas.transform.Find("Body/FxFront/GasHand").GetComponent<Image>();
                Assert.That(AssetDatabase.GetAssetPath(fist.sprite), Is.EqualTo(PromptB1181UpgradeWindowBuilder.GasHandPath),
                    "주먹은 남녀 모두 기존 그림");
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        // ------------------------------------------------------------------ 보조

        private static Transform OpenModal(GameObject instance)
        {
            var panel = instance.transform.Find(PanelPath);
            panel.parent.gameObject.SetActive(true);
            Canvas.ForceUpdateCanvases();
            return panel;
        }

        private static Image DetailIcon(UpgradeTreeView tree)
        {
            var field = typeof(UpgradeTreeView).GetField("detailIcon",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            return (Image)field.GetValue(tree);
        }

        private static void Step(UpgradeNodeHoverFx fx, float seconds)
        {
            for (var t = 0f; t < seconds; t += 1f / 60f)
            {
                fx.Tick(1f / 60f);
            }
        }

        private static Sprite NewSprite(string name)
        {
            var texture = new Texture2D(2, 2) { name = name };
            var sprite = Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.zero);
            sprite.name = name;
            return sprite;
        }

        private static void Cleanup(params Sprite[] sprites)
        {
            for (var i = 0; i < sprites.Length; i++)
            {
                if (sprites[i] != null)
                {
                    Object.DestroyImmediate(sprites[i].texture);
                    Object.DestroyImmediate(sprites[i]);
                }
            }
        }

        private static UpgradeSnapshot Snapshot(string id)
        {
            return new UpgradeSnapshot(
                id, id, 1, 3, 1f, 2f,
                new[] { new ItemCostDto(DataIds.Minerals.Copper, 1) },
                true, null, null, true, null, null, null,
                DataIds.Upgrades.DrillSpeed, 2);
        }
    }
}
