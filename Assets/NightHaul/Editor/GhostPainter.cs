using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using static NightHaul.EditorTools.PaintedTexture;

namespace NightHaul.EditorTools
{
    /// <summary>Paints the kuntilanak's textures: deathly skin, blood, a stained gown with a torn hem, and hair strands.</summary>
    static class GhostPainter
    {
        const int Size = 1024;
        public const int HairVariants = 4;

        static readonly Color Blood = new Color(0.2f, 0.008f, 0.01f);

        public static Texture2D Head(Texture2D source) => Repaint("GhostHead", source, (u, v, colour) =>
        {
            colour = Pale(colour);
            float eyes = Mathf.Max(Spot(u, v, 0.431f, 0.715f, 0.066f, 0.05f), Spot(u, v, 0.569f, 0.715f, 0.066f, 0.05f));
            colour = Color.Lerp(colour, colour * new Color(0.2f, 0.16f, 0.18f), eyes * 0.92f);
            float cheeks = Mathf.Max(Spot(u, v, 0.375f, 0.6f, 0.05f, 0.075f), Spot(u, v, 0.625f, 0.6f, 0.05f, 0.075f));
            colour = Color.Lerp(colour, colour * new Color(0.5f, 0.48f, 0.5f), cheeks * 0.75f);

            // Blood around the mouth that has run down the chin and neck.
            float mouth = Spot(u, v, 0.498f, 0.592f, 0.075f, 0.05f);
            float wiped = Spot(u, v, 0.555f, 0.578f, 0.085f, 0.035f);
            float smear = Mathf.Clamp01((Mathf.Max(mouth, wiped * 0.75f) * 1.5f - Noise(u * 0.8f, v * 1.6f, 29f) * 1.05f) * 2.2f);
            float run = Mathf.Clamp01(1f - Mathf.Abs(u - 0.498f) / 0.072f) * Mathf.InverseLerp(0.36f, 0.56f, v) * (v < 0.6f ? 1f : 0f);
            float drips = Mathf.Clamp01((Noise(u * 3.2f, v * 0.12f, 60f) - 0.44f) * 7f) * Mathf.Clamp01(run * 2f);
            colour = Color.Lerp(colour, Blood, Mathf.Clamp01(Mathf.Max(smear, drips)) * 0.93f);

            bool eyeball = Spot(u, v, 0.263f, 0.068f, 0.075f, 0.085f) > 0f && u > 0.195f;
            if (eyeball)
            {
                float edge = Mathf.InverseLerp(0.028f, 0.062f, Vector2.Distance(new Vector2(u, v), new Vector2(0.263f, 0.068f)));
                float vein = Mathf.Clamp01((Noise(u, v, 90f) - 0.55f) * 4f) * edge;
                colour = Color.Lerp(new Color(0.86f, 0.87f, 0.84f), new Color(0.42f, 0.2f, 0.18f), Mathf.Clamp01(edge * 0.55f + vein * 0.5f));
            }
            else if (u < 0.2f && v < 0.38f)
            {
                colour = Color.Lerp(colour * 0.4f, Blood, 0.35f);
            }
            colour.a = 1f;
            return colour;
        });

        /// <summary>White where the eyeballs are, so they catch a little light of their own.</summary>
        public static Texture2D EyeGlow() => Create("GhostEyeGlow", 128, (u, v) =>
        {
            float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.263f, 0.068f));
            float glow = Mathf.InverseLerp(0.05f, 0.03f, d);
            return new Color(glow, glow, glow, 1f);
        });

        public static Texture2D Hands(Texture2D source) => Repaint("GhostHands", source, (u, v, colour) =>
        {
            float blood = Mathf.Clamp01((Noise(u, v, 11f) * 0.6f + Noise(u + 3f, v, 37f) * 0.4f - 0.43f) * 6f);
            colour = Color.Lerp(Pale(colour), Blood, blood * 0.88f);
            colour.a = 1f;
            return colour;
        });

        static Color Pale(Color colour)
        {
            float grey = colour.grayscale;
            var pale = Color.Lerp(new Color(grey, grey, grey), colour, 0.28f) * new Color(0.93f, 0.99f, 0.96f);
            // Hair painted on the scalp stays black.
            return Color.Lerp(colour * 0.5f, pale, Mathf.InverseLerp(0.1f, 0.28f, grey));
        }

        public static Texture2D Gown() => Create("GhostGown", Size, (u, v) =>
        {
            float weave = 0.94f + 0.06f * Mathf.Sin(u * Size * 1.4f) * Mathf.Sin(v * Size * 1.4f);
            float streaks = Mathf.Lerp(0.8f, 1.04f, Noise(u * 6f, v * 0.7f, 14f));
            var colour = new Color(0.78f, 0.75f, 0.67f) * weave * streaks;

            float age = Mathf.Clamp01((Noise(u, v, 5f) * 0.65f + Noise(u, v + 7f, 17f) * 0.35f - 0.42f) * 3.2f);
            colour = Color.Lerp(colour, new Color(0.42f, 0.34f, 0.22f), age * 0.55f);
            float mud = Mathf.Clamp01(Mathf.InverseLerp(0.3f, 0.02f, v) * 1.15f - Noise(u, v, 13f) * 0.5f);
            colour = Color.Lerp(colour, new Color(0.13f, 0.1f, 0.075f), mud * 0.88f);

            // Rows of openwork lace above the hem and across the chest.
            colour *= 1f - 0.42f * Mathf.Max(Lace(u, v, 0.23f), Mathf.Max(Lace(u, v, 0.29f), Mathf.Max(Lace(u, v, 0.83f), Lace(u, v, 0.89f))));

            float front = Mathf.Clamp01(1f - Mathf.Abs(u - 0.5f) / 0.13f);
            float chest = front * Mathf.InverseLerp(0.56f, 0.97f, v) * 1.25f;
            float soaked = Mathf.Clamp01((chest - Noise(u * 4f, v * 0.4f, 17f) * 0.8f - Noise(u, v, 26f) * 0.35f) * 3.5f);
            float splatter = Mathf.Clamp01((Noise(u, v, 21f) * 0.5f + Noise(u, v + 3f, 58f) * 0.5f - 0.67f) * 9f);
            colour = Color.Lerp(colour, Blood * 1.15f, Mathf.Max(soaked, splatter) * 0.9f);

            float tear = 0.012f + 0.05f * Noise(u, 0.3f, 16f) + 0.05f * Mathf.Pow(Noise(u, 0.7f, 55f), 2f);
            float slit = Noise(u, 0.1f, 42f) > 0.7f ? 0.2f * Noise(u, 0.9f, 9f) : 0f;
            colour.a = v < Mathf.Max(tear, slit) ? 0f : 1f;
            return colour;
        });

        static float Lace(float u, float v, float row)
        {
            // Three staggered rows of small eyelets between two stitched edges.
            float at = (v - row) / 0.024f;
            if (Mathf.Abs(at) > 1f)
            {
                return 0f;
            }
            int line = Mathf.RoundToInt(at * 1.5f);
            var hole = new Vector2(Mathf.Repeat(u * 130f + line * 0.5f, 1f) - 0.5f, (at * 1.5f - line) * 0.9f);
            return Mathf.Abs(at) > 0.9f ? 0.6f : hole.magnitude < 0.3f ? 1f : 0.08f;
        }

        /// <summary>Four strand cards side by side: roots at the top, ragged tips at the bottom.</summary>
        public static Texture2D Hair() => Create("GhostHair", Size, (u, v) =>
        {
            float card = u * HairVariants;
            int variant = (int)card;
            float across = card - variant;
            float drift = across + Mathf.Sin(v * 5f + variant * 1.7f) * 0.018f;
            float strand = Noise(drift * 1.0f + variant * 5f, v * 0.035f, 46f);
            float fine = Noise(drift + variant * 9f, v * 0.05f, 110f);
            float shade = Mathf.Lerp(0.02f, 0.3f, Mathf.Pow(strand * 0.5f + fine * 0.5f, 1.6f));
            float edge = Mathf.Min(across, 1f - across) * 2f;
            float cover = Mathf.Clamp01(edge * 3.4f) * 1.15f - Mathf.InverseLerp(0.34f, 0f, v) * 0.95f;
            float alpha = Mathf.Clamp01((cover - strand * 0.75f - fine * 0.2f) * 6f + 0.5f);
            return new Color(shade * 1.05f, shade * 0.96f, shade * 0.92f, v > 0.995f || v < 0.004f ? 0f : alpha);
        });

        /// <summary>0 to 1 inside an ellipse, 1 at the middle.</summary>
        static float Spot(float u, float v, float cu, float cv, float ru, float rv)
        {
            float d = Mathf.Sqrt((u - cu) * (u - cu) / (ru * ru) + (v - cv) * (v - cv) / (rv * rv));
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(1f - d) * 1.6f);
        }

        static Texture2D Repaint(string name, Texture2D source, Func<float, float, Color, Color> brush)
        {
            var readable = new Texture2D(2, 2);
            readable.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(source)));
            var result = Create(name, Size, (u, v) => brush(u, v, readable.GetPixelBilinear(u, v)));
            UnityEngine.Object.DestroyImmediate(readable);
            return result;
        }
    }
}
