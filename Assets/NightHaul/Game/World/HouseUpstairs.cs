using UnityEngine;
using static NightHaul.Game.FurniturePieces;
using static NightHaul.Game.HouseParts;

namespace NightHaul.Game
{
    /// <summary>Furnishes the rooms round the landing.</summary>
    static class HouseUpstairs
    {
        public static void Build(Transform f, HousePalette p)
        {
            Master(Room(f, "Master Bedroom"), p);
            Dressing(Room(f, "Dressing Room"), p);
            Child(Room(f, "Child's Room"), p);
            Landing(Room(f, "Landing"), p);
            Office(Room(f, "Office"), p);
            Bathroom(Room(f, "Bathroom"), p);
            Linen(Room(f, "Linen Store"), p);
        }

        static void Master(Transform r, HousePalette p)
        {
            Rug(r, p, new Vector3(-4.1f, 0f, 3.5f), new Vector2(3f, 2.2f));
            Bed(r, p, new Vector3(-4.1f, 0f, 4.7f));
            Furnish(r, p, "ClassicNightstand_01", new Vector3(-5.4f, 0f, 5.62f), 180f, new Vector3(0.52f, 0.64f, 0.4f), 0.9f);
            Furnish(r, p, "GothicCommode_01", new Vector3(-2.35f, 0f, 0.95f), -90f, new Vector3(0.9f, 0.91f, 0.44f), 0.74f);
            Model(r, p, "ornate_mirror_01", new Vector3(-2.11f, 1.78f, 0.95f), -90f);
            Furnish(r, p, "Rockingchair_01", new Vector3(-7.1f, -0.08f, 3.4f), 58f, new Vector3(0.7f, 0.9f, 0.7f)).AddComponent<RockingChair>();
            Picture(r, p, new Vector3(-7.89f, 1.62f, 3.6f), 90f, -8f);
        }

        static void Dressing(Transform r, HousePalette p)
        {
            Closet(r, p, "Wardrobe", new Vector3(-2.56f, 0f, 7f), -90f);
            ClothesRail(r, p, new Vector3(-5.8f, 1.8f, 6.42f), new Vector3(-3.5f, 1.8f, 6.42f), 31);
            ClothesRail(r, p, new Vector3(-7f, 1.8f, 7.62f), new Vector3(-4.6f, 1.8f, 7.62f), 32);
            Trim(r, "Shelf", new Vector3(-4.65f, 2.0f, 6.32f), new Vector3(2.5f, 0.03f, 0.42f), p.DarkWood);
            Trim(r, "Shelf", new Vector3(-5.8f, 2.0f, 7.68f), new Vector3(2.6f, 0.03f, 0.42f), p.DarkWood);
            Model(r, p, "vintage_suitcase", new Vector3(-6f, 0.02f, 7.72f), 180f, 0.8f);
            Model(r, p, "cardboard_box_01", new Vector3(-5f, 2.02f, 6.32f), 14f, 0.8f);
        }

        static void Child(Transform r, HousePalette p)
        {
            IronBed(r, p, new Vector3(-6.7f, 0f, 9.15f), 0f);
            Doll(r, p, new Vector3(-6.62f, 0.62f, 8.55f), 14f);
            Furnish(r, p, "painted_wooden_nightstand", new Vector3(-5.8f, 0f, 8.4f), 0f, new Vector3(0.5f, 0.62f, 0.5f));
            Furnish(r, p, "SchoolDesk_01", new Vector3(-5f, 0f, 11.5f), 0f, new Vector3(0.71f, 0.8f, 0.55f));
            Chair(r, p, new Vector3(-4.9f, 0.02f, 10.8f), 9f);
            Model(r, p, "rubber_duck_toy", new Vector3(-4.8f, 0.89f, 11.5f), 150f, 0.6f);
            Rug(r, p, new Vector3(-4.6f, 0f, 9.9f), new Vector2(1.9f, 1.4f));
            var blocks = new System.Random(8);
            for (int i = 0; i < 11; i++)
            {
                float x = -4.7f + (float)blocks.NextDouble() * 1.3f;
                float z = 9.5f + (float)blocks.NextDouble() * 0.9f;
                Trim(r, "Toy Block", new Vector3(x, 0.075f, z), Vector3.one * 0.085f, p.Books[blocks.Next(p.Books.Length)])
                    .transform.localRotation = Quaternion.Euler(0f, (float)blocks.NextDouble() * 90f, 0f);
            }
            Picture(r, p, new Vector3(-4.95f, 1.6f, 8.11f), 0f, 7f, 0.8f);
        }

        static void Landing(Transform r, HousePalette p)
        {
            Rug(r, p, new Vector3(-0.85f, 0f, 6.3f), new Vector2(1.1f, 6.6f));
            Furnish(r, p, "vintage_day_bed", new Vector3(0f, 0f, 0.62f), 0f, new Vector3(1.97f, 0.6f, 0.85f), 0.95f);
            Model(r, p, "ClassicConsole_01", new Vector3(-1.63f, 0.02f, 7.2f), 90f, 0.8f);
            Solid(r, "Landing Table", new Vector3(-1.63f, 0.39f, 7.2f), new Vector3(0.47f, 0.78f, 1.23f));
            Picture(r, p, new Vector3(-1.89f, 1.68f, 5.5f), 90f, -12f);

            // The way into the loft: a hatch that has dropped open over the steps somebody left there.
            const float Top = HousePlan.WallHeight;
            Trim(r, "Loft", new Vector3(-1.25f, Top - 0.004f, 4.6f), new Vector3(0.74f, 0.012f, 0.9f), p.Black);
            foreach (var side in new[] { -1f, 1f })
            {
                Trim(r, "Hatch Frame", new Vector3(-1.25f + side * 0.41f, Top - 0.02f, 4.6f), new Vector3(0.08f, 0.05f, 1.06f), p.Paint);
                Trim(r, "Hatch Frame", new Vector3(-1.25f, Top - 0.02f, 4.6f + side * 0.49f), new Vector3(0.74f, 0.05f, 0.08f), p.Paint);
            }
            var flap = Group(r, "Hatch", new Vector3(-1.25f, Top - 0.03f, 5.04f));
            flap.localRotation = Quaternion.Euler(50f, 0f, 0f);
            Trim(flap, "Hatch Door", new Vector3(0f, 0f, 0.43f), new Vector3(0.72f, 0.025f, 0.86f), p.Paint);
            Rod(flap, "Pull Cord", new Vector3(0f, -0.02f, 0.8f), new Vector3(0f, -0.05f, 1.15f), 0.004f, p.Fence);
            Model(r, p, "wooden_ladder", new Vector3(-1.45f, 0.02f, 4.3f), 90f);
            Solid(r, "Steps", new Vector3(-1.45f, 0.65f, 4.3f), new Vector3(0.5f, 1.3f, 0.95f));
        }

        static void Office(Transform r, HousePalette p)
        {
            Rug(r, p, new Vector3(4.6f, 0f, 4.2f), new Vector2(3f, 2.4f));
            Model(r, p, "metal_office_desk", new Vector3(4.3f, 0.02f, 6.35f), 180f, 0.95f);
            Solid(r, "Desk", new Vector3(4.3f, 0.385f, 6.35f), new Vector3(1.9f, 0.77f, 0.9f));
            Furnish(r, p, "GreenChair_01", new Vector3(4.3f, 0f, 5.35f), 12f, new Vector3(0.6f, 0.6f, 0.6f));
            TableLamp(r, p, new Vector3(5f, 0.77f, 6.45f), 0.85f);
            Bookshelf(r, p, new Vector3(7.6f, 0.02f, 5.1f), -90f, 23);
            Furnish(r, p, "painted_wooden_cabinet", new Vector3(7.55f, 0f, 1.4f), -90f, new Vector3(1.2f, 1.2f, 0.6f));
            Model(r, p, "standing_picture_frame_01", new Vector3(7.5f, 1.2f, 1.7f), -105f);
            Model(r, p, "Shelf_01", new Vector3(2.12f, 0.02f, 4f), 90f, 0.95f);
            Solid(r, "Shelf", new Vector3(2.25f, 1f, 4f), new Vector3(0.28f, 2f, 0.95f));
            CaseBoard(Group(r, "Case Board", new Vector3(4.3f, 1.62f, 6.88f), 180f), p);
        }

        /// <summary>Whoever worked here was trying to understand what lives in the house.</summary>
        static void CaseBoard(Transform board, HousePalette p)
        {
            Trim(board, "Cork", Vector3.zero, new Vector3(1.6f, 0.95f, 0.03f), p.RugBorder);
            foreach (var side in new[] { -1f, 1f })
            {
                Trim(board, "Frame", new Vector3(side * 0.82f, 0f, 0.006f), new Vector3(0.05f, 1.04f, 0.045f), p.DarkWood, turnGrain: true);
                Trim(board, "Frame", new Vector3(0f, side * 0.5f, 0.006f), new Vector3(1.68f, 0.05f, 0.045f), p.DarkWood);
            }
            var pins = new[]
            {
                new Vector2(-0.62f, 0.26f), new Vector2(-0.2f, 0.33f), new Vector2(0.24f, 0.22f), new Vector2(0.6f, 0.3f),
                new Vector2(-0.5f, -0.2f), new Vector2(-0.02f, -0.16f), new Vector2(0.45f, -0.24f),
            };
            for (int i = 0; i < pins.Length; i++)
            {
                var paper = Trim(board, "Note", new Vector3(pins[i].x, pins[i].y - 0.07f, 0.02f), new Vector3(0.16f + i % 3 * 0.04f, 0.2f, 0.002f), i % 3 == 1 ? p.Books[4] : p.Candle);
                paper.transform.localRotation = Quaternion.Euler(0f, 0f, (i * 37 % 17) - 8f);
                if (i % 2 == 0)
                {
                    Trim(board, "Photograph", new Vector3(pins[i].x, pins[i].y - 0.06f, 0.022f), new Vector3(0.11f, 0.09f, 0.002f), p.Black);
                }
                Rod(board, "String", new Vector3(pins[i].x, pins[i].y, 0.028f), new Vector3(pins[5].x, pins[5].y, 0.028f), 0.002f, p.Books[0]);
            }
        }

        static void Bathroom(Transform r, HousePalette p)
        {
            Bathtub(r, p, new Vector3(3.8f, 0f, 11.42f), 0f);
            Toilet(r, p, new Vector3(2.5f, 0f, 7.75f), 90f);
            Basin(r, p, new Vector3(4.1f, 0f, 7.12f), 0f);
            Model(r, p, "ornate_mirror_01", new Vector3(4.1f, 1.7f, 7.12f), 0f);
            Rod(r, "Curtain Rail", new Vector3(2.12f, 2.1f, 10.95f), new Vector3(5.48f, 2.1f, 10.95f), 0.014f, p.Steel);
            HangingSheet(r, p, new Vector3(3f, 2.08f, 10.95f), 0.75f, 1.75f, 0f);
            Model(r, p, "wooden_bucket_01", new Vector3(5.2f, 0.02f, 7.5f), 30f);
            Solid(r, "Bucket", new Vector3(5.2f, 0.2f, 7.5f), new Vector3(0.36f, 0.4f, 0.36f));
        }

        static void Linen(Transform r, HousePalette p)
        {
            Closet(r, p, "Linen cupboard", new Vector3(7.44f, 0f, 11.2f), -90f);
            var random = new System.Random(77);
            foreach (var z in new[] { 8.1f, 9.15f })
            {
                var shelf = Group(r, "Linen Shelf", new Vector3(7.88f, 0f, z), -90f);
                Model(shelf, p, "Shelf_01", new Vector3(0f, 0.02f, 0f));
                Solid(shelf, "Shelf", new Vector3(0f, 1.04f, 0.14f), new Vector3(1f, 2.08f, 0.28f));
                foreach (var y in new[] { 0.42f, 0.98f, 1.54f })
                {
                    float x = -0.28f + (float)random.NextDouble() * 0.5f;
                    for (int fold = 0; fold < 3; fold++)
                    {
                        float slip = ((float)random.NextDouble() - 0.5f) * 0.03f;
                        Trim(shelf, "Folded Linen", new Vector3(x + slip, y - 0.045f + fold * 0.043f, 0.15f), new Vector3(0.33f, 0.038f, 0.2f), random.Next(3) == 0 ? p.Canvas : p.Sheet);
                    }
                }
            }
        }
    }
}
