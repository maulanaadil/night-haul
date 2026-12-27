using System;
using System.Collections.Generic;
using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>Small mesh generators for parts with no ready-made model. UVs are in metres so textures keep their real size.</summary>
    public static class ProceduralMesh
    {
        /// <summary>A box centred on the origin. With <paramref name="turnGrain"/> the texture runs along the other axis.</summary>
        /// <param name="place">Where the box sits on a bigger surface, so the texture carries on from its neighbours.</param>
        public static Mesh Box(Vector3 size, bool turnGrain = false, Vector3 place = default)
        {
            var b = new Builder();
            var h = size * 0.5f;
            var axes = new[] { Vector3.right, Vector3.up, Vector3.forward };
            for (int i = 0; i < 6; i++)
            {
                int axis = i / 2;
                var normal = axes[axis] * (i % 2 == 0 ? 1f : -1f);
                // Up faces run along X; side faces keep V vertical.
                var v = axis == 1 ? Vector3.forward : Vector3.up;
                var u = Vector3.Cross(normal, v);
                float halfU = Mathf.Abs(Vector3.Dot(u, h));
                float halfV = Mathf.Abs(Vector3.Dot(v, h));
                var center = Vector3.Scale(normal, h);
                b.Quad(center - u * halfU - v * halfV, center - u * halfU + v * halfV, center + u * halfU + v * halfV, center + u * halfU - v * halfV,
                    halfU * 2f, halfV * 2f, turnGrain, place == default ? Vector2.zero : new Vector2(Vector3.Dot(u, place) - halfU, Vector3.Dot(v, place) - halfV));
            }
            return b.Build("Box", flat: true);
        }

        /// <summary>Spins a side profile (radius, height), listed bottom to top, around Y.</summary>
        public static Mesh Lathe(IReadOnlyList<Vector2> profile, int segments = 20)
        {
            var b = new Builder();
            float along = 0f;
            for (int i = 0; i < profile.Count; i++)
            {
                along += i > 0 ? Vector2.Distance(profile[i], profile[i - 1]) : 0f;
                for (int s = 0; s <= segments; s++)
                {
                    float angle = s * Mathf.PI * 2f / segments;
                    b.Vertices.Add(new Vector3(Mathf.Cos(angle) * profile[i].x, profile[i].y, Mathf.Sin(angle) * profile[i].x));
                    b.Uvs.Add(new Vector2((float)s / segments, along));
                }
            }
            b.Grid(profile.Count, segments + 1);
            return b.Build("Lathe", flat: false);
        }

        /// <summary>A cloth hanging in soft folds, facing +Z and lined on the back, with its top edge centred on the origin.</summary>
        public static Mesh Curtain(float width, float height, int folds, float depth)
        {
            const float Thickness = 0.003f;
            var b = new Builder();
            int columns = folds * 6;
            foreach (bool back in new[] { false, true })
            {
                int first = b.Vertices.Count;
                for (int row = 0; row <= 4; row++)
                {
                    float down = row / 4f;
                    for (int c = 0; c <= columns; c++)
                    {
                        // Running the other way across turns the back to face -Z.
                        float across = (float)(back ? columns - c : c) / columns;
                        float wave = Mathf.Sin(across * folds * Mathf.PI * 2f + down * 0.7f) * depth * Mathf.Lerp(0.6f, 1f, down);
                        b.Vertices.Add(new Vector3((across - 0.5f) * width, -down * height, wave - (back ? Thickness : 0f)));
                        b.Uvs.Add(new Vector2(across * width * 1.4f, -down * height));
                    }
                }
                b.Grid(5, columns + 1, first);
            }
            return b.Build("Curtain", flat: false);
        }

        /// <summary>A strip of paper that has let go of a wall behind it: held along its foot at the origin, folded over towards +Z and hanging.</summary>
        public static Mesh Peel(float width, float length)
        {
            const float Thickness = 0.002f;
            const int Columns = 6;
            // Seen from the side: height, then distance from the wall.
            var fold = new[]
            {
                new Vector2(0f, 0f), new Vector2(0.07f, 0.008f), new Vector2(0.13f, 0.03f), new Vector2(0.155f, 0.065f), new Vector2(0.14f, 0.1f), new Vector2(0.08f, 0.125f),
                new Vector2(-0.05f, 0.13f), new Vector2(-0.25f, 0.11f), new Vector2(-0.5f, 0.085f), new Vector2(-0.75f, 0.075f), new Vector2(-0.9f, 0.09f), new Vector2(-0.95f, 0.12f), new Vector2(-0.93f, 0.15f),
            };
            for (int i = 0; i < fold.Length; i++)
            {
                fold[i].y *= length < 0.6f ? 0.75f : 1f;
                fold[i].x *= length;
            }
            var b = new Builder();
            foreach (bool back in new[] { false, true })
            {
                int first = b.Vertices.Count;
                float along = 0f;
                for (int row = 0; row < fold.Length; row++)
                {
                    var step = fold[Mathf.Min(row + 1, fold.Length - 1)] - fold[Mathf.Max(row - 1, 0)];
                    var outward = new Vector2(step.y, -step.x).normalized * (back ? 0f : Thickness);
                    along += row > 0 ? Vector2.Distance(fold[row], fold[row - 1]) : 0f;
                    float down = (float)row / (fold.Length - 1);
                    for (int c = 0; c <= Columns; c++)
                    {
                        float across = (float)(back ? Columns - c : c) / Columns - 0.5f;
                        // The loose end is torn narrower, twists a little and cups.
                        float x = across * width * Mathf.Lerp(1f, 0.72f + 0.1f * Mathf.Sin(row * 2.3f), down * down) + down * down * 0.05f;
                        float cup = (across * across - 0.08f) * 0.16f * down + across * 0.05f * down;
                        float torn = row == fold.Length - 1 ? Mathf.Sin(across * 23f) * 0.03f : 0f;
                        b.Vertices.Add(new Vector3(x, fold[row].x + outward.x + torn, Mathf.Max(0.001f, fold[row].y + outward.y + cup)));
                        b.Uvs.Add(new Vector2(across * width, along));
                    }
                }
                b.Grid(fold.Length, Columns + 1, first);
            }
            return b.Build("Peel", flat: false);
        }

        /// <summary>A flat card facing +Z, centred on the origin, showing its texture once.</summary>
        public static Mesh Card(float width, float height)
        {
            var b = new Builder();
            float x = width * 0.5f;
            float y = height * 0.5f;
            b.Quad(new Vector3(x, -y, 0f), new Vector3(x, y, 0f), new Vector3(-x, y, 0f), new Vector3(-x, -y, 0f), 1f, 1f, false);
            return b.Build("Card", flat: true);
        }

        /// <summary>A cloth thrown over boxes, given as floor areas and heights. It hangs in folds to the ground.</summary>
        public static Mesh Drape(IReadOnlyList<(Rect Area, float Height)> under)
        {
            const float Cell = 0.045f;
            const float Slope = 5.5f;
            var bounds = under[0].Area;
            float top = 0f;
            foreach (var (area, height) in under)
            {
                bounds = Rect.MinMaxRect(Mathf.Min(bounds.xMin, area.xMin), Mathf.Min(bounds.yMin, area.yMin), Mathf.Max(bounds.xMax, area.xMax), Mathf.Max(bounds.yMax, area.yMax));
                top = Mathf.Max(top, height);
            }
            float margin = top / Slope + 0.1f;
            int columns = Mathf.CeilToInt((bounds.width + margin * 2f) / Cell);
            int rows = Mathf.CeilToInt((bounds.height + margin * 2f) / Cell);
            var b = new Builder();
            for (int r = 0; r <= rows; r++)
            {
                for (int c = 0; c <= columns; c++)
                {
                    // Rows run from far to near so the cloth faces up.
                    var p = new Vector2(bounds.xMin - margin + c * Cell, bounds.yMax + margin - r * Cell);
                    float cloth = 0f;
                    foreach (var (area, height) in under)
                    {
                        var nearest = new Vector2(Mathf.Clamp(p.x, area.xMin, area.xMax), Mathf.Clamp(p.y, area.yMin, area.yMax));
                        float away = Vector2.Distance(p, nearest);
                        var side = p - nearest;
                        float fold = Mathf.Sin(Mathf.Atan2(side.y, side.x) * 9f + (nearest.x - nearest.y) * 24f) * 0.022f * Mathf.Clamp01(away * 12f);
                        cloth = Mathf.Max(cloth, height - Mathf.Max(0f, away + fold - 0.015f) * Slope);
                    }
                    float ripple = (Mathf.PerlinNoise(p.x * 7f + 9f, p.y * 7f + 5f) - 0.5f) * 0.035f;
                    b.Vertices.Add(new Vector3(p.x, Mathf.Max(0.004f, cloth + ripple), p.y));
                    b.Uvs.Add(new Vector2(p.x, p.y + cloth));
                }
            }
            b.Grid(rows + 1, columns + 1);
            return b.Build("Drape", flat: false);
        }

        /// <summary>Extrudes a clockwise outline in X/Y along Z, pulling the outline in at both ends for a rounded edge.</summary>
        public static Mesh Extrude(IReadOnlyList<Vector2> outline, Vector2 middle, float depth, float bevel)
        {
            var b = new Builder();
            float half = depth * 0.5f;
            var rings = new[] { (-half, bevel), (-half + bevel, 0f), (half - bevel, 0f), (half, bevel) };
            Vector3 Point(int i, (float z, float inset) ring)
            {
                var p = outline[i % outline.Count];
                p -= (p - middle).normalized * ring.inset;
                return new Vector3(p.x, p.y, ring.z);
            }
            for (int r = 0; r < rings.Length - 1; r++)
            {
                for (int i = 0; i < outline.Count; i++)
                {
                    var a = Point(i, rings[r]);
                    var c = Point(i + 1, rings[r + 1]);
                    b.Quad(a, Point(i, rings[r + 1]), c, Point(i + 1, rings[r]), Vector3.Distance(a, Point(i + 1, rings[r])), rings[r + 1].Item1 - rings[r].Item1, false);
                }
            }
            for (int i = 0; i < outline.Count; i++)
            {
                b.Triangle(new Vector3(middle.x, middle.y, -half), Point(i, rings[0]), Point(i + 1, rings[0]));
                b.Triangle(new Vector3(middle.x, middle.y, half), Point(i + 1, rings[3]), Point(i, rings[3]));
            }
            return b.Build("Extrusion", flat: true);
        }

        sealed class Builder
        {
            public readonly List<Vector3> Vertices = new List<Vector3>();
            public readonly List<Vector2> Uvs = new List<Vector2>();
            readonly List<int> triangles = new List<int>();

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float width, float height, bool turn, Vector2 from = default)
            {
                int first = Vertices.Count;
                Vertices.AddRange(new[] { a, b, c, d });
                var uv = new[] { new Vector2(0f, 0f), new Vector2(0f, height), new Vector2(width, height), new Vector2(width, 0f) };
                foreach (var p in uv)
                {
                    Uvs.Add(from + (turn ? new Vector2(p.y, p.x) : p));
                }
                triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }

            public void Triangle(Vector3 a, Vector3 b, Vector3 c)
            {
                int first = Vertices.Count;
                foreach (var p in new[] { a, b, c })
                {
                    Vertices.Add(p);
                    Uvs.Add(new Vector2(p.x, p.y));
                }
                triangles.AddRange(new[] { first, first + 1, first + 2 });
            }

            public void Grid(int rows, int columns, int first = 0)
            {
                for (int r = 0; r < rows - 1; r++)
                {
                    for (int c = 0; c < columns - 1; c++)
                    {
                        int a = first + r * columns + c;
                        int below = a + columns;
                        triangles.AddRange(new[] { a, below, a + 1, a + 1, below, below + 1 });
                    }
                }
            }

            public Mesh Build(string name, bool flat)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(Vertices);
                mesh.SetUVs(0, Uvs);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                if (!flat)
                {
                    WeldSeam(mesh);
                }
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }

            /// <summary>Averages normals where vertices share a position, so a round shape shows no seam.</summary>
            static void WeldSeam(Mesh mesh)
            {
                var positions = mesh.vertices;
                var normals = mesh.normals;
                var sums = new Dictionary<Vector3Int, Vector3>();
                Vector3Int Key(Vector3 p) => Vector3Int.RoundToInt(p * 5000f);
                for (int i = 0; i < positions.Length; i++)
                {
                    sums.TryGetValue(Key(positions[i]), out var sum);
                    sums[Key(positions[i])] = sum + normals[i];
                }
                for (int i = 0; i < positions.Length; i++)
                {
                    normals[i] = sums[Key(positions[i])].normalized;
                }
                mesh.normals = normals;
            }
        }
    }
}
