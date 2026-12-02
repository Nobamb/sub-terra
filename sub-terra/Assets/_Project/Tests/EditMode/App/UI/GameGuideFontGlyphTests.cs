using NUnit.Framework;
using SubTerra.App.Editor.DataValidation;
using SubTerra.Shared.Localization;

namespace SubTerra.App.Tests.UI
{
    /// <summary>가이드에 나오는 모든 글자가 폰트 에셋에 저장돼 있어야 한다(저장되지 않은 글자는 빌드·재시작 뒤 빈칸이 된다).</summary>
    public sealed class GameGuideFontGlyphTests
    {
        [Test]
        public void GuideFont_StoresEveryGuideGlyphInKoreanAndEnglish()
        {
            var font = GameGuideFontGlyphBuilder.LoadGuideFont();
            Assert.That(font, Is.Not.Null, "가이드 폰트");

            var text = GameGuideFontGlyphBuilder.CollectGuideText();
            Assert.That(text, Does.Contain("착지 위험"), "한국어 본문을 모았다");
            Assert.That(text, Does.Contain("Fall Damage"), "영어 본문을 모았다");

            var missing = GameGuideFontGlyphBuilder.FindMissingStoredGlyphs(font, text);
            Assert.That(missing, Is.Empty,
                "폰트 에셋에 저장되지 않은 가이드 글자: " + missing + " (SubTerra/UI/Save Game Guide Font Glyphs 실행)");
        }

        [Test]
        public void GuideFont_FormerlyMissingGlyphsAreStored()
        {
            var font = GameGuideFontGlyphBuilder.LoadGuideFont();
            // 산소·착지 위험·완충판 설명에서 빠져 보이던 글자와 같은 계열의 글자.
            Assert.That(GameGuideFontGlyphBuilder.FindMissingStoredGlyphs(font, "짐약될끝씩싣뛰펼–"), Is.Empty);
        }

        [Test]
        public void CollectGuideText_DoesNotChangeCurrentLanguage()
        {
            var before = LocalizationService.Current;
            GameGuideFontGlyphBuilder.CollectGuideText();
            Assert.That(LocalizationService.Current, Is.EqualTo(before));
        }
    }
}
