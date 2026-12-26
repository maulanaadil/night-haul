using UnityEngine;
using static NightHaul.Game.FurniturePieces;
using static NightHaul.Game.HouseParts;

namespace NightHaul.Game
{
    /// <summary>Furnishes the three rooms under the house. They join in a ring, so nobody is trapped at the far end.</summary>
    static class HouseBasement
    {
        public static void Build(Transform f, HousePalette p)
        {
            Cellar(Room(f, "Cellar"), p);
            Boiler(Room(f, "Boiler Room"), p);
            LongRoom(Room(f, "Long Room"), p);
        }

        static void Cellar(Transform r, HousePalette p)
        {
            foreach (var z in new[] { 1.4f, 2.5f, 3.6f })
            {
                Furnish(r, p, "worn_metal_rack", new Vector3(-5.55f, 0f, z), 90f, new Vector3(0.92f, 1.9f, 0.6f));
            }
            Jars(r, p, 5);
            foreach (var (x, z, yaw) in new[] { (-5.4f, 6.95f, 20f), (-4.6f, 7f, 80f), (-5.42f, 6.1f, 140f) })
            {
                Furnish(r, p, "wine_barrel_01", new Vector3(x, 0f, z), yaw, new Vector3(0.7f, 0.87f, 0.7f));
            }
            Model(r, p, "wooden_table_02", new Vector3(-2.8f, 0.02f, 0.55f), 0f, 1.1f);
            Solid(r, "Workbench", new Vector3(-2.8f, 0.44f, 0.55f), new Vector3(1.24f, 0.88f, 0.78f));
            Furnish(r, p, "wooden_crate_01", new Vector3(-0.35f, 0f, 6.9f), 12f, new Vector3(0.8f, 0.4f, 0.6f));
            Model(r, p, "cardboard_box_01", new Vector3(-0.4f, 0.4f, 6.9f), 40f, 1.1f);
            Model(r, p, "old_tyre", new Vector3(-1.2f, 0.32f, 7.3f), 80f, 1.1f);
            Closet(r, p, "Old locker", new Vector3(-0.27f, 0f, 5f), -90f);
            Pillar(r, p, new Vector3(-2.4f, 0f, 4.1f));
            Rod(r, "Pipe", new Vector3(-5.95f, 2.6f, 0.5f), new Vector3(0.1f, 2.6f, 0.5f), 0.05f, p.Rust);
        }

        /// <summary>Preserves on the racks. Better not to look at what is in them.</summary>
        static void Jars(Transform r, HousePalette p, int seed)
        {
            var random = new System.Random(seed);
            foreach (var z in new[] { 1.4f, 2.5f, 3.6f })
            {
                foreach (var y in new[] { 0.68f, 1.2f })
                {
                    for (float along = -0.34f; along < 0.36f; along += 0.13f + (float)random.NextDouble() * 0.14f)
                    {
                        float size = 0.8f + (float)random.NextDouble() * 0.5f;
                        var place = new Vector3(-5.5f, y, z + along);
                        Round(r, "Jar", place, random.Next(3) == 0 ? p.Books[0] : p.Books[3], new Vector2(0f, 0f), new Vector2(0.045f * size, 0f), new Vector2(0.045f * size, 0.12f * size), new Vector2(0.03f * size, 0.14f * size));
                        Round(r, "Lid", place + Vector3.up * 0.14f * size, p.Steel, new Vector2(0.034f * size, 0f), new Vector2(0.034f * size, 0.018f), new Vector2(0f, 0.018f));
                    }
                }
            }
        }

        static void Boiler(Transform r, HousePalette p)
        {
            var boiler = Group(r, "Boiler", new Vector3(-4.7f, 0f, 11f), 180f);
            Solid(boiler, "Boiler", new Vector3(0f, 1f, 0f), new Vector3(1.3f, 2f, 1.3f));
            Round(boiler, "Tank", new Vector3(0f, 0.12f, 0f), p.Rust, new Vector2(0f, 0f), new Vector2(0.62f, 0f), new Vector2(0.62f, 0.08f), new Vector2(0.58f, 0.1f), new Vector2(0.58f, 1.5f),
                new Vector2(0.62f, 1.52f), new Vector2(0.62f, 1.6f), new Vector2(0.5f, 1.74f), new Vector2(0.16f, 1.84f), new Vector2(0.16f, 2.68f));
            Trim(boiler, "Fire Door", new Vector3(0f, 0.55f, 0.6f), new Vector3(0.5f, 0.42f, 0.06f), p.Black);
            for (int i = 0; i < 5; i++)
            {
                Trim(boiler, "Embers", new Vector3(-0.16f + i * 0.08f, 0.52f, 0.634f), new Vector3(0.028f, 0.24f, 0.006f), p.Embers);
            }
            Round(boiler, "Gauge", new Vector3(0.12f, 1.2f, 0.56f), p.Enamel, new Vector2(0.09f, 0f), new Vector2(0.09f, 0.03f), new Vector2(0f, 0.03f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            foreach (var (from, to) in new[]
            {
                (new Vector3(-4.7f, 2.45f, 11f), new Vector3(1.9f, 2.45f, 11f)), (new Vector3(-4.2f, 2.6f, 7.7f), new Vector3(-4.2f, 2.6f, 11.9f)),
                (new Vector3(-0.6f, 2.45f, 11f), new Vector3(-0.6f, 0f, 11f)), (new Vector3(-5.9f, 1f, 9.4f), new Vector3(-5.9f, 1f, 11f)),
                (new Vector3(-5.9f, 1f, 9.4f), new Vector3(-5.9f, 2.7f, 9.4f)),
            })
            {
                Rod(r, "Pipe", from, to, 0.055f, p.Rust);
            }
            Solid(r, "Pipe", new Vector3(-0.6f, 1.2f, 11f), new Vector3(0.14f, 2.4f, 0.14f));
            Furnish(r, p, "barrel_stove", new Vector3(-2.9f, 0f, 11.5f), 0f, new Vector3(0.6f, 0.86f, 0.6f));
            Furnish(r, p, "trashbag", new Vector3(-5.5f, 0f, 8.2f), 70f, new Vector3(0.5f, 0.5f, 0.44f));
            Closet(r, p, "Boiler cupboard", new Vector3(0.7f, 0f, 11.44f), 180f);
        }

        static void LongRoom(Transform r, HousePalette p)
        {
            Pillar(r, p, new Vector3(4.25f, 0f, 5.2f));
            Pillar(r, p, new Vector3(4.25f, 0f, 7.8f));
            // Washing hung out to dry where no sun has ever been.
            foreach (var (x, z, width, drop) in new[] { (3.1f, 3.6f, 0.9f, 1.8f), (5.5f, 4.4f, 0.7f, 2.0f), (3f, 6.5f, 0.75f, 2.05f), (5.4f, 7f, 0.95f, 1.7f), (3.2f, 8.4f, 0.6f, 1.95f) })
            {
                Rod(r, "Line", new Vector3(2.1f, 2.5f, z), new Vector3(6.4f, 2.46f, z), 0.005f, p.Rubber);
                HangingSheet(r, p, new Vector3(x, 2.48f, z), width, drop, (x * 13f) % 9f - 4f);
            }
            Furnish(r, p, "wheelchair_01", new Vector3(5.7f, 0f, 1.6f), -115f, new Vector3(0.8f, 1f, 0.9f));
            Chair(r, p, new Vector3(4.3f, 0.02f, 11.35f), 0f);
            Furnish(r, p, "cardboard_box_01", new Vector3(2.5f, 0f, 11.6f), 80f, new Vector3(0.5f, 0.42f, 0.6f), 1.2f);
        }
    }
}
