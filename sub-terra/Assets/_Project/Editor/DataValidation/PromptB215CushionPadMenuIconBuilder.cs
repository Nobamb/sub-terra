using System.Collections.Generic;
using System.IO;
using SubTerra.App.Core.Data;
using UnityEditor;
using UnityEngine;

namespace SubTerra.App.Editor.DataValidation
{
    /// <summary>
    /// B-215 건설 창 완충판 미리보기: 월드의 낮은(최소 높이) 완충판 모습을 한 장으로 합성해
    /// cushion_pad_menu.png를 만들고, 피벗 중앙 + Full Rect로 가져온 뒤 Building_Support_Basic.icon에 연결한다.
    /// 월드 그림(cushion_pad_top/post)과 support_pillar_mine.png(가이드 스킨이 사용)는 읽기만 한다.
    /// 명시한 경로만 건드리며 프리팹·씬은 저장하지 않는다.
    /// </summary>
    public static class PromptB215CushionPadMenuIconBuilder
    {
        public const string IconFileName = "cushion_pad_menu.png";
        public const string IconPath = "Assets/_Project/Art/Facilities/MVP/" + IconFileName;
        public const string TopArtPath = PromptB199CushionPadBuilder.TopArtPath;
        public const string PostArtPath = PromptB199CushionPadBuilder.PostArtPath;
        public const float PixelsPerUnit = 256f;

        // 월드 최소 높이 프리팹(SupportPillar)을 256px/유닛으로 찍은 기준 화면에 맞춘 배치다(위쪽이 0행).
        // 윗면은 그대로 두고, 그 아래 기둥은 위/아래 끝 장식 중 아래쪽 59행만 보이며 윗면 밑으로 5행 겹친다.
        public const int CapWidth = 256;
        public const int CapHeight = 150;
        public const int PostWidth = 100;
        public const int PostHeight = 142;
        public const int PostVisibleRows = 59;
        public const int PostOverlapRows = 5;
        // 윗면 스프라이트 맨 위 3행은 투명이다. 불투명 영역 기준으로 사방 여백을 같게 둔다.
        public const int CapTransparentTopRows = 3;
        public const int Margin = 36;

        public const int CanvasWidth = 320;
        public const int CanvasHeight =
            Margin + (CapHeight - CapTransparentTopRows) + (PostVisibleRows - PostOverlapRows) + Margin;

        [MenuItem("SubTerra/MVP2/Build B-215 Cushion Pad Menu Icon")]
        public static void BuildFromMenu() => Debug.Log("[SubTerra] " + Build());

        public static string Build()
        {
            var top = ReadPixels(TopArtPath, CapWidth, CapHeight);
            var post = ReadPixels(PostArtPath, PostWidth, PostHeight);
            var pixels = Compose(top, post);

            var texture = new Texture2D(CanvasWidth, CanvasHeight, TextureFormat.RGBA32, false);
            try
            {
                texture.SetPixels32(FlipRows(pixels, CanvasWidth, CanvasHeight));
                texture.Apply();
                var bytes = texture.EncodeToPNG();
                if (!File.Exists(IconPath) || !BytesEqual(File.ReadAllBytes(IconPath), bytes))
                    File.WriteAllBytes(IconPath, bytes);
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }

            AssetDatabase.ImportAsset(IconPath, ImportAssetOptions.ForceSynchronousImport);
            ConfigureImporter();
            var icon = AssetDatabase.LoadAssetAtPath<Sprite>(IconPath);
            if (icon == null) throw new System.InvalidOperationException("Cushion pad menu icon could not be imported.");

            WireData(icon);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return "B-215 cushion pad menu icon " + CanvasWidth + "x" + CanvasHeight
                + " wired to " + PhaseFSupportBuilder.SupportDataPath;
        }

        /// <summary>위쪽이 0행인 RGBA 배열 두 장(윗면·기둥)을 월드 모습대로 한 장에 합성한다.</summary>
        public static Color32[] Compose(Color32[] top, Color32[] post)
        {
            var canvas = new Color32[CanvasWidth * CanvasHeight];
            int capX = (CanvasWidth - CapWidth) / 2;
            int capY = Margin - CapTransparentTopRows;
            int postX = (CanvasWidth - PostWidth) / 2;
            int postY = capY + CapHeight - PostOverlapRows;
            int postSourceTop = PostHeight - PostVisibleRows;

            for (int y = 0; y < PostVisibleRows; y++)
            {
                for (int x = 0; x < PostWidth; x++)
                    Blend(canvas, postX + x, postY + y, post[(postSourceTop + y) * PostWidth + x]);
            }

            for (int y = 0; y < CapHeight; y++)
            {
                for (int x = 0; x < CapWidth; x++)
                    Blend(canvas, capX + x, capY + y, top[y * CapWidth + x]);
            }

            return canvas;
        }

        /// <summary>알파가 있는 픽셀을 감싸는 경계(위쪽이 0행). 없으면 빈 사각형.</summary>
        public static RectInt OpaqueBounds(Color32[] pixels, int width, int height)
        {
            int minX = width, minY = height, maxX = -1, maxY = -1;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (pixels[y * width + x].a == 0) continue;
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }

            return maxX < 0 ? new RectInt(0, 0, 0, 0) : new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }

        private static void Blend(Color32[] canvas, int x, int y, Color32 src)
        {
            if (src.a == 0) return;
            int index = y * CanvasWidth + x;
            var dst = canvas[index];
            float sa = src.a / 255f;
            float da = dst.a / 255f;
            float outA = sa + da * (1f - sa);
            if (outA <= 0f) return;
            float inv = 1f - sa;
            canvas[index] = new Color32(
                (byte)Mathf.Round((src.r * sa + dst.r * da * inv) / outA),
                (byte)Mathf.Round((src.g * sa + dst.g * da * inv) / outA),
                (byte)Mathf.Round((src.b * sa + dst.b * da * inv) / outA),
                (byte)Mathf.Round(outA * 255f));
        }

        private static Color32[] ReadPixels(string path, int width, int height)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                texture.LoadImage(File.ReadAllBytes(path));
                if (texture.width != width || texture.height != height)
                    throw new System.InvalidOperationException(
                        path + " size changed: " + texture.width + "x" + texture.height);
                return FlipRows(texture.GetPixels32(), width, height);
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        // 텍스처는 아래쪽이 0행, 이 파일의 합성은 위쪽이 0행이라 읽고 쓸 때 행을 뒤집는다.
        private static Color32[] FlipRows(Color32[] source, int width, int height)
        {
            var result = new Color32[source.Length];
            for (int y = 0; y < height; y++)
                System.Array.Copy(source, y * width, result, (height - 1 - y) * width, width);
            return result;
        }

        private static bool BytesEqual(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
                if (a[i] != b[i]) return false;
            return true;
        }

        private static void ConfigureImporter()
        {
            var importer = AssetImporter.GetAtPath(IconPath) as TextureImporter;
            if (importer == null) throw new System.InvalidOperationException("Not a texture: " + IconPath);

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            bool changed = importer.textureType != TextureImporterType.Sprite
                || settings.spriteMode != (int)SpriteImportMode.Single
                || !Mathf.Approximately(settings.spritePixelsPerUnit, PixelsPerUnit)
                || settings.spriteMeshType != SpriteMeshType.FullRect
                || settings.spriteAlignment != (int)SpriteAlignment.Center
                || importer.mipmapEnabled
                || !importer.alphaIsTransparency;
            if (!changed) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spritePivot = new Vector2(0.5f, 0.5f);
            settings.spriteExtrude = 1;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        private static void WireData(Sprite icon)
        {
            var data = AssetDatabase.LoadAssetAtPath<BuildingData>(PhaseFSupportBuilder.SupportDataPath);
            if (data == null) throw new System.InvalidOperationException("Missing " + PhaseFSupportBuilder.SupportDataPath);
            // 아이디·프리팹·전력·비용은 그대로, 설명과 아이콘만 바꾼다.
            data.EditorSet(
                data.Id,
                data.DisplayName,
                PromptB199CushionPadBuilder.Description,
                data.RuntimePrefab,
                icon,
                data.PowerDraw,
                new List<ItemCostEntry>(data.BuildCosts));
            EditorUtility.SetDirty(data);
        }
    }
}
