using System;
using System.IO;
using SubTerra.App.Tutorial;
using SubTerra.App.UI.HUD;
using SubTerra.App.UI.Tutorial;
using SubTerra.Shared.Localization;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SubTerra.App.Editor.DataValidation
{
    /// <summary>
    /// prompt-B 107 퀘스트 창 비주얼만 교체한다.
    /// 퀘스트 순서, 완료 판정, 보상 지급, 시설 창 위치는 건드리지 않는다.
    /// </summary>
    public static class PromptB107QuestUiBuilder
    {
        public const string Art = "Assets/_Project/Art/UI/Gameplay/Quest/";
        public const string IntegrationScenePath =
            "Assets/_Project/Scenes/App/Mine_Demo_Integration.unity";

        // 압축한 HUD 아래에 배치한다. 긴 설명은 클릭해서 여는 기존 상세창에서 확인한다.
        public const float SummaryCardX = 16f;
        public const float SummaryCardY = -BasicHudView.BelowHudY;
        public const float SummaryCardWidth = 460f;
        public const float SummaryCardHeight = 116f;
        public const float SummaryHeaderInset = 36f;
        public const float SummaryHeaderY = -10f;
        public const float ThumbnailHeight = 236f;
        private const string CloseCornerMaskPath = Art + "quest-close-corner-mask.png";

        public static void ApplyDetailsCloseLayout(RectTransform close)
        {
            Place(close, -72f, -92f, 61f, 61f, Vector2.one, new Vector2(.5f, .5f));
            var image = close.GetComponent<UnityEngine.UI.Image>();
            image.sprite = LoadCloseCornerMask();
            image.color = Color.white;
            var mask = close.GetComponent<UnityEngine.UI.Mask>();
            if (mask == null) mask = close.gameObject.AddComponent<UnityEngine.UI.Mask>();
            mask.showMaskGraphic = false;
        }

        private static Sprite LoadCloseCornerMask()
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CloseCornerMaskPath);
            if (sprite != null) return sprite;

            const int size = 64;
            const int cut = 15;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            try
            {
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = new Color32(255, 255, 255,
                        (byte)(x + y <= 2 * (size - 1) - cut ? 255 : 0));
                texture.SetPixels32(pixels);
                texture.Apply();
                File.WriteAllBytes(CloseCornerMaskPath, texture.EncodeToPNG());
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }

            AssetDatabase.ImportAsset(CloseCornerMaskPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(CloseCornerMaskPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(CloseCornerMaskPath);
        }

        [MenuItem("SubTerra/UI/Align Quest Details Close Button Only")]
        public static void AlignDetailsCloseButtons()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            var scene = SceneManager.GetSceneByPath(IntegrationScenePath);
            if (scene.IsValid() && scene.isLoaded && scene.isDirty)
                throw new InvalidOperationException("Mine_Demo_Integration has unsaved changes.");
            bool closeAfter = !scene.IsValid() || !scene.isLoaded;
            if (closeAfter) scene = EditorSceneManager.OpenScene(IntegrationScenePath, OpenSceneMode.Additive);
            try
            {
                var root = Find(scene, "DemoObjectiveRoot");
                ApplyDetailsCloseLayout((RectTransform)root.transform.Find("QuestDetailsPanel/QuestDetailsCloseButton"));
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Scene save failed.");
            }
            finally { if (closeAfter && scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true); }
            const string surfacePrefab = "Assets/_Project/Prefabs/UI/SurfaceBasePanel.prefab";
            var surface = PrefabUtility.LoadPrefabContents(surfacePrefab);
            try
            {
                ApplyDetailsCloseLayout((RectTransform)surface.transform.Find("SurfaceQuestRoot/QuestDetailsPanel/QuestDetailsCloseButton"));
                PrefabUtility.SaveAsPrefabAsset(surface, surfacePrefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(surface); }
        }
        private const float DetailsW = 880f;
        private const float DetailsH = 718f;

        private const string IconCopper = "Assets/_Project/Art/Icons/icon_copper.png";
        private const string IconIron = "Assets/_Project/Art/Icons/icon_iron.png";
        private const string IconLithium = "Assets/_Project/Art/Icons/icon_lithium.png";
        private const string IconGold = "Assets/_Project/Art/UI/SurfaceBase/Icons/icon-gold.png";

        [MenuItem("SubTerra/UI/Build Prompt-B 107 Quest Window")]
        public static void BuildFromMenu()
        {
            Debug.Log("[SubTerra] " + Build());
        }

        [MenuItem("SubTerra/UI/Apply Mission Summary Text Spacing")]
        public static void ApplySummaryTextSpacing()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            var scene = SceneManager.GetSceneByPath(IntegrationScenePath);
            if (scene.IsValid() && scene.isLoaded && scene.isDirty)
                throw new InvalidOperationException("Mine_Demo_Integration에 저장되지 않은 변경이 있습니다.");
            bool closeAfter = !scene.IsValid() || !scene.isLoaded;
            if (closeAfter) scene = EditorSceneManager.OpenScene(IntegrationScenePath, OpenSceneMode.Additive);
            try
            {
                var root = Find(scene, "DemoObjectiveRoot");
                var card = root != null ? root.transform.Find("QuestSummaryButton") as RectTransform : null;
                if (card == null || card.Find("ObjectiveTitle") == null || card.Find("ObjectiveBody") == null)
                    throw new InvalidOperationException("Mission summary text is missing.");
                DemoObjectiveView.ApplySummaryTextSpacing(card);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Scene save failed.");
            }
            finally
            {
                if (closeAfter && scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
            }
        }

        public static string Build()
        {
            if (EditorApplication.isPlaying)
            {
                throw new InvalidOperationException("Stop Play Mode first.");
            }

            ImportSprites();
            var scene = SceneManager.GetSceneByPath(IntegrationScenePath);
            if (scene.IsValid() && scene.isLoaded && scene.isDirty)
            {
                throw new InvalidOperationException("Mine_Demo_Integration에 저장되지 않은 변경이 있습니다.");
            }

            var closeAfter = !scene.IsValid() || !scene.isLoaded;
            if (closeAfter)
            {
                scene = EditorSceneManager.OpenScene(IntegrationScenePath, OpenSceneMode.Additive);
            }

            try
            {
                var root = Find(scene, "DemoObjectiveRoot");
                if (root == null)
                {
                    throw new InvalidOperationException("DemoObjectiveRoot가 없습니다.");
                }

                var view = root.GetComponent<DemoObjectiveView>();
                var font = FontOf(root.transform);
                LayoutSummary(root.transform, view, font);
                LayoutDetails(root.transform, view, font);
                EditorUtility.SetDirty(view);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                {
                    throw new InvalidOperationException("Mine_Demo_Integration 저장에 실패했습니다.");
                }

                return "Prompt-B 107 quest window built.";
            }
            finally
            {
                if (closeAfter && scene.IsValid() && scene.isLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        private static void LayoutSummary(Transform root, DemoObjectiveView view, TMP_FontAsset font)
        {
            var button = EnsureButton(root, "QuestSummaryButton");
            var rect = button.GetComponent<RectTransform>();
            Place(rect, SummaryCardX, SummaryCardY, SummaryCardWidth, SummaryCardHeight, new Vector2(0f, 1f), new Vector2(0f, 1f));
            var hit = ClearHit(button);
            var fade = EnsureFade(button, "quest-active-off", "quest-active-on");
            button.transform.SetAsFirstSibling();
            Wire(button, view.OnObjectiveDetailsClicked);

            // 글자를 카드 자식으로 넣어 프레임 밖으로 나가지 않게 한다.
            // 프레임의 가로 구분선은 높이의 약 34% 지점이다.
            Adopt(button.transform, root, "QuestMissionLabel");
            Adopt(button.transform, root, "ProgressCount");
            Adopt(button.transform, root, "QuestStatusIcon");
            Adopt(button.transform, root, "ObjectiveTitle");
            Adopt(button.transform, root, "ObjectiveBody");

            const float headerFont = 18f;
            var mission = EnsureLabel(button.transform, "QuestMissionLabel", font);
            Style(mission, headerFont, Cyan, TextAlignmentOptions.MidlineLeft, false);
            mission.fontStyle = FontStyles.Bold;
            mission.characterSpacing = 4f;
            LocalizationService.PreviewLanguage(GameLanguageCodes.Korean,
                () => mission.text = LocalizationService.Get("quest.mission_hint"));
            Place(mission.rectTransform, SummaryHeaderInset, SummaryHeaderY, 170f, 32f, new Vector2(0f, 1f), new Vector2(0f, 1f));

            var marks = EnsureLabel(button.transform, "QuestMissionMarks", font);
            marks.text = string.Empty;
            marks.gameObject.SetActive(false);

            var progress = button.transform.Find("ProgressCount").GetComponent<TMP_Text>();
            Style(progress, headerFont, Color.white, TextAlignmentOptions.MidlineRight, false);
            Place(progress.rectTransform, -SummaryHeaderInset, SummaryHeaderY, 170f, 32f, new Vector2(1f, 1f), new Vector2(1f, 1f));

            const float iconSize = 32f;
            var icon = EnsureImage(button.transform, "QuestStatusIcon", QuestSprite("quest-status-ring"));
            icon.preserveAspect = true;
            Place(icon.rectTransform, SummaryHeaderInset - 4f, -57f, iconSize, iconSize, new Vector2(0f, 1f), new Vector2(0f, 1f));

            var titleX = SummaryHeaderInset - 4f + iconSize + 14f;
            var titleWidth = SummaryCardWidth - titleX - SummaryHeaderInset;
            var title = button.transform.Find("ObjectiveTitle").GetComponent<TMP_Text>();
            Style(title, 20f, Color.white, TextAlignmentOptions.MidlineLeft, false);
            title.fontStyle = FontStyles.Bold;
            title.overflowMode = TextOverflowModes.Ellipsis;
            Place(title.rectTransform, titleX, -44f, titleWidth, 30f, new Vector2(0f, 1f), new Vector2(0f, 1f));

            var body = button.transform.Find("ObjectiveBody").GetComponent<TMP_Text>();
            Style(body, 16f, new Color(0.85f, 0.93f, 0.96f), TextAlignmentOptions.TopLeft, true);
            body.overflowMode = TextOverflowModes.Ellipsis;
            Place(body.rectTransform, titleX, -76f, titleWidth, 26f, new Vector2(0f, 1f), new Vector2(0f, 1f));
            CenterOnFirstLines(icon.rectTransform, title.rectTransform, body);

            var nextAction = root.Find("NextAction");
            if (nextAction != null)
            {
                nextAction.gameObject.SetActive(false);
            }

            mission.transform.SetSiblingIndex(2);
            marks.transform.SetSiblingIndex(3);
            icon.transform.SetSiblingIndex(4);

            Assign(view, "objectiveTitleText", title);
            Assign(view, "objectiveBodyText", body);
            Assign(view, "progressCountText", progress);
            Assign(view, "basicStatusIcon", icon);
            Assign(view, "basicStatusClearSprite", QuestSprite("quest-status-check"));
            Assign(view, "basicStatusRingSprite", QuestSprite("quest-status-ring"));
            EditorUtility.SetDirty(hit);
            EditorUtility.SetDirty(fade);
        }

        private static void LayoutDetails(Transform root, DemoObjectiveView view, TMP_FontAsset font)
        {
            var panel = Required(root, "QuestDetailsPanel");
            panel.gameObject.SetActive(true);
            var panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = new Vector2(DetailsW, DetailsH);
            panelRect.localScale = Vector3.one;
            var frame = panel.GetComponent<Image>();
            if (frame == null)
            {
                frame = panel.gameObject.AddComponent<Image>();
            }

            frame.sprite = QuestSprite("quest-particular-frame");
            frame.type = Image.Type.Simple;
            frame.color = Color.white;
            frame.preserveAspect = false;
            frame.raycastTarget = true;

            if (panel.GetComponent<Canvas>() == null)
            {
                panel.gameObject.AddComponent<Canvas>();
            }

            if (panel.GetComponent<GraphicRaycaster>() == null)
            {
                panel.gameObject.AddComponent<GraphicRaycaster>();
            }

            var log = EnsureLabel(panel, "QuestMissionLogLabel", font);
            Style(log, 15f, Cyan, TextAlignmentOptions.MidlineLeft, false);
            log.fontStyle = FontStyles.Bold;
            log.characterSpacing = 4f;
            log.text = "MISSION LOG";
            Place(log.rectTransform, 78f, -60f, 300f, 26f, new Vector2(0f, 1f), new Vector2(0f, 1f));

            var title = StyleExisting(panel, "QuestDetailsTitle", 32f, Color.white, TextAlignmentOptions.MidlineLeft, false);
            title.fontStyle = FontStyles.Bold;
            title.overflowMode = TextOverflowModes.Overflow;
            Place(title.rectTransform, 78f, -92f, 640f, 46f, new Vector2(0f, 1f), new Vector2(0f, 1f));

            var statusPlate = EnsureImage(panel, "QuestStatusPlate", QuestSprite("quest-status-plate"));
            statusPlate.type = Image.Type.Sliced;
            Place(statusPlate.rectTransform, 74f, -142f, 732f, 44f, new Vector2(0f, 1f), new Vector2(0f, 1f));

            var statusIcon = EnsureImage(panel, "QuestDetailsStatusIcon", QuestSprite("quest-status-ring"));
            statusIcon.preserveAspect = true;
            Place(statusIcon.rectTransform, 86f, -148f, 32f, 32f, new Vector2(0f, 1f), new Vector2(0f, 1f));

            var status = StyleExisting(panel, "QuestDetailsStatus", 18f, Cyan, TextAlignmentOptions.MidlineLeft, false);
            status.fontStyle = FontStyles.Bold;
            Place(status.rectTransform, 126f, -148f, 260f, 34f, new Vector2(0f, 1f), new Vector2(0f, 1f));

            var progress = EnsureLabel(panel, "QuestDetailsProgress", font);
            Style(progress, 20f, Color.white, TextAlignmentOptions.MidlineRight, false);
            progress.fontStyle = FontStyles.Bold;
            Place(progress.rectTransform, 440f, -148f, 160f, 34f, new Vector2(0f, 1f), new Vector2(0f, 1f));

            var badge = EnsureBadge(panel, font);
            Place(badge.GetComponent<RectTransform>(), 630f, -147f, 128f, 34f, new Vector2(0f, 1f), new Vector2(0f, 1f));

            EnsureDivider(panel, "QuestStatusDivider", 78f, -192f, 724f);

            var missionIcon = EnsureImage(panel, "QuestMissionIcon", QuestSprite("quest-icon-mission"));
            missionIcon.preserveAspect = true;
            Place(missionIcon.rectTransform, 78f, -202f, 24f, 24f, new Vector2(0f, 1f), new Vector2(0f, 1f));
            var missionHeader = EnsureLabel(panel, "QuestMissionHeader", font);
            Style(missionHeader, 17f, Color.white, TextAlignmentOptions.MidlineLeft, false);
            missionHeader.fontStyle = FontStyles.Bold;
            LocalizationService.PreviewLanguage(GameLanguageCodes.Korean,
                () => missionHeader.text = LocalizationService.Get("quest.mission_details"));
            Place(missionHeader.rectTransform, 108f, -200f, 80f, 26f, new Vector2(0f, 1f), new Vector2(0f, 1f));

            EnsureDivider(panel, "QuestMissionDivider", 192f, -212f, 610f);

            var body = StyleExisting(panel, "QuestDetailsBody", 16f, new Color(0.88f, 0.95f, 0.98f), TextAlignmentOptions.TopLeft, true);
            body.overflowMode = TextOverflowModes.Overflow;
            Place(body.rectTransform, 78f, -228f, 724f, 42f, new Vector2(0f, 1f), new Vector2(0f, 1f));
            var next = StyleExisting(panel, "QuestDetailsNextAction", 14f, new Color(0.65f, 0.88f, 0.95f), TextAlignmentOptions.TopLeft, true);
            Place(next.rectTransform, 78f, -270f, 724f, 22f, new Vector2(0f, 1f), new Vector2(0f, 1f));

            var thumbnail = EnsureThumbnail(panel, font);
            Place(thumbnail.GetComponent<RectTransform>(), 78f, -296f, 724f, ThumbnailHeight, new Vector2(0f, 1f), new Vector2(0f, 1f));
            HideThumbnailDots(panel);

            var rewardIcon = EnsureImage(panel, "QuestRewardIcon", QuestSprite("quest-icon-reward"));
            rewardIcon.preserveAspect = true;
            Place(rewardIcon.rectTransform, 78f, -536f, 24f, 24f, new Vector2(0f, 1f), new Vector2(0f, 1f));
            var rewardHeader = EnsureLabel(panel, "QuestRewardHeader", font);
            Style(rewardHeader, 17f, Color.white, TextAlignmentOptions.MidlineLeft, false);
            rewardHeader.fontStyle = FontStyles.Bold;
            LocalizationService.PreviewLanguage(GameLanguageCodes.Korean,
                () => rewardHeader.text = LocalizationService.Get("quest.reward_header"));
            Place(rewardHeader.rectTransform, 108f, -534f, 120f, 26f, new Vector2(0f, 1f), new Vector2(0f, 1f));

            EnsureDivider(panel, "QuestRewardDivider", 232f, -546f, 570f);

            var legacyReward = StyleExisting(panel, "QuestDetailsReward", 16f, Color.white, TextAlignmentOptions.MidlineLeft, false);
            Place(legacyReward.rectTransform, 78f, -564f, 400f, 28f, new Vector2(0f, 1f), new Vector2(0f, 1f));
            legacyReward.gameObject.SetActive(false);

            var row = EnsureRect(panel, "QuestRewardRow");
            Place(row, 78f, -564f, 724f, 72f, new Vector2(0f, 1f), new Vector2(0f, 1f));
            var copper = EnsureSlot(row, "RewardSlotCopper", font, "quest.reward_copper", SpriteAt(IconCopper), 0f);
            var iron = EnsureSlot(row, "RewardSlotIron", font, "quest.reward_iron", SpriteAt(IconIron), 330f);
            var lithium = EnsureSlot(row, "RewardSlotLithium", font, "quest.reward_lithium", SpriteAt(IconLithium), 0f);
            var gold = EnsureSlot(row, "RewardSlotGold", font, "quest.reward_gold", SpriteAt(IconGold), 330f);

            var index = StyleExisting(panel, "QuestDetailsIndex", 14f, new Color(0.7f, 0.9f, 0.93f), TextAlignmentOptions.Center, false);
            Place(index.rectTransform, 330f, -636f, 220f, 28f, new Vector2(0f, 1f), new Vector2(0f, 1f));
            index.gameObject.SetActive(false);

            var brand = EnsureLabel(panel, "QuestBrandText", font);
            Style(brand, 12f, new Color(0.3f, 0.65f, 0.75f, 0.7f), TextAlignmentOptions.MidlineRight, false);
            brand.text = "PROJECT SUB-TERRA";
            Place(brand.rectTransform, 550f, -654f, 252f, 20f, new Vector2(0f, 1f), new Vector2(0f, 1f));

            var close = EnsureButton(panel, "QuestDetailsCloseButton");
            ClearHit(close);
            ApplyDetailsCloseLayout(close.GetComponent<RectTransform>());
            HideLabel(close.transform);
            EnsureFade(close, "quest-close-button-active-off", "quest-close-button-active-on");
            Wire(close, view.OnDetailsDismissClicked);

            var prev = EnsureButton(panel, "QuestDetailsPrevButton");
            Place(prev.GetComponent<RectTransform>(), 18f, 12f, 64f, 258f, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f));
            ClearHit(prev);
            HideLabel(prev.transform);
            EnsureFade(prev, "quest-particular-button-active-off", "quest-particular-button-active-on");
            prev.transform.localScale = Vector3.one;
            Wire(prev, view.OnDetailsPrevClicked);

            var nextButton = EnsureButton(panel, "QuestDetailsNextButton");
            Place(nextButton.GetComponent<RectTransform>(), -18f, 12f, 64f, 258f, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f));
            ClearHit(nextButton);
            HideLabel(nextButton.transform);
            EnsureFade(nextButton, "quest-particular-button-active-off", "quest-particular-button-active-on");
            nextButton.transform.localScale = new Vector3(-1f, 1f, 1f);
            Wire(nextButton, view.OnDetailsNextClicked);

            close.transform.SetAsLastSibling();
            prev.transform.SetAsLastSibling();
            nextButton.transform.SetAsLastSibling();

            Assign(view, "detailsTitleText", title);
            Assign(view, "detailsBodyText", body);
            Assign(view, "detailsStatusIcon", statusIcon);
            Assign(view, "detailsStatusClearSprite", QuestSprite("quest-status-check"));
            Assign(view, "detailsStatusRingSprite", QuestSprite("quest-status-ring"));
            Assign(view, "detailsClearBadge", badge);
            Assign(view, "detailsProgressText", progress);
            Assign(view, "copperSlot", copper);
            Assign(view, "ironSlot", iron);
            Assign(view, "lithiumSlot", lithium);
            Assign(view, "goldSlot", gold);
            Assign(view, "thumbnailView", thumbnail.GetComponent<QuestThumbnailView>());
            badge.SetActive(false);
            panel.gameObject.SetActive(false);
            // 켜진 상태에서는 부모 HUD 캔버스에 중첩되어 Render Mode 대입이 무시된다.
            // 꺼진 뒤에 루트 캔버스가 되므로, 그때 Overlay로 저장해야 화면 밖에 남지 않는다.
            var canvas = panel.GetComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = UiLayerPriority.QuestPopup;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        }

        private static GameObject EnsureBadge(Transform parent, TMP_FontAsset font)
        {
            var rect = EnsureRect(parent, "QuestClearBadge");
            var image = rect.GetComponent<Image>();
            if (image == null)
            {
                image = rect.gameObject.AddComponent<Image>();
            }

            image.sprite = QuestSprite("quest-clear-badge");
            image.color = Color.white;
            image.type = Image.Type.Simple;
            image.raycastTarget = false;
            var label = EnsureLabel(rect, "Label", font);
            Style(label, 14f, Color.white, TextAlignmentOptions.Center, false);
            LocalizationService.PreviewLanguage(GameLanguageCodes.Korean,
                () => label.text = LocalizationService.Get("quest.cleared"));
            var labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            return rect.gameObject;
        }

        private static QuestRewardSlotView EnsureSlot(
            Transform row,
            string name,
            TMP_FontAsset font,
            string labelKey,
            Sprite icon,
            float x)
        {
            var rect = EnsureRect(row, name);
            Place(rect, x, 0f, 310f, 72f, new Vector2(0f, 1f), new Vector2(0f, 1f));
            var plate = EnsureImage(rect, "Plate", QuestSprite("quest-reward-plate"));
            plate.type = Image.Type.Sliced;
            Stretch(plate.rectTransform);
            var iconImage = EnsureImage(rect, "Icon", icon);
            iconImage.preserveAspect = true;
            Place(iconImage.rectTransform, 16f, -12f, 52f, 52f, new Vector2(0f, 1f), new Vector2(0f, 1f));
            var nameText = EnsureLabel(rect, "Name", font);
            Style(nameText, 15f, new Color(0.75f, 0.9f, 0.95f), TextAlignmentOptions.MidlineLeft, false);
            LocalizationService.PreviewLanguage(GameLanguageCodes.Korean,
                () => nameText.text = LocalizationService.Get(labelKey));
            Place(nameText.rectTransform, 78f, -12f, 210f, 24f, new Vector2(0f, 1f), new Vector2(0f, 1f));
            var amount = EnsureLabel(rect, "Amount", font);
            Style(amount, 24f, Color.white, TextAlignmentOptions.MidlineLeft, false);
            amount.fontStyle = FontStyles.Bold;
            amount.text = "0";
            Place(amount.rectTransform, 78f, -38f, 210f, 28f, new Vector2(0f, 1f), new Vector2(0f, 1f));
            var slot = rect.GetComponent<QuestRewardSlotView>();
            if (slot == null)
            {
                slot = rect.gameObject.AddComponent<QuestRewardSlotView>();
            }

            var serialized = new SerializedObject(slot);
            serialized.FindProperty("nameText").objectReferenceValue = nameText;
            serialized.FindProperty("amountText").objectReferenceValue = amount;
            serialized.FindProperty("mineralLabel").stringValue = nameText.text;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return slot;
        }

        private static GameObject EnsureThumbnail(Transform parent, TMP_FontAsset font)
        {
            var rect = EnsureRect(parent, "QuestThumbnail");
            var backdrop = EnsureImage(rect, "Backdrop", null);
            backdrop.color = new Color(0.02f, 0.05f, 0.08f, 0.95f);
            Stretch(backdrop.rectTransform);

            var frame = EnsureImage(rect, "Frame", QuestSprite("quest-thumbnail-frame"));
            frame.type = Image.Type.Sliced;
            Stretch(frame.rectTransform);

            var secondary = EnsureImage(rect, "Secondary", null);
            var primary = EnsureImage(rect, "Primary", null);
            var tertiary = EnsureImage(rect, "Tertiary", null);
            secondary.gameObject.SetActive(false);
            primary.gameObject.SetActive(false);
            tertiary.gameObject.SetActive(false);
            var placeholder = EnsureLabel(rect, "Placeholder", font);
            Style(placeholder, 16f, new Color(0.55f, 0.75f, 0.8f), TextAlignmentOptions.Center, false);
            LocalizationService.PreviewLanguage(GameLanguageCodes.Korean,
                () => placeholder.text = LocalizationService.Get("quest.thumbnail_preparing"));
            var placeholderRect = placeholder.rectTransform;
            placeholderRect.anchorMin = Vector2.zero;
            placeholderRect.anchorMax = Vector2.one;
            placeholderRect.offsetMin = Vector2.zero;
            placeholderRect.offsetMax = Vector2.zero;
            placeholder.gameObject.SetActive(false);
            var view = rect.GetComponent<QuestThumbnailView>();
            if (view == null)
            {
                view = rect.gameObject.AddComponent<QuestThumbnailView>();
            }

            var serialized = new SerializedObject(view);
            serialized.FindProperty("primaryImage").objectReferenceValue = primary;
            serialized.FindProperty("secondaryImage").objectReferenceValue = secondary;
            serialized.FindProperty("tertiaryImage").objectReferenceValue = tertiary;
            serialized.FindProperty("placeholderText").objectReferenceValue = placeholder;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PromptB1072QuestThumbnailBuilder.Configure(view);
            return rect.gameObject;
        }

        private static Image EnsureDivider(Transform parent, string name, float x, float y, float width)
        {
            var line = EnsureImage(parent, name, null);
            line.color = new Color(0f, 0.85f, 1f, 0.35f);
            Place(line.rectTransform, x, y, width, 1.5f, new Vector2(0f, 1f), new Vector2(0f, 1f));
            return line;
        }

        private static void HideThumbnailDots(Transform parent)
        {
            var dots = parent.Find("QuestThumbnailDots");
            if (dots == null)
            {
                dots = EnsureRect(parent, "QuestThumbnailDots");
            }

            dots.gameObject.SetActive(false);
        }

        private static void CenterOnFirstLines(RectTransform icon, RectTransform title, TMP_Text body)
        {
            var titleCenter = title.anchoredPosition.y - title.sizeDelta.y * 0.5f;
            var bodyCenter = body.rectTransform.anchoredPosition.y - body.fontSize * 0.55f;
            var mid = (titleCenter + bodyCenter) * 0.5f;
            icon.anchoredPosition = new Vector2(icon.anchoredPosition.x, mid + icon.sizeDelta.y * 0.5f);
            EditorUtility.SetDirty(icon);
        }

        private static QuestSpriteCrossfade EnsureFade(Button button, string off, string on)
        {
            var normal = EnsureImage(button.transform, "NormalImage", QuestSprite(off));
            var hover = EnsureImage(button.transform, "HoverImage", QuestSprite(on));
            Stretch(normal.rectTransform);
            Stretch(hover.rectTransform);
            normal.color = Color.white;
            normal.raycastTarget = true;
            hover.color = new Color(1f, 1f, 1f, 0f);
            hover.raycastTarget = false;
            normal.transform.SetAsFirstSibling();
            hover.transform.SetSiblingIndex(1);
            var fade = button.GetComponent<QuestSpriteCrossfade>();
            if (fade == null)
            {
                fade = button.gameObject.AddComponent<QuestSpriteCrossfade>();
            }

            var serialized = new SerializedObject(fade);
            serialized.FindProperty("normalImage").objectReferenceValue = normal;
            serialized.FindProperty("hoverImage").objectReferenceValue = hover;
            serialized.FindProperty("selectable").objectReferenceValue = button;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return fade;
        }

        private static Image ClearHit(Button button)
        {
            var hit = button.GetComponent<Image>();
            if (hit == null)
            {
                hit = button.gameObject.AddComponent<Image>();
            }

            hit.sprite = null;
            hit.type = Image.Type.Simple;
            hit.color = new Color(1f, 1f, 1f, 0f);
            hit.raycastTarget = true;
            var renderer = button.GetComponent<CanvasRenderer>();
            if (renderer != null)
            {
                renderer.cullTransparentMesh = false;
            }

            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            return hit;
        }

        private static void HideLabel(Transform button)
        {
            var label = button.Find("Label");
            if (label != null)
            {
                label.gameObject.SetActive(false);
            }
        }

        private static TMP_Text StyleExisting(
            Transform parent,
            string name,
            float size,
            Color color,
            TextAlignmentOptions alignment,
            bool wrap)
        {
            var text = Required(parent, name).GetComponent<TMP_Text>();
            Style(text, size, color, alignment, wrap);
            return text;
        }

        private static void Style(
            TMP_Text text,
            float size,
            Color color,
            TextAlignmentOptions alignment,
            bool wrap)
        {
            text.fontSize = size;
            text.enableAutoSizing = false;
            text.color = color;
            text.alignment = alignment;
            text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            text.overflowMode = TextOverflowModes.Overflow;
            EditorUtility.SetDirty(text);
        }

        private static TMP_Text EnsureLabel(Transform parent, string name, TMP_FontAsset font)
        {
            var rect = EnsureRect(parent, name);
            var text = rect.GetComponent<TextMeshProUGUI>();
            if (text == null)
            {
                text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            }

            text.font = font;
            EditorUtility.SetDirty(text);
            return text;
        }

        private static Image EnsureImage(Transform parent, string name, Sprite sprite)
        {
            var rect = EnsureRect(parent, name);
            var image = rect.GetComponent<Image>();
            if (image == null)
            {
                image = rect.gameObject.AddComponent<Image>();
            }

            image.sprite = sprite;
            image.color = Color.white;
            image.raycastTarget = false;
            image.type = Image.Type.Simple;
            EditorUtility.SetDirty(image);
            return image;
        }

        private static Button EnsureButton(Transform parent, string name)
        {
            var existing = parent.Find(name);
            GameObject go;
            if (existing == null)
            {
                go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(parent, false);
            }
            else
            {
                go = existing.gameObject;
                if (go.GetComponent<Image>() == null)
                {
                    go.AddComponent<Image>();
                }

                if (go.GetComponent<Button>() == null)
                {
                    go.AddComponent<Button>();
                }
            }

            go.layer = parent.gameObject.layer;
            EditorUtility.SetDirty(go);
            return go.GetComponent<Button>();
        }

        private static RectTransform EnsureRect(Transform parent, string name)
        {
            var existing = parent.Find(name);
            if (existing != null)
            {
                return (RectTransform)existing;
            }

            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.gameObject.layer = parent.gameObject.layer;
            EditorUtility.SetDirty(rect.gameObject);
            return rect;
        }

        private static Transform Required(Transform parent, string name)
        {
            var child = parent.Find(name);
            if (child == null)
            {
                throw new InvalidOperationException(parent.name + "에 " + name + "이 없습니다.");
            }

            return child;
        }

        private static void Place(
            RectTransform rect,
            float x,
            float y,
            float width,
            float height,
            Vector2 anchor,
            Vector2 pivot)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
            EditorUtility.SetDirty(rect);
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }

        private static void Wire(Button button, UnityEngine.Events.UnityAction action)
        {
            while (button.onClick.GetPersistentEventCount() > 0)
            {
                UnityEventTools.RemovePersistentListener(button.onClick, 0);
            }

            UnityEventTools.AddPersistentListener(button.onClick, action);
        }

        private static void Assign(UnityEngine.Object target, string field, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            if (property == null)
            {
                throw new InvalidOperationException(target.GetType().Name + "." + field + " 필드가 없습니다.");
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static TMP_FontAsset FontOf(Transform root)
        {
            var source = root.Find("ObjectiveTitle");
            if (source == null)
            {
                var button = root.Find("QuestSummaryButton");
                source = button != null ? button.Find("ObjectiveTitle") : null;
            }

            var text = source != null ? source.GetComponent<TMP_Text>() : null;
            if (text == null || text.font == null)
            {
                throw new InvalidOperationException("ObjectiveTitle 폰트가 없습니다.");
            }

            return text.font;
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

        private static void ImportSprites()
        {
            var folder = Path.Combine(Application.dataPath, "_Project/Art/UI/Gameplay/Quest");
            foreach (var file in Directory.GetFiles(folder, "*.png"))
            {
                var assetPath = Art + Path.GetFileName(file);
                AssetDatabase.ImportAsset(assetPath);
                var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = 2048;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                var border = SliceBorder(Path.GetFileName(file));
                if (border > 0f)
                {
                    settings.spriteBorder = new Vector4(border, border, border, border);
                }

                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
        }

        private static float SliceBorder(string fileName)
        {
            switch (fileName)
            {
                case "quest-thumbnail-frame.png":
                    return 14f;
                case "quest-status-plate.png":
                    return 18f;
                case "quest-reward-plate.png":
                    return 28f;
                case "quest-clear-badge.png":
                    return 20f;
                default:
                    return 0f;
            }
        }

        private static Transform Adopt(Transform parent, Transform previousParent, string name)
        {
            var here = parent.Find(name);
            if (here != null)
            {
                return here;
            }

            if (previousParent == null)
            {
                return null;
            }

            var there = previousParent.Find(name);
            if (there == null)
            {
                return null;
            }

            there.SetParent(parent, false);
            return there;
        }

        private static Sprite QuestSprite(string name)
        {
            return SpriteAt(Art + name + ".png");
        }

        private static Sprite SpriteAt(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                throw new InvalidOperationException("스프라이트가 없습니다: " + path);
            }

            return sprite;
        }

        private static readonly Color Cyan = new Color(0.45f, 0.95f, 1f, 1f);
    }
}
