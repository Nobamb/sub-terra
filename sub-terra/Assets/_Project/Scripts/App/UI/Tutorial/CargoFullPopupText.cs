using static SubTerra.Shared.Localization.LocalizationService;
using System.Text;
using SubTerra.App.Tutorial;
using SubTerra.App.UI.HUD;

namespace SubTerra.App.UI.Tutorial
{
    /// <summary>화물 공간 부족 팝업(B-152) 문구. 무게 표시는 HUD 화물 표시와 같은 형식이다.</summary>
    public static class CargoFullPopupText
    {
        public static string Title => Get("quest.cargo_full.title");
        public static string Guide => Get("quest.cargo_full.guide");
        public static string RewardCaption => Get("quest.cargo_full.reward_caption");
        public static string LoadCaption => Get("quest.cargo_full.load_caption");
        public static string DumpTitle => Get("quest.cargo_full.discard_title");
        public static string DumpSubtitle => Get("quest.cargo_full.discard_hint");
        public static string ForfeitTitle => Get("quest.cargo_full.skip_title");
        public static string Footer => Get("quest.cargo_full.discard_footer");

        /// <summary>"철 ×2", 여러 종류면 "구리 ×3 · 철 ×2".</summary>
        public static string RewardLabel(QuestReward reward)
        {
            if (reward.IsEmpty)
            {
                return Get("quest.reward_none");
            }

            var builder = new StringBuilder();
            Append(builder, Get("quest.reward_copper"), reward.Copper);
            Append(builder, Get("quest.reward_iron"), reward.Iron);
            Append(builder, Get("quest.reward_lithium"), reward.Lithium);
            Append(builder, Get("quest.reward_gold"), reward.Gold);
            return builder.ToString();
        }

        public static string ForfeitSubtitle(QuestReward reward)
        {
            var label = RewardLabel(reward);
            return string.Format(Get("quest.cargo_full.skip_reward"), label);
        }

        public static string LoadLabel(CargoShortfallModel model)
        {
            return string.Format(Get("quest.cargo_full.load"),
                HudFormatter.FormatCargoAmount(model.CurrentWeight),
                HudFormatter.FormatCargoAmount(model.MaxCapacity));
        }

        public static string ShortfallLabel(CargoShortfallModel model)
        {
            return string.Format(Get("quest.cargo_full.shortfall"), HudFormatter.FormatCargoAmount(model.Shortfall));
        }

        private static void Append(StringBuilder builder, string label, int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            if (builder.Length > 0)
            {
                builder.Append(" · ");
            }

            builder.Append(label).Append(" ×").Append(amount);
        }
    }
}
