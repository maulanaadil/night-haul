using UnityEngine;
using static NightHaul.EditorTools.PaintedTexture;

namespace NightHaul.EditorTools
{
    /// <summary>Paints old painted wood: the trim round doors and windows, and the boards on the outside of the house.</summary>
    static class PaintedWoodPainter
    {
        public const float TrimMetres = 2.4f;
        public const float BoardMetres = 2.4f;
        const int Boards = 16;

        static readonly Color Cream = new Color(0.72f, 0.68f, 0.59f);
        static readonly Color Blue = new Color(0.31f, 0.375f, 0.42f);
        static readonly Color BareWood = new Color(0.4f, 0.35f, 0.29f);

        /// <summary>Yellowed gloss paint with the grain showing through and chips along it.</summary>
        public static Texture2D Trim() => Create("OldPaint", 1024, (u, v) =>
        {
            float grain = Tiling(u, v, 7f, 170f, 2f);
            float dirt = Tiling(u, v, 5f, 9f, 6f);
            float chips = Tiling(u, v, 60f, 210f, 4f) * 0.55f + Tiling(u, v, 7f, 14f, 8f) * 0.45f;
            var color = Cream * Mathf.Lerp(0.86f, 1.04f, grain) * Mathf.Lerp(0.72f, 1.05f, dirt);
            return Opaque(Color.Lerp(color, BareWood * Mathf.Lerp(0.8f, 1.2f, grain), Mathf.InverseLerp(0.69f, 0.75f, chips) * 0.8f));
        }, tiles: true);

        /// <summary>Overlapping boards laid sideways, each a little different, with the paint coming away.</summary>
        public static Texture2D Clapboard() => Create("Clapboard", 2048, (u, v) =>
        {
            int board = Mathf.Min(Boards - 1, Mathf.FloorToInt(v * Boards));
            float up = v * Boards - board;
            float joint = Mathf.Repeat(board * 0.387f + 0.11f, 1f);
            float tone = Mathf.Repeat((board * 2 + (u > joint ? 1 : 0)) * 0.618f, 1f);
            float grain = Tiling(u, v, 9f, 180f, 3f);
            float weather = Tiling(u, v, 3f, 3f, 7f);
            float peeling = Tiling(u, v, 26f, 90f, 5f) * 0.55f + weather * 0.45f;
            var color = Blue * Mathf.Lerp(0.93f, 1.05f, tone) * Mathf.Lerp(0.9f, 1.05f, grain);
            color = Color.Lerp(color, BareWood * Mathf.Lerp(0.7f, 1.15f, grain), Mathf.InverseLerp(0.61f, 0.65f, peeling));
            color *= Mathf.Lerp(1.08f, 0.9f, up);
            // The board above throws a shadow on the top of this one.
            color *= Mathf.Lerp(1f, 0.22f, Mathf.InverseLerp(0.86f, 0.97f, up));
            color *= Mathf.Abs(u - joint) < 0.0012f ? 0.4f : 1f;
            return Opaque(color);
        }, tiles: true);

        static Color Opaque(Color color)
        {
            color.a = 1f;
            return color;
        }
    }
}
