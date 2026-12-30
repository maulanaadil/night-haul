using System.IO;
using NightHaul.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NightHaul.EditorTools
{
    /// <summary>The title, set in Ferrum, then worn away and left to bleed.</summary>
    static class LogoPainter
    {
        const int Width = 2048;
        const int Height = 768;
        const string Path = "Assets/NightHaul/Art/Generated/Logo.png";

        static readonly Color Bone = new Color(0.94f, 0.9f, 0.81f);
        static readonly Color Blood = new Color(0.62f, 0.035f, 0.04f);

        public static Texture2D Create()
        {
            var letters = Typeset("NIGHT HAUL");
            int baseline = Baseline(letters);
            var drips = Drips(letters, baseline);
            var pixels = new Color[Width * Height];
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    float u = x / (float)Height, v = y / (float)Height;
                    float wear = PaintedTexture.Noise(u, v, 21f) * 0.55f + PaintedTexture.Noise(u, v + 5f, 74f) * 0.45f;
                    float scratch = PaintedTexture.Noise(u * 0.4f + v * 2.6f, v * 0.3f - u * 0.2f, 60f);
                    float ink = letters[y * Width + x] * Mathf.Clamp01((wear - 0.29f) * 9f) * Mathf.Clamp01((0.8f - scratch) * 14f + 0.2f);
                    float height = (y - baseline) / (float)Height;
                    float soaked = Mathf.Clamp01((PaintedTexture.Noise(u, v * 0.35f, 9f) * 0.3f - 0.05f - height) * 9f);
                    float drip = drips[y * Width + x];
                    var colour = Color.Lerp(Bone * Mathf.Lerp(0.72f, 1f, wear * 1.6f), Blood * Mathf.Lerp(0.6f, 1.1f, wear), Mathf.Max(soaked, drip));
                    colour.a = Mathf.Max(ink, drip);
                    pixels[y * Width + x] = colour;
                }
            }
            return Save(pixels);
        }

        /// <summary>The row the letters stand on: the lowest one with a good amount of ink.</summary>
        static int Baseline(float[] letters)
        {
            for (int y = 0; y < Height; y++)
            {
                float ink = 0f;
                for (int x = 0; x < Width; x++)
                {
                    ink += letters[y * Width + x];
                }
                if (ink > Width * 0.1f)
                {
                    return y;
                }
            }
            return 0;
        }

        /// <summary>Thin runs of blood from the feet of the letters, each ending in a bead.</summary>
        static float[] Drips(float[] letters, int baseline)
        {
            var cover = new float[letters.Length];
            var random = new System.Random(4);
            for (int x = 20; x < Width - 20; x += random.Next(13, 46))
            {
                if (letters[(baseline + 8) * Width + x] < 0.9f || letters[(baseline + 8) * Width + x + 6] < 0.9f)
                {
                    continue;
                }
                float length = 24f + 190f * Mathf.Pow((float)random.NextDouble(), 2.4f);
                float width = 2.6f + 2.6f * (float)random.NextDouble();
                for (int y = Mathf.Max(0, baseline - (int)length - 10); y < baseline + 14; y++)
                {
                    float down = Mathf.Clamp01((baseline - y) / length);
                    float half = width * Mathf.Lerp(1.7f, 0.75f, Mathf.Clamp01(down * 5f));
                    float bead = Vector2.Distance(new Vector2(0f, y), new Vector2(0f, baseline - length)) / (width * 2.1f);
                    half = Mathf.Max(half * (down < 1f ? 1f : 0f), bead < 1f ? width * 1.45f * Mathf.Sqrt(1f - bead * bead) : 0f);
                    for (int side = -10; side <= 10; side++)
                    {
                        int at = y * Width + x + side;
                        cover[at] = Mathf.Max(cover[at], Mathf.Clamp01(half - Mathf.Abs(side) + 0.5f));
                    }
                }
            }
            return cover;
        }

        static float[] Typeset(string text)
        {
            var stage = new GameObject("Logo Stage");
            var word = new GameObject("Word").AddComponent<TextMesh>();
            word.transform.SetParent(stage.transform, false);
            word.font = UiTheme.Heading;
            word.fontSize = 400;
            word.characterSize = 0.1f;
            word.anchor = TextAnchor.MiddleCenter;
            word.text = text;
            word.GetComponent<MeshRenderer>().sharedMaterial = word.font.material;
            var bounds = word.GetComponent<MeshRenderer>().bounds;

            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.transform.SetParent(stage.transform, false);
            camera.transform.position = new Vector3(bounds.center.x, bounds.center.y - bounds.size.y * 0.06f, -10f);
            camera.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            camera.orthographic = true;
            camera.orthographicSize = bounds.size.x * 1.07f * Height / Width * 0.5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = target;
            RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = target });
            RenderTexture.active = target;
            var picture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            RenderTexture.active = null;
            camera.targetTexture = null;

            var source = picture.GetPixels();
            var ink = new float[source.Length];
            for (int i = 0; i < ink.Length; i++)
            {
                ink[i] = source[i].r;
            }
            Object.DestroyImmediate(picture);
            Object.DestroyImmediate(stage);
            target.Release();
            return ink;
        }

        static Texture2D Save(Color[] pixels)
        {
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels);
            File.WriteAllBytes(Path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(Path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(Path);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            foreach (var platform in ArtImporter.CompactTexturePlatforms)
            {
                importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                {
                    name = platform, overridden = true, maxTextureSize = 1024, format = TextureImporterFormat.ASTC_5x5,
                });
            }
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(Path);
        }
    }
}
