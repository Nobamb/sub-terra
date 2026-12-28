using SubTerra.App.Audio;
using SubTerra.App.Tutorial;
using SubTerra.App.UI.Sell;
using SubTerra.Shared.Audio;
using SubTerra.Shared.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SubTerra.App.UI.MainMenu
{
    /// <summary>
    /// 디스플레이 칸의 '대사 표시 속도' 줄. 즉시·빠름·보통·느림 버튼을 가로로 놓고 고른 하나만 강조한다.
    /// 설정 초안이라 적용을 누르기 전에는 게임 값이 바뀌지 않는다.
    /// </summary>
    public sealed class SettingsTextSpeedRow : MonoBehaviour
    {
        public const string GroupName = "DialogueTextSpeedGroup";
        public const string LabelKey = "settings.dialogue_text_speed";

        private static readonly (DialogueTextSpeed speed, string key)[] Options =
        {
            (DialogueTextSpeed.Instant, LabelKey + ".instant"),
            (DialogueTextSpeed.Fast, LabelKey + ".fast"),
            (DialogueTextSpeed.Normal, LabelKey + ".normal"),
            (DialogueTextSpeed.Slow, LabelKey + ".slow")
        };

        // 위쪽 드롭다운과 같은 자리(줄 가운데 기준 -55~385)를 네 칸으로 나눈다.
        private const float ControlsLeft = -55f;
        private const float ButtonWidth = 104f;
        private const float ButtonGap = 8f;
        private const float ButtonHeight = 36f;

        private readonly ResourceSellButton[] buttons = new ResourceSellButton[4];
        private readonly TMP_Text[] buttonLabels = new TMP_Text[4];
        private TMP_Text label;
        private DialogueTextSpeed value;

        public TMP_Text Label => label;

        public DialogueTextSpeed Value
        {
            get => value;
            set
            {
                this.value = value;
                for (var i = 0; i < buttons.Length; i++)
                    buttons[i].SetVariant(Options[i].speed == value
                        ? ResourceSellButton.Variant.Primary : ResourceSellButton.Variant.Normal);
            }
        }

        public Button ButtonFor(DialogueTextSpeed speed) => buttons[(int)speed].Button;
        public TMP_Text ButtonLabelFor(DialogueTextSpeed speed) => buttonLabels[(int)speed];

        internal static SettingsTextSpeedRow Create(RectTransform source, RectTransform card, TMP_Text sourceLabel, int row)
        {
            var position = source.anchoredPosition - new Vector2(0f, SettingsDisplayRows.RowSpacing * row);
            var group = ResourceSellUi.Centered(card, GroupName, position, source.sizeDelta);
            group.SetSiblingIndex(source.GetSiblingIndex() + row);
            var view = group.gameObject.AddComponent<SettingsTextSpeedRow>();
            view.Build(group, sourceLabel);
            return view;
        }

        private void Build(RectTransform group, TMP_Text sourceLabel)
        {
            label = Instantiate(sourceLabel, group, false);
            label.name = SettingsDisplayRows.LabelName;
            var left = group.sizeDelta.x * 0.5f + ControlsLeft;
            var top = (group.sizeDelta.y - ButtonHeight) * 0.5f;
            for (var i = 0; i < Options.Length; i++)
            {
                var speed = Options[i].speed;
                var button = ResourceSellButton.Create(group, speed.ToString(), left + i * (ButtonWidth + ButtonGap), top,
                    ButtonWidth, ButtonHeight, label.font, "-", 19f, ResourceSellButton.Variant.Normal);
                // 눌린 버튼에 선택이 남으면 강조가 두 개로 보이고 Enter가 다시 누른다.
                UiKeyboardSubmitGuard.ConfigurePointerPreferredButton(button.Button);
                button.Button.onClick.AddListener(() => Value = speed);
                UiSfx.Attach(button.Button, SfxId.UiClick, hover: true);
                buttons[i] = button;
                buttonLabels[i] = button.GetComponentInChildren<TMP_Text>(true);
            }

            Value = TutorialDialoguePreferences.DefaultTextSpeed;
            RefreshLabel();
        }

        public void RefreshLabel()
        {
            label.text = LocalizationService.Get(LabelKey);
            for (var i = 0; i < Options.Length; i++) buttonLabels[i].text = LocalizationService.Get(Options[i].key);
        }
    }
}
