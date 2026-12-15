using System;
using System.Linq;
using SubTerra.App.UI.MainMenu;
using SubTerra.App.UI.SurfaceBase;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SubTerra.App.Editor.DataValidation
{
    public static class SharedSettingsPanelPrefabBuilder
    {
        public const string PrefabPath = "Assets/_Project/Prefabs/UI/SharedSettingsPanel.prefab";

        [MenuItem("SubTerra/UI/Migrate to Shared Settings Panel")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play Mode before migrating settings panels.");

            var scene = SceneManager.GetSceneByPath(PromptB104SettingsMenuBuilder.ScenePath);
            if (scene.isLoaded && scene.isDirty)
                throw new InvalidOperationException("Save existing Integration scene edits before migrating settings panels.");

            var shared = LoadOrCreatePrefab();
            MigratePrefab<MainMenuView>(PromptB104SettingsMenuBuilder.MainPrefab, shared);
            MigratePrefab<SurfaceBaseView>(PromptB104SettingsMenuBuilder.SurfacePrefab, shared);

            var opened = !scene.isLoaded;
            if (opened)
                scene = EditorSceneManager.OpenScene(PromptB104SettingsMenuBuilder.ScenePath, OpenSceneMode.Additive);
            try
            {
                var underground = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<SurfaceBaseView>(true))
                    .Single(view => view.name == "UndergroundSettings");
                if (ConvertPanel(underground, shared) && !EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException("Could not save the Integration scene.");
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static GameObject LoadOrCreatePrefab()
        {
            var shared = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (shared != null) return shared;

            var title = PrefabUtility.LoadPrefabContents(PromptB104SettingsMenuBuilder.MainPrefab);
            try
            {
                shared = PrefabUtility.SaveAsPrefabAsset(PanelOf(title.GetComponent<MainMenuView>()), PrefabPath);
                if (shared == null)
                    throw new InvalidOperationException("Could not save the shared settings panel.");

                return shared;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(title);
            }
        }

        private static void MigratePrefab<TView>(string path, GameObject shared) where TView : Component
        {
            var contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (ConvertPanel(contents.GetComponent<TView>(), shared)
                    && PrefabUtility.SaveAsPrefabAsset(contents, path) == null)
                    throw new InvalidOperationException("Could not save " + path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static bool ConvertPanel(Component view, GameObject shared)
        {
            var panel = PanelOf(view);
            if (PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(panel) == PrefabPath)
                return false;

            var bindings = CapturePanelBindings(view, panel);
            var settings = new ConvertToPrefabInstanceSettings
            {
                objectMatchMode = ObjectMatchMode.ByHierarchy,
                recordPropertyOverridesOfMatches = true,
                changeRootNameToAssetName = false,
                componentsNotMatchedBecomesOverride = true,
                gameObjectsNotMatchedBecomesOverride = true,
            };
            PrefabUtility.ConvertToPrefabInstance(panel, shared, settings, InteractionMode.AutomatedAction);

            var linkedPanel = PanelOf(view);
            if (PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(linkedPanel) != PrefabPath
                || !bindings.SequenceEqual(CapturePanelBindings(view, linkedPanel)))
                throw new InvalidOperationException("The settings panel or its view bindings changed on " + view.name);

            return true;
        }

        private static GameObject PanelOf(Component view)
        {
            var panel = new SerializedObject(view).FindProperty("settingsRoot").objectReferenceValue as GameObject;
            return panel != null ? panel : throw new InvalidOperationException("Settings panel missing on " + view.name);
        }

        private static string[] CapturePanelBindings(Component view, GameObject panel)
        {
            var serializedView = new SerializedObject(view);
            var property = serializedView.GetIterator();
            var bindings = new System.Collections.Generic.List<string>();
            for (var hasProperty = property.Next(true); hasProperty; hasProperty = property.Next(false))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference) continue;

                var target = property.objectReferenceValue;
                var transform = target is Component component ? component.transform : (target as GameObject)?.transform;
                if (transform == null || (transform != panel.transform && !transform.IsChildOf(panel.transform))) continue;

                bindings.Add(property.propertyPath + "=" + target.GetType().FullName + "/"
                    + AnimationUtility.CalculateTransformPath(transform, panel.transform));
            }
            return bindings.ToArray();
        }
    }
}
