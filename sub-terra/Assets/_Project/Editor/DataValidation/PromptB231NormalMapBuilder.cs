using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace SubTerra.App.Editor.DataValidation
{
    /// <summary>
    /// B-231: tools/normal-maps/generate_normal_maps.py가 만든 노멀맵의 임포트 설정을 원본과 맞추고
    /// 원본 스프라이트의 Secondary Texture(_NormalMap)로 연결한다. 아래 목록의 경로만 건드린다.
    /// </summary>
    public static class PromptB231NormalMapBuilder
    {
        public const string SecondaryTextureName = "_NormalMap";
        private const string Art = "Assets/_Project/Art/";

        public static readonly string[] SourcePaths =
        {
            Art + "Tiles/Ground/ground_normal_01.png",
            Art + "Tiles/Ground/ground_normal_gold_01.png",
            Art + "Tiles/Ground/ground_gas_01.png",
            Art + "Tiles/Ground/ground_gas_gold_01.png",
            Art + "Tiles/Ore/ore_copper_01.png",
            Art + "Tiles/Ore/ore_copper_gold_01.png",
            Art + "Tiles/Ore/ore_iron_01.png",
            Art + "Tiles/Ore/ore_iron_gold_01.png",
            Art + "Tiles/Ore/ore_lithium_01.png",
            Art + "Tiles/Ore/ore_lithium_gold_01.png",
            Art + "Facilities/MVP/light_basic_cartoon_v3.png"
        };

        public static string NormalPathFor(string sourcePath) =>
            Art + "NormalMaps/" + System.IO.Path.GetFileNameWithoutExtension(sourcePath) + "_n.png";

        [MenuItem("SubTerra/MVP2/B-231 Apply Normal Maps")]
        public static void ApplyAll() => Apply(SourcePaths);

        public static int Apply(IEnumerable<string> sourcePaths)
        {
            var linked = 0;
            foreach (var sourcePath in sourcePaths)
            {
                var normalPath = NormalPathFor(sourcePath);
                AssetDatabase.ImportAsset(normalPath);
                var source = AssetImporter.GetAtPath(sourcePath) as TextureImporter;
                var normal = AssetImporter.GetAtPath(normalPath) as TextureImporter;
                if (source == null || normal == null)
                {
                    Debug.LogError("[B-231] 원본 또는 노멀맵이 없습니다: " + sourcePath);
                    continue;
                }

                MatchImportSettings(source, normal);
                if (Link(source, AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath))) linked++;
            }

            Debug.Log("[B-231] 노멀맵 연결: " + linked + "개 변경");
            return linked;
        }

        private static void MatchImportSettings(TextureImporter source, TextureImporter normal)
        {
            normal.textureType = TextureImporterType.NormalMap;
            normal.convertToNormalmap = false;
            normal.mipmapEnabled = source.mipmapEnabled;
            normal.npotScale = TextureImporterNPOTScale.None;
            normal.filterMode = source.filterMode;
            normal.wrapMode = TextureWrapMode.Clamp;
            normal.maxTextureSize = source.maxTextureSize;
            normal.textureCompression = source.textureCompression;
            normal.SaveAndReimport();
        }

        private static bool Link(TextureImporter source, Texture2D normalMap)
        {
            var factories = new SpriteDataProviderFactories();
            factories.Init();
            var provider = factories.GetSpriteEditorDataProviderFromObject(source);
            provider.InitSpriteEditorDataProvider();
            var secondary = provider.GetDataProvider<ISecondaryTextureDataProvider>();
            var textures = (secondary.textures ?? new SecondarySpriteTexture[0]).ToList();
            var index = textures.FindIndex(t => t.name == SecondaryTextureName);
            if (index >= 0 && textures[index].texture == normalMap) return false;
            var entry = new SecondarySpriteTexture { name = SecondaryTextureName, texture = normalMap };
            if (index >= 0) textures[index] = entry;
            else textures.Add(entry);
            secondary.textures = textures.ToArray();
            provider.Apply();
            source.SaveAndReimport();
            return true;
        }
    }
}
