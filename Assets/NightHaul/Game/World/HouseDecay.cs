using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static NightHaul.Game.HouseParts;
using Random = System.Random;

namespace NightHaul.Game
{
    /// <summary>
    /// What years of neglect did to the house: broken boarded windows, fallen ceilings, debris, dust sheets,
    /// cobwebs, damp, blood, and the candles somebody still lights.
    /// </summary>
    static class HouseDecay
    {
        const float Floor = 0.02f;
        const float WallFace = 0.108f;

        /// <summary>Candle clusters: where they stand. The lighting places a baked light over each.</summary>
        public static readonly Vector3[] Candles =
        {
            new Vector3(-1.62f, 0.78f, 6.72f), new Vector3(5.35f, 0.77f, 6.42f), new Vector3(-9.68f, 1.2f, 5.12f),
            new Vector3(8f, 0.65f, 13.55f), new Vector3(-6.85f, 0.905f, 10.7f), new Vector3(-0.98f, 0.04f, 13.5f),
        };

        public static void Build(Transform parent, HousePalette p)
        {
            var hall = Group(parent, "Hall Decay");
            var living = Group(parent, "Living Decay");
            var kitchen = Group(parent, "Kitchen Decay");
            var study = Group(parent, "Study Decay");
            var bedroom = Group(parent, "Bedroom Decay");

            Hall(hall, p);
            Living(living, p);
            Kitchen(kitchen, p);
            Study(study, p);
            Bedroom(bedroom, p);
            foreach (var place in Candles)
            {
                Cluster(place.x > 2f ? (place.z < 7f ? study : bedroom) : place.x > -2f ? hall : place.z < 7f ? living : kitchen, p, place);
            }
            DeadTree(parent, p, new Vector3(-7.6f, 0f, -4.4f), 5);
            DeadTree(parent, p, new Vector3(9.6f, 0f, -4.8f), 12);
        }

        static void Hall(Transform r, HousePalette p)
        {
            Model(r, p, "wheelchair_01", new Vector3(-1.05f, Floor, 12.55f), 158f);
            Solid(r, "Wheelchair", new Vector3(-1.05f, 0.5f, 12.55f), new Vector3(0.8f, 1f, 0.9f));
            Model(r, p, "wooden_ladder", new Vector3(1.6f, Floor, 8.75f), 90f);
            Solid(r, "Ladder", new Vector3(1.62f, 0.65f, 8.75f), new Vector3(0.5f, 1.3f, 0.95f));

            CeilingHole(r, p, new Vector2(0.75f, 8.7f), 0.62f, 3);
            Leaves(r, p, new Vector3(0f, 0f, 1f), new Vector2(1.6f, 1f), 70, 21);
            Card(r, "Blood Trail", new Vector3(0.05f, 0.047f, 4.6f), Quaternion.Euler(-90f, 180f, 0f), new Vector2(1f, 4.4f), p.BloodTrail);
            Card(r, "Hands", new Vector3(2f - WallFace - 0.004f, 1.42f, 5.1f), Quaternion.Euler(0f, -90f, 0f), new Vector2(0.62f, 0.62f), p.BloodHands);
            Damp(r, p, new Vector3(-2f + WallFace, 0f, 8.6f), 90f, 1.9f);
            Damp(r, p, new Vector3(2f - WallFace, 0f, 1.6f), -90f, 1.7f);
            Damp(r, p, new Vector3(-0.6f, 0f, 14f - WallFace), 180f, 1.8f);
            Webs(r, p, new Rect(-2f, 0f, 4f, 14f));
        }

        static void Living(Transform r, HousePalette p)
        {
            Sheet(r, p, new Vector3(-6f, Floor, 0.92f),
                (new Rect(-1.06f, -0.45f, 2.12f, 0.3f), 0.88f), (new Rect(-1.06f, -0.3f, 0.2f, 0.72f), 0.64f),
                (new Rect(0.86f, -0.3f, 0.2f, 0.72f), 0.64f), (new Rect(-0.9f, -0.3f, 1.8f, 0.74f), 0.48f));

            Model(r, p, "wooden_crate_01", new Vector3(-2.45f, Floor, 1.8f), 90f);
            Model(r, p, "television_02", new Vector3(-2.45f, 0.36f, 1.78f), -84f, 1.15f);
            Solid(r, "Television", new Vector3(-2.45f, 0.42f, 1.8f), new Vector3(0.42f, 0.84f, 0.84f));
            Model(r, p, "cardboard_box_01", new Vector3(-4.3f, Floor, 6.62f), 100f, 1.15f);
            Model(r, p, "cardboard_box_01", new Vector3(-4.33f, 0.4f, 6.6f), 70f, 0.95f);
            Solid(r, "Boxes", new Vector3(-4.3f, 0.36f, 6.62f), new Vector3(0.6f, 0.72f, 0.48f));

            CeilingHole(r, p, new Vector2(-4.4f, 4.9f), 0.85f, 8);
            Leaves(r, p, new Vector3(-9.1f, 0f, 2.3f), new Vector2(0.8f, 1.2f), 50, 22);
            Leaves(r, p, new Vector3(-9.3f, 0f, 4.5f), new Vector2(0.3f, 0.7f), 26, 23);
            Damp(r, p, new Vector3(-7.9f, 0f, WallFace), 0f, 2.1f);
            Damp(r, p, new Vector3(-10f + WallFace, 0f, 3.1f), 90f, 1.4f);
            Damp(r, p, new Vector3(-2f - WallFace, 0f, 5.6f), -90f, 1.9f);
            Webs(r, p, new Rect(-10f, 0f, 8f, 7f));
        }

        static void Kitchen(Transform r, HousePalette p)
        {
            var fallen = Group(r, "Fallen Chair", new Vector3(-4.75f, 0.32f, 8.05f));
            fallen.localRotation = Quaternion.Euler(0f, 35f, 90f);
            Model(fallen, p, "painted_wooden_chair_02", Vector3.zero);
            Solid(fallen, "Chair", new Vector3(0f, 0.6f, 0f), new Vector3(0.6f, 1.2f, 0.6f));
            Model(r, p, "wooden_bucket_01", new Vector3(-2.5f, Floor, 11.75f), 30f);
            Solid(r, "Bucket", new Vector3(-2.5f, 0.2f, 11.75f), new Vector3(0.36f, 0.4f, 0.36f));
            Scatter(r, "Broken Plates", p.Enamel, new Vector3(-7.6f, Floor, 12.75f), new Vector2(0.9f, 0.4f), 26, 0.03f, 0.09f, 0.006f, 31);
            Leaves(r, p, new Vector3(-5f, 0f, 12.9f), new Vector2(1f, 0.4f), 26, 24);
            Damp(r, p, new Vector3(-10f + WallFace, 0f, 10.6f), 90f, 2.4f);
            Damp(r, p, new Vector3(-2f - WallFace, 0f, 8.1f), -90f, 1.8f);
            Damp(r, p, new Vector3(-8.6f, 0f, 7f + WallFace), 0f, 1.4f);
            Webs(r, p, new Rect(-10f, 7f, 8f, 7f));
        }

        static void Study(Transform r, HousePalette p)
        {
            // Something tall stands in the corner under a sheet.
            Sheet(r, p, new Vector3(2.62f, Floor, 6.4f), (new Rect(-0.09f, -0.09f, 0.18f, 0.18f), 1.74f), (new Rect(-0.2f, -0.12f, 0.4f, 0.22f), 1.42f));
            Solid(r, "Covered Figure", new Vector3(2.62f, 0.85f, 6.4f), new Vector3(0.6f, 1.7f, 0.5f));
            Model(r, p, "cardboard_box_01", new Vector3(9.45f, Floor, 3.25f), 80f, 1.2f);
            Solid(r, "Box", new Vector3(9.45f, 0.2f, 3.25f), new Vector3(0.6f, 0.42f, 0.5f));

            var random = new Random(41);
            for (int i = 0; i < 15; i++)
            {
                var place = new Vector3(8.5f + Next(random, -0.7f, 0.55f), 0.035f + (i % 3) * 0.012f, 4.6f + Next(random, -0.8f, 0.8f));
                Trim(r, "Fallen Book", place, new Vector3(0.15f, 0.034f, 0.21f), p.Books[random.Next(p.Books.Length)])
                    .transform.localRotation = Quaternion.Euler(Next(random, -7f, 7f), Next(random, 0f, 360f), Next(random, -7f, 7f));
            }
            Scatter(r, "Papers", p.Candle, new Vector3(6f, Floor + 0.016f, 4.2f), new Vector2(1.7f, 0.9f), 24, 0.14f, 0.21f, 0.0015f, 42, flat: true);
            Leaves(r, p, new Vector3(9.3f, 0f, 2.2f), new Vector2(0.5f, 0.9f), 34, 25);
            Damp(r, p, new Vector3(7.6f, 0f, WallFace), 0f, 2.2f);
            Damp(r, p, new Vector3(2f + WallFace, 0f, 1.6f), 90f, 1.7f);
            Damp(r, p, new Vector3(3.8f, 0f, 7f - WallFace), 180f, 2f);
            Webs(r, p, new Rect(2f, 0f, 8f, 7f));
        }

        static void Bedroom(Transform r, HousePalette p)
        {
            CeilingHole(r, p, new Vector2(4.1f, 11.6f), 0.75f, 17);
            Card(r, "Hands", new Vector3(4.6f, 1.35f, 7f + WallFace + 0.004f), Quaternion.identity, new Vector2(0.66f, 0.66f), p.BloodHands);
            Card(r, "Stain", new Vector3(6.4f, 0.04f, 9.55f), Quaternion.Euler(-90f, 70f, 0f), new Vector2(1f, 1.7f), p.BloodTrail);
            Leaves(r, p, new Vector3(4.6f, 0f, 13.4f), new Vector2(1f, 0.4f), 34, 26);
            Damp(r, p, new Vector3(6.5f, 0f, 14f - WallFace), 180f, 2.3f);
            Damp(r, p, new Vector3(10f - WallFace, 0f, 11f), -90f, 2f);
            Damp(r, p, new Vector3(2f + WallFace, 0f, 13f), 90f, 1.5f);
            Webs(r, p, new Rect(2f, 7f, 8f, 7f));
        }

        // ---------- pieces ----------

        static float Next(Random random, float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());

        static GameObject Card(Transform r, string name, Vector3 position, Quaternion rotation, Vector2 size, Material material)
        {
            var card = Part(r, name, ProceduralMesh.Card(size.x, size.y), position, material);
            card.transform.localRotation = rotation;
            card.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return card;
        }

        static void Damp(Transform r, HousePalette p, Vector3 wall, float yaw, float width) =>
            Card(r, "Damp", wall + Vector3.up * (HouseShell.WallHeight - 0.98f), Quaternion.Euler(0f, yaw, 0f), new Vector2(width, 1.8f), p.Damp);

        /// <summary>A web across each top corner of a room.</summary>
        static void Webs(Transform r, HousePalette p, Rect room)
        {
            const float Size = 0.95f;
            float inset = 0.13f + Size * 0.3f;
            foreach (var (x, z, yaw) in new[] { (room.xMin, room.yMin, 45f), (room.xMin, room.yMax, 135f), (room.xMax, room.yMax, 225f), (room.xMax, room.yMin, 315f) })
            {
                var centre = new Vector3(Mathf.MoveTowards(x, room.center.x, inset), HouseShell.WallHeight - 0.42f, Mathf.MoveTowards(z, room.center.y, inset));
                Card(r, "Cobweb", centre, Quaternion.Euler(-22f, yaw, 0f) * Quaternion.Euler(0f, 0f, 45f), new Vector2(Size, Size), p.Cobweb);
            }
        }

        static void Leaves(Transform r, HousePalette p, Vector3 centre, Vector2 spread, int count, int seed) =>
            Scatter(r, "Dead Leaves", p.Leaf, centre + Vector3.up * (Floor + 0.012f), spread, count, 0.035f, 0.075f, 0.002f, seed, flat: true);

        /// <summary>Loose bits lying around a point, thickest in the middle. They have no colliders.</summary>
        static void Scatter(Transform r, string name, Material material, Vector3 centre, Vector2 spread, int count, float small, float large, float thickness, int seed, bool flat = false)
        {
            var random = new Random(seed);
            for (int i = 0; i < count; i++)
            {
                float angle = Next(random, 0f, Mathf.PI * 2f);
                float reach = Mathf.Pow(Next(random, 0f, 1f), 0.75f);
                float size = Next(random, small, large);
                float height = thickness > 0f ? thickness : size * Next(random, 0.35f, 0.8f);
                float tilt = flat ? 9f : 40f;
                var place = centre + new Vector3(Mathf.Cos(angle) * spread.x * reach, height * 0.3f + (flat ? i % 5 * 0.002f : 0f), Mathf.Sin(angle) * spread.y * reach);
                Trim(r, name, place, new Vector3(size, height, size * Next(random, 0.5f, 1f)), material)
                    .transform.localRotation = Quaternion.Euler(Next(random, -tilt, tilt), Next(random, 0f, 360f), Next(random, -tilt, tilt));
            }
        }

        /// <summary>A hole into the dark loft, with laths hanging from it and what fell lying underneath.</summary>
        static void CeilingHole(Transform r, HousePalette p, Vector2 at, float radius, int seed)
        {
            var random = new Random(seed);
            const int points = 15;
            var outline = new Vector2[points];
            for (int i = 0; i < points; i++)
            {
                float angle = -i * Mathf.PI * 2f / points;
                outline[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius * Next(random, 0.62f, 1.08f);
            }
            float ceiling = HouseShell.WallHeight;
            var hole = Part(r, "Ceiling Hole", ProceduralMesh.Extrude(outline, Vector2.zero, 0.02f, 0.004f), new Vector3(at.x, ceiling - 0.004f, at.y), p.Black);
            hole.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            for (int i = 0; i < 9; i++)
            {
                float across = Mathf.Lerp(-0.72f, 0.72f, i / 8f) * radius;
                float length = radius * Next(random, 0.5f, 1.15f);
                float droop = i % 3 == 0 ? Next(random, 25f, 62f) : Next(random, 0f, 7f);
                var hinge = Group(r, "Lath", new Vector3(at.x + across, ceiling - 0.02f, at.y - radius * 0.72f));
                hinge.localRotation = Quaternion.Euler(droop, Next(random, -5f, 5f), 0f);
                Trim(hinge, "Lath", new Vector3(0f, 0f, length * 0.5f), new Vector3(0.036f, 0.01f, length), p.Fence, turnGrain: true);
            }
            var below = new Vector3(at.x, Floor, at.y);
            Scatter(r, "Rubble", p.Rubble, below, Vector2.one * radius * 0.75f, 46, 0.03f, 0.13f, 0f, seed + 100);
            Scatter(r, "Rubble", p.Rubble, below, Vector2.one * radius * 1.35f, 40, 0.012f, 0.045f, 0f, seed + 200);
            for (int i = 0; i < 6; i++)
            {
                Trim(r, "Splinter", below + new Vector3(Next(random, -0.6f, 0.6f), 0.05f + i * 0.012f, Next(random, -0.6f, 0.6f)), new Vector3(0.045f, 0.014f, Next(random, 0.3f, 0.85f)), p.Fence, turnGrain: true)
                    .transform.localRotation = Quaternion.Euler(Next(random, -10f, 10f), Next(random, 0f, 360f), 0f);
            }
        }

        static void Sheet(Transform r, HousePalette p, Vector3 position, params (Rect Area, float Height)[] under) =>
            Part(r, "Dust Sheet", ProceduralMesh.Drape(under), position, p.Sheet);

        static void Cluster(Transform r, HousePalette p, Vector3 place)
        {
            var random = new Random((int)(place.x * 100f + place.z * 10f));
            foreach (var (x, z) in new[] { (0f, 0f), (0.075f, 0.03f), (-0.05f, 0.065f) })
            {
                float height = Next(random, 0.05f, 0.17f);
                var candle = Group(r, "Candle", place + new Vector3(x, 0f, z));
                Round(candle, "Wax", Vector3.zero, p.Candle, new Vector2(0f, 0f), new Vector2(0.042f, 0f), new Vector2(0.036f, 0.008f), new Vector2(0.024f, 0.014f),
                    new Vector2(0.021f, height), new Vector2(0.015f, height - 0.004f), new Vector2(0f, height - 0.006f));
                Round(candle, "Flame", new Vector3(0f, height + 0.004f, 0f), p.Flame, new Vector2(0f, 0f), new Vector2(0.006f, 0.008f), new Vector2(0.007f, 0.016f), new Vector2(0.003f, 0.034f), new Vector2(0f, 0.045f))
                    .GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        static void DeadTree(Transform parent, HousePalette p, Vector3 position, int seed)
        {
            var tree = Group(parent, "Dead Tree", position);
            Solid(tree, "Trunk", new Vector3(0f, 1.2f, 0f), new Vector3(0.4f, 2.4f, 0.4f));
            Branch(tree, p, Vector3.zero, new Vector3(0.05f, 1f, 0.03f), 1.7f, 0.16f, 5, new Random(seed));
        }

        static void Branch(Transform tree, HousePalette p, Vector3 from, Vector3 direction, float length, float radius, int depth, Random random)
        {
            var to = from + direction.normalized * length;
            Part(tree, "Branch", ProceduralMesh.Lathe(new[] { new Vector2(radius, 0f), new Vector2(radius * 0.68f, length) }, depth > 2 ? 8 : 5), from, p.Bark)
                .transform.localRotation = Quaternion.FromToRotation(Vector3.up, direction);
            if (depth == 0)
            {
                return;
            }
            int forks = depth > 3 ? 2 : random.Next(2, 4);
            for (int i = 0; i < forks; i++)
            {
                var bent = direction.normalized + new Vector3(Next(random, -0.75f, 0.75f), Next(random, -0.25f, 0.35f), Next(random, -0.75f, 0.75f));
                Branch(tree, p, to, bent, length * Next(random, 0.6f, 0.82f), radius * 0.66f, depth - 1, random);
            }
        }
    }
}
