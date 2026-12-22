using System.Collections;
using SubTerra.App.Audio;
using SubTerra.Shared.Audio;
using SubTerra.Shared.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace SubTerra.App.UI.HUD
{
    /// <summary>기능·단축키는 기존 HUD에 맡기고 메뉴의 두 시각 상태만 전환한다.</summary>
    public sealed class GameplaySideMenuController : MonoBehaviour
    {
        public const float ExitSeconds = 0.5f;
        public const float EnterSeconds = 0.3f;
        private const SfxId ExpandSfx = SfxId.UiPopupOpen;
        private const SfxId CollapseSfx = SfxId.UiPopupClose;
        [SerializeField] private RectTransform openRoot;
        [SerializeField] private RectTransform closedRoot;
        [SerializeField] private CanvasGroup inputGroup;
        public bool IsOpen { get; private set; }
        public bool IsTransitioning { get; private set; }

        private void OnEnable()
        {
            LocalizationService.LanguageChanged += RefreshLabels;
            RefreshLabels();
            ResetClosed();
        }

        private void Update()
        {
            if (UiPauseGate.IsHeld) return;
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.slashKey.wasPressedThisFrame) return;
            if (IsTypingInField()) return;
            Toggle();
        }

        /// <summary>열린 우측 메뉴를 닫는다. 이미 닫혀 있거나 전환 중이면 무시한다.</summary>
        public void CloseIfOpen()
        {
            if (!IsOpen || IsTransitioning) return;
            Toggle();
        }

        /// <summary>닫힌 우측 메뉴를 연다. 이미 열려 있거나 전환 중이면 무시한다.</summary>
        public void OpenIfClosed()
        {
            if (IsOpen || IsTransitioning) return;
            Toggle();
        }

        public const string BuildButtonName = "Open0";
        public const string UpgradeButtonName = "Open2";

        /// <summary>B-228 메뉴가 열려 있으면 해당 버튼, 접혀 있으면 메뉴를 펴는 버튼 자리를 준다. 전환 중에는 null.</summary>
        public RectTransform FindHintTarget(string buttonName)
        {
            if (IsTransitioning) return null;
            var root = IsOpen ? openRoot : closedRoot;
            if (root == null || !root.gameObject.activeInHierarchy) return null;
            return root.Find(IsOpen ? "PanelShortcutBar/" + buttonName : "MenuToggleButton") as RectTransform;
        }

        private static bool IsTypingInField()
        {
            var selected = EventSystem.current;
            return selected != null
                && selected.currentSelectedGameObject != null
                && selected.currentSelectedGameObject.GetComponent<TMP_InputField>() != null;
        }

        private void OnDisable()
        {
            LocalizationService.LanguageChanged -= RefreshLabels;
            StopAllCoroutines();
            ResetClosed();
        }

        private void RefreshLabels()
        {
            var bar = openRoot != null ? openRoot.Find("PanelShortcutBar") : null;
            if (bar == null) return;

            SetShortcutLabel(bar, "Open0", LocalizationService.Get("mine.menu.build") + " [B]");
            SetShortcutLabel(bar, "Open1", LocalizationService.Get("inventory.ui.inventory") + " [I]");
            SetShortcutLabel(bar, "Open2", LocalizationService.Get("mine.menu.upgrades") + " [U]");
            SetShortcutLabel(bar, "Open3", LocalizationService.Get("mine.menu.game_guide") + " [G]");
            SetShortcutLabel(bar, "SettingsShortcut", LocalizationService.Get("main_menu.settings"));
            SetShortcutLabel(bar, "QuitShortcut", LocalizationService.Get("mine.menu.quit_o"));
        }

        private static void SetShortcutLabel(Transform bar, string buttonName, string text)
        {
            var label = bar.Find(buttonName)?.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = text;
        }

        private void ResetClosed()
        {
            IsOpen = false;
            IsTransitioning = false;
            if (openRoot != null)
            {
                SetX(openRoot, 0f);
                openRoot.gameObject.SetActive(false);
            }
            if (closedRoot != null)
            {
                SetX(closedRoot, 0f);
                closedRoot.gameObject.SetActive(true);
            }
            if (inputGroup != null) inputGroup.interactable = true;
        }

        public void Toggle()
        {
            if (IsTransitioning || !isActiveAndEnabled || openRoot == null || closedRoot == null) return;
            StartCoroutine(Transition());
        }

        private IEnumerator Transition()
        {
            IsTransitioning = true;
            if (Application.isPlaying) SfxPlayer.Play(IsOpen ? CollapseSfx : ExpandSfx);
            inputGroup.interactable = false;
            var outgoing = IsOpen ? openRoot : closedRoot;
            var incoming = IsOpen ? closedRoot : openRoot;
            // 우측 앵커·피벗 기준: 왼쪽 끝까지 화면 밖으로 나간 후에만 교체한다.
            yield return Slide(outgoing, false, ExitSeconds);
            outgoing.gameObject.SetActive(false);
            SetX(incoming, incoming.rect.width + 8f);
            incoming.gameObject.SetActive(true);
            yield return Slide(incoming, true, EnterSeconds);
            IsOpen = !IsOpen;
            inputGroup.interactable = true;
            IsTransitioning = false;
        }

        private static IEnumerator Slide(RectTransform panel, bool entering, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                SetX(panel, (panel.rect.width + 8f) * (entering ? 1f - t : t));
                yield return null;
            }
            SetX(panel, entering ? 0f : panel.rect.width + 8f);
        }

        private static void SetX(RectTransform panel, float x)
        {
            var position = panel.anchoredPosition;
            position.x = x;
            panel.anchoredPosition = position;
        }
    }
}
