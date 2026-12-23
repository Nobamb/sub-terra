using static SubTerra.Shared.Localization.LocalizationService;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SubTerra.App.Core.Data;
using SubTerra.Shared;
using SubTerra.Shared.Localization;
using UnityEngine;

namespace SubTerra.App.UI.Guide
{
    /// <summary>상세 패널이 그대로 그리는 결과물.</summary>
    public sealed class GuideDetailModel
    {
        public string CardId { get; set; }
        public string Title { get; set; }
        public string Keys { get; set; }
        public string DemoId { get; set; }
        public Sprite Icon { get; set; }
        public List<GuideLine> Lines { get; } = new List<GuideLine>();
        public List<GuideCardDef> Related { get; } = new List<GuideCardDef>();
    }

    /// <summary>
    /// 정적 카드 정의에 카탈로그 값(무게·가격·전력 요구·건설 재료)을 더해 상세 내용을 만든다.
    /// 값은 모두 IGuideData에서 읽으므로 가이드에 숫자를 따로 박지 않는다.
    /// </summary>
    public static class GuideDetailBuilder
    {
        public static GuideDetailModel Build(GuideCardDef card, IGuideData data)
        {
            var model = new GuideDetailModel
            {
                CardId = card.Id,
                Title = card.Title,
                Keys = GuideKeyLayout.Resolve(card, ControlPreferences.Scheme),
                DemoId = card.DemoId
            };

            var dynamicLines = new List<GuideLine>();
            if (card.Kind == GuideCardKind.Resource && data != null)
            {
                AddItemLines(card, data, dynamicLines, model);
            }
            else if (card.Kind == GuideCardKind.Facility && data != null)
            {
                AddFacilityLines(card, data, dynamicLines, model);
            }
            else if (card.Id == "mech.grid" && data != null)
            {
                AddGridLines(data, dynamicLines);
            }

            var inserted = false;
            for (var i = 0; i < card.Lines.Count; i++)
            {
                var line = card.Lines[i];
                if (!inserted && (line.Kind == GuideLineKind.Tip || line.Kind == GuideLineKind.Warning))
                {
                    model.Lines.AddRange(dynamicLines);
                    inserted = true;
                }

                model.Lines.Add(line);
            }

            if (!inserted)
            {
                model.Lines.AddRange(dynamicLines);
            }

            for (var i = 0; i < card.Related.Count; i++)
            {
                if (GameGuideCatalog.TryGet(card.Related[i], out var related))
                {
                    model.Related.Add(related);
                }
            }

            return model;
        }

        private static void AddItemLines(GuideCardDef card, IGuideData data, List<GuideLine> lines, GuideDetailModel model)
        {
            if (!data.TryGetItem(card.SourceId, out var item))
            {
                return;
            }

            model.Icon = item.Icon;
            var isMineral = !item.IsRare;
            lines.Add(new GuideLine(GuideLineKind.Data, LocalizationService.Get("guide.label.weight_price"),
                string.Format(LocalizationService.Get("guide.item.weight_price"), Number(item.UnitWeight), item.UnitPrice)));

            var settlementName = LocalizationService.Get("building.settlement.basic.name", ItemDisplayNames.SettlementName);
            if (isMineral)
            {
                lines.Add(new GuideLine(GuideLineKind.Data, LocalizationService.Get("guide.label.obtain"), LocalizationService.Get("guide.mineral.obtain")));
                var uses = new List<string>();
                var buildings = BuildingsUsing(data, item.Name);
                if (buildings.Count > 0)
                {
                    uses.Add(string.Format(LocalizationService.Get("guide.mineral.build"), string.Join(", ", buildings)));
                }

                if (data.IsUpgradeMaterial(card.SourceId))
                {
                    uses.Add(LocalizationService.Get("guide.mineral.upgrade"));
                }

                uses.Add(LocalizationService.Get("guide.mineral.sell"));
                lines.Add(new GuideLine(GuideLineKind.Data, LocalizationService.Get("guide.label.uses"), string.Join(" · ", uses)));
                lines.Add(new GuideLine(GuideLineKind.Data, LocalizationService.Get("guide.label.storage"),
                    string.Format(LocalizationService.Get("guide.mineral.storage"), settlementName)));
            }
            else
            {
                lines.Add(new GuideLine(GuideLineKind.Data, LocalizationService.Get("guide.label.obtain"),
                    LocalizationService.Get("guide.fuel.obtain")));
                lines.Add(new GuideLine(GuideLineKind.Data, LocalizationService.Get("guide.label.storage"),
                    string.Format(LocalizationService.Get("guide.fuel.storage"), settlementName)));
                lines.Add(new GuideLine(GuideLineKind.Tip, string.Empty,
                    LocalizationService.Get("guide.fuel.tip")));
            }
        }

        private static void AddFacilityLines(GuideCardDef card, IGuideData data, List<GuideLine> lines, GuideDetailModel model)
        {
            if (string.IsNullOrEmpty(card.SourceId) || !data.TryGetBuilding(card.SourceId, out var building))
            {
                return;
            }

            model.Icon = building.Icon;
            if (building.Costs != null && building.Costs.Count > 0)
            {
                var parts = new List<string>();
                for (var i = 0; i < building.Costs.Count; i++)
                {
                    parts.Add(building.Costs[i].DisplayName + " " + building.Costs[i].Quantity);
                }

                lines.Add(new GuideLine(GuideLineKind.Data, LocalizationService.Get("guide.label.materials"), string.Join(" · ", parts)));
            }

            lines.Add(new GuideLine(GuideLineKind.Data, LocalizationService.Get("guide.label.power"),
                building.PowerDraw > 0 ? LocalizationService.Get("guide.power.required") : LocalizationService.Get("guide.power.free")));
        }

        private static void AddGridLines(IGuideData data, List<GuideLine> lines)
        {
            var needs = new List<string>();
            var free = new List<string>();
            for (var i = 0; i < data.Buildings.Count; i++)
            {
                var building = data.Buildings[i];
                (building.PowerDraw > 0 ? needs : free).Add(Text(building.Name, ItemDisplayNames.LocalizedBuilding(building.Id)));
            }

            if (needs.Count > 0)
            {
                lines.Add(new GuideLine(GuideLineKind.Data, LocalizationService.Get("guide.copy.powered_facilities"), string.Join(" · ", needs)));
            }

            if (free.Count > 0)
            {
                lines.Add(new GuideLine(GuideLineKind.Data, LocalizationService.Get("guide.copy.facilities_that_need_no_power"), string.Join(" · ", free)));
            }
        }

        private static List<string> BuildingsUsing(IGuideData data, string itemName)
        {
            var names = new List<string>();
            for (var i = 0; i < data.Buildings.Count; i++)
            {
                var building = data.Buildings[i];
                for (var c = 0; building.Costs != null && c < building.Costs.Count; c++)
                {
                    if (building.Costs[c].ItemName == itemName)
                    {
                        names.Add(Text(building.Name, ItemDisplayNames.LocalizedBuilding(building.Id)));
                        break;
                    }
                }
            }

            return names;
        }

        private static string Number(float value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        /// <summary>플레인 텍스트 한 덩어리(테스트·접근성).</summary>
        public static string ToPlainText(GuideDetailModel model)
        {
            var builder = new StringBuilder();
            builder.Append(model.Title).Append('\n');
            for (var i = 0; i < model.Lines.Count; i++)
            {
                if (!string.IsNullOrEmpty(model.Lines[i].Label))
                {
                    builder.Append(model.Lines[i].Label).Append(": ");
                }

                builder.Append(model.Lines[i].Text).Append('\n');
            }

            return builder.ToString();
        }
    }
}
