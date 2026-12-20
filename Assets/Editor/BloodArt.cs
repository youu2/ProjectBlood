using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ProjectBlood
{
    public static class BloodArt
    {
        public static void Inspect() => Process(false);
        public static void Import() => Process(true);

        private static void Process(bool import)
        {
            string source = Environment.GetEnvironmentVariable("PB_SOURCE");
            string reference = Environment.GetEnvironmentVariable("PB_REFERENCE");
            if (string.IsNullOrEmpty(source) || !source.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                || string.IsNullOrEmpty(reference) || !reference.StartsWith("Assets/Art/") || reference.Contains(".."))
                throw new ArgumentException("需要 PNG 草图和 Assets/Art 下的参考图");
            var sample = AssetImporter.GetAtPath(reference) as TextureImporter;
            if (!sample || sample.textureType != TextureImporterType.Sprite || sample.spriteImportMode != SpriteImportMode.Single)
                throw new ArgumentException("参考图必须为单张 Sprite");
            sample.GetSourceTextureWidthAndHeight(out int width, out int height);
            var bytes = File.ReadAllBytes(source);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (bytes.Length < 8 || BitConverter.ToString(bytes, 0, 8) != "89-50-4E-47-0D-0A-1A-0A"
                    || !texture.LoadImage(bytes) || texture.width != width || texture.height != height)
                    throw new InvalidDataException($"必须为 {width}x{height} PNG");
                int clear = 0, opaque = 0, soft = 0;
                foreach (var pixel in texture.GetPixels32())
                    if (pixel.a == 0) clear++;
                    else if (pixel.a == 255) opaque++;
                    else soft++;
                if (clear == 0 || opaque == 0) throw new InvalidDataException("需同时包含透明背景和不透明像素");
                Debug.Log($"[PB] INSPECTED {width}x{height} PPU={sample.spritePixelsPerUnit} soft={soft}");
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
            if (!import) return;

            string path = "Assets/Art/Sprites/" + Path.GetFileName(source);
            if (File.Exists(path) || File.Exists(path + ".meta")) throw new IOException("目标已存在 " + path);
            using (var file = File.Open(path, FileMode.CreateNew, FileAccess.Write)) file.Write(bytes, 0, bytes.Length);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var target = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = new TextureImporterSettings();
            sample.ReadTextureSettings(settings);
            settings.filterMode = FilterMode.Point;
            settings.mipmapEnabled = false;
            settings.alphaIsTransparency = true;
            target.SetTextureSettings(settings);
            target.textureCompression = TextureImporterCompression.Uncompressed;
            target.SaveAndReimport();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (!sprite || sprite.pixelsPerUnit != sample.spritePixelsPerUnit || sprite.texture.filterMode != FilterMode.Point)
                throw new InvalidDataException("导入结果异常，请检查 " + path);
            Debug.Log("[PB] IMPORTED " + path);
        }
    }
}
