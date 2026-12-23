using System.IO;
using System.Linq;
using NUnit.Framework;
using SubTerra.App.Editor.DataValidation;
using SubTerra.App.State;
using SubTerra.App.Tutorial;
using SubTerra.App.UI.Tutorial;
using SubTerra.Shared;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SubTerra.App.Tests.Tutorial
{
    public sealed class PromptB107QuestUiTests
    {
        [Test]
        public void Issue267_SavedSurfaceAndMineCloseButtonsShareContentInsets()
        {
            var surface = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/SurfaceBasePanel.prefab");
            Check(surface.transform.Find("SurfaceQuestRoot/QuestDetailsPanel/QuestDetailsCloseButton"));
            var scene = EditorSceneManager.OpenScene(PromptB107QuestUiBuilder.IntegrationScenePath, OpenSceneMode.Additive);
            try { Check(Find(scene, "QuestDetailsCloseButton").transform); }
            finally { EditorSceneManager.CloseScene(scene, true); }

            void Check(Transform target)
            {
                var rect = (RectTransform)target;
                Assert.That(rect.anchoredPosition, Is.EqualTo(new Vector2(-72f, -92f)));
                Assert.That(rect.sizeDelta, Is.EqualTo(new Vector2(61f, 61f)));
                Assert.That(target.GetComponent<UnityEngine.UI.Mask>().showMaskGraphic, Is.False);
                Assert.That(target.GetComponent<UnityEngine.UI.Image>().sprite.name, Is.EqualTo("quest-close-corner-mask"));
                Assert.That(rect.anchorMin, Is.EqualTo(Vector2.one));
                Assert.That(rect.anchorMax, Is.EqualTo(Vector2.one));
                Assert.That(target.GetComponent<Button>().onClick.GetPersistentMethodName(0),
                    Is.EqualTo(nameof(DemoObjectiveView.OnDetailsDismissClicked)));
                foreach (string name in new[] { "NormalImage", "HoverImage" })
                {
                    var image = (RectTransform)target.Find(name);
                    Assert.That(image.anchorMin, Is.EqualTo(Vector2.zero));
                    Assert.That(image.anchorMax, Is.EqualTo(Vector2.one));
                    Assert.That(image.offsetMin, Is.EqualTo(Vector2.zero));
                    Assert.That(image.offsetMax, Is.EqualTo(Vector2.zero));
                }
                PromptB107QuestUiBuilder.ApplyDetailsCloseLayout(rect);
                Assert.That(rect.anchoredPosition, Is.EqualTo(new Vector2(-72f, -92f)));
            }
        }

        [Test]
        public void CompactSummary_ShowsActionWhileDetailsKeepFullDescription()
        {
            var host = new GameObject("SummaryContent", typeof(RectTransform));
            try
            {
                var card = new GameObject("QuestSummaryButton", typeof(RectTransform));
                card.transform.SetParent(host.transform, false);
                var titleRoot = new GameObject("ObjectiveTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
                titleRoot.transform.SetParent(card.transform, false);
                var bodyRoot = new GameObject("ObjectiveBody", typeof(RectTransform), typeof(TextMeshProUGUI));
                bodyRoot.transform.SetParent(card.transform, false);
                var detailsRoot = new GameObject("DetailsBody", typeof(RectTransform), typeof(TextMeshProUGUI));
                detailsRoot.transform.SetParent(host.transform, false);
                var view = host.AddComponent<DemoObjectiveView>();
                var serialized = new SerializedObject(view);
                serialized.FindProperty("objectiveTitleText").objectReferenceValue = titleRoot.GetComponent<TMP_Text>();
                serialized.FindProperty("objectiveBodyText").objectReferenceValue = bodyRoot.GetComponent<TMP_Text>();
                serialized.FindProperty("detailsBodyText").objectReferenceValue = detailsRoot.GetComponent<TMP_Text>();
                serialized.ApplyModifiedPropertiesWithoutUndo();
                view.ApplyCompactSummary();
                view.ApplyCompactSummary();
                var definition = DemoObjectiveCatalog.GetRequired(DemoObjectiveIds.PurifyGasWithOutpost);
                view.SetObjective(new DemoObjectiveReadModel(definition.Id, definition.Title, definition.Description,
                    definition.NextActionHint, 15, 18, false, false, false, "", ""));
                view.SetDetailsText(definition.Title, definition.Description, definition.NextActionHint);
                Assert.That(bodyRoot.activeSelf, Is.True);
                Assert.That(bodyRoot.GetComponent<TMP_Text>().text, Is.EqualTo(definition.NextActionHint));
                Assert.That(detailsRoot.GetComponent<TMP_Text>().text, Is.EqualTo(definition.Description));
                Assert.That(((RectTransform)card.transform).sizeDelta, Is.EqualTo(new Vector2(460f, 116f)));
                Assert.That(card.transform.localScale, Is.EqualTo(Vector3.one));
                var titleRect = (RectTransform)titleRoot.transform;
                var bodyRect = (RectTransform)bodyRoot.transform;
                Assert.That(titleRect.anchoredPosition.y, Is.EqualTo(-44f));
                Assert.That(116f + bodyRect.anchoredPosition.y - bodyRect.sizeDelta.y, Is.EqualTo(14f));
                Assert.That(-bodyRect.anchoredPosition.y, Is.GreaterThanOrEqualTo(
                    -titleRect.anchoredPosition.y + titleRect.sizeDelta.y + 2f));
                Assert.That(bodyRoot.GetComponent<TMP_Text>().fontSizeMax, Is.EqualTo(16f));
                Assert.That(bodyRoot.GetComponent<TMP_Text>().overflowMode, Is.EqualTo(TextOverflowModes.Ellipsis));
            }
            finally { Object.DestroyImmediate(host); }
        }

        [TestCase(DemoObjectiveIds.PlaceSupportInDanger, "Support")]
        [TestCase(DemoObjectiveIds.PlaceLadder, "Ladder")]
        [TestCase(DemoObjectiveIds.PlaceLightAtDepth, "Light")]
        [TestCase(DemoObjectiveIds.StoreMineral, "Storage")]
        [TestCase(DemoObjectiveIds.InstallOutpostCore, "OutpostCore")]
        [TestCase(DemoObjectiveIds.ChargeNearOutpost, "Charger")]
        [TestCase(DemoObjectiveIds.HealNearOutpost, "Clinic")]
        [TestCase(DemoObjectiveIds.PurifyGasWithOutpost, "OutpostCore")]
        [TestCase(DemoObjectiveIds.SellAtSettlement, "Settlement")]
        [TestCase(DemoObjectiveIds.EmergencyEscapeReturn, "EmergencyEscapePortal")]
        public void Issue221_FacilityQuestImagesUseConceptScenes(string id, string building)
        {
            var root = new GameObject("FacilityQuestThumbnail", typeof(RectTransform));
            try
            {
                var image = ChildImage(root.transform, "Primary");
                var view = root.AddComponent<QuestThumbnailView>();
                var serialized = new SerializedObject(view);
                serialized.FindProperty("primaryImage").objectReferenceValue = image;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PromptB1072QuestThumbnailBuilder.Configure(view);
                view.Show(id, true);
                var data = AssetDatabase.LoadAssetAtPath<SubTerra.App.Core.Data.BuildingData>(
                    "Assets/_Project/Data/Buildings/Building_" + building + (building == "EmergencyEscapePortal" ? ".asset" : "_Basic.asset"));
                Assert.That(data, Is.Not.Null);
                Assert.That(AssetDatabase.GetAssetPath(image.sprite), Is.EqualTo(PromptB1072QuestThumbnailBuilder.PathFor(id)));
                Assert.That(image.sprite, Is.Not.SameAs(data.Icon), "상세창에 건설 메뉴의 단독 시설 아이콘을 표시하면 안 된다.");
                Assert.That(image.sprite.rect.width / image.sprite.rect.height, Is.EqualTo(3f).Within(0.01f));
                Assert.That(image.preserveAspect, Is.True);
                Assert.That(image.raycastTarget, Is.False);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void Issue408_QuestThumbnailsSelectArtForAllObjectivesAndFallBackWhenMissing()
        {
            var previousGender = PlayerGenderPresentation.Current;
            var root = new GameObject("GenderedQuestThumbnail", typeof(RectTransform));
            try
            {
                var image = ChildImage(root.transform, "Primary");
                var view = root.AddComponent<QuestThumbnailView>();
                var serialized = new SerializedObject(view);
                serialized.FindProperty("primaryImage").objectReferenceValue = image;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PromptB1072QuestThumbnailBuilder.Configure(view);

                // B-229: 산소 퀘스트 그림은 아직 없어 '준비 중' 자리 표시를 쓴다. 나머지는 모두 그림이 있어야 한다.
                Assert.That(DemoObjectiveIds.Ordered.Except(PromptB1072QuestThumbnailBuilder.IdsWithThumbnail()),
                    Is.EqualTo(new[] { DemoObjectiveIds.OxygenNearOutpost }));
                foreach (var objectiveId in PromptB1072QuestThumbnailBuilder.IdsWithThumbnail())
                {
                    var malePath = PromptB1072QuestThumbnailBuilder.PathFor(objectiveId);
                    var femalePath = "Assets/_Project/Resources/UI/FemaleQuestThumbnails/" + Path.GetFileName(malePath);

                    PlayerGenderPresentation.Set(PlayerGender.Female);
                    view.Show(objectiveId, true);
                    Assert.That(AssetDatabase.GetAssetPath(image.sprite), Is.EqualTo(femalePath), objectiveId);

                    PlayerGenderPresentation.Set(PlayerGender.Male);
                    view.Show(objectiveId, true);
                    Assert.That(AssetDatabase.GetAssetPath(image.sprite), Is.EqualTo(malePath), objectiveId);
                }

                const string missingId = "demo.quest.__missing_female_thumbnail_test";
                serialized.Update();
                var entries = serialized.FindProperty("entries");
                var missingEntry = entries.GetArrayElementAtIndex(System.Array.IndexOf(DemoObjectiveIds.Ordered, DemoObjectiveIds.MineCopper));
                missingEntry.FindPropertyRelative("objectiveId").stringValue = missingId;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                PlayerGenderPresentation.Set(PlayerGender.Female);
                view.Show(missingId, true);
                Assert.That(AssetDatabase.GetAssetPath(image.sprite),
                    Is.EqualTo(PromptB1072QuestThumbnailBuilder.PathFor(DemoObjectiveIds.MineCopper)));
            }
            finally
            {
                PlayerGenderPresentation.Set(previousGender);
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void Issue221_SurfaceQuestEntriesUseConceptScenes()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PromptB117SurfaceBaseBuilder.PrefabPath);
            Assert.That(prefab, Is.Not.Null);
            var view = prefab.GetComponentInChildren<QuestThumbnailView>(true);
            Assert.That(view, Is.Not.Null);
            var entries = new SerializedObject(view).FindProperty("entries");
            Assert.That(entries.arraySize, Is.EqualTo(18));
            for (int i = 0; i < entries.arraySize; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                var id = entry.FindPropertyRelative("objectiveId").stringValue;
                Assert.That(AssetDatabase.GetAssetPath(entry.FindPropertyRelative("primary").objectReferenceValue),
                    Is.EqualTo(PromptB1072QuestThumbnailBuilder.PathFor(id)), id);
            }
        }

        [Test]
        public void SurfaceQuestGold_UsesSellCoin_WithinExistingSquare()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PromptB117SurfaceBaseBuilder.PrefabPath);
            var icon = FindChild(prefab.transform, "RewardSlotGold").Find("Icon").GetComponent<Image>();
            Assert.That(AssetDatabase.GetAssetPath(icon.sprite), Is.EqualTo("Assets/_Project/Art/UI/SurfaceBase/Icons/icon-gold.png"));
            Assert.That(icon.preserveAspect, Is.True);
            Assert.That(icon.rectTransform.sizeDelta, Is.EqualTo(new Vector2(52f, 52f)));
        }

        [Test]
        public void Issue221_SavedSceneQuestEntriesUseConceptScenes()
        {
            var scene = SceneManager.GetSceneByPath(PromptB107QuestUiBuilder.IntegrationScenePath);
            bool closeAfter = !scene.IsValid() || !scene.isLoaded;
            if (closeAfter) scene = EditorSceneManager.OpenScene(PromptB107QuestUiBuilder.IntegrationScenePath, OpenSceneMode.Additive);
            try
            {
                QuestThumbnailView view = null;
                foreach (var root in scene.GetRootGameObjects())
                {
                    var candidate = root.GetComponentInChildren<QuestThumbnailView>(true);
                    if (candidate != null) view = candidate;
                }
                Assert.That(view, Is.Not.Null);
                var entries = new SerializedObject(view).FindProperty("entries");
                int checkedFacilities = 0;
                for (int i = 0; i < entries.arraySize; i++)
                {
                    var entry = entries.GetArrayElementAtIndex(i);
                    var id = entry.FindPropertyRelative("objectiveId").stringValue;
                    var sprite = entry.FindPropertyRelative("primary").objectReferenceValue as Sprite;
                    Assert.That(sprite, Is.Not.Null, id);
                    Assert.That(AssetDatabase.GetAssetPath(sprite), Is.EqualTo(PromptB1072QuestThumbnailBuilder.PathFor(id)), id);
                    checkedFacilities++;
                }
                Assert.That(checkedFacilities, Is.EqualTo(18));
            }
            finally { if (closeAfter) EditorSceneManager.CloseScene(scene, true); }
        }

        [Test]
        public void Crossfade_FadesAcrossPointThreeSecondsAndBack()
        {
            var root = new GameObject("fade", typeof(RectTransform), typeof(Button));
            var normal = ChildImage(root.transform, "NormalImage");
            var hover = ChildImage(root.transform, "HoverImage");
            var fade = root.AddComponent<QuestSpriteCrossfade>();
            var button = root.GetComponent<Button>();
            var serialized = new SerializedObject(fade);
            serialized.FindProperty("normalImage").objectReferenceValue = normal;
            serialized.FindProperty("hoverImage").objectReferenceValue = hover;
            serialized.FindProperty("selectable").objectReferenceValue = button;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.That(QuestSpriteCrossfade.DurationSeconds, Is.EqualTo(0.3f));
            fade.SetPointed(true);
            fade.Tick(0.15f);
            Assert.That(hover.color.a, Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(normal.color.a, Is.EqualTo(1f).Within(0.001f));
            fade.Tick(0.15f);
            Assert.That(hover.color.a, Is.EqualTo(1f).Within(0.001f));
            Assert.That(normal.color.a, Is.EqualTo(1f).Within(0.001f));
            fade.SetPointed(false);
            fade.Tick(0.3f);
            Assert.That(hover.color.a, Is.EqualTo(0f).Within(0.001f));
            Assert.That(normal.color.a, Is.EqualTo(1f).Within(0.001f));

            button.interactable = false;
            fade.SetPointed(true);
            fade.Tick(0.3f);
            Assert.That(hover.color.a, Is.EqualTo(0f).Within(0.001f));
            Object.DestroyImmediate(root);
        }

        [Test]
        public void Scene_UsesQuestFramesWithoutCoveringTheFacilityPanel()
        {
            PromptB107QuestUiBuilder.Build();
            var scene = SceneManager.GetSceneByPath(PromptB107QuestUiBuilder.IntegrationScenePath);
            var closeAfter = !scene.IsValid() || !scene.isLoaded;
            if (closeAfter)
            {
                scene = EditorSceneManager.OpenScene(
                    PromptB107QuestUiBuilder.IntegrationScenePath,
                    OpenSceneMode.Additive);
            }

            try
            {
                var root = Find(scene, "DemoObjectiveRoot");
                Assert.That(scene.GetRootGameObjects().Any(r => r.name == "DroneScanPulseVisuals"), Is.False,
                    "실행 중 생성한 스캔 루트를 씬에 저장하면 안 된다.");
                var summary = Find(scene, "QuestSummaryButton");
                var details = Find(scene, "QuestDetailsPanel");
                var view = root.GetComponent<DemoObjectiveView>();
                var summaryRect = summary.GetComponent<RectTransform>();
                var bottom = summaryRect.anchoredPosition.y - summaryRect.sizeDelta.y;

                Assert.That(view.HasDetailsReferences(), Is.True);
                Assert.That(view.HasRewardLogReferences(), Is.True);
                Assert.That(details.activeSelf, Is.False);
                var hud = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SubTerra.App.UI.HUD.BasicHudView>(true)).Single();
                var building = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SubTerra.App.UI.Building.BuildingMenuView>(true)).Single();
                var hudRect = (RectTransform)hud.transform;
                Assert.That(summaryRect.anchoredPosition.y, Is.LessThan(hudRect.anchoredPosition.y - hudRect.sizeDelta.y));
                Assert.That(bottom, Is.GreaterThan(((RectTransform)building.transform).anchoredPosition.y));
                Assert.That(summaryRect.sizeDelta.x, Is.EqualTo(PromptB107QuestUiBuilder.SummaryCardWidth));
                Assert.That(summaryRect.sizeDelta.y, Is.EqualTo(PromptB107QuestUiBuilder.SummaryCardHeight));
                Assert.That(summaryRect.sizeDelta.x, Is.LessThanOrEqualTo(500f));

                var summaryFade = summary.GetComponent<QuestSpriteCrossfade>();
                Assert.That(summaryFade, Is.Not.Null);
                Assert.That(Image(summary.transform, "NormalImage").sprite.name, Is.EqualTo("quest-active-off"));
                Assert.That(Image(summary.transform, "HoverImage").sprite.name, Is.EqualTo("quest-active-on"));
                Assert.That(Image(summary.transform, "HoverImage").color.a, Is.EqualTo(0f));
                Assert.That(Image(summary.transform, "NormalImage").raycastTarget, Is.True);
                Assert.That(Image(summary.transform, "HoverImage").raycastTarget, Is.False);
                Assert.That(summary.GetComponent<CanvasRenderer>().cullTransparentMesh, Is.False);
                Assert.That(summary.transform.Find("ObjectiveTitle"), Is.Not.Null);
                var mission = summary.transform.Find("QuestMissionLabel").GetComponent<RectTransform>();
                var progress = summary.transform.Find("ProgressCount").GetComponent<RectTransform>();
                var missionText = mission.GetComponent<TMP_Text>();
                var progressText = progress.GetComponent<TMP_Text>();
                Assert.That(mission.anchoredPosition.x, Is.GreaterThanOrEqualTo(32f));
                Assert.That(progress.anchoredPosition.x, Is.LessThanOrEqualTo(-32f));
                Assert.That(mission.anchoredPosition.y, Is.EqualTo(PromptB107QuestUiBuilder.SummaryHeaderY).Within(0.5f));
                Assert.That(progress.anchoredPosition.y, Is.EqualTo(PromptB107QuestUiBuilder.SummaryHeaderY).Within(0.5f));
                Assert.That(missionText.fontSize, Is.EqualTo(18f).Within(0.1f));
                Assert.That(progressText.fontSize, Is.EqualTo(18f).Within(0.1f));
                Assert.That(summary.transform.Find("QuestMissionMarks").gameObject.activeSelf, Is.False);
                var statusIcon = summary.transform.Find("QuestStatusIcon").GetComponent<RectTransform>();
                var titleRect = summary.transform.Find("ObjectiveTitle").GetComponent<RectTransform>();
                var bodyText = summary.transform.Find("ObjectiveBody").GetComponent<TMP_Text>();
                var titleCenter = titleRect.anchoredPosition.y - titleRect.sizeDelta.y * 0.5f;
                var bodyCenter = bodyText.rectTransform.anchoredPosition.y - bodyText.fontSize * 0.55f;
                var iconCenter = statusIcon.anchoredPosition.y - statusIcon.sizeDelta.y * 0.5f;
                Assert.That(titleRect.anchoredPosition.y, Is.EqualTo(-44f));
                Assert.That(bodyText.rectTransform.anchoredPosition.y, Is.LessThan(-74f));
                Assert.That(iconCenter, Is.EqualTo((titleCenter + bodyCenter) * 0.5f).Within(1f));
                Assert.That(summary.GetComponent<Button>().onClick.GetPersistentMethodName(0),
                    Is.EqualTo(nameof(DemoObjectiveView.OnObjectiveDetailsClicked)));

                var detailsRect = details.GetComponent<RectTransform>();
                Assert.That(detailsRect.anchorMin, Is.EqualTo(new Vector2(0.5f, 0.5f)));
                Assert.That(detailsRect.sizeDelta.x, Is.GreaterThanOrEqualTo(640f));
                Assert.That(detailsRect.sizeDelta.y, Is.GreaterThanOrEqualTo(320f));
                Assert.That(details.GetComponent<Image>().sprite.name, Is.EqualTo("quest-particular-frame"));
                Assert.That(details.GetComponent<Canvas>().sortingOrder, Is.EqualTo(UiLayerPriority.QuestPopup));

                var prev = Find(scene, "QuestDetailsPrevButton");
                var next = Find(scene, "QuestDetailsNextButton");
                var close = Find(scene, "QuestDetailsCloseButton");
                Assert.That(Image(prev.transform, "NormalImage").sprite, Is.SameAs(Image(next.transform, "NormalImage").sprite));
                Assert.That(Image(prev.transform, "HoverImage").sprite.name, Is.EqualTo("quest-particular-button-active-on"));
                Assert.That(next.transform.localScale.x, Is.EqualTo(-1f));
                Assert.That(prev.transform.localScale.x, Is.EqualTo(1f));
                Assert.That(Image(close.transform, "NormalImage").sprite.name, Is.EqualTo("quest-close-button-active-off"));
                Assert.That(Image(close.transform, "HoverImage").sprite.name, Is.EqualTo("quest-close-button-active-on"));
                Assert.That(Image(close.transform, "NormalImage").raycastTarget, Is.True);
                Assert.That(Image(prev.transform, "NormalImage").raycastTarget, Is.True);
                Assert.That(Image(next.transform, "NormalImage").raycastTarget, Is.True);
                Assert.That(details.GetComponent<Canvas>().renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay));
                Assert.That(prev.GetComponent<Button>().onClick.GetPersistentMethodName(0),
                    Is.EqualTo(nameof(DemoObjectiveView.OnDetailsPrevClicked)));
                Assert.That(next.GetComponent<Button>().onClick.GetPersistentMethodName(0),
                    Is.EqualTo(nameof(DemoObjectiveView.OnDetailsNextClicked)));
                Assert.That(close.GetComponent<Button>().onClick.GetPersistentMethodName(0),
                    Is.EqualTo(nameof(DemoObjectiveView.OnDetailsDismissClicked)));
                var thumbnail = Find(scene, "QuestThumbnail").GetComponent<RectTransform>();
                Assert.That(thumbnail.GetComponent<QuestThumbnailView>().EntryCount, Is.EqualTo(18));
                Assert.That(thumbnail.sizeDelta.y, Is.EqualTo(PromptB107QuestUiBuilder.ThumbnailHeight));
                Assert.That(Find(scene, "QuestThumbnailDots").activeSelf, Is.False);
                Assert.That(Find(scene, "RewardSlotCopper"), Is.Not.Null);
                Assert.That(Find(scene, "RewardSlotIron"), Is.Not.Null);
                Assert.That(Find(scene, "RewardSlotLithium"), Is.Not.Null);
                Assert.That(Find(scene, "RewardSlotGold"), Is.Not.Null);
                Assert.That(Find(scene, "QuestStatusPlate"), Is.Not.Null);
                Assert.That(Find(scene, "QuestStatusDivider"), Is.Not.Null);
                Assert.That(Find(scene, "QuestMissionDivider"), Is.Not.Null);
                Assert.That(Find(scene, "QuestRewardDivider"), Is.Not.Null);
                Assert.That(Find(scene, "QuestThumbnailDots"), Is.Not.Null);
                Assert.That(Find(scene, "QuestBrandText"), Is.Not.Null);
                var facility = Find(scene, "BuildingPanel").GetComponent<RectTransform>();
                Assert.That(facility.anchoredPosition.y, Is.LessThanOrEqualTo(bottom - 12f));

                var clone = Object.Instantiate(root);
                try
                {
                    var cloneView = clone.GetComponent<DemoObjectiveView>();
                    var current = DemoObjectiveCatalog.GetRequired(DemoObjectiveIds.UpgradeDrillSpeed);
                    cloneView.SetObjective(new DemoObjectiveReadModel(
                        current.Id,
                        current.Title,
                        current.Description,
                        current.NextActionHint,
                        6,
                        18,
                        false,
                        false,
                        false,
                        string.Empty,
                        string.Empty));
                    Assert.That(FindChild(clone.transform, "ProgressCount").GetComponent<TMP_Text>().text,
                        Is.EqualTo("진행도 6 / 18"));
                    Assert.That(FindChild(clone.transform, "ObjectiveTitle").GetComponent<TMP_Text>().text,
                        Is.EqualTo(current.Title));
                    Assert.That(FindChild(clone.transform, "ObjectiveBody").GetComponent<TMP_Text>().text,
                        Is.EqualTo(current.NextActionHint));
                    Assert.That(FindChild(clone.transform, "QuestStatusIcon").GetComponent<Image>().sprite.name,
                        Is.EqualTo("quest-status-ring"));

                    // 진행 중 퀘스트 상세 테스트: 3번째 퀘스트 탐색 시 3 / 18 표시 확인
                    cloneView.ApplyQuestDetailsVisual(current.Id, current.Reward, false, true, 3, 18, false);
                    var widthForThree = AssertRewardsFill(clone.transform, 3);
                    Assert.That(FindChild(clone.transform, "QuestDetailsProgress").GetComponent<TMP_Text>().text,
                        Is.EqualTo("3 / 18"));
                    Assert.That(FindChild(clone.transform, "QuestDetailsStatus").GetComponent<TMP_Text>().text,
                        Is.EqualTo("진행 중"));
                    Assert.That(FindChild(clone.transform, "QuestClearBadge").gameObject.activeSelf, Is.False);

                    var escape = DemoObjectiveCatalog.GetRequired(DemoObjectiveIds.EmergencyEscapeReturn);
                    cloneView.SetDetailsText(escape.Title, escape.Description, string.Empty);
                    cloneView.ApplyQuestDetailsVisual(escape.Id, escape.Reward, true, false, 18, 18, true);
                    var widthForTwo = AssertRewardsFill(clone.transform, 2);
                    Assert.That(widthForTwo, Is.GreaterThan(widthForThree));
                    Assert.That(FindChild(clone.transform, "QuestDetailsTitle").GetComponent<TMP_Text>().text,
                        Is.EqualTo(escape.Title));
                    Assert.That(FindChild(clone.transform, "QuestDetailsBody").GetComponent<TMP_Text>().text,
                        Is.EqualTo(escape.Description));
                    Assert.That(FindChild(clone.transform, "RewardSlotLithium").gameObject.activeSelf, Is.True);
                    Assert.That(FindChild(clone.transform, "RewardSlotGold").gameObject.activeSelf, Is.True);
                    Assert.That(FindChild(clone.transform, "RewardSlotCopper").gameObject.activeSelf, Is.False);
                    Assert.That(FindChild(clone.transform, "RewardSlotLithium").Find("Amount").GetComponent<TMP_Text>().text,
                        Is.EqualTo("5"));
                    Assert.That(FindChild(clone.transform, "RewardSlotGold").Find("Amount").GetComponent<TMP_Text>().text,
                        Is.EqualTo("300"));
                    Assert.That(FindChild(clone.transform, "QuestDetailsStatus").GetComponent<TMP_Text>().text,
                        Is.EqualTo("모든 목표 완료"));
                    Assert.That(FindChild(clone.transform, "QuestDetailsProgress").GetComponent<TMP_Text>().text,
                        Is.EqualTo("18 / 18"));
                    Assert.That(FindChild(clone.transform, "QuestClearBadge").gameObject.activeSelf, Is.True);
                    Assert.That(FindChild(clone.transform, "QuestThumbnail").Find("Primary").GetComponent<Image>().sprite,
                        Is.Not.Null);
                    Assert.That(FindChild(clone.transform, "QuestThumbnail").Find("Tertiary").gameObject.activeSelf, Is.False);
                    var thumbnailView = FindChild(clone.transform, "QuestThumbnail").GetComponent<QuestThumbnailView>();
                    var image = FindChild(clone.transform, "QuestThumbnail").Find("Primary").GetComponent<UnityEngine.UI.Image>();
                    foreach (var id in DemoObjectiveIds.Ordered)
                    {
                        thumbnailView.Show(id, true);
                        Assert.That(AssetDatabase.GetAssetPath(image.sprite), Is.EqualTo(PromptB1072QuestThumbnailBuilder.PathFor(id)));
                        Assert.That(image.sprite.rect.width / image.sprite.rect.height, Is.GreaterThan(2.5f));
                        Assert.That(image.rectTransform.anchorMin, Is.EqualTo(Vector2.zero));
                        Assert.That(image.rectTransform.anchorMax, Is.EqualTo(Vector2.one));
                        Assert.That(image.preserveAspect, Is.True);
                        Assert.That(image.raycastTarget, Is.False);
                    }
                    Assert.That(image.color, Is.EqualTo(Color.white));
                    thumbnailView.Show(escape.Id, false);
                    Assert.That(image.color.r, Is.EqualTo(0.7f).Within(0.001f));
                    thumbnailView.Show("unknown.quest", false);
                    Assert.That(image.gameObject.activeSelf, Is.False);
                    Assert.That(FindChild(clone.transform, "QuestThumbnail").Find("Placeholder").gameObject.activeSelf, Is.True);
                    thumbnailView.Show(escape.Id, true);

                    Capture(clone, "quest-basic.png", false, false);
                    Capture(clone, "quest-hover.png", true, false);
                    cloneView.SetDetailsNavInteractable(true, true);
                    Capture(clone, "quest-details.png", false, true);
                    cloneView.SetDetailsNavInteractable(false, true);
                    Assert.That(FindChild(clone.transform, "QuestDetailsPrevButton").gameObject.activeSelf, Is.False);
                    Assert.That(FindChild(clone.transform, "QuestDetailsNextButton").gameObject.activeSelf, Is.True);
                }
                finally
                {
                    Object.DestroyImmediate(clone);
                }
            }
            finally
            {
                if (closeAfter && scene.IsValid() && scene.isLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        private static void Capture(GameObject root, string fileName, bool hover, bool details)
        {
            var host = new GameObject("QuestCapture", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = host.GetComponent<Canvas>();
            var scaler = host.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            var cameraObject = new GameObject("QuestCaptureCamera", typeof(Camera));
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.02f, 0.05f, 0.07f);
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            var texture = new RenderTexture(1920, 1080, 24);
            camera.targetTexture = texture;
            var placed = Object.Instantiate(root, host.transform, false);
            var placedRect = placed.GetComponent<RectTransform>();
            placedRect.anchorMin = Vector2.zero;
            placedRect.anchorMax = Vector2.one;
            placedRect.offsetMin = Vector2.zero;
            placedRect.offsetMax = Vector2.zero;
            foreach (var popupName in new[] { "GuidancePanel", "DemoCompletePanel", "QuestRewardCapacityPanel", "QuestRewardDumpPanel", "QuestClearRewardPanel" })
            {
                var popup = FindChild(placed.transform, popupName);
                if (popup != null)
                {
                    popup.gameObject.SetActive(false);
                }
            }

            var summary = FindChild(placed.transform, "QuestSummaryButton").GetComponent<QuestSpriteCrossfade>();
            summary.SetPointed(hover);
            summary.Tick(hover ? QuestSpriteCrossfade.DurationSeconds : 0f);
            FindChild(placed.transform, "QuestDetailsPanel").gameObject.SetActive(details);
            foreach (var tmp in placed.GetComponentsInChildren<TMP_Text>(true))
            {
                tmp.ForceMeshUpdate();
            }
            Canvas.ForceUpdateCanvases();
            camera.Render();
            var previous = RenderTexture.active;
            try
            {
                RenderTexture.active = texture;
                var image = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0f, 0f, 1920f, 1080f), 0, 0);
                image.Apply();
                var directory = Path.Combine(
                    Application.dataPath,
                    "..",
                    "..",
                    "work_process",
                    "MVP2",
                    "UI-fix-markdown-document",
                    "evidence",
                    "prompt-b107-2");
                Directory.CreateDirectory(directory);
                File.WriteAllBytes(Path.Combine(directory, fileName), image.EncodeToPNG());
                Object.DestroyImmediate(image);
            }
            finally
            {
                RenderTexture.active = previous;
                camera.targetTexture = null;
                Object.DestroyImmediate(texture);
                Object.DestroyImmediate(cameraObject);
                Object.DestroyImmediate(host);
            }
        }

        private static float AssertRewardsFill(Transform root, int visibleCount)
        {
            var row = FindChild(root, "QuestRewardRow").GetComponent<RectTransform>();
            var names = new[] { "RewardSlotCopper", "RewardSlotIron", "RewardSlotLithium", "RewardSlotGold" };
            RectTransform first = null;
            RectTransform last = null;
            var count = 0;
            var width = 0f;
            for (var i = 0; i < names.Length; i++)
            {
                var slot = FindChild(root, names[i]);
                if (!slot.gameObject.activeSelf)
                {
                    continue;
                }

                var rect = slot.GetComponent<RectTransform>();
                if (first == null)
                {
                    first = rect;
                    width = rect.sizeDelta.x;
                }

                Assert.That(rect.sizeDelta.x, Is.EqualTo(width).Within(0.5f));
                Assert.That(rect.anchoredPosition.x + rect.sizeDelta.x, Is.LessThanOrEqualTo(row.sizeDelta.x + 0.5f));
                last = rect;
                count++;
            }

            Assert.That(count, Is.EqualTo(visibleCount));
            Assert.That(first.anchoredPosition.x, Is.EqualTo(0f).Within(0.5f));
            var right = last.anchoredPosition.x + last.sizeDelta.x;
            Assert.That(right, Is.EqualTo(row.sizeDelta.x).Within(1f));
            return width;
        }

        private static Image ChildImage(Transform parent, string name)
        {
            var child = new GameObject(name, typeof(RectTransform), typeof(Image));
            child.transform.SetParent(parent, false);
            return child.GetComponent<Image>();
        }

        private static Image Image(Transform parent, string name)
        {
            return parent.Find(name).GetComponent<Image>();
        }

        private static GameObject Find(Scene scene, string name)
        {
            var roots = scene.GetRootGameObjects();
            for (var i = 0; i < roots.Length; i++)
            {
                var transforms = roots[i].GetComponentsInChildren<Transform>(true);
                for (var j = 0; j < transforms.Length; j++)
                {
                    if (transforms[j].name == name)
                    {
                        return transforms[j].gameObject;
                    }
                }
            }

            return null;
        }

        private static Transform FindChild(Transform root, string name)
        {
            var transforms = root.GetComponentsInChildren<Transform>(true);
            for (var i = 0; i < transforms.Length; i++)
            {
                if (transforms[i].name == name)
                {
                    return transforms[i];
                }
            }

            return null;
        }
    }
}
