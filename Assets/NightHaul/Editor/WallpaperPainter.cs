using UnityEngine;
using static NightHaul.EditorTools.PaintedTexture;

namespace NightHaul.EditorTools
{
    /// <summary>Paints old printed wallpaper that repeats in both directions. Rooms tint it their own colour.</summary>
    static class WallpaperPainter
    {
        public const float MetresPerTile = 1.2f;
        const int Size = 1024;
        const float Turn = Mathf.PI * 2f;

        static readonly Color Paper = new Color(0.93f, 0.87f, 0.74f);
        static readonly Color Ink = new Color(0.55f, 0.46f, 0.36f);
        static readonly Color Stain = new Color(0.5f, 0.37f, 0.22f);

        /// <summary>Offset rows of open flowers, joined by thin stems.</summary>
        public static Texture2D Flowers() => Create("WallpaperFlowers", Size, (u, v) =>
        {
            const float Columns = 4f;
            float column = Mathf.Floor(u * Columns);
            var cell = new Vector2(Mathf.Repeat(u * Columns, 1f) - 0.5f, Mathf.Repeat(v * 3f + (column % 2f) * 0.5f, 1f) - 0.5f);
            cell.y *= Columns / 3f;
            float r = cell.magnitude;
            float angle = Mathf.Atan2(cell.y, cell.x);
            float petals = 0.2f + 0.085f * Mathf.Cos(angle * 6f);
            float ink = Edge(petals - r) * 0.8f;
            ink -= Edge(petals * 0.72f - r) * 0.35f;
            ink = Mathf.Max(ink, Edge(0.07f - r));
            float stem = Mathf.Abs(cell.x - 0.05f * Mathf.Sin(cell.y * Turn * 0.75f));
            ink = Mathf.Max(ink, r > 0.27f ? Edge(0.012f - stem) * 0.6f : 0f);
            foreach (float side in new[] { -1f, 1f })
            {
                var leaf = cell - new Vector2(side * 0.1f, side * 0.42f);
                float turned = Mathf.Abs(leaf.x * 0.8f + leaf.y * side * 0.6f) * 2.6f;
                ink = Mathf.Max(ink, Edge(0.1f - new Vector2(leaf.x * 0.6f - leaf.y * side * 0.8f, turned).magnitude) * 0.55f);
            }
            return Aged(u, v, ink);
        }, tiles: true);

        /// <summary>Broad faded stripes with a pinline between them.</summary>
        public static Texture2D Stripes() => Create("WallpaperStripes", Size, (u, v) =>
        {
            float across = Mathf.Repeat(u * 8f, 1f);
            float ink = Edge(0.22f - Mathf.Abs(across - 0.5f)) * 0.42f;
            ink = Mathf.Max(ink, Edge(0.018f - Mathf.Abs(Mathf.Abs(across - 0.5f) - 0.3f)) * 0.7f);
            return Aged(u, v, ink);
        }, tiles: true);

        static float Edge(float inside) => Mathf.InverseLerp(-0.006f, 0.006f, inside);

        static Color Aged(float u, float v, float ink)
        {
            float worn = Tiling(u, v, 3f, 0f);
            float grain = Tiling(u, v, 41f, 5f);
            var color = Color.Lerp(Paper, Ink, ink * Mathf.Lerp(0.45f, 1f, worn));
            color = Color.Lerp(color, Stain, Mathf.InverseLerp(0.58f, 0.95f, Tiling(u, v, 2f, 9f)) * 0.55f);
            color *= Mathf.Lerp(0.82f, 1.04f, grain);
            color.a = 1f;
            return color;
        }

        /// <summary>Noise that meets itself at the edges, by blending each side into the opposite one.</summary>
        static float Tiling(float u, float v, float scale, float shift)
        {
            float At(float x, float y) => Noise(x + shift, y + shift, scale);
            float x0 = Mathf.Lerp(At(u, v), At(u - 1f, v), Mathf.SmoothStep(0f, 1f, u));
            float x1 = Mathf.Lerp(At(u, v - 1f), At(u - 1f, v - 1f), Mathf.SmoothStep(0f, 1f, u));
            return Mathf.Lerp(x0, x1, Mathf.SmoothStep(0f, 1f, v));
        }
    }
}
