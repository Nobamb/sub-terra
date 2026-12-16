using SubTerra.Shared.Localization;

namespace SubTerra.App.UI.Progression
{
    /// <summary>
    /// 심층 구역 해금 창(B-154) 문구. 레벨 자리는 #223 레벨제용으로 미리 둔다(지금은 넘기지 않는다).
    /// </summary>
    public static class DeepZoneUnlockPopupText
    {
        public static string CloseLabel => LocalizationService.Get("deep_zone.popup.close");

        /// <summary>B-154-1: 심층 띠는 리튬만 나온다(MineLayerDistribution 심층 띠).</summary>
        public static string Detail => LocalizationService.Get("deep_zone.popup.detail");

        /// <summary>정적 폰트 아틀라스에 넣어 둘 글자. 숫자는 깊이·레벨 값이 바뀌어도 그릴 수 있게 모두 넣는다.</summary>
        public static string FontCharacters
        {
            get
            {
                var characters = "심층 구역 해금 진입 가능 닫기 0123456789~ML.v·";
                LocalizationService.PreviewLanguage(GameLanguageCodes.Korean, () => characters += Detail);
                return characters;
            }
        }

        public static string Header(int? level = null) =>
            level.HasValue
                ? string.Format(LocalizationService.Get("deep_zone.popup.unlocked_level"), level.Value)
                : LocalizationService.Get("deep_zone.popup.deep_zone_unlocked");

        public static string Range(int minDepth, int maxDepth, int? level = null)
        {
            var range = minDepth + "~" + maxDepth + "M";
            return level.HasValue
                ? string.Format(LocalizationService.Get("deep_zone.popup.range_level"), level.Value, range)
                : string.Format(LocalizationService.Get("deep_zone.popup.range"), range);
        }
    }
}
