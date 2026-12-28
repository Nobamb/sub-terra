using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using SubTerra.App.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SubTerra.App.Tests.UI
{
    /// <summary>prompt-B 35-3: Enter Submit이 단축키/시설 버튼에 남지 않도록 하는 가드 검증.</summary>
    public sealed class UiKeyboardSubmitGuardTests
    {
        [TestCase(typeof(InputField))]
        [TestCase(typeof(TMPro.TMP_InputField))]
        public void Enter_BlocksInputFieldsAndPausedInput_ThenClearsSelectionBeforeClick(System.Type inputType)
        {
            var previous = EventSystem.current;
            var systemObject = new GameObject("EventSystem", typeof(EventSystem));
            var system = systemObject.GetComponent<EventSystem>();
            // The EditMode-created EventSystem may not receive OnEnable before the assertion.
            var systems = (List<EventSystem>)typeof(EventSystem).GetField("m_EventSystems", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            var manualRegistration = !systems.Contains(system);
            if (manualRegistration) systems.Add(system);
            EventSystem.current = system;
            var field = new GameObject("Search", typeof(RectTransform), inputType);
            var target = new GameObject("Explore", typeof(RectTransform), typeof(Button));
            var button = target.GetComponent<Button>();
            const string owner = "test.enter.guard";
            int clicks = 0;
            try
            {
                button.onClick.AddListener(() =>
                {
                    Assert.That(system.currentSelectedGameObject, Is.Null);
                    clicks++;
                });
                Assert.That(EventSystem.current, Is.SameAs(system));
                system.SetSelectedGameObject(field);
                Assert.That(UiKeyboardSubmitGuard.IsEditingText(), Is.True);
                Assert.That(UiKeyboardSubmitGuard.TrySubmitShortcut(button), Is.False);
                Assert.That(system.currentSelectedGameObject, Is.SameAs(field));

                UiPauseGate.AcquireInput(owner);
                system.SetSelectedGameObject(target);
                UiKeyboardSubmitGuard.ClearShortcutSelection(button);
                Assert.That(system.currentSelectedGameObject, Is.Null);
                Assert.That(UiKeyboardSubmitGuard.TrySubmitShortcut(button), Is.False);
                UiPauseGate.ReleaseInput(owner);

                system.SetSelectedGameObject(target);
                Assert.That(UiKeyboardSubmitGuard.TrySubmitShortcut(button), Is.True);
                Assert.That(clicks, Is.EqualTo(1));
            }
            finally
            {
                UiPauseGate.ReleaseInput(owner);
                system.SetSelectedGameObject(null);
                if (manualRegistration) systems.Remove(system);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(field);
                Object.DestroyImmediate(systemObject);
                if (previous != null && systems.Contains(previous)) EventSystem.current = previous;
            }
        }

        [Test]
        public void ClearSelection_RemovesCurrentSelectedGameObject()
        {
            var eventSystemGo = new GameObject("EventSystem");
            var eventSystem = eventSystemGo.AddComponent<EventSystem>();
            var selected = new GameObject("SelectedButton");
            selected.AddComponent<RectTransform>();
            selected.AddComponent<Image>();
            selected.AddComponent<Button>();

            try
            {
                eventSystem.SetSelectedGameObject(selected);
                Assert.That(eventSystem.currentSelectedGameObject, Is.EqualTo(selected));

                SubTerra.App.UI.UiKeyboardSubmitGuard.ClearSelection();

                Assert.That(eventSystem.currentSelectedGameObject, Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(selected);
                Object.DestroyImmediate(eventSystemGo);
            }
        }

        [Test]
        public void ConfigurePointerPreferredButton_DisablesNavigationAndClearsAfterClick()
        {
            var eventSystemGo = new GameObject("EventSystem");
            var eventSystem = eventSystemGo.AddComponent<EventSystem>();
            var buttonGo = new GameObject("GuideButton");
            buttonGo.AddComponent<RectTransform>();
            buttonGo.AddComponent<Image>();
            var button = buttonGo.AddComponent<Button>();
            var clicked = false;
            button.onClick.AddListener(() => clicked = true);

            try
            {
                SubTerra.App.UI.UiKeyboardSubmitGuard.ConfigurePointerPreferredButton(button);

                Assert.That(button.navigation.mode, Is.EqualTo(Navigation.Mode.None));

                eventSystem.SetSelectedGameObject(buttonGo);
                Assert.That(eventSystem.currentSelectedGameObject, Is.EqualTo(buttonGo));

                // 클릭 시 업무 리스너와 함께 선택이 해제되어야 한다.
                button.onClick.Invoke();
                Assert.That(clicked, Is.True);
                Assert.That(eventSystem.currentSelectedGameObject, Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(buttonGo);
                Object.DestroyImmediate(eventSystemGo);
            }
        }

        [Test]
        public void ConfigureButtonsUnder_AppliesToAllChildButtons()
        {
            var root = new GameObject("ShortcutBar");
            root.AddComponent<RectTransform>();
            var childA = new GameObject("A");
            childA.transform.SetParent(root.transform);
            childA.AddComponent<RectTransform>();
            childA.AddComponent<Image>();
            var buttonA = childA.AddComponent<Button>();
            var childB = new GameObject("B");
            childB.transform.SetParent(root.transform);
            childB.AddComponent<RectTransform>();
            childB.AddComponent<Image>();
            var buttonB = childB.AddComponent<Button>();

            try
            {
                // 기본 Navigation은 Automatic.
                Assert.That(buttonA.navigation.mode, Is.Not.EqualTo(Navigation.Mode.None));

                SubTerra.App.UI.UiKeyboardSubmitGuard.ConfigureButtonsUnder(root.transform);

                Assert.That(buttonA.navigation.mode, Is.EqualTo(Navigation.Mode.None));
                Assert.That(buttonB.navigation.mode, Is.EqualTo(Navigation.Mode.None));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
