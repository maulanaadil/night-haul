using UnityEngine;
using static NightHaul.Game.HouseParts;

namespace NightHaul.Game
{
    /// <summary>What the house wears on the outside: gable roof, chimney, pale trim and the front porch.</summary>
    static class HouseExterior
    {
        const float Eaves = HousePlan.StoreyHeight + HousePlan.WallHeight;
        const float Middle = HousePlan.Back * 0.5f;

        public static void Build(Transform parent, HousePalette p)
        {
            Bands(Group(parent, "Outside Trim"), p);
            Roof(Group(parent, "Roof", new Vector3(0f, Eaves + 0.1f, Middle)), p);
            Chimney(Group(parent, "Chimney", new Vector3(HousePlan.Left - 0.42f, 0f, 4.2f)), p);
            Porch(Group(parent, "Porch"), p);
        }

        /// <summary>Boards round the joints between the storeys, which also keep the moon out of them.</summary>
        static void Bands(Transform r, HousePalette p)
        {
            const float Out = 0.14f;
            foreach (var (y, height) in new[] { (HousePlan.WallHeight + 0.1f, 0.3f), (Eaves - 0.02f, 0.26f), (0.1f, 0.3f) })
            {
                var material = y < 1f ? p.Brick : p.Paint;
                foreach (var z in new[] { 0f, HousePlan.Back })
                {
                    float side = z > 1f ? 1f : -1f;
                    if (y > 1f)
                    {
                        Trim(r, "Band", new Vector3(0f, y, z + side * 0.04f), new Vector3(HousePlan.Right * 2f + Out * 2f, height, 0.2f), material);
                        continue;
                    }
                    foreach (var x in side > 0f ? new[] { -4.5f, 4.5f } : new[] { -4.55f, 4.55f })
                    {
                        Trim(r, "Footing", new Vector3(x, y, z + side * 0.115f), new Vector3(side > 0f ? 9f : 7.1f, height, 0.05f), material);
                    }
                }
                foreach (var x in new[] { -1f, 1f })
                {
                    float width = y > 1f ? 0.2f : 0.05f;
                    Trim(r, "Band", new Vector3(x * (HousePlan.Right + (y > 1f ? 0.04f : 0.115f)), y, Middle), new Vector3(width, height, HousePlan.Back + Out), material);
                }
            }
            foreach (var x in new[] { -1f, 1f })
            {
                foreach (var z in new[] { 0f, HousePlan.Back })
                {
                    Trim(r, "Corner Board", new Vector3(x * (HousePlan.Right + 0.03f), Eaves * 0.5f, z + (z > 1f ? 0.03f : -0.03f)), new Vector3(0.26f, Eaves, 0.26f), p.Paint, turnGrain: true);
                }
            }
        }

        static void Roof(Transform roof, HousePalette p)
        {
            const float Rise = 3.3f;
            const float HalfSpan = Middle + 0.7f;
            const float Length = 17.2f;
            float pitch = Mathf.Atan2(Rise, HalfSpan) * Mathf.Rad2Deg;
            float slope = Mathf.Sqrt(Rise * Rise + HalfSpan * HalfSpan);
            foreach (var side in new[] { -1f, 1f })
            {
                var slab = Trim(roof, "Roof Slope", new Vector3(0f, Rise * 0.5f, side * HalfSpan * 0.5f), new Vector3(Length, 0.12f, slope), p.Roof);
                slab.transform.localRotation = Quaternion.Euler(side * pitch, 0f, 0f);
                Trim(roof, "Gutter", new Vector3(0f, -0.04f, side * (HalfSpan + 0.04f)), new Vector3(Length, 0.18f, 0.12f), p.Paint);
                foreach (var end in new[] { -1f, 1f })
                {
                    var barge = Trim(roof, "Barge Board", new Vector3(end * Length * 0.5f, Rise * 0.5f - 0.04f, side * HalfSpan * 0.5f), new Vector3(0.05f, 0.24f, slope), p.Paint);
                    barge.transform.localRotation = Quaternion.Euler(side * pitch, 0f, 0f);
                }
            }
            const float Wall = Middle + 0.1f;
            const float Top = Rise * Wall / HalfSpan;
            foreach (var side in new[] { -1f, 1f })
            {
                var gable = Part(roof, "Gable", ProceduralMesh.Extrude(
                    new[] { new Vector2(-Wall, -0.05f), new Vector2(0f, Top), new Vector2(Wall, -0.05f) }, new Vector2(0f, 0.8f), 0.2f, 0.01f),
                    new Vector3(side * HousePlan.Right, 0f, 0f), p.Siding);
                gable.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                for (int i = 0; i < 6; i++)
                {
                    Trim(roof, "Loft Vent", new Vector3(side * (HousePlan.Right + 0.12f), 1.35f + i * 0.1f, 0f), new Vector3(0.04f, 0.055f, 0.62f), p.Paint);
                }
            }
        }

        static void Chimney(Transform r, HousePalette p)
        {
            Box(r, "Stack", new Vector3(0f, 4.6f, 0f), new Vector3(0.64f, 9.2f, 1.3f), p.Brick);
            Trim(r, "Cap", new Vector3(0f, 9.24f, 0f), new Vector3(0.8f, 0.16f, 1.46f), p.Concrete);
            foreach (var z in new[] { -0.3f, 0.3f })
            {
                Round(r, "Pot", new Vector3(0f, 9.32f, z), p.Brick, new Vector2(0.15f, 0f), new Vector2(0.12f, 0.36f), new Vector2(0.15f, 0.4f), new Vector2(0.1f, 0.4f));
            }
        }

        static void Porch(Transform r, HousePalette p)
        {
            const float Reach = 2.1f;
            const float HalfWidth = 2.6f;
            const float PostHeight = 2.55f;
            Trim(r, "Deck", new Vector3(0f, 0.012f, -Reach * 0.5f - 0.1f), new Vector3(HalfWidth * 2f + 0.2f, 0.04f, Reach), p.Fence, turnGrain: true);
            foreach (var x in new[] { -HalfWidth, -1.25f, 1.25f, HalfWidth })
            {
                Trim(r, "Post", new Vector3(x, PostHeight * 0.5f, -Reach), new Vector3(0.13f, PostHeight, 0.13f), p.Paint, turnGrain: true);
                Solid(r, "Post", new Vector3(x, PostHeight * 0.5f, -Reach), new Vector3(0.14f, PostHeight, 0.14f));
            }
            foreach (var side in new[] { -1f, 1f })
            {
                Railing(r, p, new Vector3(side * HalfWidth, 0f, -Reach), new Vector3(side * 1.25f, 0f, -Reach));
                Railing(r, p, new Vector3(side * HalfWidth, 0f, -Reach), new Vector3(side * HalfWidth, 0f, -0.15f));
            }
            Trim(r, "Beam", new Vector3(0f, PostHeight + 0.08f, -Reach), new Vector3(HalfWidth * 2f + 0.3f, 0.2f, 0.16f), p.Paint);
            foreach (var side in new[] { -1f, 1f })
            {
                Trim(r, "Beam", new Vector3(side * HalfWidth, PostHeight + 0.08f, -Reach * 0.5f), new Vector3(0.14f, 0.2f, Reach), p.Paint);
            }
            var roof = Group(r, "Porch Roof", new Vector3(0f, PostHeight + 0.42f, -Reach * 0.5f - 0.12f));
            roof.localRotation = Quaternion.Euler(-17f, 0f, 0f);
            Trim(roof, "Shingles", Vector3.zero, new Vector3(HalfWidth * 2f + 0.7f, 0.1f, Reach + 0.65f), p.Roof);
            Trim(r, "Porch Ceiling", new Vector3(0f, PostHeight + 0.14f, -Reach * 0.5f), new Vector3(HalfWidth * 2f, 0.03f, Reach), p.Ceiling);
        }

        static void Railing(Transform r, HousePalette p, Vector3 from, Vector3 to)
        {
            float length = Vector3.Distance(from, to);
            var run = Group(r, "Railing", from);
            run.localRotation = Quaternion.LookRotation(to - from);
            Solid(run, "Railing", new Vector3(0f, 0.45f, length * 0.5f), new Vector3(0.08f, 0.9f, length));
            foreach (var y in new[] { 0.14f, 0.88f })
            {
                Trim(run, "Rail", new Vector3(0f, y, length * 0.5f), new Vector3(0.06f, 0.05f, length), p.Paint);
            }
            int count = Mathf.RoundToInt(length / 0.15f);
            for (int i = 1; i < count; i++)
            {
                Trim(run, "Spindle", new Vector3(0f, 0.5f, length * i / count), new Vector3(0.03f, 0.7f, 0.03f), p.Paint);
            }
        }
    }
}
