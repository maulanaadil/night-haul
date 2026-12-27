using UnityEngine;
using static NightHaul.EditorTools.PaintedTexture;

namespace NightHaul.EditorTools
{
    /// <summary>
    /// Paints mould. The two broad layers are multiplied into walls, ceilings, floors and furniture by their materials, so
    /// they cost no extra drawing: 0.5 leaves the surface as it is and 0 turns it black. The rest are see-through marks.
    /// </summary>
    static class MouldPainter
    {
        /// <summary>How much wall one copy of the wall layer covers. Its height is a storey's: V runs from skirting to cornice.</summary>
        public static readonly Vector2 WallMetres = new Vector2(4.8f, Game.HousePlan.WallHeight);
        public static readonly Vector2 PatchMetres = new Vector2(3f, 3f);

        static readonly Color Tide = new Color(0.66f, 0.52f, 0.34f);
        static readonly Color Film = new Color(0.205f, 0.225f, 0.13f);
        static readonly Color Colony = new Color(0.07f, 0.085f, 0.055f);

        /// <summary>Climbs from the floor and creeps down from the ceiling.</summary>
        public static Texture2D Wall() => Create("MouldWall", 1024, (u, v) =>
        {
            float height = v * WallMetres.y;
            float climb = 0.2f + 1.7f * Tiling(u, 0.3f, 4f, 1f, 1f);
            float hang = 0.12f + 1.1f * Tiling(u, 0.6f, 5f, 1f, 8f);
            float fromFloor = 1f - height / climb;
            float fromCeiling = 1f - (WallMetres.y - height) / hang;
            float run = Tiling(u, v, 90f, 2.5f, 3f) * Mathf.Clamp01(fromCeiling + 0.75f);
            return Grow(u, v, WallMetres, Mathf.Max(-0.7f, Mathf.Max(fromFloor, fromCeiling)) * 0.8f - 0.08f, run);
        }, tiles: true, linear: true);

        /// <summary>Patches with no up or down.</summary>
        public static Texture2D Patches() => Create("MouldPatches", 1024, (u, v) => Grow(u, v, PatchMetres, 0.02f, 0f), tiles: true, linear: true);

        /// <summary>The mark of water that came through a ceiling: brown rings, black at the heart.</summary>
        public static Texture2D Stain() => Create("CeilingStain", 512, (u, v) =>
        {
            var p = new Vector2(u - 0.5f, v - 0.5f) * 2f;
            float r = p.magnitude * 1.12f + (Noise(u, v, 4f) - 0.5f) * 0.42f + (Noise(u, v, 15f) - 0.5f) * 0.12f + (Noise(u, v, 40f) - 0.5f) * 0.05f;
            float edge = Mathf.InverseLerp(0.8f, 0.72f, r);
            float rings = Mathf.Max(Ring(r, 0.72f, 0.05f), Mathf.Max(Ring(r, 0.54f, 0.035f) * 0.7f, Ring(r, 0.4f, 0.03f) * 0.5f));
            float heart = Mathf.InverseLerp(0.55f, 0.05f, r) * Mathf.Lerp(0.5f, 1f, Noise(u, v, 22f));
            float rich = Mathf.InverseLerp(0.8f, 0.1f, r);
            float spots = Mathf.Max(Spots(u, v, 70, 70, rich * 0.8f), Spots(u, v, 130, 130, rich));
            float alpha = Mathf.Max(edge * (0.22f + rings * 0.5f), Mathf.Max(heart * 0.8f, spots * 0.9f));
            var color = Color.Lerp(new Color(0.1f, 0.065f, 0.03f), new Color(0.018f, 0.02f, 0.013f), Mathf.Max(heart, spots));
            color.a = alpha * Mathf.InverseLerp(1f, 0.93f, Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)));
            return color;
        });

        /// <summary>Standing water. The shape is all in the alpha; the shine comes from the material.</summary>
        public static Texture2D Puddle() => Create("Puddle", 512, (u, v) =>
        {
            var p = new Vector2(u - 0.5f, v - 0.5f) * 2f;
            float r = p.magnitude + (Noise(u, v, 3.2f) - 0.5f) * 0.8f + (Noise(u, v, 9f) - 0.5f) * 0.18f;
            float alpha = Mathf.InverseLerp(0.74f, 0.66f, r) * 0.86f + Mathf.InverseLerp(0.95f, 0.7f, r) * 0.1f;
            return new Color(0.012f, 0.015f, 0.011f, alpha * Mathf.InverseLerp(1f, 0.92f, Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y))));
        });

        /// <summary>Four nails dragged down through paper into plaster, twice.</summary>
        public static Texture2D Scratches() => Create("Scratches", 512, (u, v) =>
        {
            float gouge = 0f;
            for (int i = 0; i < 8; i++)
            {
                bool second = i > 3;
                float x = (second ? 0.56f : 0.14f) + i % 4 * 0.085f + (v - 0.5f) * (second ? -0.16f : 0.12f) + Mathf.Sin(v * 7f + i) * 0.008f;
                float top = 0.95f - Mathf.Abs(i % 4 - 1.6f) * 0.05f - (second ? 0.12f : 0f);
                float bottom = 0.1f + Noise(i, 0.4f, 3.7f) * 0.35f;
                float along = Mathf.InverseLerp(bottom, top, v);
                float width = 0.013f * Mathf.Sqrt(Mathf.Clamp01(along * (1f - along) * 4f)) * (0.8f + 0.5f * Noise(i * 3f, v, 14f));
                gouge = Mathf.Max(gouge, width <= 0f ? 0f : Mathf.InverseLerp(width, width * 0.55f, Mathf.Abs(u - x)));
            }
            float depth = Noise(u, v, 60f);
            return new Color(0.2f * depth + 0.03f, 0.165f * depth + 0.022f, 0.12f * depth + 0.016f, gouge * 0.95f);
        });

        /// <summary>Loose hair, roots at the top. Every strand has its own length and wanders its own way.</summary>
        public static Texture2D LooseHair() => Create("LooseHair", 512, (u, v) =>
        {
            float down = 1f - v;
            float cover = 0f;
            float shade = 0f;
            for (int i = 0; i < 90; i++)
            {
                float length = Mathf.Lerp(0.45f, 0.99f, Hash(i, 1, 5));
                float x = 0.1f + 0.8f * Hash(i, 2, 5) + (Hash(i, 3, 5) - 0.5f) * 0.14f * down + Mathf.Sin(down * Mathf.Lerp(3f, 9f, Hash(i, 4, 5)) + i) * 0.022f * down;
                float width = 0.0075f * Mathf.Sqrt(Mathf.Clamp01((length - down) * 3f));
                float here = width <= 0f ? 0f : Mathf.InverseLerp(width, width * 0.5f, Mathf.Abs(u - x));
                if (here > cover)
                {
                    cover = here;
                    shade = Hash(i, 6, 5);
                }
            }
            return new Color(0.03f + 0.035f * shade, 0.026f + 0.028f * shade, 0.022f + 0.02f * shade, cover);
        });

        /// <param name="wet">Above 0 mould takes hold, below 0 the surface stays dry.</param>
        static Color Grow(float u, float v, Vector2 metres, float wet, float run)
        {
            float broad = Tiling(u, v, metres.x / 1.1f, metres.y / 1.1f, 2f);
            float ragged = Tiling(u, v, metres.x / 0.16f, metres.y / 0.16f, 6f);
            float grain = Tiling(u, v, metres.x / 0.035f, metres.y / 0.035f, 4f);
            float life = wet + (broad - 0.5f) * 1.7f + (ragged - 0.5f) * 0.45f;
            var color = Color.Lerp(Color.white, Tide, Ring(life, -0.08f, 0.09f) * 0.6f + Mathf.InverseLerp(-0.35f, 0.1f, life) * 0.45f);
            color = Color.Lerp(color, Film, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.7f, life + (grain - 0.5f) * 0.35f)) * 0.9f);
            color = Color.Lerp(color, Film, Mathf.InverseLerp(0.55f, 0.85f, run) * 0.6f);
            int across = Mathf.RoundToInt(metres.x / 0.05f);
            int up = Mathf.RoundToInt(metres.y / 0.05f);
            float spots = Mathf.Max(Spots(u, v, across, up, Mathf.InverseLerp(-0.2f, 0.7f, life)), Spots(u, v, across * 2, up * 2, Mathf.InverseLerp(-0.3f, 0.6f, life)));
            color = Color.Lerp(color, Colony, spots * 0.92f) * 0.5f;
            color.a = 1f;
            return color;
        }

        static float Ring(float at, float centre, float halfWidth) => Mathf.Clamp01(1f - Mathf.Abs(at - centre) / halfWidth);

        /// <summary>Round colonies, one to a cell. The richer the ground, the more of them and the bigger. It tiles.</summary>
        static float Spots(float u, float v, int across, int up, float rich)
        {
            if (rich <= 0f)
            {
                return 0f;
            }
            float x = u * across;
            float y = v * up;
            int column = Mathf.FloorToInt(x);
            int row = Mathf.FloorToInt(y);
            float most = 0f;
            for (int j = -1; j <= 1; j++)
            {
                for (int i = -1; i <= 1; i++)
                {
                    int c = (column + i + across) % across;
                    int r = (row + j + up) % up;
                    float luck = Hash(c, r, 1);
                    if (luck > rich)
                    {
                        continue;
                    }
                    float radius = Mathf.Lerp(0.12f, 0.62f, rich * Hash(c, r, 2));
                    float dx = column + i + 0.2f + 0.6f * Hash(c, r, 3) - x;
                    float dy = row + j + 0.2f + 0.6f * Hash(c, r, 4) - y;
                    most = Mathf.Max(most, Mathf.InverseLerp(radius, radius * 0.45f, Mathf.Sqrt(dx * dx + dy * dy)));
                }
            }
            return most;
        }

        static float Hash(int x, int y, int salt)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + salt * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }
    }
}
