using System;
using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>The look of every screen: bone lettering on dark glass, with blood red for what matters.</summary>
    public static class UiTheme
    {
        public static readonly Color Bone = new Color(0.93f, 0.89f, 0.8f);
        public static readonly Color Faded = new Color(0.93f, 0.89f, 0.8f, 0.66f);
        public static readonly Color Glass = new Color(0.025f, 0.027f, 0.036f, 0.8f);
        public static readonly Color Edge = new Color(0.93f, 0.89f, 0.8f, 0.2f);
        public static readonly Color Blood = new Color(0.5f, 0.045f, 0.05f, 0.95f);
        public static readonly Color Danger = new Color(1f, 0.36f, 0.3f);
        public static readonly Color Gold = new Color(0.95f, 0.76f, 0.38f);
        public static readonly Color Safe = new Color(0.55f, 0.88f, 0.62f);
        public static readonly Color Night = new Color(0.012f, 0.013f, 0.02f);

        const int Corner = 14;

        static Font heading, body;
        static Sprite circle, ring, panel, frame, fade, vignette;

        /// <summary>Tall, gaunt letters for titles, buttons and numbers.</summary>
        public static Font Heading => heading != null ? heading : heading = Resources.Load<Font>("Ferrum");

        /// <summary>Plain letters for everything that has to be read quickly.</summary>
        public static Font Body => body != null ? body : body = Resources.Load<Font>("Vegur");

        public static Sprite Circle => circle != null ? circle : circle = Shape(128, 0, p => 62f - p.magnitude);

        public static Sprite Ring => ring != null ? ring : ring = Shape(256, 0, p => 1.8f - Mathf.Abs(p.magnitude - 124f));

        public static Sprite Panel => panel != null ? panel : panel = Shape(64, Corner + 2, p => -Rounded(p, 32f));

        public static Sprite Frame => frame != null ? frame : frame = Shape(64, Corner + 2, p => 1f - Mathf.Abs(Rounded(p, 31f)));

        /// <summary>Solid on the left, gone on the right.</summary>
        public static Sprite Fade => fade != null ? fade : fade = Paint(64, 0, p => Mathf.SmoothStep(1f, 0f, p.x / 64f + 0.5f));

        /// <summary>Clear in the middle, dark at the corners.</summary>
        public static Sprite Vignette => vignette != null ? vignette : vignette = Paint(128, 0, p => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(44f, 88f, p.magnitude)));

        static float Rounded(Vector2 p, float half)
        {
            var q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - Vector2.one * (half - Corner);
            return Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - Corner;
        }

        /// <summary>Draws a white shape from its signed distance in pixels; inside is positive.</summary>
        public static Sprite Shape(int size, int border, Func<Vector2, float> inside) =>
            Paint(size, border, p => Mathf.Clamp01(inside(p) + 0.5f));

        static Sprite Paint(int size, int border, Func<Vector2, float> alpha)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha(p) * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.one * border);
        }
    }
}
