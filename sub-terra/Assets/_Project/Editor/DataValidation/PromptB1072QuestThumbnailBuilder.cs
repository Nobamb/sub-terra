using System;
using SubTerra.App.Tutorial;
using SubTerra.App.UI.Tutorial;
using SubTerra.App.Core.Data;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SubTerra.App.Editor.DataValidation
{
    /// <summary>상세 퀘스트의 썸네일 참조만 갱신한다. 다른 UI 레이아웃은 저장하지 않는다.</summary>
    public static class PromptB1072QuestThumbnailBuilder
    {
        public const string Art = PromptB107QuestUiBuilder.Art + "Thumbnails/";

        public static string PathFor(string objectiveId) =>
            Art + objectiveId.Substring("demo.quest.".Length) + ".png";

        [MenuItem("SubTerra/UI/Apply Prompt-B 107-2 Quest Thumbnails")]
        public static void Apply()
        {
            ApplyToScene(true);
            ApplySurfaceReferences();
        }

        [MenuItem("SubTerra/UI/Refresh Quest Thumbnail References Only")]
        public static void ApplyReferences()
        {
            ApplyToScene(false);
            ApplySurfaceReferences();
        }

        public static void ApplySurfaceReferences()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            var panel = PrefabUtility.LoadPrefabContents(PromptB117SurfaceBaseBuilder.PrefabPath);
            try
            {
                var view = panel.GetComponentInChildren<QuestThumbnailView>(true);
                if (view == null) throw new InvalidOperationException("Surface QuestThumbnailView missing.");
                Configure(view);
                PrefabUtility.SaveAsPrefabAsset(panel, PromptB117SurfaceBaseBuilder.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(panel); }
        }

        private static void ApplyToScene(bool importTextures)
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            var scene = SceneManager.GetSceneByPath(PromptB107QuestUiBuilder.IntegrationScenePath);
            if (scene.IsValid() && scene.isLoaded && scene.isDirty)
                throw new InvalidOperationException("Integration 씬에 저장되지 않은 변경이 있습니다.");
            if (importTextures) Import();
            bool closeAfter = !scene.IsValid() || !scene.isLoaded;
            if (closeAfter)
                scene = EditorSceneManager.OpenScene(PromptB107QuestUiBuilder.IntegrationScenePath, OpenSceneMode.Additive);
            try
            {
                QuestThumbnailView target = null;
                foreach (var root in scene.GetRootGameObjects())
                {
                    var candidate = root.GetComponentInChildren<QuestThumbnailView>(true);
                    if (candidate != null) target = candidate;
                }
                if (target == null) throw new InvalidOperationException("QuestThumbnailView missing.");
                Configure(target);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Integration save failed.");
            }
            finally
            {
                if (closeAfter) EditorSceneManager.CloseScene(scene, true);
            }
        }

        public static void Configure(QuestThumbnailView view)
        {
            var serialized = new SerializedObject(view);
            var entries = serialized.FindProperty("entries");
            var ids = IdsWithThumbnail();
            entries.arraySize = ids.Count;
            for (int i = 0; i < ids.Count; i++)
            {
                var id = ids[i];
                // 건설 메뉴 아이콘은 투명 배경의 시설 그림이다. 상세창은 배경이 있는 전용 장면을 쓴다.
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PathFor(id));
                if (sprite == null) throw new InvalidOperationException("Thumbnail missing: " + id);
                var entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("objectiveId").stringValue = id;
                entry.FindPropertyRelative("primary").objectReferenceValue = sprite;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(view);
        }

        /// <summary>그림이 아직 없는 퀘스트(B-229 산소)는 등록하지 않아 '준비 중' 자리 표시가 나온다.</summary>
        public static System.Collections.Generic.List<string> IdsWithThumbnail()
        {
            var ids = new System.Collections.Generic.List<string>();
            foreach (var id in DemoObjectiveIds.Ordered)
                if (System.IO.File.Exists(PathFor(id))) ids.Add(id);
            return ids;
        }

        public static BuildingData FacilityFor(string objectiveId)
        {
            string name = objectiveId switch
            {
                DemoObjectiveIds.PlaceSupportInDanger => "Support",
                DemoObjectiveIds.PlaceLadder => "Ladder",
                DemoObjectiveIds.PlaceLightAtDepth => "Light",
                DemoObjectiveIds.StoreMineral => "Storage",
                DemoObjectiveIds.InstallOutpostCore => "OutpostCore",
                DemoObjectiveIds.ChargeNearOutpost => "Charger",
                DemoObjectiveIds.HealNearOutpost => "Clinic",
                DemoObjectiveIds.OxygenNearOutpost => "OxygenRefiller",
                DemoObjectiveIds.PurifyGasWithOutpost => "OutpostCore",
                DemoObjectiveIds.SellAtSettlement => "Settlement",
                DemoObjectiveIds.EmergencyEscapeReturn => "EmergencyEscapePortal",
                _ => null
            };
            return name == null ? null : AssetDatabase.LoadAssetAtPath<BuildingData>(
                "Assets/_Project/Data/Buildings/Building_" + name + (name == "EmergencyEscapePortal" ? ".asset" : "_Basic.asset"));
        }

        private static void Import()
        {
            foreach (var id in IdsWithThumbnail())
            {
                var path = PathFor(id);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.maxTextureSize = 2048;
                importer.filterMode = FilterMode.Bilinear;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
        }
    }
}
