#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using SubTerra.App.Core.Data;
using SubTerra.App.Integration;
using SubTerra.App.UI.Building;
using SubTerra.App.UI.Guide;
using SubTerra.App.UI.Outpost;
using SubTerra.Gameplay.Building;
using SubTerra.Shared;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SubTerra.App.Editor.DataValidation
{
    /// <summary>prompt-B 229 산소보충기 데이터·프리팹·건설 메뉴·시설 팝업·가이드 그림·Integration 배선을 한정 갱신한다.</summary>
    public static class PromptB229OxygenRefillerBuilder
    {
        public const string PrefabPath = PromptB49FacilityVisualBuilder.OxygenRefillerPrefabPath;
        public const string DataPath = "Assets/_Project/Data/Buildings/Building_OxygenRefiller_Basic.asset";
        public const string PlacementPath = "Assets/_Project/Data/Buildings/Placement/oxygen_refiller_basicPlacement.asset";
        public const string ArtworkPath = "Assets/_Project/Art/Facilities/MVP/oxygen_refiller_basic_v1.png";
        public const string MistSheetPath = "Assets/_Project/Resources/Facilities/OxygenRefillerMistSheet.png";

        private const string CatalogPath = "Assets/_Project/Data/Catalog/GameDataCatalog.asset";
        private const string OutpostPanelPath = "Assets/_Project/Prefabs/UI/OutpostPanel.prefab";
        private const string GuideSkinPath = "Assets/_Project/Resources/UI/GameGuideSkin.asset";
        private const string GuideKey = "fac.oxygen_refiller";
        private const string Id = DataIds.Buildings.OxygenRefillerBasic;
        private const string PreviousId = DataIds.Buildings.ClinicBasic;

        [MenuItem("SubTerra/UI/Build Prompt-B 229 Oxygen Refiller")]
        public static void BuildFromMenu()
        {
            Debug.Log("[SubTerra] " + Build());
        }

        public static string Build()
        {
            if (EditorApplication.isPlaying)
            {
                throw new InvalidOperationException("Stop Play Mode first.");
            }

            ImportSprite(ArtworkPath, TextureImporterCompression.Uncompressed);
            ImportSprite(MistSheetPath, TextureImporterCompression.CompressedHQ);
            var data = BuildData(BuildPrefab());
            var placement = BuildPlacement(data);
            RegisterCatalog(data);
            UpdateBuildingMenu(data.Icon);
            UpdateServicePopup();
            RegisterGuideSprite(data.Icon);
            // 이 빌더가 만든 에셋만 저장한다(다른 dirty 에셋을 끌어들이지 않는다).
            foreach (var path in new[] { DataPath, PlacementPath, CatalogPath, GuideSkinPath })
            {
                AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadMainAssetAtPath(path));
            }

            WireIntegrationScene(placement);
            return "Prompt-B 229 oxygen refiller data, menu, popup, guide sprite and Integration wiring ready.";
        }

        private static void ImportSprite(string path, TextureImporterCompression compression)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException("Missing texture: " + path);
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 2048;
            importer.textureCompression = compression;
            importer.SaveAndReimport();
        }

        // 보건소 프리팹과 같은 구성(전력 노드·시설·배치 인스턴스)을 복사하고 그림만 바꾼다.
        private static GameObject BuildPrefab()
        {
            var root = PrefabUtility.LoadPrefabContents(PromptB49FacilityVisualBuilder.ClinicPrefabPath);
            try
            {
                root.name = "OxygenRefillerFacility";
                PromptB49FacilityVisualBuilder.ApplyVisual(root, FacilityVisualKind.OxygenRefiller, keepPoweredVisual: true);
                return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static BuildingData BuildData(GameObject prefab)
        {
            var data = AssetDatabase.LoadAssetAtPath<BuildingData>(DataPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<BuildingData>();
                AssetDatabase.CreateAsset(data, DataPath);
            }

            data.EditorSet(
                Id,
                ItemDisplayNames.Building(Id),
                "전력망에 연결되면 플레이어 산소를 최대치까지 보충합니다.",
                prefab,
                PromptB49FacilityVisualBuilder.GetArtworkSprite(FacilityVisualKind.OxygenRefiller),
                3,
                new List<ItemCostEntry> { new ItemCostEntry(DataIds.Minerals.Copper, 3) });
            EditorUtility.SetDirty(data);
            return data;
        }

        private static BuildingPlacementDefinition BuildPlacement(BuildingData data)
        {
            var placement = AssetDatabase.LoadAssetAtPath<BuildingPlacementDefinition>(PlacementPath);
            if (placement == null)
            {
                placement = ScriptableObject.CreateInstance<BuildingPlacementDefinition>();
                AssetDatabase.CreateAsset(placement, PlacementPath);
            }

            placement.EditorSet(data.Id, data.RuntimePrefab, new Vector2Int(2, 2), true);
            placement.EditorSetCosts(new ItemCostDto(DataIds.Minerals.Copper, 3));
            EditorUtility.SetDirty(placement);
            return placement;
        }

        private static void RegisterCatalog(BuildingData data)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<GameDataCatalog>(CatalogPath);
            var serialized = new SerializedObject(catalog);
            var buildings = serialized.FindProperty("buildings");
            var after = -1;
            for (var i = buildings.arraySize - 1; i >= 0; i--)
            {
                var current = buildings.GetArrayElementAtIndex(i).objectReferenceValue as BuildingData;
                if (current == null) continue;
                if (current.Id == Id) return;
                if (current.Id == PreviousId) after = i;
            }

            if (after < 0) throw new InvalidOperationException("Clinic is missing from the catalog.");
            buildings.InsertArrayElementAtIndex(after + 1);
            buildings.GetArrayElementAtIndex(after + 1).objectReferenceValue = data;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
        }

        /// <summary>보건소 레일 버튼·목록 칸·이름표를 복제해 바로 다음에 넣고, 아래 칸과 레일 높이만 한 칸 늘린다.</summary>
        private static void UpdateBuildingMenu(Sprite icon)
        {
            const string path = PromptB188BuildingModeBuilder.BuildingMenuPrefabPath;
            var root = PrefabUtility.LoadPrefabContents(path);
            GameObject environment = null;
            try
            {
                // 루트 Canvas의 RectTransform이 화면 크기로 끌려가지 않게 임시 Canvas 아래에서 고친다(B-191과 같은 방법).
                environment = new GameObject("B229CanvasEnvironment", typeof(RectTransform), typeof(Canvas));
                EditorSceneManager.MoveGameObjectToScene(environment, root.scene);
                root.transform.SetParent(environment.transform, false);

                var view = root.GetComponent<BuildingMenuView>();
                var binder = root.GetComponent<BuildingMenuBinder>();
                var serialized = new SerializedObject(view);
                var entries = serialized.FindProperty("entries");
                if (FindChild(root.transform, "Select_" + Id) == null)
                {
                    var index = IndexOfEntry(entries, PreviousId);
                    if (index < 0) throw new InvalidOperationException("Clinic rail button is missing.");
                    var button = CloneAfter(FindChild(root.transform, "Select_" + PreviousId), "Select_" + Id);
                    var row = CloneAfter(FindChild(root.transform, "Row_" + PreviousId), "Row_" + Id);
                    var tag = CloneAfter(FindChild(root.transform, "RailHoverHologram_" + PreviousId), "RailHoverHologram_" + Id);
                    foreach (var clone in new[] { button, row })
                    {
                        clone.GetComponent<BuildingMenuEntryButton>().EditorSet(Id, binder);
                        clone.Find("Icon").GetComponent<Image>().sprite = icon;
                    }

                    Insert(entries, index + 1, button.GetComponent<BuildingMenuEntryVisual>());
                    Insert(serialized.FindProperty("catalogRows"), index + 1, row.GetComponent<BuildingMenuCatalogRowView>());
                    Insert(serialized.FindProperty("railHolograms"), index + 1, tag.GetComponent<BuildingRailHologram>());
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }

                LayoutRail(root.transform, entries, serialized.FindProperty("catalogRows"));
                root.transform.SetParent(null, false);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                if (root.transform.parent != null) root.transform.SetParent(null, false);
                if (environment != null) UnityEngine.Object.DestroyImmediate(environment);
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void LayoutRail(Transform root, SerializedProperty entries, SerializedProperty rows)
        {
            for (var i = 0; i < entries.arraySize; i++)
            {
                var entry = (Component)entries.GetArrayElementAtIndex(i).objectReferenceValue;
                SetY(entry.transform, PromptB188BuildingModeBuilder.IconY(i));
                var row = (Component)rows.GetArrayElementAtIndex(i).objectReferenceValue;
                SetY(row.transform, -i * (PromptB188BuildingModeBuilder.RowHeight + PromptB188BuildingModeBuilder.RowSpacing));
            }

            const float padding = PromptB188BuildingModeBuilder.Padding;
            const float expandHeight = PromptB188BuildingModeBuilder.ExpandHeight;
            var height = PromptB188BuildingModeBuilder.RailHeight(entries.arraySize);
            var rail = (RectTransform)FindChild(root, "Rail");
            rail.sizeDelta = new Vector2(rail.sizeDelta.x, height);
            SetY(rail.Find("RailDivider"), -(height - padding - expandHeight - padding - 2f));
            SetY(rail.Find("ExpandButton"), -(height - padding - expandHeight));
        }

        private static void SetY(Transform target, float y)
        {
            var rect = (RectTransform)target;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
        }

        private static Transform CloneAfter(Transform source, string name)
        {
            if (source == null) throw new InvalidOperationException("Missing clinic UI source for " + name);
            var clone = UnityEngine.Object.Instantiate(source.gameObject, source.parent, false);
            clone.name = name;
            clone.transform.SetSiblingIndex(source.GetSiblingIndex() + 1);
            return clone.transform;
        }

        private static int IndexOfEntry(SerializedProperty entries, string buildingId)
        {
            for (var i = 0; i < entries.arraySize; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i).objectReferenceValue as BuildingMenuEntryVisual;
                if (entry != null && entry.BuildingId == buildingId) return i;
            }

            return -1;
        }

        private static void Insert(SerializedProperty array, int index, UnityEngine.Object value)
        {
            if (value == null) throw new InvalidOperationException("Missing component for " + array.name);
            array.InsertArrayElementAtIndex(index);
            array.GetArrayElementAtIndex(index).objectReferenceValue = value;
        }

        private static void UpdateServicePopup()
        {
            var root = PrefabUtility.LoadPrefabContents(OutpostPanelPath);
            try
            {
                var popup = root.GetComponentInChildren<FacilityServicePopupView>(true);
                if (popup == null) throw new InvalidOperationException("FacilityServicePopupView is missing.");
                var serialized = new SerializedObject(popup);
                serialized.FindProperty("oxygenSprite").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Sprite>(FacilityServicePopupBuilder.OxygenPath);
                serialized.FindProperty("oxygenFillSprite").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Sprite>(FacilityServicePopupBuilder.OxygenFillPath);
                if (serialized.ApplyModifiedPropertiesWithoutUndo())
                {
                    PrefabUtility.SaveAsPrefabAsset(root, OutpostPanelPath);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void RegisterGuideSprite(Sprite sprite)
        {
            var skin = AssetDatabase.LoadAssetAtPath<GameGuideSkin>(GuideSkinPath);
            if (skin == null) throw new InvalidOperationException("GameGuideSkin is missing.");
            skin.sprites.RemoveAll(entry => entry.key == GuideKey);
            var clinic = skin.sprites.FindIndex(entry => entry.key == "fac.clinic");
            skin.sprites.Insert(clinic + 1, new GuideSpriteEntry { key = GuideKey, sprite = sprite });
            skin.ResetLookup();
            EditorUtility.SetDirty(skin);
        }

        private static void WireIntegrationScene(BuildingPlacementDefinition definition)
        {
            const string path = PromptB86ClinicBuilder.IntegrationScenePath;
            var scene = SceneManager.GetSceneByPath(path);
            var wasLoaded = scene.IsValid() && scene.isLoaded;
            if (wasLoaded && scene.isDirty) throw new InvalidOperationException("Integration 씬에 저장되지 않은 변경이 있습니다.");
            if (!wasLoaded) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var placement = FindInScene<BuildingPlacementSystem>(scene);
                var bridge = FindInScene<GameplayBuildingPlacementBridge>(scene);
                if (placement == null || bridge == null)
                {
                    throw new InvalidOperationException("Integration BuildingPlacementSystem/Bridge is missing.");
                }

                var changed = false;
                var placementObject = new SerializedObject(placement);
                var definitions = placementObject.FindProperty("restoreDefinitions");
                if (!Enumerable.Range(0, definitions.arraySize)
                        .Any(i => definitions.GetArrayElementAtIndex(i).objectReferenceValue == definition))
                {
                    definitions.InsertArrayElementAtIndex(definitions.arraySize);
                    definitions.GetArrayElementAtIndex(definitions.arraySize - 1).objectReferenceValue = definition;
                    placementObject.ApplyModifiedPropertiesWithoutUndo();
                    changed = true;
                }

                var bridgeObject = new SerializedObject(bridge);
                var bindings = bridgeObject.FindProperty("bindings");
                if (!Enumerable.Range(0, bindings.arraySize)
                        .Any(i => bindings.GetArrayElementAtIndex(i).FindPropertyRelative("buildingId").stringValue == Id))
                {
                    bindings.InsertArrayElementAtIndex(bindings.arraySize);
                    var added = bindings.GetArrayElementAtIndex(bindings.arraySize - 1);
                    added.FindPropertyRelative("buildingId").stringValue = Id;
                    added.FindPropertyRelative("definition").objectReferenceValue = definition;
                    bridgeObject.ApplyModifiedPropertiesWithoutUndo();
                    changed = true;
                }

                if (changed)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }
            finally
            {
                if (!wasLoaded) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static Transform FindChild(Transform root, string name)
        {
            return root.GetComponentsInChildren<Transform>(true).FirstOrDefault(child => child.name == name);
        }

        private static T FindInScene<T>(Scene scene) where T : Component
        {
            return scene.GetRootGameObjects()
                .Select(go => go.GetComponentInChildren<T>(true))
                .FirstOrDefault(component => component != null);
        }
    }
}
#endif
