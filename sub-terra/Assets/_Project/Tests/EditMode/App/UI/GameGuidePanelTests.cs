using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SubTerra.App.Editor.DataValidation;
using SubTerra.App.UI.HUD;
using SubTerra.Shared.Localization;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SubTerra.App.Tests.UI
{
    /// <summary>prompt-B 31번 게임 가이드 창·Digger 최하단 배치 정적 검증.</summary>
    public sealed class GameGuidePanelTests
    {
        private const string ScenePath =
            "Assets/_Project/Scenes/App/Mine_Demo_Integration.unity";
        private const string GuidePrefabPath =
            "Assets/_Project/Prefabs/UI/GameGuidePanel.prefab";

        public void BuildLayout()
        {
            PromptB31_1LayoutBuilder.Build();
        }

        [Test]
        public void GuidePrefab_HasTabsScrollAndClose()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GuidePrefabPath);
            Assert.That(prefab, Is.Not.Null);

            var view = prefab.GetComponent<GameGuidePanelView>();
            Assert.That(view, Is.Not.Null);
            Assert.That(view.HasRequiredReferences(), Is.True);
            Assert.That(view.CloseButton, Is.Not.Null);

            var scroll = prefab.GetComponentInChildren<ScrollRect>(true);
            Assert.That(scroll, Is.Not.Null);
            Assert.That(scroll.vertical, Is.True);
            Assert.That(scroll.horizontal, Is.False);

            var body = prefab.GetComponentsInChildren<TextMeshProUGUI>(true)
                .FirstOrDefault(t => t.name == "BodyText");
            Assert.That(body, Is.Not.Null);
            Assert.That(body.fontSize, Is.EqualTo(GameGuidePanelView.GuideFontSize).Within(0.1f));
            Assert.That(body.font, Is.Not.Null);

            var tabButtons = prefab.GetComponentsInChildren<Button>(true)
                .Where(b => b.name.StartsWith("TabButton_"))
                .ToArray();
            Assert.That(tabButtons.Length, Is.EqualTo(GameGuidePanelView.TabCount));
        }

        [Test]
        public void GuideContent_CoversThreeMajorSections()
        {
            var previousLanguage = LocalizationService.Current;
            try
            {
                LocalizationService.SetLanguage(GameLanguage.Korean);
                var controls = GameGuidePanelView.GetTabBody(GameGuidePanelView.GuideTab.Controls);
                var mechanics = GameGuidePanelView.GetTabBody(GameGuidePanelView.GuideTab.Mechanics);
                var resources = GameGuidePanelView.GetTabBody(GameGuidePanelView.GuideTab.Resources);

                // B-140: 글 본문이 카드 정의(GameGuideCatalog)로 바뀌었다. 세 탭의 핵심 항목이 모두 있는지 본다.
                Assert.That(controls, Does.Contain("좌우 이동"));
                Assert.That(controls, Does.Contain("채굴"));
                Assert.That(controls, Does.Contain("[T]"));
                Assert.That(controls, Does.Contain("광산 초기화 타이머"));
                Assert.That(mechanics, Does.Contain("가스 지대"));
                Assert.That(mechanics, Does.Contain("· 산소 -"));
                Assert.That(mechanics, Does.Contain("· 착지 위험 -"));
                Assert.That(resources, Does.Contain("리튬"));
                Assert.That(resources, Does.Contain("엘리베이터"));
            }
            finally
            {
                LocalizationService.SetLanguage(previousLanguage);
            }
        }

        [Test]
        public void IntegrationScene_GuideStartsHidden_DiggerAtBottom_LegendDisabled()
        {
            var scene = OpenIntegration();
            var canvas = Find<Canvas>(scene, "HUDCanvas");
            Assert.That(canvas, Is.Not.Null);

            var digger = FindRect(scene, "DroneDialoguePanel");
            Assert.That(digger, Is.Not.Null);
            Assert.That(digger.anchoredPosition.y, Is.EqualTo(24f).Within(0.5f));

            var legend = FindTransform(scene, "TerrainLegendPanel");
            if (legend != null)
            {
                Assert.That(legend.gameObject.activeSelf, Is.False);
            }

            var guide = FindTransform(scene, "GameGuidePanel");
            Assert.That(guide, Is.Not.Null);
            Assert.That(guide.gameObject.activeSelf, Is.False);

            var guideRect = guide as RectTransform;
            Assert.That(guideRect, Is.Not.Null);
            // 전체 화면 70% (여백 15%).
            Assert.That(guideRect.anchorMin.x, Is.EqualTo(0.15f).Within(0.001f));
            Assert.That(guideRect.anchorMax.x, Is.EqualTo(0.85f).Within(0.001f));
            Assert.That(guideRect.anchorMin.y, Is.EqualTo(0.15f).Within(0.001f));
            Assert.That(guideRect.anchorMax.y, Is.EqualTo(0.85f).Within(0.001f));

            var guideView = guide.GetComponent<GameGuidePanelView>();
            Assert.That(guideView, Is.Not.Null);
            Assert.That(guideView.HasRequiredReferences(), Is.True);
            Assert.That(guideView.CloseButton, Is.Not.Null);

            var openGuide = canvas.transform.Find("OpenGameGuideButton");
            Assert.That(openGuide, Is.Not.Null);
            Assert.That(openGuide.GetComponent<Button>(), Is.Not.Null);
            Assert.That(openGuide.gameObject.activeSelf, Is.True);

            var chrome = canvas.GetComponent<HudPanelChromeController>();
            Assert.That(chrome, Is.Not.Null);
            Assert.That(chrome.IsGameGuideOpen, Is.False);

            // 미표시 버그 회귀: 닫힌 root에서 Open 시 root가 켜져야 한다.
            chrome.OpenGameGuide();
            Assert.That(chrome.IsGameGuideOpen, Is.True);
            Assert.That(guide.gameObject.activeSelf, Is.True);
            chrome.CloseGameGuide();
            Assert.That(guide.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void IntegrationScene_BuildingMenu_IsBelowQuestOnLeft()
        {
            var scene = OpenIntegration();
            var building = FindRect(scene, "BuildingPanel")
                ?? FindRect(scene, "BuildingMenu");
            var title = FindRect(scene, "ObjectiveTitle");
            Assert.That(building, Is.Not.Null);
            Assert.That(title, Is.Not.Null);

            Assert.That(building.anchorMin.x, Is.EqualTo(0f).Within(0.01f));
            Assert.That(building.pivot.x, Is.EqualTo(0f).Within(0.01f));
            Assert.That(building.sizeDelta.x, Is.GreaterThanOrEqualTo(440f));
            // 퀘스트보다 아래 (y가 더 작음).
            Assert.That(building.anchoredPosition.y, Is.LessThan(title.anchoredPosition.y - 100f));

            var cancel = building.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name == "CancelButton");
            Assert.That(cancel, Is.Null);

            var controlsBody = GameGuidePanelView.GetTabBody(GameGuidePanelView.GuideTab.Controls);
            Assert.That(controlsBody, Does.Not.Contain("[F]"));
            Assert.That(controlsBody, Does.Contain("[E]"));
            Assert.That(controlsBody, Does.Contain("[T]"));
        }

        [Test]
        public void ChromeController_TogglesGameGuide()
        {
            var host = new GameObject("ChromeHost");
            host.SetActive(false);
            var guideRoot = new GameObject("GuideRoot");
            var buildingRoot = new GameObject("BuildingRoot");
            var diggerRoot = new GameObject("DiggerRoot");
            var openGuide = new GameObject("OpenGuide");
            openGuide.AddComponent<RectTransform>();
            openGuide.AddComponent<Image>();
            openGuide.AddComponent<Button>();
            var openBuilding = CreateButton("OpenBuilding");
            var openDigger = CreateButton("OpenDigger");
            try
            {
                var chrome = host.AddComponent<HudPanelChromeController>();
                var so = new SerializedObject(chrome);
                so.FindProperty("buildingMenuRoot").objectReferenceValue = buildingRoot;
                so.FindProperty("buildingOpenButton").objectReferenceValue = openBuilding;
                so.FindProperty("diggerBotRoot").objectReferenceValue = diggerRoot;
                so.FindProperty("diggerOpenButton").objectReferenceValue = openDigger;
                so.FindProperty("gameGuideRoot").objectReferenceValue = guideRoot;
                so.FindProperty("gameGuideOpenButton").objectReferenceValue =
                    openGuide.GetComponent<Button>();
                so.FindProperty("buildingMenuOpen").boolValue = true;
                so.FindProperty("diggerBotOpen").boolValue = true;
                so.FindProperty("gameGuideOpen").boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();

                InvokePrivateAwake(chrome);

                Assert.That(chrome.IsGameGuideOpen, Is.False);
                Assert.That(guideRoot.activeSelf, Is.False);

                chrome.OpenGameGuide();
                Assert.That(chrome.IsGameGuideOpen, Is.True);
                Assert.That(guideRoot.activeSelf, Is.True);
                // prompt-B 32: 우측 중앙 가이드 버튼은 숨기고 상단 [G]만 사용.
                Assert.That(openGuide.activeSelf, Is.False);

                chrome.CloseGameGuide();
                Assert.That(chrome.IsGameGuideOpen, Is.False);
                Assert.That(guideRoot.activeSelf, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(guideRoot);
                Object.DestroyImmediate(buildingRoot);
                Object.DestroyImmediate(diggerRoot);
                Object.DestroyImmediate(openGuide);
                Object.DestroyImmediate(openBuilding.gameObject);
                Object.DestroyImmediate(openDigger.gameObject);
            }
        }

        [Test]
        public void GuideView_SelectsTabsThroughSessionState()
        {
            // B-140: 호스트 뷰는 탭 선택을 세션 상태(GameGuideState)에 위임하고 기존 참조 계약을 유지한다.
            SubTerra.App.UI.Guide.GameGuideState.ResetSessionForTests();
            var root = new GameObject("GuideRuntime");
            var tab0 = CreateButton("Tab0");
            var tab1 = CreateButton("Tab1");
            var tab2 = CreateButton("Tab2");
            var close = CreateButton("Close");
            var bodyGo = new GameObject("BodyText", typeof(RectTransform));
            var body = bodyGo.AddComponent<TextMeshProUGUI>();

            try
            {
                var view = root.AddComponent<GameGuidePanelView>();
                var so = new SerializedObject(view);
                so.FindProperty("closeButton").objectReferenceValue = close;
                so.FindProperty("bodyText").objectReferenceValue = body;
                var tabs = so.FindProperty("tabButtons");
                tabs.arraySize = 3;
                tabs.GetArrayElementAtIndex(0).objectReferenceValue = tab0;
                tabs.GetArrayElementAtIndex(1).objectReferenceValue = tab1;
                tabs.GetArrayElementAtIndex(2).objectReferenceValue = tab2;
                so.ApplyModifiedPropertiesWithoutUndo();

                Assert.That(view.HasRequiredReferences(), Is.True);
                Assert.That(view.ActiveTab, Is.EqualTo(GameGuidePanelView.GuideTab.Controls));
                view.SelectTab(GameGuidePanelView.GuideTab.Mechanics);
                Assert.That(view.ActiveTab, Is.EqualTo(GameGuidePanelView.GuideTab.Mechanics));
                view.SelectTab(GameGuidePanelView.GuideTab.Resources);
                Assert.That(GameGuidePanelView.GetTabBody(view.ActiveTab), Does.Contain("리튬"));
            }
            finally
            {
                SubTerra.App.UI.Guide.GameGuideState.ResetSessionForTests();
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(bodyGo);
                Object.DestroyImmediate(tab0.gameObject);
                Object.DestroyImmediate(tab1.gameObject);
                Object.DestroyImmediate(tab2.gameObject);
                Object.DestroyImmediate(close.gameObject);
            }
        }

        private static Button CreateButton(string name)
        {
            var go = new GameObject(name);
            go.AddComponent<RectTransform>();
            go.AddComponent<Image>();
            return go.AddComponent<Button>();
        }

        private static void InvokePrivateAwake(Component component)
        {
            var awake = component.GetType().GetMethod(
                "Awake",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(awake, Is.Not.Null, "테스트 대상의 Awake 초기화가 필요합니다.");
            awake.Invoke(component, null);
        }

        private static Scene OpenIntegration()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            return scene;
        }

        private static T Find<T>(Scene scene, string name)
            where T : Component
        {
            return scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<T>(true))
                .FirstOrDefault(item => item.name == name);
        }

        private static RectTransform FindRect(Scene scene, string name)
        {
            return FindTransform(scene, name) as RectTransform;
        }

        private static Transform FindTransform(Scene scene, string name)
        {
            return scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .FirstOrDefault(item => item.name == name);
        }
    }
}
