using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace NightHaul.EditorTools
{
    /// <summary>Makes a texture asset by asking a brush for the colour at every point.</summary>
    static class PaintedTexture
    {
        public static float Noise(float u, float v, float scale) => Mathf.Clamp01(Mathf.PerlinNoise(u * scale + 31.7f, v * scale + 11.3f));

        public static Texture2D Create(string name, int size, Func<float, float, Color> brush, bool tiles = false)
        {
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    pixels[y * size + x] = brush((x + 0.5f) / size, (y + 0.5f) / size);
                }
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels);
            string path = $"Assets/NightHaul/Art/Generated/{name}.png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.mipMapsPreserveCoverage = true;
            importer.alphaTestReferenceValue = 0.45f;
            importer.anisoLevel = 4;
            importer.wrapModeU = TextureWrapMode.Repeat;
            importer.wrapModeV = tiles ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            foreach (var platform in new[] { "Android", "iPhone" })
            {
                importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                {
                    name = platform, overridden = true, maxTextureSize = 1024, format = TextureImporterFormat.ASTC_5x5,
                });
            }
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
