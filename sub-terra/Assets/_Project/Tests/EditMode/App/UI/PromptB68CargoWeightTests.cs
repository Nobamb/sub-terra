using NUnit.Framework;
using SubTerra.App.Editor.DataValidation;
using SubTerra.App.Economy;
using SubTerra.App.Inventory;
using SubTerra.App.UI.Inventory;
using SubTerra.Shared.Localization;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SubTerra.App.Tests.UI
{
    public sealed class PromptB68CargoWeightTests
    {
        private const string PrefabPath =
            "Assets/_Project/Prefabs/UI/InventoryPanel.prefab";

        [Test]
        public void InventoryPanel_HasVisibleWeightHelpAndHoverDescription()
        {
            PromptB68InventoryWeightBuilder.Build();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(prefab, Is.Not.Null);

            var icon = prefab.transform.Find("PanelRoot/WeightHelpIcon");
            var tooltip = prefab.transform.Find("PanelRoot/WeightTooltip");
            var cargo = prefab.transform.Find("PanelRoot/CargoSummaryText");
            var close = prefab.transform.Find("CloseButton");
            Assert.That(icon, Is.Not.Null);
            Assert.That(tooltip, Is.Not.Null);
            Assert.That(cargo, Is.Not.Null);
            Assert.That(close, Is.Not.Null);
            Assert.That(tooltip.gameObject.activeSelf, Is.False);

            var hover = icon.GetComponent<InventoryWeightTooltip>();
            Assert.That(hover, Is.Not.Null);
            Assert.That(hover.TooltipRoot, Is.EqualTo(tooltip.gameObject));

            var iconImage = icon.GetComponent<Image>();
            var iconLabel = icon.GetComponentInChildren<TMP_Text>(true);
            Assert.That(iconImage, Is.Not.Null);
            Assert.That(iconImage.raycastTarget, Is.True);
            Assert.That(iconImage.color.a, Is.EqualTo(1f));
            Assert.That(iconLabel, Is.Not.Null);
            Assert.That(iconLabel.text, Is.EqualTo("?"));
            Assert.That(iconLabel.color, Is.Not.EqualTo(iconImage.color));

            // prompt-B 112: 앵커가 달라도 같은 패널 좌표계에서 가로 범위를 비교한다.
            var panelWidth = ((RectTransform)prefab.transform).sizeDelta.x;
            // prompt-B 190: ?는 화면에 보이는 "적재 현황" 제목 바로 오른쪽에 둔다(CargoSummaryText는 숨김 계약용).
            var card = (RectTransform)prefab.transform.Find("PanelRoot/CargoCard");
            var cargoLabel = (RectTransform)card.Find("CargoLabel");
            var cardRange = HorizontalRange(card, panelWidth);
            var labelRange = HorizontalRange(cargoLabel, card.sizeDelta.x);
            var cargoRange = new Vector2(cardRange.x + labelRange.x, cardRange.x + labelRange.y);
            var iconRange = HorizontalRange((RectTransform)icon, panelWidth);
            var closeRange = HorizontalRange((RectTransform)close, panelWidth);
            Assert.That(cargoRange.y, Is.LessThan(iconRange.x), "적재 현황 제목과 도움말 아이콘이 겹칩니다.");
            Assert.That(iconRange.y, Is.LessThan(closeRange.x), "도움말 아이콘이 닫기 버튼에 가려집니다.");

            var description = tooltip.GetComponentInChildren<TMP_Text>(true);
            Assert.That(description.text, Does.Contain("이동 속도"));
            Assert.That(description.text, Does.Contain("더 이상 자원을 채굴할 수 없습니다"));
            Assert.That(description.text, Does.Contain("75%"));
            Assert.That(description.text, Does.Contain("1.5배"));
        }

        private static Vector2 HorizontalRange(RectTransform rect, float parentWidth)
        {
            var left = rect.anchorMin.x * parentWidth + rect.anchoredPosition.x - rect.pivot.x * rect.sizeDelta.x;
            return new Vector2(left, left + rect.sizeDelta.x);
        }

        [Test]
        public void WeightHelpIcon_ShowsOnlyWhileHovered()
        {
            var icon = new GameObject("WeightHelpIcon", typeof(RectTransform));
            var tooltip = new GameObject("WeightTooltip");
            tooltip.SetActive(false);
            try
            {
                var hover = icon.AddComponent<InventoryWeightTooltip>();
                var serialized = new SerializedObject(hover);
                serialized.FindProperty("tooltipRoot").objectReferenceValue = tooltip;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                hover.OnPointerEnter((PointerEventData)null);
                Assert.That(tooltip.activeSelf, Is.True);

                hover.OnPointerExit((PointerEventData)null);
                Assert.That(tooltip.activeSelf, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(icon);
                Object.DestroyImmediate(tooltip);
            }
        }

        [Test]
        public void WeightHelp_And_GoldBonusText_FollowLanguage()
        {
            var icon = new GameObject("WeightHelpIcon", typeof(RectTransform));
            var tooltip = new GameObject("WeightTooltip");
            var label = new GameObject("Description", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            label.transform.SetParent(tooltip.transform, false);
            tooltip.SetActive(false);
            try
            {
                var hover = icon.AddComponent<InventoryWeightTooltip>();
                var serialized = new SerializedObject(hover);
                serialized.FindProperty("tooltipRoot").objectReferenceValue = tooltip;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                // PreviewLanguage는 언어 변경 이벤트를 보내지 않아 다른 구독자의 영향을 받지 않는다.
                LocalizationService.PreviewLanguage("en", () =>
                {
                    hover.OnPointerEnter((PointerEventData)null);
                    Assert.That(label.text, Is.EqualTo(InventoryWeightTooltip.HelpTextEnglish));
                    Assert.That(EconomyPricing.FormatGoldGain(110, 10), Is.EqualTo("100G + 10G Bonus"));
                    Assert.That(MiningYieldCommit.FormatHudFeedback("", 0, 0, 25, 5), Is.EqualTo("Gold +25G (+5G Bonus)"));
                });

                hover.OnPointerExit((PointerEventData)null);
                LocalizationService.PreviewLanguage("ko", () =>
                {
                    hover.OnPointerEnter((PointerEventData)null);
                    Assert.That(label.text, Is.EqualTo(InventoryWeightTooltip.HelpTextKorean));
                    Assert.That(EconomyPricing.FormatGoldGain(110, 10), Is.EqualTo("100G + 10G 보너스"));
                });
            }
            finally
            {
                Object.DestroyImmediate(icon);
                Object.DestroyImmediate(tooltip);
            }
        }
    }
}
