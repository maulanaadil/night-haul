using UnityEngine;
using static NightHaul.EditorTools.PaintedTexture;

namespace NightHaul.EditorTools
{
    /// <summary>Paints the see-through marks an abandoned house collects: cobwebs, damp and blood.</summary>
    static class DecayPainter
    {
        const int Size = 512;

        /// <summary>A web spun into the top left corner.</summary>
        public static Texture2D Cobweb() => Create("Cobweb", Size, (u, v) =>
        {
            var p = new Vector2(u, 1f - v);
            float r = p.magnitude;
            float angle = Mathf.Atan2(p.y, p.x) / (Mathf.PI * 0.5f);
            const float spokes = 9f;
            float spoke = Mathf.Abs(Mathf.Repeat(angle * spokes + 0.5f, 1f) - 0.5f) / spokes * r * Mathf.PI * 0.5f;
            // Threads between the spokes sag towards the corner.
            float sag = Mathf.Sin(Mathf.Repeat(angle * spokes, 1f) * Mathf.PI) * 0.055f * r;
            float ring = Mathf.Abs(Mathf.Repeat((r + sag) * 15f + Noise(angle, 0f, 4f) * 0.8f, 1f) - 0.5f) / 15f;
            float reach = 0.62f + 0.34f * Noise(angle, 0.5f, 7f);
            float threads = Mathf.Max(Mathf.InverseLerp(0.0036f, 0.0012f, spoke), Mathf.InverseLerp(0.0032f, 0.001f, ring) * 0.75f);
            float dust = Mathf.Clamp01(0.55f - r) * 0.42f * Noise(u, v, 24f);
            float alpha = Mathf.Clamp01(threads * 0.62f + dust) * Mathf.InverseLerp(reach, reach - 0.08f, r);
            return new Color(0.62f, 0.62f, 0.6f, alpha);
        });

        /// <summary>Snow on a television with no signal. It tiles, so the screen can jump to any part of it.</summary>
        public static Texture2D TvStatic()
        {
            var random = new System.Random(4);
            return Create("TvStatic", 128, (u, v) =>
            {
                float speck = (float)random.NextDouble();
                float band = 0.75f + 0.25f * Mathf.Sin(v * Mathf.PI * 4f);
                float level = speck * speck * band;
                return new Color(level, level, level, 1f);
            }, tiles: true);
        }

        /// <summary>One soft speck of dust.</summary>
        public static Texture2D Speck() => Create("Speck", 32, (u, v) =>
        {
            float soft = Mathf.SmoothStep(1f, 0f, Vector2.Distance(new Vector2(u, v), Vector2.one * 0.5f) * 2f);
            return new Color(1f, 1f, 1f, soft);
        });

        /// <summary>Damp and dirt running down from the top edge.</summary>
        public static Texture2D Damp() => Create("Damp", Size, (u, v) =>
        {
            float reach = 0.25f + 0.75f * Noise(u, 0.4f, 6f) * Noise(u, 0.8f, 19f) * 1.7f;
            float streak = Mathf.Clamp01(1f - (1f - v) / reach) * Mathf.Lerp(0.55f, 1f, Noise(u * 2f, v * 0.2f, 24f));
            float blotch = Mathf.Clamp01(Noise(u, v, 7f) * 1.5f - 0.55f) * v;
            float sides = Mathf.Clamp01(Mathf.Min(u, 1f - u) * 6f) * Mathf.InverseLerp(0f, 0.1f, v);
            return new Color(0.028f, 0.032f, 0.018f, Mathf.Clamp01(streak * 0.9f + blotch * 0.6f) * sides * 0.9f);
        });

        /// <summary>A body was dragged from the bottom of this picture to the top.</summary>
        public static Texture2D BloodTrail() => Create("BloodTrail", Size, (u, v) =>
        {
            float bend = 0.5f + Mathf.Sin(v * 5f) * 0.09f;
            float width = Mathf.Lerp(0.3f, 0.13f, v) * (0.8f + 0.4f * Noise(0f, v, 9f));
            float body = Mathf.Clamp01((1f - Mathf.Abs(u - bend) / width) * 1.8f);
            float scrape = Noise(u, v * 0.05f, 60f);
            float pool = Mathf.Clamp01((1.15f - Vector2.Distance(new Vector2(u, v * 1.6f), new Vector2(0.5f, 0.24f)) / 0.24f - Noise(u, v, 8f) * 0.5f) * 5f);
            float alpha = Mathf.Max(Mathf.Clamp01((body - scrape * 0.95f) * 2.4f) * Mathf.InverseLerp(1f, 0.8f, v), pool);
            return new Color(0.13f, 0.008f, 0.006f, alpha * 0.92f);
        });

        /// <summary>Two hands pressed to the wall and pulled down it.</summary>
        public static Texture2D BloodHands() => Create("BloodHands", Size, (u, v) =>
        {
            float alpha = Mathf.Max(Hand(u, v, new Vector2(0.27f, 0.72f), 0.14f), Hand(1f - u, v + 0.09f, new Vector2(0.27f, 0.72f), -0.1f));
            return new Color(0.16f, 0.01f, 0.008f, alpha * Mathf.Lerp(0.6f, 1f, Noise(u, v, 40f)) * 0.95f);
        });

        static float Hand(float u, float v, Vector2 palm, float tilt)
        {
            var p = new Vector2(u, v) - palm;
            p = new Vector2(p.x * Mathf.Cos(tilt) + p.y * Mathf.Sin(tilt), p.y * Mathf.Cos(tilt) - p.x * Mathf.Sin(tilt));
            float d = new Vector2(p.x / 0.085f, p.y / 0.085f).magnitude - 1f;
            for (int finger = 0; finger < 5; finger++)
            {
                float angle = (finger == 0 ? 62f : 24f - (finger - 1) * 15f) * Mathf.Deg2Rad;
                float length = finger == 0 ? 0.14f : 0.2f - Mathf.Abs(finger - 2.4f) * 0.014f;
                var tip = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * length;
                var start = tip * 0.42f;
                float t = Mathf.Clamp01(Vector2.Dot(p - start, tip - start) / (tip - start).sqrMagnitude);
                d = Mathf.Min(d, (Vector2.Distance(p, Vector2.Lerp(start, tip, t)) - 0.019f) / 0.085f);
            }
            float print = Mathf.Clamp01(-d * 7f + 0.3f);
            float smear = Mathf.Abs(p.x) < 0.085f && p.y < 0f ? Mathf.Clamp01(1f + p.y / 0.5f) * Mathf.Clamp01((Noise(p.x, p.y * 0.04f, 90f) - 0.42f) * 5f) : 0f;
            return Mathf.Max(print, smear);
        }
    }
}
