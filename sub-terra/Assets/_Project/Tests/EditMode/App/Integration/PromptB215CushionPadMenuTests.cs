using System.IO;
using NUnit.Framework;
using SubTerra.App.Core.Data;
using SubTerra.App.Editor.DataValidation;
using SubTerra.Shared.Localization;
using UnityEditor;
using UnityEngine;

namespace SubTerra.App.Tests.Integration
{
    /// <summary>B-215 / #349: 건설 창 완충판 미리보기 중앙 정렬(낮은 완충판 아이콘)과 설명 「10%」.</summary>
    public sealed class PromptB215CushionPadMenuTests
    {
        private const string ExpectedKorean =
            "착지 피해를 10%로 줄여 주는 발판입니다. 위에 서서 위/아래 방향키로 높이를 조절합니다.";
        private const string ExpectedEnglish =
            "Reduces fall damage to 10% of normal. Stand on the pad and press Up or Down to adjust its height.";
        private const string OldIconPath = "Assets/_Project/Art/Facilities/MVP/support_pillar_mine.png";

        private static BuildingData Support() =>
            AssetDatabase.LoadAssetAtPath<BuildingData>(PhaseFSupportBuilder.SupportDataPath);

        [Test]
        public void Description_KoreanAssetAndBuildersDropApprox()
        {
            Assert.That(Support().Description, Is.EqualTo(ExpectedKorean));
            Assert.That(PromptB199CushionPadBuilder.Description, Is.EqualTo(ExpectedKorean));
            Assert.That(Support().Description, Does.Not.Contain("약"));
        }

        [Test]
        public void Description_EnglishUses10PercentWithoutAbout()
        {
            // PreviewLanguage는 변경 이벤트를 내지 않아 다른 테스트가 남긴 구독자에 영향받지 않는다.
            string text = null;
            LocalizationService.PreviewLanguage("en", () =>
                text = LocalizationService.Get("building.support.basic.description", Support().Description));
            Assert.That(text, Is.EqualTo(ExpectedEnglish));
            Assert.That(text, Does.Not.Contain("about"));
        }

        [Test]
        public void Icon_UsesLowCushionPadMenuArtNotTallPillar()
        {
            var icon = Support().Icon;
            Assert.That(icon, Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(icon), Is.EqualTo(PromptB215CushionPadMenuIconBuilder.IconPath));
            Assert.That(icon.rect.height, Is.LessThan(icon.rect.width), "낮은 완충판이라 세로가 가로보다 짧아야 한다");
        }

        [Test]
        public void Icon_ImportIsFullRectWithCenterPivot()
        {
            var importer = AssetImporter.GetAtPath(PromptB215CushionPadMenuIconBuilder.IconPath) as TextureImporter;
            Assert.That(importer, Is.Not.Null);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            Assert.That(settings.spriteMeshType, Is.EqualTo(SpriteMeshType.FullRect));
            Assert.That(settings.spriteAlignment, Is.EqualTo((int)SpriteAlignment.Center));

            var icon = Support().Icon;
            Assert.That(icon.pivot.x, Is.EqualTo(icon.rect.width * 0.5f).Within(0.01f));
            Assert.That(icon.pivot.y, Is.EqualTo(icon.rect.height * 0.5f).Within(0.01f));
        }

        [Test]
        public void Icon_OpaquePixelsHaveEvenMarginOnAllSides()
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                texture.LoadImage(File.ReadAllBytes(PromptB215CushionPadMenuIconBuilder.IconPath));
                int w = texture.width, h = texture.height;
                Assert.That(w, Is.EqualTo(PromptB215CushionPadMenuIconBuilder.CanvasWidth));
                Assert.That(h, Is.EqualTo(PromptB215CushionPadMenuIconBuilder.CanvasHeight));

                var bounds = PromptB215CushionPadMenuIconBuilder.OpaqueBounds(FlipRows(texture.GetPixels32(), w, h), w, h);
                int left = bounds.xMin, right = w - bounds.xMax, top = bounds.yMin, bottom = h - bounds.yMax;
                Assert.That(System.Math.Abs(left - right), Is.LessThanOrEqualTo(1), "좌우 여백 " + left + "/" + right);
                Assert.That(System.Math.Abs(top - bottom), Is.LessThanOrEqualTo(1), "상하 여백 " + top + "/" + bottom);
                Assert.That(System.Math.Abs(left - top), Is.LessThanOrEqualTo(2), "사방 여백이 비슷해야 한다");
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void Compose_IsDeterministicAndKeepsWorldArtUntouched()
        {
            var top = Solid(PromptB215CushionPadMenuIconBuilder.CapWidth * PromptB215CushionPadMenuIconBuilder.CapHeight, 255, 0, 0);
            var post = Solid(PromptB215CushionPadMenuIconBuilder.PostWidth * PromptB215CushionPadMenuIconBuilder.PostHeight, 0, 0, 255);
            var a = PromptB215CushionPadMenuIconBuilder.Compose(top, post);
            var b = PromptB215CushionPadMenuIconBuilder.Compose(top, post);
            Assert.That(a, Is.EqualTo(b));

            var bounds = PromptB215CushionPadMenuIconBuilder.OpaqueBounds(
                a, PromptB215CushionPadMenuIconBuilder.CanvasWidth, PromptB215CushionPadMenuIconBuilder.CanvasHeight);
            Assert.That(bounds.xMin, Is.EqualTo((PromptB215CushionPadMenuIconBuilder.CanvasWidth - PromptB215CushionPadMenuIconBuilder.CapWidth) / 2));
            Assert.That(bounds.width, Is.EqualTo(PromptB215CushionPadMenuIconBuilder.CapWidth));
        }

        [Test]
        public void OldPillarArtAndWorldArtStayUnchanged()
        {
            Assert.That(ReadSize(OldIconPath), Is.EqualTo(new Vector2Int(256, 563)), "support_pillar_mine.png는 그대로");
            Assert.That(ReadSize(PromptB215CushionPadMenuIconBuilder.TopArtPath), Is.EqualTo(new Vector2Int(256, 150)));
            Assert.That(ReadSize(PromptB215CushionPadMenuIconBuilder.PostArtPath), Is.EqualTo(new Vector2Int(100, 142)));
        }

        private static Vector2Int ReadSize(string path)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                texture.LoadImage(File.ReadAllBytes(path));
                return new Vector2Int(texture.width, texture.height);
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        private static Color32[] Solid(int count, byte r, byte g, byte b)
        {
            var pixels = new Color32[count];
            for (int i = 0; i < count; i++) pixels[i] = new Color32(r, g, b, 255);
            return pixels;
        }

        private static Color32[] FlipRows(Color32[] source, int width, int height)
        {
            var result = new Color32[source.Length];
            for (int y = 0; y < height; y++)
                System.Array.Copy(source, y * width, result, (height - 1 - y) * width, width);
            return result;
        }
    }
}
