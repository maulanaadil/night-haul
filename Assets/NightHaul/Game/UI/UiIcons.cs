using System;
using System.Collections.Generic;
using UnityEngine;

namespace NightHaul.Game
{
    public enum Icon
    {
        Hand,
        Drop,
        Van,
        Hide,
        Exit,
        Shove,
        Throw,
        Crouch,
        Flashlight,
        Eye,
        Pause,
        Heart,
        Ghost,
        Sack,
        Person,
        Back,
        Lock,
    }

    /// <summary>Icons drawn in code, as distances to simple shapes. Coordinates run from -1 to 1.</summary>
    public static class UiIcons
    {
        const int Size = 128;

        static readonly Dictionary<Icon, Sprite> Made = new Dictionary<Icon, Sprite>();

        public static Sprite Get(Icon icon)
        {
            if (!Made.TryGetValue(icon, out var sprite) || sprite == null)
            {
                var shape = Draw(icon);
                Made[icon] = sprite = UiTheme.Shape(Size, 0, p => -shape(p / (Size * 0.5f)) * Size * 0.5f);
            }
            return sprite;
        }

        // Every shape returns a distance: negative inside, positive outside.
        static Func<Vector2, float> Draw(Icon icon)
        {
            switch (icon)
            {
                case Icon.Hand:
                    return p => Any(Box(p, 0f, -0.3f, 0.36f, 0.34f, 0.16f), Line(p, -0.3f, -0.1f, -0.33f, 0.42f, 0.095f), Line(p, -0.1f, 0f, -0.11f, 0.7f, 0.095f),
                        Line(p, 0.1f, 0f, 0.12f, 0.68f, 0.095f), Line(p, 0.29f, -0.1f, 0.34f, 0.45f, 0.09f), Line(p, -0.3f, -0.4f, -0.68f, 0.02f, 0.1f));
                case Icon.Drop:
                    return p => Any(Line(p, 0f, 0.7f, 0f, -0.15f, 0.09f), Line(p, 0f, -0.2f, -0.32f, 0.12f, 0.09f), Line(p, 0f, -0.2f, 0.32f, 0.12f, 0.09f),
                        Line(p, -0.6f, -0.6f, 0.6f, -0.6f, 0.09f));
                case Icon.Van:
                    return p => Any(Cut(Any(Box(p, -0.22f, 0.12f, 0.6f, 0.42f, 0.08f), Box(p, 0.5f, -0.02f, 0.34f, 0.28f, 0.12f)),
                        Any(Dot(p, -0.42f, -0.36f, 0.27f), Dot(p, 0.44f, -0.36f, 0.27f), Box(p, 0.58f, 0.08f, 0.13f, 0.09f, 0.03f))), Dot(p, -0.42f, -0.36f, 0.18f), Dot(p, 0.44f, -0.36f, 0.18f));
                case Icon.Eye:
                    return Eye;
                case Icon.Hide:
                    return p => Any(Cut(Eye(p), Line(p, -0.62f, -0.62f, 0.62f, 0.62f, 0.17f)), Line(p, -0.62f, -0.62f, 0.62f, 0.62f, 0.075f));
                case Icon.Exit:
                    return p => Any(Cut(Box(p, -0.25f, 0f, 0.42f, 0.74f, 0.06f), Any(Box(p, -0.25f, 0f, 0.27f, 0.59f, 0.02f), Box(p, 0.2f, 0f, 0.2f, 0.3f, 0f))),
                        Line(p, -0.2f, 0f, 0.72f, 0f, 0.085f), Line(p, 0.74f, 0f, 0.46f, 0.28f, 0.085f), Line(p, 0.74f, 0f, 0.46f, -0.28f, 0.085f));
                case Icon.Shove:
                    return p => Any(Line(p, -0.62f, 0.5f, -0.2f, 0f, 0.1f), Line(p, -0.62f, -0.5f, -0.2f, 0f, 0.1f), Line(p, -0.1f, 0.5f, 0.32f, 0f, 0.1f),
                        Line(p, -0.1f, -0.5f, 0.32f, 0f, 0.1f), Line(p, 0.64f, 0.56f, 0.64f, -0.56f, 0.1f));
                case Icon.Throw:
                    return p => Any(Cut(Mathf.Abs(Dot(p, 0f, -0.3f, 0.66f)) - 0.075f, Any(Box(p, 0f, -0.72f, 1f, 0.42f, 0f), Box(p, 0.7f, -0.2f, 0.3f, 0.2f, 0f))),
                        Dot(p, -0.6f, -0.42f, 0.23f), Line(p, 0.64f, -0.1f, 0.3f, 0.02f, 0.08f), Line(p, 0.64f, -0.1f, 0.72f, 0.26f, 0.08f));
                case Icon.Crouch:
                    return p => Any(Dot(p, 0.12f, 0.54f, 0.19f), Line(p, 0.02f, 0.2f, -0.3f, -0.2f, 0.14f), Line(p, -0.3f, -0.24f, 0.22f, -0.2f, 0.12f),
                        Line(p, 0.22f, -0.2f, 0.06f, -0.68f, 0.1f), Line(p, 0.04f, 0.16f, 0.46f, 0.02f, 0.085f), Line(p, 0.06f, -0.7f, 0.28f, -0.7f, 0.08f));
                case Icon.Flashlight:
                    return p => Any(Box(p, -0.42f, 0f, 0.36f, 0.14f, 0.05f), Box(p, 0.06f, 0f, 0.13f, 0.27f, 0.06f), Line(p, 0.4f, 0f, 0.78f, 0f, 0.06f),
                        Line(p, 0.38f, 0.24f, 0.7f, 0.42f, 0.06f), Line(p, 0.38f, -0.24f, 0.7f, -0.42f, 0.06f));
                case Icon.Pause:
                    return p => Any(Box(p, -0.24f, 0f, 0.12f, 0.46f, 0.05f), Box(p, 0.24f, 0f, 0.12f, 0.46f, 0.05f));
                case Icon.Heart:
                    return p => Any(Dot(p, -0.29f, 0.2f, 0.41f), Dot(p, 0.29f, 0.2f, 0.41f), Diamond(p, 0f, -0.09f, 0.58f));
                case Icon.Ghost:
                    return Kuntilanak;
                case Icon.Sack:
                    return p => Any(Oval(p, 0f, -0.24f, 0.58f, 0.5f), Line(p, -0.17f, 0.3f, 0.17f, 0.3f, 0.09f), Line(p, -0.12f, 0.42f, -0.28f, 0.66f, 0.1f),
                        Line(p, 0.12f, 0.42f, 0.28f, 0.66f, 0.1f), Line(p, 0f, 0.42f, 0f, 0.62f, 0.12f));
                case Icon.Person:
                    return p => Any(Dot(p, 0f, 0.36f, 0.3f), Cut(Oval(p, 0f, -0.72f, 0.62f, 0.66f), Box(p, 0f, -1f, 1f, 0.3f, 0f)));
                case Icon.Back:
                    return p => Any(Line(p, -0.5f, 0f, 0.6f, 0f, 0.09f), Line(p, -0.52f, 0f, -0.12f, 0.4f, 0.09f), Line(p, -0.52f, 0f, -0.12f, -0.4f, 0.09f));
                default:
                    return p => Any(Box(p, 0f, -0.24f, 0.46f, 0.36f, 0.08f), Cut(Mathf.Abs(Dot(p, 0f, 0.2f, 0.3f)) - 0.08f, Box(p, 0f, -0.24f, 1f, 0.4f, 0f)));
            }
        }

        static float Eye(Vector2 p)
        {
            float lids = Mathf.Max(Dot(p, 0f, -0.52f, 0.98f), Dot(p, 0f, 0.52f, 0.98f));
            return Any(Mathf.Abs(lids + 0.07f) - 0.07f, Dot(p, 0f, 0f, 0.21f));
        }

        // Long hair over the shoulders, a bare face with two dark eyes, and a torn hem.
        static float Kuntilanak(Vector2 p)
        {
            float hem = -0.66f + 0.13f * Mathf.Abs(Mathf.Repeat(p.x * 2.6f, 1f) - 0.5f) * 2f;
            float shape = Any(Dot(p, 0f, 0.4f, 0.42f), Mathf.Max(Box(p, 0f, -0.2f, 0.42f + (0.4f - p.y) * 0.14f, 0.62f, 0f), hem - p.y));
            float face = Cut(Oval(p, 0f, 0.3f, 0.23f, 0.31f), Any(Oval(p, -0.1f, 0.34f, 0.055f, 0.08f), Oval(p, 0.1f, 0.34f, 0.055f, 0.08f), Oval(p, 0f, 0.13f, 0.05f, 0.075f)));
            float parting = Any(Line(p, -0.19f, 0f, -0.25f, -0.36f, 0.03f), Line(p, 0.19f, 0f, 0.25f, -0.36f, 0.03f));
            return Cut(shape, Any(face, parting));
        }

        static float Any(params float[] shapes) => Mathf.Min(shapes);

        static float Cut(float shape, float hole) => Mathf.Max(shape, -hole);

        static float Dot(Vector2 p, float x, float y, float radius) => Vector2.Distance(p, new Vector2(x, y)) - radius;

        static float Oval(Vector2 p, float x, float y, float rx, float ry) =>
            (new Vector2((p.x - x) / rx, (p.y - y) / ry).magnitude - 1f) * Mathf.Min(rx, ry);

        static float Diamond(Vector2 p, float x, float y, float reach) => (Mathf.Abs(p.x - x) + Mathf.Abs(p.y - y) - reach) * 0.7071f;

        static float Box(Vector2 p, float x, float y, float halfWidth, float halfHeight, float round)
        {
            var q = new Vector2(Mathf.Abs(p.x - x) - halfWidth + round, Mathf.Abs(p.y - y) - halfHeight + round);
            return Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - round;
        }

        static float Line(Vector2 p, float ax, float ay, float bx, float by, float thickness)
        {
            var a = new Vector2(ax, ay);
            var along = new Vector2(bx, by) - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, along) / along.sqrMagnitude);
            return Vector2.Distance(p, a + along * t) - thickness;
        }
    }
}
