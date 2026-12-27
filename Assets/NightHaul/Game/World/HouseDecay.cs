using System.Collections.Generic;
using System.Linq;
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
        /// <summary>From the middle of a wall to just in front of its paper.</summary>
        internal const float WallFace = 0.108f;

        public static readonly Vector3 MantelCandle = new Vector3(-7.68f, 1.2f, 4.85f);

        /// <summary>Candle clusters: where they stand. The lighting places a baked light over each.</summary>
        public static readonly Vector3[] Candles =
        {
            new Vector3(-1.62f, 0.78f, 6f), MantelCandle, new Vector3(6.7f, 0.92f, 6.66f), new Vector3(-4.95f, 0.94f, 9.55f),
            new Vector3(-5.4f, 3.65f, 5.62f), new Vector3(-5.8f, 3.64f, 8.4f), new Vector3(-1.62f, 3.78f, 7.72f), new Vector3(7.5f, 4.2f, 1.05f), new Vector3(2.45f, 3.03f, 11.45f),
            new Vector3(-2.4f, -2.1f, 0.5f), new Vector3(-4.6f, -2.11f, 7f), new Vector3(4.25f, -2.97f, 10.5f), new Vector3(2.45f, -2.97f, 0.7f),
            new Vector3(5.2f, 0.87f, 11.5f), new Vector3(7.6f, 0.03f, 10.7f), new Vector3(-7.6f, 3.03f, 6.5f), new Vector3(7.6f, 3.03f, 10.2f),
        };

        static readonly Vector3[] BurntOut = { new Vector3(3.2f, -2.97f, 10.9f), new Vector3(5.2f, -2.97f, 11f), new Vector3(-3.25f, 3.03f, 7.75f) };

        public static void Build(Transform parent, HousePalette p)
        {
            Transform Room(string name) => Group(parent, name + " Decay", Vector3.up * HousePlan.Find(name).Y);
            Hall(Room("Hallway"), p);
            Living(Room("Living Room"), p);
            Kitchen(Room("Kitchen"), p);
            Dining(Room("Dining Room"), p);
            Laundry(Room("Laundry"), p);
            Washroom(Room("Washroom"), p);
            Master(Room("Master Bedroom"), p);
            Dressing(Room("Dressing Room"), p);
            Child(Room("Child's Room"), p);
            Landing(Room("Landing"), p);
            Office(Room("Office"), p);
            Bathroom(Room("Bathroom"), p);
            Basement(Room("Cellar"), Room("Boiler Room"), Room("Long Room"), p);

            HouseRot.Build(parent, p);

            var webs = Group(parent, "Webs");
            foreach (int level in new[] { HousePlan.Basement, HousePlan.Ground, HousePlan.Upstairs })
            {
                var storey = Group(webs, HousePlan.NameOf(level), Vector3.up * HousePlan.HeightOf(level));
                foreach (var room in HousePlan.Rooms)
                {
                    if (room.Level == level)
                    {
                        // The cellar's far corner is behind the wall of the stairs.
                        bool cellar = room.Name == "Cellar";
                        Webs(storey, p, cellar ? Rect.MinMaxRect(room.Floor.xMin, room.Floor.yMin, HousePlan.Stairs.xMin, room.Floor.yMax) : room.Floor);
                    }
                }
            }
            var candles = Group(parent, "Candles");
            foreach (var storey in Candles.Concat(BurntOut).GroupBy(place => Mathf.FloorToInt((place.y + 0.1f) / HousePlan.StoreyHeight)))
            {
                var lit = Group(candles, HousePlan.NameOf(storey.Key));
                foreach (var place in storey)
                {
                    Cluster(lit, p, place, burning: !BurntOut.Contains(place));
                }
            }
            DeadTree(parent, p, new Vector3(-7.6f, 0f, -4.4f), 5);
            DeadTree(parent, p, new Vector3(9.6f, 0f, -4.8f), 12);
        }

        // ---------- ground floor ----------

        static void Hall(Transform r, HousePalette p)
        {
            Model(r, p, "wheelchair_01", new Vector3(1.25f, Floor, 11.3f), 205f);
            Solid(r, "Wheelchair", new Vector3(1.25f, 0.5f, 11.3f), new Vector3(0.8f, 1f, 0.9f));
            Leaves(r, p, new Vector3(0f, 0f, 1f), new Vector2(1.6f, 1f), 70, 21);
            Card(r, "Blood Trail", new Vector3(-0.72f, 0.047f, 5.2f), Quaternion.Euler(-90f, 180f, 0f), new Vector2(1f, 4.4f), p.BloodTrail);
            Card(r, "Hands", new Vector3(0.3f - WallFace - 0.004f, 1.15f, 6.7f), Quaternion.Euler(0f, -90f, 0f), new Vector2(0.62f, 0.62f), p.BloodHands);
            Damp(r, p, new Vector3(-2f + WallFace, 0f, 8f), 90f, 1.5f);
            Damp(r, p, new Vector3(2f - WallFace, 0f, 2.9f), -90f, 0.9f);
            Damp(r, p, new Vector3(0.2f, 0f, HousePlan.Back - WallFace), 180f, 2f);
        }

        static void Living(Transform r, HousePalette p)
        {
            Sheet(r, p, new Vector3(-5f, Floor, 0.92f),
                (new Rect(-1.06f, -0.45f, 2.12f, 0.3f), 0.88f), (new Rect(-1.06f, -0.3f, 0.2f, 0.72f), 0.64f),
                (new Rect(0.86f, -0.3f, 0.2f, 0.72f), 0.64f), (new Rect(-0.9f, -0.3f, 1.8f, 0.74f), 0.48f));
            Leaves(r, p, new Vector3(-7.3f, 0f, 2.6f), new Vector2(0.6f, 0.9f), 40, 22);
            Leaves(r, p, new Vector3(-7.1f, 0f, 4.2f), new Vector2(0.3f, 0.7f), 26, 23);
            Damp(r, p, new Vector3(-5f, 0f, WallFace), 0f, 1.1f);
            Damp(r, p, new Vector3(-6.5f, 0f, 7f - WallFace), 180f, 1.9f);
            Damp(r, p, new Vector3(-2f - WallFace, 0f, 4.4f), -90f, 1.5f);
        }

        static void Kitchen(Transform r, HousePalette p)
        {
            var fallen = Group(r, "Fallen Chair", new Vector3(-3.2f, 0.32f, 7.7f));
            fallen.localRotation = Quaternion.Euler(0f, 155f, 90f);
            Model(fallen, p, "painted_wooden_chair_02", Vector3.zero);
            Scatter(r, "Broken Plates", p.Enamel, new Vector3(-4.2f, Floor, 10.8f), new Vector2(0.9f, 0.35f), 26, 0.03f, 0.09f, 0.006f, 31);
            Leaves(r, p, new Vector3(-5f, 0f, 10.9f), new Vector2(1f, 0.4f), 26, 24);
            Damp(r, p, new Vector3(HousePlan.Left + WallFace, 0f, 10f), 90f, 1.9f);
            Damp(r, p, new Vector3(-2f - WallFace, 0f, 7.9f), -90f, 1.5f);
            Damp(r, p, new Vector3(-6.4f, 0f, 7f + WallFace), 0f, 1.4f);
        }

        static void Dining(Transform r, HousePalette p)
        {
            var fallen = Group(r, "Fallen Chair", new Vector3(6.3f, 0.32f, 2.3f));
            fallen.localRotation = Quaternion.Euler(0f, 35f, 90f);
            Model(fallen, p, "painted_wooden_chair_02", Vector3.zero);
            Solid(fallen, "Chair", new Vector3(0f, 0.6f, 0f), new Vector3(0.6f, 1.2f, 0.6f));
            Scatter(r, "Broken Plates", p.Enamel, new Vector3(4.2f, Floor, 2.6f), new Vector2(0.7f, 0.5f), 22, 0.03f, 0.09f, 0.006f, 33);
            Leaves(r, p, new Vector3(6.2f, 0f, 0.7f), new Vector2(1f, 0.4f), 34, 25);
            Damp(r, p, new Vector3(7.5f, 0f, 7f - WallFace), 180f, 0.9f);
            Damp(r, p, new Vector3(HousePlan.Right - WallFace, 0f, 1.6f), -90f, 1.8f);
            Damp(r, p, new Vector3(2f + WallFace, 0f, 5.8f), 90f, 1.8f);
        }

        static void Laundry(Transform r, HousePalette p)
        {
            Damp(r, p, new Vector3(2.7f, 0f, HousePlan.Back - WallFace), 180f, 1.1f);
            Damp(r, p, new Vector3(5.6f - WallFace, 0f, 8.2f), -90f, 1.8f);
            Card(r, "Stain", new Vector3(3.8f, 0.04f, 10.6f), Quaternion.Euler(-90f, 95f, 0f), new Vector2(0.8f, 1.6f), p.BloodTrail);
        }

        static void Washroom(Transform r, HousePalette p)
        {
            Damp(r, p, new Vector3(6.8f, 0f, HousePlan.Back - WallFace), 180f, 1.8f);
            Damp(r, p, new Vector3(HousePlan.Right - WallFace, 0f, 10.3f), -90f, 1.8f);
            Scatter(r, "Tiles", p.WallTile, new Vector3(7f, Floor, 8f), new Vector2(0.7f, 0.7f), 18, 0.04f, 0.1f, 0.01f, 36);
        }

        // ---------- upstairs ----------

        static void Master(Transform r, HousePalette p)
        {
            CeilingHole(r, p, new Vector2(-6.3f, 2.3f), 0.72f, 17);
            Card(r, "Hands", new Vector3(-3f, 1.35f, 6f - WallFace - 0.004f), Quaternion.Euler(0f, 180f, 0f), new Vector2(0.66f, 0.66f), p.BloodHands);
            Card(r, "Stain", new Vector3(-3.9f, 0.04f, 2.9f), Quaternion.Euler(-90f, 70f, 0f), new Vector2(1f, 1.7f), p.BloodTrail);
            Leaves(r, p, new Vector3(-3.8f, 0f, 0.6f), new Vector2(1f, 0.4f), 34, 26);
            Damp(r, p, new Vector3(-5f, 0f, WallFace), 0f, 1.1f);
            Damp(r, p, new Vector3(HousePlan.Left + WallFace, 0f, 4.8f), 90f, 1.8f);
            Damp(r, p, new Vector3(-2f - WallFace, 0f, 4.8f), -90f, 1.6f);
        }

        static void Dressing(Transform r, HousePalette p)
        {
            // Something tall stands at the end of the rail under a sheet.
            Sheet(r, p, new Vector3(-7.55f, Floor, 7.5f), (new Rect(-0.09f, -0.09f, 0.18f, 0.18f), 1.74f), (new Rect(-0.2f, -0.12f, 0.4f, 0.22f), 1.42f));
            Solid(r, "Covered Figure", new Vector3(-7.55f, 0.85f, 7.5f), new Vector3(0.6f, 1.7f, 0.5f));
            Damp(r, p, new Vector3(-5f, 0f, 6f + WallFace), 0f, 2f);
        }

        static void Child(Transform r, HousePalette p)
        {
            Leaves(r, p, new Vector3(-7.4f, 0f, 10.4f), new Vector2(0.5f, 0.7f), 26, 27);
            Damp(r, p, new Vector3(-6.7f, 0f, HousePlan.Back - WallFace), 180f, 1.9f);
            Damp(r, p, new Vector3(-7f, 0f, 8f + WallFace), 0f, 1.6f);
            Damp(r, p, new Vector3(-2f - WallFace, 0f, 8.7f), -90f, 1.2f);
        }

        static void Landing(Transform r, HousePalette p)
        {
            Card(r, "Hands", new Vector3(-2f + WallFace + 0.004f, 1.3f, 8.7f), Quaternion.Euler(0f, 90f, 0f), new Vector2(0.6f, 0.6f), p.BloodHands);
            Leaves(r, p, new Vector3(-0.8f, 0f, 11.2f), new Vector2(0.9f, 0.6f), 40, 28);
            Damp(r, p, new Vector3(2f - WallFace, 0f, 5.4f), -90f, 2.2f);
            Damp(r, p, new Vector3(-2f + WallFace, 0f, 6.4f), 90f, 1.4f);
            Damp(r, p, new Vector3(1.1f, 0f, HousePlan.Back - WallFace), 180f, 1.4f);
        }

        static void Office(Transform r, HousePalette p)
        {
            CeilingHole(r, p, new Vector2(3.6f, 2f), 0.62f, 3);
            var random = new Random(41);
            for (int i = 0; i < 15; i++)
            {
                var place = new Vector3(6.5f + Next(random, -0.7f, 0.5f), 0.035f + (i % 3) * 0.012f, 4.9f + Next(random, -0.8f, 0.8f));
                Trim(r, "Fallen Book", place, new Vector3(0.15f, 0.034f, 0.21f), p.Books[random.Next(p.Books.Length)])
                    .transform.localRotation = Quaternion.Euler(Next(random, -7f, 7f), Next(random, 0f, 360f), Next(random, -7f, 7f));
            }
            Scatter(r, "Papers", p.Candle, new Vector3(4.6f, Floor + 0.016f, 4.6f), new Vector2(1.5f, 0.8f), 24, 0.14f, 0.21f, 0.0015f, 42, flat: true);
            Damp(r, p, new Vector3(5f, 0f, WallFace), 0f, 1.1f);
            Damp(r, p, new Vector3(HousePlan.Right - WallFace, 0f, 1.6f), -90f, 1.8f);
            Damp(r, p, new Vector3(2f + WallFace, 0f, 5.4f), 90f, 1.7f);
        }

        static void Bathroom(Transform r, HousePalette p)
        {
            Card(r, "Blood Trail", new Vector3(3.4f, 0.047f, 9.9f), Quaternion.Euler(-90f, 172f, 0f), new Vector2(0.9f, 2.4f), p.BloodTrail);
            Damp(r, p, new Vector3(2.7f, 0f, HousePlan.Back - WallFace), 180f, 1.1f);
            Damp(r, p, new Vector3(2f + WallFace, 0f, 7.9f), 90f, 1.4f);
            Damp(r, p, new Vector3(5.6f - WallFace, 0f, 8.3f), -90f, 1.8f);
            Scatter(r, "Tiles", p.WallTile, new Vector3(5f, Floor, 8.3f), new Vector2(0.5f, 0.8f), 18, 0.04f, 0.1f, 0.01f, 37);
        }

        // ---------- under the house ----------

        static void Basement(Transform cellar, Transform boiler, Transform longRoom, HousePalette p)
        {
            Scatter(cellar, "Rubble", p.Rubble, new Vector3(-1.4f, Floor, 3.2f), new Vector2(1.2f, 1f), 40, 0.02f, 0.09f, 0f, 51);
            Scatter(cellar, "Broken Jar", p.Glass, new Vector3(-4.7f, Floor, 2.7f), new Vector2(0.4f, 0.4f), 14, 0.02f, 0.06f, 0.004f, 52);
            Damp(cellar, p, new Vector3(-6f + WallFace, 0f, 5f), 90f, 2f);
            Damp(cellar, p, new Vector3(-0.9f, 0f, WallFace), 0f, 2.2f);
            Scatter(boiler, "Rubble", p.Rubble, new Vector3(-2.2f, Floor, 11.2f), new Vector2(0.9f, 0.5f), 40, 0.02f, 0.1f, 0f, 53);
            Damp(boiler, p, new Vector3(-1.6f, 0f, HousePlan.Back - WallFace), 180f, 2f);
            Card(longRoom, "Blood Trail", new Vector3(4.6f, 0.03f, 9.1f), Quaternion.Euler(-90f, 180f, 0f), new Vector2(1.1f, 3f), p.BloodTrail);
            Card(longRoom, "Hands", new Vector3(3.4f, 1.3f, HousePlan.Back - WallFace - 0.004f), Quaternion.Euler(0f, 180f, 0f), new Vector2(0.7f, 0.7f), p.BloodHands);
            Damp(longRoom, p, new Vector3(6.5f - WallFace, 0f, 3.2f), -90f, 2.2f);
            Damp(longRoom, p, new Vector3(6.5f - WallFace, 0f, 9f), -90f, 2f);
            Damp(longRoom, p, new Vector3(2f + WallFace, 0f, 5.5f), 90f, 2.2f);
            FurniturePieces.Doll(longRoom, p, new Vector3(4.28f, 0.47f, 11.4f), 188f);
        }

        // ---------- pieces ----------

        internal static float Next(Random random, float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());

        internal static GameObject Card(Transform r, string name, Vector3 position, Quaternion rotation, Vector2 size, Material material)
        {
            var card = Part(r, name, ProceduralMesh.Card(size.x, size.y), position, material);
            card.transform.localRotation = rotation;
            card.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return card;
        }

        static void Damp(Transform r, HousePalette p, Vector3 wall, float yaw, float width) =>
            Card(r, "Damp", wall + Vector3.up * (HousePlan.WallHeight - 0.98f), Quaternion.Euler(0f, yaw, 0f), new Vector2(width, 1.8f), p.Damp);

        /// <summary>A web across each top corner of a room.</summary>
        static void Webs(Transform r, HousePalette p, Rect room)
        {
            const float Size = 0.95f;
            float inset = 0.13f + Size * 0.3f;
            foreach (var (x, z, yaw) in new[] { (room.xMin, room.yMin, 45f), (room.xMin, room.yMax, 135f), (room.xMax, room.yMax, 225f), (room.xMax, room.yMin, 315f) })
            {
                var centre = new Vector3(Mathf.MoveTowards(x, room.center.x, inset), HousePlan.WallHeight - 0.42f, Mathf.MoveTowards(z, room.center.y, inset));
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
            float ceiling = HousePlan.WallHeight;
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

        static void Cluster(Transform r, HousePalette p, Vector3 place, bool burning)
        {
            var random = new Random((int)(place.x * 100f + place.y * 31f + place.z * 10f));
            foreach (var (x, z) in new[] { (0f, 0f), (0.075f, 0.03f), (-0.05f, 0.065f) })
            {
                float height = Next(random, 0.05f, 0.17f);
                var candle = Group(r, "Candle", place + new Vector3(x, 0f, z));
                var wax = new[]
                {
                    new Vector2(0f, 0f), new Vector2(0.042f, 0f), new Vector2(0.036f, 0.008f), new Vector2(0.024f, 0.014f),
                    new Vector2(0.021f, height), new Vector2(0.015f, height - 0.004f), new Vector2(0f, height - 0.006f),
                };
                var flame = new[] { new Vector2(0f, 0f), new Vector2(0.007f, 0.012f), new Vector2(0.003f, 0.034f), new Vector2(0f, 0.045f) };
                Part(candle, "Wax", ProceduralMesh.Lathe(wax, 9), Vector3.zero, p.Candle);
                if (burning)
                {
                    Part(candle, "Flame", ProceduralMesh.Lathe(flame, 6), new Vector3(0f, height + 0.004f, 0f), p.Flame)
                        .GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                }
            }
        }

        static void DeadTree(Transform parent, HousePalette p, Vector3 position, int seed)
        {
            var tree = Group(parent, "Dead Tree", position);
            Solid(tree, "Trunk", new Vector3(0f, 1.2f, 0f), new Vector3(0.4f, 2.4f, 0.4f));
            Branch(tree, p, Vector3.zero, new Vector3(0.05f, 1f, 0.03f), 1.7f, 0.16f, 5, new Random(seed));
        }

        internal static void Branch(Transform tree, HousePalette p, Vector3 from, Vector3 direction, float length, float radius, int depth, Random random)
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
