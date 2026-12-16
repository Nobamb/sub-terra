using System;
using SubTerra.Shared.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SubTerra.App.UI.Economy
{
    /// <summary>판매 목록 한 행. 표시만 하며 클릭 시 mineralId를 위임한다.</summary>
    public sealed class EconomySellRowView : MonoBehaviour
    {
        [SerializeField] private string mineralId;
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text ownedText;
        [SerializeField] private TMP_Text unitPriceText;
        [SerializeField] private Button selectButton;
        [SerializeField] private Graphic selectedChrome;

        private Color unselectedChromeColor;
        private bool hasUnselectedChromeColor;

        public string MineralId => mineralId;
        public event Action<string> Selected;

        private void Awake()
        {
            if (selectButton != null)
            {
                selectButton.onClick.AddListener(OnClicked);
            }
        }

        private void OnDestroy()
        {
            if (selectButton != null)
            {
                selectButton.onClick.RemoveListener(OnClicked);
            }
        }

        public void Bind(SellMineralRowReadModel row)
        {
            mineralId = row.MineralId;

            if (iconImage != null)
            {
                iconImage.sprite = row.Icon;
                iconImage.enabled = row.Icon != null;
            }

            if (nameText != null)
            {
                nameText.text = string.IsNullOrEmpty(row.DisplayName) ? row.MineralId : row.DisplayName;
                nameText.color = row.IsRare
                    ? new Color(0.45f, 0.92f, 0.88f, 1f)
                    : Color.white;
            }

            if (ownedText != null)
            {
                ownedText.text = string.Format(LocalizationService.Get("economy.sell.owned_amount"), row.OwnedQuantity);
            }

            if (unitPriceText != null)
            {
                unitPriceText.text = row.UnitPrice + "G";
            }

            if (selectedChrome != null)
            {
                if (!hasUnselectedChromeColor)
                {
                    unselectedChromeColor = selectedChrome.color;
                    hasUnselectedChromeColor = true;
                }

                if (selectButton != null && selectedChrome == selectButton.targetGraphic)
                {
                    // 선택 강조가 버튼의 레이캐스트 Graphic을 끄면 행을 처음부터 클릭할 수 없다.
                    selectedChrome.enabled = true;
                    selectedChrome.color = row.IsSelected
                        ? Color.Lerp(unselectedChromeColor, Color.white, 0.25f)
                        : unselectedChromeColor;
                }
                else
                {
                    selectedChrome.enabled = row.IsSelected;
                }
            }
        }

        private void OnClicked()
        {
            if (!string.IsNullOrEmpty(mineralId))
            {
                Selected?.Invoke(mineralId);
            }
        }

        /// <summary>런타임/빌더에서 참조를 주입한다.</summary>
        public void BindReferences(
            string id,
            Image icon,
            TMP_Text name,
            TMP_Text owned,
            TMP_Text unitPrice,
            Button select,
            Graphic chrome)
        {
            if (selectButton != null)
            {
                selectButton.onClick.RemoveListener(OnClicked);
            }

            mineralId = id;
            iconImage = icon;
            nameText = name;
            ownedText = owned;
            unitPriceText = unitPrice;
            selectButton = select;
            selectedChrome = chrome;

            if (selectButton != null)
            {
                selectButton.onClick.AddListener(OnClicked);
            }
        }

#if UNITY_EDITOR
        public void EditorBind(
            string id,
            Image icon,
            TMP_Text name,
            TMP_Text owned,
            TMP_Text unitPrice,
            Button select,
            Graphic chrome)
        {
            BindReferences(id, icon, name, owned, unitPrice, select, chrome);
        }
#endif
    }
}
