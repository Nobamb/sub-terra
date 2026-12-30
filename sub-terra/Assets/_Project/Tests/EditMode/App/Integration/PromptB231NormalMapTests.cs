using NUnit.Framework;
using SubTerra.App.Editor.DataValidation;
using SubTerra.App.Integration;
using SubTerra.Gameplay.Hazards;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SubTerra.App.Tests.Integration
{
    /// <summary>B-231: 1차 대상 스프라이트의 노멀맵 연결, 임포트 설정, 둥근 모서리 셰이더 패스.</summary>
    public sealed class PromptB231NormalMapTests
    {
        [TestCaseSource(typeof(PromptB231NormalMapBuilder), nameof(PromptB231NormalMapBuilder.SourcePaths))]
        public void SpriteHasMatchingNormalMap(string sourcePath)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(sourcePath);
            Assert.That(sprite, Is.Not.Null);
            var secondary = new SecondarySpriteTexture[sprite.GetSecondaryTextureCount()];
            sprite.GetSecondaryTextures(secondary);
            var entry = System.Array.Find(secondary, t => t.name == PromptB231NormalMapBuilder.SecondaryTextureName);
            Assert.That(entry.texture, Is.Not.Null, "_NormalMap Secondary Texture");

            var normalPath = PromptB231NormalMapBuilder.NormalPathFor(sourcePath);
            Assert.That(AssetDatabase.GetAssetPath(entry.texture), Is.EqualTo(normalPath));
            Assert.That(entry.texture.width, Is.EqualTo(sprite.texture.width));
            Assert.That(entry.texture.height, Is.EqualTo(sprite.texture.height));

            var source = (TextureImporter)AssetImporter.GetAtPath(sourcePath);
            var normal = (TextureImporter)AssetImporter.GetAtPath(normalPath);
            Assert.That(normal.textureType, Is.EqualTo(TextureImporterType.NormalMap));
            Assert.That(normal.convertToNormalmap, Is.False);
            Assert.That(normal.maxTextureSize, Is.EqualTo(source.maxTextureSize));
            Assert.That(normal.textureCompression, Is.EqualTo(source.textureCompression));
        }

        [Test]
        public void RoundedCornerShaderRendersNormals()
        {
            // 이 패스가 없으면 노멀맵을 쓰는 광원이 전경 타일을 전혀 비추지 않는다.
            var shader = Resources.Load<Shader>("MineRoundedCorners");
            var lightMode = new ShaderTagId("LightMode");
            var modes = new System.Collections.Generic.List<string>();
            for (var i = 0; i < shader.passCount; i++) modes.Add(shader.FindPassTagValue(i, lightMode).name);

            Assert.That(modes, Is.EquivalentTo(new[] { "Universal2D", "NormalsRendering" }));
            Assert.That(ShaderUtil.ShaderHasError(shader), Is.False);
        }

        [Test]
        public void LightPrefabUsesTheSameUnpoweredLevelAsTheRules()
        {
            // 프리팹에 저장된 값이 코드 상수보다 우선하므로 둘이 어긋나면 실제 게임에서는 바뀌지 않는다.
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Gameplay/Power/LightFacility.prefab");
            var source = prefab.GetComponentInChildren<GasVisionClearanceSource>(true);
            var level = new SerializedObject(source).FindProperty("unpoweredLevel").floatValue;
            Assert.That(level, Is.EqualTo(GasVisualRules.LightUnpoweredLevel).Within(0.0001f));
        }

        [Test]
        public void DepthDarknessNumbersAreUnchanged()
        {
            Assert.That(DepthDarknessBlockVisual.StartDepth, Is.EqualTo(10));
            Assert.That(DepthDarknessBlockVisual.FullDepth, Is.EqualTo(30));
            Assert.That(DepthDarknessBlockVisual.StartScreenOpacity, Is.EqualTo(0.5f));
            Assert.That(DepthDarknessBlockVisual.FullScreenOpacity, Is.EqualTo(0.95f));
        }
    }
}
