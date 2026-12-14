#if UNITY_EDITOR || SUBTERRA_BUILD_DEVELOPMENT
using System.Globalization;
using System.Text;
using SubTerra.App.UI.HUD;
using SubTerra.Gameplay.Player;
using TMPro;
using UnityEngine;

namespace SubTerra.App.Integration
{
    /// <summary>개발용 산소 소모 표시. 광산 초기화 시계와 같은 캔버스를 사용한다.</summary>
    internal sealed class DebugOxygenStatusOverlay : MonoBehaviour
    {
        private PlayerSurvivalController survival;
        private GasWarningPanelView gasWarning;
        private RectTransform root;
        private RectTransform canvasRect;
        private TMP_Text label;
        private (bool Recovering, double BaseRate, double FinalRate, bool Climbing,
            float Cargo, float Activity, float Gas, float Upgrade)? lastRates;

        internal static string Toggle(PlayerSurvivalController player)
        {
            var clock = FindFirstObjectByType<MineResetClockOverlay>();
            if (clock == null) return "광산 초기화 시계를 찾을 수 없습니다";

            var overlay = clock.GetComponentInChildren<DebugOxygenStatusOverlay>(true);
            if (overlay != null && overlay.gameObject.activeSelf && overlay.survival == player)
            {
                overlay.gameObject.SetActive(false);
                return "O2 상태 표시 꺼짐";
            }

            if (overlay == null)
            {
                var box = new GameObject("DebugOxygenStatus", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                box.transform.SetParent(clock.transform, false);
                box.transform.SetAsFirstSibling();
                overlay = box.AddComponent<DebugOxygenStatusOverlay>();
                overlay.Build();
            }

            overlay.survival = player;
            overlay.gasWarning = FindFirstObjectByType<GasWarningPanelView>();
            overlay.lastRates = null;
            overlay.gameObject.SetActive(true);
            overlay.LateUpdate();
            return "O2 상태 표시 켜짐";
        }

        private void Build()
        {
            canvasRect = (RectTransform)transform.parent;
            root = (RectTransform)transform;
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 1f);
            root.sizeDelta = new Vector2(680f, 54f);
            var background = GetComponent<UnityEngine.UI.Image>();
            background.color = Color.white;
            background.raycastTarget = false;

            var textObject = new GameObject("Readout", typeof(RectTransform));
            textObject.transform.SetParent(root, false);
            label = textObject.AddComponent<TextMeshProUGUI>();
            label.color = Color.black;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 12f;
            label.fontSizeMax = 18f;
            label.raycastTarget = false;
            var textRect = label.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(8f, 4f);
            textRect.offsetMax = new Vector2(-8f, -4f);
        }

        private void LateUpdate()
        {
            if (survival == null || !survival.TryGetDebugOxygenRates(out var rates))
            {
                gameObject.SetActive(false);
                return;
            }

            var top = GasWarningClockLayout.BelowClockY;
            if (gasWarning != null && gasWarning.WarningRoot != null && gasWarning.WarningRoot.activeInHierarchy
                && gasWarning.GasRiskText != null)
            {
                gasWarning.SyncClockClearance();
                var warningText = gasWarning.GasRiskText.rectTransform;
                var screenBottom = RectTransformUtility.WorldToScreenPoint(null,
                    warningText.TransformPoint(new Vector3(warningText.rect.center.x, warningText.rect.yMin, 0f)));
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenBottom, null, out var bottom))
                {
                    top = Mathf.Min(top, bottom.y - canvasRect.rect.yMax - GasWarningClockLayout.Gap);
                }
            }

            root.anchoredPosition = new Vector2(0f, top);
            if (lastRates.HasValue && lastRates.Value.Equals(rates)) return;
            lastRates = rates;
            if (rates.Recovering)
            {
                label.text = Number(rates.BaseRate) + "heal/s";
                return;
            }

            var current = rates.BaseRate;
            var deltas = new StringBuilder();
            var factors = new StringBuilder();
            AppendFactor(deltas, factors, "짐", rates.Cargo, ref current);
            AppendFactor(deltas, factors, rates.Climbing ? "사다리 소모" : "걷기 소모", rates.Activity, ref current);
            AppendFactor(deltas, factors, "가스노출", rates.Gas, ref current);
            AppendFactor(deltas, factors, "산소 절감", rates.Upgrade, ref current);
            label.text = Number(rates.BaseRate) + "dem/s";
            if (factors.Length > 0)
            {
                label.text += "(" + deltas + ")=" + Number(rates.FinalRate) + "dem/s\n" + factors;
            }
        }

        private static void AppendFactor(StringBuilder deltas, StringBuilder factors, string name, float factor,
            ref double current)
        {
            if (factor == 1f) return;
            var next = current * factor;
            var difference = next - current;
            deltas.Append(difference >= 0d ? '+' : '-').Append(Number(System.Math.Abs(difference))).Append("dem/s");
            if (factors.Length > 0) factors.Append('+');
            factors.Append(name).Append(' ').Append(Number(factor)).Append('배');
            current = next;
        }

        private static string Number(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
#endif
