using UnityEngine;
using static NightHaul.Game.HouseDecay;
using static NightHaul.Game.HouseParts;
using Random = System.Random;

namespace NightHaul.Game
{
    /// <summary>
    /// What the damp grew and what it brought down: stained ceilings, standing water, peeling paper, fungus, roots, hair.
    /// Nothing here has a collider. The mould on the walls themselves is part of their materials.
    /// </summary>
    static class HouseRot
    {
        const float Up = 0f, Right = 90f, Down = 180f, Left = -90f;
        const float PaperWidth = 0.53f;

        public static void Build(Transform parent, HousePalette p)
        {
            Transform rot = Group(parent, "Rot");
            Transform Room(string name) => rot.Find(name) ?? Group(rot, name, Vector3.up * HousePlan.Find(name).Y);

            // Each: room, middle, how wide.
            foreach (var (room, x, z, size) in new[]
            {
                ("Living Room", -3.5f, 5f, 2.2f), ("Kitchen", -6.7f, 10.4f, 2f), ("Hallway", -0.9f, 9.3f, 1.9f), ("Hallway", -0.9f, 2.2f, 1.3f), ("Dining Room", 3.5f, 5.4f, 2.2f),
                ("Laundry", 4.4f, 8.6f, 1.7f), ("Washroom", 6.9f, 10.6f, 1.7f), ("Master Bedroom", -6.3f, 2.3f, 2.6f), ("Child's Room", -4.2f, 10f, 2.2f), ("Landing", -0.8f, 9f, 2f),
                ("Office", 3.6f, 2f, 2.4f), ("Bathroom", 3.4f, 9.4f, 2f), ("Cellar", -3f, 4f, 2.6f), ("Boiler Room", -1f, 9.7f, 2f), ("Long Room", 4.3f, 6f, 2.6f),
            })
            {
                Card(Room(room), "Ceiling Stain", new Vector3(x, HousePlan.WallHeight - 0.006f, z), Quaternion.Euler(90f, x * 71f, 0f), new Vector2(size, size), p.Stain);
            }
            foreach (var (room, x, z, size) in new[]
            {
                ("Kitchen", -3.7f, 9.9f, 1.3f), ("Hallway", -1.1f, 9.4f, 1.2f), ("Laundry", 3.9f, 8.6f, 1.7f), ("Washroom", 6.7f, 9.6f, 1.4f), ("Bathroom", 4.4f, 9f, 1.8f),
                ("Cellar", -3f, 4f, 2.6f), ("Boiler Room", -1f, 9.7f, 1.9f), ("Long Room", 4.3f, 5.9f, 2.8f),
            })
            {
                Card(Room(room), "Puddle", new Vector3(x, 0.036f, z), Quaternion.Euler(-90f, x * 53f, 0f), new Vector2(size, size * 0.8f), p.Puddle);
            }
            foreach (var (room, x, z, facing) in new[]
            {
                ("Master Bedroom", -2f, 4.1f, Left), ("Child's Room", -3.4f, 12f, Down), ("Landing", 2f, 8.25f, Left), ("Cellar", -4.7f, 7.6f, Down), ("Long Room", 2f, 8.2f, Right),
            })
            {
                Card(Room(room), "Scratches", OnWall(x, z, facing, 0.006f, 1.2f), Quaternion.Euler(0f, facing, x * 3f), new Vector2(0.62f, 0.85f), p.Scratches);
            }
            // The last number is how high the paper still holds.
            foreach (var (room, x, z, facing, holds) in new[]
            {
                ("Living Room", -2f, 5.9f, Left, 1.45f), ("Living Room", -5.25f, 7f, Down, 1.75f), ("Hallway", -2f, 5.1f, Right, 1.4f), ("Hallway", -1.5f, 12f, Down, 1.65f),
                ("Dining Room", 2f, 3.5f, Right, 1.2f), ("Dining Room", 5.6f, 7f, Down, 1.6f), ("Master Bedroom", -2f, 1.2f, Left, 1.55f), ("Master Bedroom", -4.4f, 6f, Down, 1.75f),
                ("Child's Room", -5.3f, 8f, Up, 1.4f), ("Landing", -2f, 4.6f, Right, 1.3f), ("Landing", 2f, 11.2f, Left, 1.55f), ("Office", 2f, 3.6f, Right, 1.5f),
            })
            {
                PeelingPaper(Room(room), p, OnWall(x, z, facing, 0f, holds), facing);
            }
            foreach (var (room, x, z, facing, height) in new[]
            {
                ("Living Room", -2f, 6.65f, Left, 0.5f), ("Kitchen", -8f, 7.35f, Right, 0.7f), ("Laundry", 5.6f, 7.4f, Left, 0.6f), ("Washroom", 7.6f, 12f, Down, 0.6f),
                ("Master Bedroom", -8f, 5.6f, Right, 0.6f), ("Bathroom", 5.6f, 7.5f, Left, 0.7f), ("Cellar", -6f, 2.2f, Right, 0.8f), ("Boiler Room", -0.4f, 12f, Down, 0.7f),
                ("Long Room", 6.5f, 6.3f, Left, 0.8f),
            })
            {
                Fungus(Room(room), p, OnWall(x, z, facing, -0.008f, height), facing);
            }
            foreach (var (room, x, z) in new[] { ("Cellar", -4.6f, 5.3f), ("Cellar", -1.6f, 1.5f), ("Boiler Room", -5f, 8.5f), ("Long Room", 3.2f, 3.4f), ("Long Room", 5.7f, 8.4f) })
            {
                var random = new Random((int)(x * 10f + z * 100f));
                for (int i = 0; i < 3; i++)
                {
                    var from = new Vector3(x + Next(random, -0.25f, 0.25f), HousePlan.WallHeight + 0.02f, z + Next(random, -0.25f, 0.25f));
                    Branch(Room(room), p, from, new Vector3(Next(random, -0.5f, 0.5f), -1f, Next(random, -0.5f, 0.5f)), Next(random, 0.2f, 0.32f), 0.022f, 3, random);
                }
            }
            LongHair(Room("Master Bedroom"), Room("Bathroom"), p);
            SeatedGuest(Room("Dining Room"), p);
        }

        /// <summary>A point just in front of a wall, given a spot on the wall's middle line and the way its face looks.</summary>
        static Vector3 OnWall(float x, float z, float facing, float gap, float height) =>
            new Vector3(x, height, z) + Quaternion.Euler(0f, facing, 0f) * Vector3.forward * (WallFace + gap);

        /// <summary>A width of paper that let go at the top and folded over itself, with bare plaster where it was.</summary>
        static void PeelingPaper(Transform r, HousePalette p, Vector3 at, float facing)
        {
            var strip = Group(r, "Peeling Paper", at, facing);
            float bare = HousePlan.WallHeight - 0.08f - at.y;
            Trim(strip, "Bare Plaster", new Vector3(0f, bare * 0.5f, -0.006f), new Vector3(PaperWidth, bare, 0.006f), p.KitchenWall);
            Part(strip, "Flap", ProceduralMesh.Peel(PaperWidth, Mathf.Min(bare * 0.8f, at.y - 0.35f)), new Vector3(0f, 0f, -0.002f), p.PaperBack);
        }

        /// <summary>Bracket fungus: caps growing out of the wall, half of each buried in it.</summary>
        static void Fungus(Transform r, HousePalette p, Vector3 at, float facing)
        {
            var colony = Group(r, "Fungus", at, facing);
            var random = new Random((int)(at.x * 10f + at.z * 100f));
            for (int i = 0; i < 18; i++)
            {
                float size = Next(random, 0.02f, 0.075f);
                float up = Next(random, -1f, 1f);
                var cap = Round(colony, "Cap", new Vector3(Next(random, -0.13f, 0.13f) * (1.2f - Mathf.Abs(up)), up * 0.32f, 0f), p.Fungus,
                    new Vector2(size * 0.35f, 0f), new Vector2(size * 0.94f, size * 0.12f), new Vector2(size, size * 0.24f), new Vector2(size * 0.7f, size * 0.44f), new Vector2(0f, size * 0.52f));
                cap.transform.localRotation = Quaternion.Euler(Next(random, -4f, 16f), Next(random, 0f, 360f), 0f);
            }
        }

        static void LongHair(Transform bedroom, Transform bathroom, HousePalette p)
        {
            // It hangs out of the hole in the ceiling...
            var hole = new Vector3(-6.25f, HousePlan.WallHeight + 0.05f, 2.35f);
            for (int i = 0; i < 6; i++)
            {
                var facing = Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward;
                Hair(bedroom, p, hole + facing * 0.05f, hole + facing * 0.09f + Vector3.down * (0.95f + i % 3 * 0.14f), facing, 0.42f);
            }
            // ...and over the side of the bath.
            foreach (var (x, length) in new[] { (3.42f, 0.44f), (3.62f, 0.52f) })
            {
                var rim = new Vector3(x, 0.622f, 11.005f);
                Hair(bathroom, p, rim, rim + new Vector3(0.03f, -length, -0.012f), Vector3.back, 0.36f);
                Hair(bathroom, p, new Vector3(x + 0.03f, 0.46f, 11.32f), rim + new Vector3(0f, 0.004f, -0.01f), Vector3.up, 0.36f);
            }
        }

        static void Hair(Transform r, HousePalette p, Vector3 root, Vector3 tip, Vector3 facing, float width)
        {
            var along = root - tip;
            Card(r, "Hair", (root + tip) * 0.5f, Quaternion.LookRotation(Vector3.ProjectOnPlane(facing, along), along), new Vector2(width, along.magnitude), p.Hair);
        }

        /// <summary>Somebody is still waiting at the dining table, under a dust sheet.</summary>
        static void SeatedGuest(Transform r, HousePalette p)
        {
            var guest = Group(r, "Seated Guest", new Vector3(5.8f, 0.02f, 4.7f), 196f);
            Part(guest, "Dust Sheet", ProceduralMesh.Drape(new[]
            {
                // The chair's back, then shoulders, head and lap.
                (new Rect(-0.24f, -0.34f, 0.48f, 0.12f), 1f), (new Rect(-0.23f, -0.25f, 0.46f, 0.2f), 1.1f), (new Rect(-0.08f, -0.19f, 0.16f, 0.18f), 1.4f), (new Rect(-0.26f, -0.3f, 0.52f, 0.58f), 0.64f),
            }), Vector3.zero, p.Sheet);
        }
    }
}
