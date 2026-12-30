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

        /// <summary>Noise that meets itself at the edges, by blending each side into the opposite one.</summary>
        public static float Tiling(float u, float v, float scaleU, float scaleV, float shift)
        {
            float At(float x, float y) => Mathf.Clamp01(Mathf.PerlinNoise((x + shift) * scaleU + 31.7f, (y + shift) * scaleV + 11.3f));
            float near = Mathf.Lerp(At(u, v), At(u - 1f, v), Mathf.SmoothStep(0f, 1f, u));
            float far = Mathf.Lerp(At(u, v - 1f), At(u - 1f, v - 1f), Mathf.SmoothStep(0f, 1f, u));
            return Mathf.Lerp(near, far, Mathf.SmoothStep(0f, 1f, v));
        }

        public static Texture2D Create(string name, int size, Func<float, float, Color> brush, bool tiles = false, bool linear = false)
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
            importer.sRGBTexture = !linear;
            importer.alphaIsTransparency = !linear;
            importer.mipMapsPreserveCoverage = !linear;
            importer.alphaTestReferenceValue = 0.45f;
            importer.anisoLevel = 4;
            importer.wrapModeU = TextureWrapMode.Repeat;
            importer.wrapModeV = tiles ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            foreach (var platform in ArtImporter.CompactTexturePlatforms)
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
