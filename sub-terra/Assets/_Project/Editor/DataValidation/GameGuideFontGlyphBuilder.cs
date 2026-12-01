using System.Collections.Generic;
using System.Text;
using SubTerra.App.Core.Data;
using SubTerra.App.UI.Guide;
using SubTerra.App.UI.HUD;
using SubTerra.Shared.Localization;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace SubTerra.App.Editor.DataValidation
{
    /// <summary>
    /// 게임 가이드에 나오는 모든 글자(한국어·영어, 상세 내용·시연 글자·버튼 포함)를 가이드 폰트 에셋의
    /// 저장된 글자 표에 넣는다. 동적 폰트는 저장되지 않은 글자를 실행 중에 만들어 쓰는데, 그 글자는 빌드나
    /// 재시작 뒤 빈칸으로 그려진다(예: 짐, 약, 될). 폰트 에셋 한 개만 명시한 경로로 저장하며 씬·프리팹은 건드리지 않는다.
    /// </summary>
    public static class GameGuideFontGlyphBuilder
    {
        private const string CatalogPath = "Assets/_Project/Data/Catalog/GameDataCatalog.asset";

        // GameGuidePopupView가 코드에 직접 적는 글자들(카탈로그 밖). 바꾸면 이 목록도 함께 갱신한다.
        private static readonly string[] FixedTexts =
        {
            GameGuidePopupView.Title,
            "접기", "펼치기", "Collapse", "Expand",
            "관련 안내", "Related Guides",
            "전체", "자원", "시설", "All", "Resources", "Facilities", "Resource", "Facility",
            "REC", "E키를 눌러 귀환"
        };

        [MenuItem("SubTerra/UI/Save Game Guide Font Glyphs")]
        public static void BuildFromMenu() => Debug.Log("[SubTerra] " + Build());

        public static TMP_FontAsset LoadGuideFont()
        {
            var skin = Resources.Load<MineResetTimedPopupSkin>(MineResetTimedPopupSkin.ResourcePath);
            return skin != null ? skin.font : null;
        }

        public static string Build()
        {
            var font = LoadGuideFont();
            if (font == null) return "guide-font-missing";
            return KoreanFontAssetUtility.EnsureCharactersSaved(font, CollectGuideText());
        }

        /// <summary>한국어와 영어 가이드에 나오는 모든 글자를 한 문자열로 모은다.</summary>
        public static string CollectGuideText()
        {
            var builder = new StringBuilder();
            foreach (var code in new[] { GameLanguageCodes.Korean, GameLanguageCodes.English })
            {
                // PreviewLanguage는 변경 이벤트를 내지 않아 열려 있는 화면에 영향을 주지 않는다.
                LocalizationService.PreviewLanguage(code, () => CollectCurrentLanguage(builder));
            }

            for (var i = 0; i < FixedTexts.Length; i++) builder.Append(FixedTexts[i]).Append('\n');
            return builder.ToString();
        }

        /// <summary>저장된 글자 표(와 아틀라스)에 없는 글자. 비어 있어야 한다.</summary>
        public static string FindMissingStoredGlyphs(TMP_FontAsset font, string text)
        {
            var missing = new StringBuilder();
            var seen = new HashSet<char>();
            foreach (var c in text)
            {
                if (char.IsWhiteSpace(c) || char.IsControl(c) || !seen.Add(c)) continue;
                if (!HasStoredGlyph(font, c)) missing.Append(c);
            }

            return missing.ToString();
        }

        private static void CollectCurrentLanguage(StringBuilder builder)
        {
            foreach (GuideTabKind tab in System.Enum.GetValues(typeof(GuideTabKind)))
                builder.Append(GameGuideCatalog.TabTitle(tab)).Append('\n');
            builder.Append(GameGuideCatalog.FirstExploreTitle).Append('\n')
                .Append(GameGuideCatalog.FirstExploreHint).Append('\n')
                .Append(GameGuideCatalog.FirstExploreCollapsedLabel).Append('\n');

            foreach (var step in GameGuideCatalog.FirstSteps)
                builder.Append(step.Title).Append('\n').Append(step.Caption).Append('\n');

            var catalog = AssetDatabase.LoadAssetAtPath<GameDataCatalog>(CatalogPath);
            var data = catalog != null ? new GameDataGuideData(catalog) : null;
            foreach (var card in GameGuideCatalog.All)
            {
                builder.Append(card.Title).Append('\n').Append(card.Summary).Append('\n').Append(card.Keys).Append('\n');
                foreach (var line in card.Lines) builder.Append(line.Label).Append('\n').Append(line.Text).Append('\n');
                // 자원·시설 카드는 카탈로그 값(무게, 가격, 건설 재료 등)이 붙은 상세 내용으로 한 번 더 모은다.
                var detail = GuideDetailBuilder.Build(card, data);
                builder.Append(GuideDetailBuilder.ToPlainText(detail)).Append('\n');
                foreach (var related in detail.Related) builder.Append(related.Title).Append('\n');
            }

            foreach (var clip in GuideDemoLibrary.All)
            {
                foreach (var layer in clip.Layers)
                    if (layer.Kind == DemoLayerKind.Text) builder.Append(layer.Content).Append('\n');
            }
        }

        // 메모리 조회표가 아니라 저장된 글자 표와 아틀라스로 확인한다(동적 추가만으로는 다시 열 때 빈칸이 된다).
        private static bool HasStoredGlyph(TMP_FontAsset font, char c)
        {
            var fonts = new List<TMP_FontAsset> { font };
            if (font.fallbackFontAssetTable != null) fonts.AddRange(font.fallbackFontAssetTable);

            foreach (var candidate in fonts)
            {
                if (candidate == null || candidate.characterTable == null) continue;
                foreach (var character in candidate.characterTable)
                {
                    if (character.unicode == c && character.glyph != null
                        && character.glyph.atlasIndex < candidate.atlasTextures.Length
                        && candidate.atlasTextures[character.glyph.atlasIndex] != null)
                        return true;
                }
            }

            return false;
        }
    }
}
