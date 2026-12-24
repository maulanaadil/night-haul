using UnityEngine;
using static NightHaul.Game.HouseParts;

namespace NightHaul.Game
{
    /// <summary>
    /// Furnishes each room. Models are visual only; invisible boxes give the nav mesh, sight checks and
    /// physics simple shapes to work with.
    /// </summary>
    static class HouseFurniture
    {
        public static void Build(Transform f, HousePalette p)
        {
            Living(Group(f, "Living Room"), p);
            Kitchen(Group(f, "Kitchen"), p);
            Study(Group(f, "Study"), p);
            Bedroom(Group(f, "Bedroom"), p);
            Hall(Group(f, "Hallway"), p);
        }

        static void Living(Transform r, HousePalette p)
        {
            Rug(r, p, new Vector3(-6f, 0f, 2.5f), new Vector2(3.4f, 2.6f));
            Solid(r, "Sofa", new Vector3(-6f, 0.42f, 0.92f), new Vector3(2.17f, 0.84f, 0.95f));
            Model(r, p, "CoffeeTable_01", new Vector3(-6f, 0.02f, 2.8f), 0f, 0.84f);
            Solid(r, "Coffee Table", new Vector3(-6f, 0.23f, 2.8f), new Vector3(1.3f, 0.46f, 0.8f));
            Model(r, p, "ArmChair_01", new Vector3(-8.5f, 0.02f, 1.3f), 50f);
            Solid(r, "Armchair", new Vector3(-8.5f, 0.45f, 1.3f), new Vector3(0.8f, 0.9f, 0.8f));
            Fireplace(r, p);
            Bookshelf(r, p, new Vector3(-3.2f, 0.02f, 6.6f), 180f, 11);
            FloorLamp(r, p, new Vector3(-2.6f, 0.02f, 0.6f));
            Model(r, p, "side_table_tall_01", new Vector3(-9.5f, 0.02f, 0.5f));
            Model(r, p, "potted_plant_04", new Vector3(-9.5f, 0.78f, 0.5f), 40f, 1.3f);
            Solid(r, "Plant Stand", new Vector3(-9.5f, 0.4f, 0.5f), new Vector3(0.38f, 0.8f, 0.38f));
            Picture(r, p, new Vector3(-2.11f, 1.6f, 1.6f), -90f, 11f);
            Closet(r, p, "Coat closet", new Vector3(-9.45f, 0f, 6.1f), 90f);
        }

        static void Kitchen(Transform r, HousePalette p)
        {
            Solid(r, "Counter", new Vector3(-5.5f, 0.45f, 13.55f), new Vector3(6f, 0.9f, 0.7f));
            Cupboards(r, p, -8.5f, -7.28f);
            Cupboards(r, p, -6.72f, -2.5f);
            Model(r, p, "electric_stove", new Vector3(-7f, 0.02f, 13.53f), 180f, 1.03f);
            Trim(r, "Backsplash", new Vector3(-5.5f, 1.14f, 13.885f), new Vector3(6f, 0.5f, 0.02f), p.WallTile);
            WallCupboard(r, p, -8.5f, -7.4f);
            WallCupboard(r, p, -3.9f, -2.5f);
            Trim(r, "Extractor Hood", new Vector3(-7f, 1.72f, 13.68f), new Vector3(0.6f, 0.16f, 0.42f), p.Steel);
            Trim(r, "Extractor Pipe", new Vector3(-7f, 2.3f, 13.78f), new Vector3(0.26f, 1f, 0.22f), p.Steel);
            Trim(r, "Sink", new Vector3(-5.6f, 0.915f, 13.5f), new Vector3(0.62f, 0.012f, 0.42f), p.Steel);
            Trim(r, "Sink Bowl", new Vector3(-5.6f, 0.92f, 13.5f), new Vector3(0.5f, 0.008f, 0.32f), p.Black);
            Rod(r, "Tap", new Vector3(-5.6f, 0.92f, 13.77f), new Vector3(-5.6f, 1.2f, 13.77f), 0.014f, p.Steel);
            Rod(r, "Spout", new Vector3(-5.6f, 1.19f, 13.77f), new Vector3(-5.6f, 1.16f, 13.58f), 0.012f, p.Steel);
            Model(r, p, "brass_pot_01", new Vector3(-7.1f, 0.91f, 13.65f), 25f, 0.72f);
            Model(r, p, "wooden_cutting_board", new Vector3(-3.4f, 0.91f, 13.5f), 12f);
            Fridge(r, p);

            Solid(r, "Island", new Vector3(-6f, 0.45f, 10.4f), new Vector3(2.2f, 0.9f, 1.1f));
            Trim(r, "Island Base", new Vector3(-6f, 0.45f, 10.4f), new Vector3(2.04f, 0.84f, 0.94f), p.KitchenWood);
            Trim(r, "Island Plinth", new Vector3(-6f, 0.06f, 10.4f), new Vector3(1.96f, 0.1f, 0.86f), p.Black);
            Trim(r, "Island Top", new Vector3(-6f, 0.88f, 10.4f), new Vector3(2.2f, 0.05f, 1.1f), p.Marble);
            foreach (var side in new[] { -1f, 1f })
            {
                for (int i = 0; i < 4; i++)
                {
                    CupboardDoor(r, p, new Vector3(-6.75f + i * 0.5f, 0.47f, 10.4f + side * 0.475f), new Vector2(0.46f, 0.68f), side);
                }
            }
            Model(r, p, "wooden_bowl_02", new Vector3(-5.6f, 0.905f, 10.55f), 0f, 1.8f);
            Model(r, p, "brass_pan_01", new Vector3(-5.2f, 0.905f, 10.3f), 65f);

            Model(r, p, "wooden_table_02", new Vector3(-3.6f, 0.02f, 8.4f));
            Solid(r, "Table", new Vector3(-3.6f, 0.4f, 8.4f), new Vector3(1.13f, 0.8f, 0.71f));
            Chair(r, p, new Vector3(-3.6f, 0.02f, 9.05f), 174f);
            Model(r, p, "painted_wooden_cabinet", new Vector3(-2.42f, 0.02f, 12.75f), -90f);
            Solid(r, "Cabinet", new Vector3(-2.4f, 0.6f, 12.75f), new Vector3(0.6f, 1.2f, 1.2f));
            Closet(r, p, "Pantry", new Vector3(-9.45f, 0f, 8.2f), 90f);
        }

        static void Study(Transform r, HousePalette p)
        {
            Rug(r, p, new Vector3(6f, 0f, 3.6f), new Vector2(3.4f, 2.4f));
            Model(r, p, "metal_office_desk", new Vector3(6f, 0.02f, 6.3f), 180f, 0.95f);
            Solid(r, "Desk", new Vector3(6f, 0.385f, 6.3f), new Vector3(1.9f, 0.77f, 0.9f));
            Model(r, p, "GreenChair_01", new Vector3(6f, 0.02f, 5.35f), 12f);
            Solid(r, "Chair", new Vector3(6f, 0.3f, 5.35f), new Vector3(0.6f, 0.6f, 0.6f));
            TableLamp(r, p, new Vector3(6.7f, 0.77f, 6.4f), 0.85f);
            Bookshelf(r, p, new Vector3(9.6f, 0.02f, 4.5f), -90f, 23);
            Model(r, p, "painted_wooden_cabinet", new Vector3(3.2f, 0.02f, 0.4f));
            Solid(r, "Cabinet", new Vector3(3.2f, 0.6f, 0.42f), new Vector3(1.2f, 1.2f, 0.6f));
            Model(r, p, "standing_picture_frame_01", new Vector3(3.5f, 1.2f, 0.4f), -15f);
            Picture(r, p, new Vector3(2.11f, 1.66f, 5.3f), 90f, -7f);
        }

        static void Bedroom(Transform r, HousePalette p)
        {
            Rug(r, p, new Vector3(6.5f, 0f, 10.6f), new Vector2(3.2f, 2.2f));
            Bed(r, p, new Vector3(6.5f, 0f, 11.75f));
            Model(r, p, "ClassicNightstand_01", new Vector3(8f, 0.02f, 13.55f), 180f, 0.9f);
            Solid(r, "Nightstand", new Vector3(8f, 0.32f, 13.55f), new Vector3(0.52f, 0.64f, 0.4f));
            Model(r, p, "GothicCommode_01", new Vector3(2.33f, 0.02f, 8.4f), 90f, 0.74f);
            Solid(r, "Dresser", new Vector3(2.33f, 0.455f, 8.4f), new Vector3(0.44f, 0.91f, 0.9f));
            Model(r, p, "ornate_mirror_01", new Vector3(2.1f, 1.75f, 9.2f), 90f);
            Model(r, p, "Rockingchair_01", new Vector3(9.2f, -0.08f, 12.6f), -120f);
            Solid(r, "Rocking Chair", new Vector3(9.2f, 0.45f, 12.6f), new Vector3(0.7f, 0.9f, 0.7f));
            Closet(r, p, "Wardrobe", new Vector3(9.45f, 0f, 8.2f), -90f);
        }

        static void Hall(Transform r, HousePalette p)
        {
            Rug(r, p, new Vector3(0f, 0f, 6.6f), new Vector2(1.3f, 9.5f));
            Model(r, p, "ClassicConsole_01", new Vector3(-1.63f, 0.02f, 7f), 90f, 0.8f);
            Solid(r, "Hall Table", new Vector3(-1.63f, 0.39f, 7f), new Vector3(0.47f, 0.78f, 1.23f));
            Model(r, p, "standing_picture_frame_01", new Vector3(-1.65f, 0.78f, 7.35f), 75f);
            Model(r, p, "vintage_grandfather_clock_01", new Vector3(1.5f, 0.02f, 13.62f), 180f);
            Solid(r, "Grandfather Clock", new Vector3(1.5f, 1.1f, 13.62f), new Vector3(0.63f, 2.2f, 0.43f));
            Picture(r, p, new Vector3(-1.89f, 1.64f, 5.6f), 90f, 14f);
            Picture(r, p, new Vector3(1.89f, 1.68f, 7.4f), -90f, -5f, 0.8f);
        }

        // ---------- pieces ----------

        static void Rug(Transform r, HousePalette p, Vector3 center, Vector2 size)
        {
            Trim(r, "Rug Border", center + Vector3.up * 0.025f, new Vector3(size.x, 0.01f, size.y), p.RugBorder);
            Trim(r, "Rug", center + Vector3.up * 0.027f, new Vector3(size.x - 0.24f, 0.012f, size.y - 0.24f), p.Rug);
        }

        /// <summary>A picture that has slipped on its nail.</summary>
        static void Picture(Transform r, HousePalette p, Vector3 position, float yaw, float slip, float scale = 1f)
        {
            var nail = Group(r, "Picture", position, yaw);
            nail.localRotation *= Quaternion.Euler(0f, 0f, slip);
            Model(nail, p, "hanging_picture_frame_02", Vector3.zero, 0f, scale);
        }

        static void Chair(Transform r, HousePalette p, Vector3 position, float yaw)
        {
            Model(r, p, "painted_wooden_chair_01", position, yaw);
            Solid(r, "Kitchen Chair", position + Vector3.up * 0.45f, new Vector3(0.42f, 0.9f, 0.42f));
        }

        static void Fireplace(Transform r, HousePalette p)
        {
            var fire = Group(r, "Fireplace", new Vector3(-9.9f, 0f, 4.5f), 90f);
            Solid(fire, "Mantel", new Vector3(0f, 0.6f, 0.25f), new Vector3(1.8f, 1.2f, 0.5f));
            foreach (var x in new[] { -0.7f, 0.7f })
            {
                Trim(fire, "Brick Pier", new Vector3(x, 0.56f, 0.2f), new Vector3(0.4f, 1.12f, 0.4f), p.Brick);
            }
            Trim(fire, "Brick Lintel", new Vector3(0f, 0.95f, 0.2f), new Vector3(1f, 0.34f, 0.4f), p.Brick);
            Trim(fire, "Fire Back", new Vector3(0f, 0.4f, 0.02f), new Vector3(1f, 0.8f, 0.03f), p.Black);
            Trim(fire, "Hearth", new Vector3(0f, 0.04f, 0.38f), new Vector3(1.8f, 0.05f, 0.76f), p.Marble);
            Trim(fire, "Mantel Shelf", new Vector3(0f, 1.16f, 0.25f), new Vector3(1.9f, 0.08f, 0.5f), p.DarkWood);
            Trim(fire, "Chimney Breast", new Vector3(0f, 2f, 0.1f), new Vector3(1.5f, 1.6f, 0.2f), p.LivingWall);
            foreach (var (from, to) in new[] { (-0.3f, 0.25f), (0.28f, -0.2f), (-0.1f, 0.32f) })
            {
                Rod(fire, "Log", new Vector3(from, 0.14f, 0.12f), new Vector3(to, 0.2f, 0.28f), 0.055f, p.DarkWood);
            }
            Model(fire, p, "ornate_mirror_01", new Vector3(0f, 2f, 0.2f), 0f, 1.25f);
        }

        static void Bookshelf(Transform r, HousePalette p, Vector3 position, float yaw, int seed)
        {
            var shelf = Group(r, "Bookshelf", position, yaw);
            Model(shelf, p, "wooden_bookshelf_worn", Vector3.zero);
            Solid(shelf, "Bookshelf", new Vector3(0f, 1.03f, 0f), new Vector3(1.37f, 2.06f, 0.58f));
            var random = new System.Random(seed);
            foreach (var y in BookShelfHeights)
            {
                float x = -0.58f;
                while (x < 0.5f)
                {
                    float width = 0.022f + (float)random.NextDouble() * 0.03f;
                    if (random.Next(9) == 0)
                    {
                        x += 0.12f;
                        continue;
                    }
                    float height = 0.17f + (float)random.NextDouble() * 0.08f;
                    Trim(shelf, "Book", new Vector3(x + width * 0.5f, y + height * 0.5f, 0.08f), new Vector3(width - 0.002f, height, 0.16f), p.Books[random.Next(p.Books.Length)]);
                    x += width;
                }
            }
        }

        static readonly float[] BookShelfHeights = { 0.45f, 0.78f, 1.1f, 1.42f };

        static readonly Vector2[] LampFoot =
        {
            new Vector2(0f, 0f), new Vector2(0.14f, 0f), new Vector2(0.14f, 0.015f), new Vector2(0.04f, 0.035f), new Vector2(0.012f, 0.06f),
        };

        static void FloorLamp(Transform r, HousePalette p, Vector3 position)
        {
            var lamp = Group(r, "Floor Lamp", position);
            Solid(lamp, "Lamp", new Vector3(0f, 0.8f, 0f), new Vector3(0.16f, 1.6f, 0.16f));
            Round(lamp, "Foot", Vector3.zero, p.Brass, LampFoot);
            Rod(lamp, "Stem", new Vector3(0f, 0.05f, 0f), new Vector3(0f, 1.5f, 0f), 0.012f, p.Brass);
            LampShade(lamp, p, 1.4f, 0.24f, 0.15f, 0.3f);
        }

        static void TableLamp(Transform r, HousePalette p, Vector3 position, float scale)
        {
            var lamp = Group(r, "Table Lamp", position);
            lamp.localScale = Vector3.one * scale;
            Round(lamp, "Base", Vector3.zero, p.Brass,
                new Vector2(0f, 0f), new Vector2(0.09f, 0f), new Vector2(0.09f, 0.015f), new Vector2(0.03f, 0.03f), new Vector2(0.05f, 0.08f),
                new Vector2(0.065f, 0.14f), new Vector2(0.05f, 0.2f), new Vector2(0.015f, 0.24f), new Vector2(0.012f, 0.36f));
            LampShade(lamp, p, 0.32f, 0.16f, 0.09f, 0.2f);
        }

        static void LampShade(Transform lamp, HousePalette p, float y, float bottom, float top, float height)
        {
            var shade = Round(lamp, "Shade", new Vector3(0f, y, 0f), p.Shade, new Vector2(bottom, 0f), new Vector2(top, height));
            shade.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static void Cupboards(Transform r, HousePalette p, float x0, float x1)
        {
            float width = x1 - x0;
            float middle = (x0 + x1) * 0.5f;
            Trim(r, "Base Units", new Vector3(middle, 0.46f, 13.6f), new Vector3(width, 0.8f, 0.58f), p.KitchenWood);
            Trim(r, "Plinth", new Vector3(middle, 0.06f, 13.64f), new Vector3(width, 0.1f, 0.5f), p.Black);
            Trim(r, "Worktop", new Vector3(middle, 0.885f, 13.56f), new Vector3(width, 0.045f, 0.68f), p.Marble);
            Doors(r, p, x0, x1, 0.48f, 0.68f, 13.31f);
        }

        static void WallCupboard(Transform r, HousePalette p, float x0, float x1)
        {
            Trim(r, "Wall Unit", new Vector3((x0 + x1) * 0.5f, 1.85f, 13.72f), new Vector3(x1 - x0, 0.75f, 0.34f), p.KitchenWood);
            Doors(r, p, x0, x1, 1.85f, 0.7f, 13.55f);
        }

        static void Doors(Transform r, HousePalette p, float x0, float x1, float y, float height, float z)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / 0.55f));
            float width = (x1 - x0) / count;
            for (int i = 0; i < count; i++)
            {
                CupboardDoor(r, p, new Vector3(x0 + (i + 0.5f) * width, y, z - 0.006f), new Vector2(width - 0.02f, height), -1f);
            }
        }

        static void CupboardDoor(Transform r, HousePalette p, Vector3 center, Vector2 size, float facing)
        {
            var door = Group(r, "Cupboard Door", center, facing > 0f ? 0f : 180f);
            const float Rail = 0.06f;
            Trim(door, "Panel", Vector3.zero, new Vector3(size.x, size.y, 0.012f), p.KitchenWood, turnGrain: true);
            foreach (var side in new[] { -1f, 1f })
            {
                Trim(door, "Stile", new Vector3(side * (size.x - Rail) * 0.5f, 0f, 0.012f), new Vector3(Rail, size.y, 0.014f), p.KitchenWood, turnGrain: true);
                Trim(door, "Rail", new Vector3(0f, side * (size.y - Rail) * 0.5f, 0.012f), new Vector3(size.x - Rail * 2f, Rail, 0.014f), p.KitchenWood);
            }
            Rod(door, "Handle", new Vector3(size.x * 0.5f - 0.03f, -0.06f, 0.035f), new Vector3(size.x * 0.5f - 0.03f, 0.06f, 0.035f), 0.006f, p.Brass);
        }

        static void Fridge(Transform r, HousePalette p)
        {
            var fridge = Group(r, "Fridge", new Vector3(-9.45f, 0f, 13.45f), 180f);
            Solid(fridge, "Fridge", new Vector3(0f, 0.95f, 0f), new Vector3(0.8f, 1.9f, 0.8f));
            var outline = new[] { new Vector2(-0.38f, 0.08f), new Vector2(-0.38f, 1.8f), new Vector2(-0.3f, 1.88f), new Vector2(0.3f, 1.88f), new Vector2(0.38f, 1.8f), new Vector2(0.38f, 0.08f) };
            Part(fridge, "Cabinet", ProceduralMesh.Extrude(outline, new Vector2(0f, 1f), 0.68f, 0.03f), Vector3.zero, p.Enamel);
            foreach (var (y0, y1) in new[] { (0.1f, 1.28f), (1.3f, 1.86f) })
            {
                var door = new[] { new Vector2(-0.37f, y0), new Vector2(-0.37f, y1), new Vector2(0.37f, y1), new Vector2(0.37f, y0) };
                Part(fridge, "Door", ProceduralMesh.Extrude(door, new Vector2(0f, (y0 + y1) * 0.5f), 0.06f, 0.02f), new Vector3(0f, 0f, 0.37f), p.Enamel);
                Rod(fridge, "Handle", new Vector3(-0.29f, y0 + 0.14f, 0.43f), new Vector3(-0.29f, Mathf.Min(y1 - 0.1f, y0 + 0.5f), 0.43f), 0.012f, p.Steel);
            }
            Trim(fridge, "Base", new Vector3(0f, 0.05f, 0f), new Vector3(0.7f, 0.08f, 0.6f), p.Black);
        }

        // ---------- hiding spots ----------

        /// <summary>A walk-in closet. Its front faces <paramref name="yaw"/>.</summary>
        static void Closet(Transform parent, HousePalette p, string label, Vector3 floorCenter, float yaw)
        {
            var root = Group(parent, label, floorCenter, yaw);
            Box(root, "Body", new Vector3(0f, 1.05f, 0f), new Vector3(1.1f, 2.1f, 0.9f), p.Panel, GameLayers.Interactable, turnGrain: true);
            Trim(root, "Crown", new Vector3(0f, 2.13f, 0.02f), new Vector3(1.2f, 0.09f, 0.98f), p.DarkWood);
            Trim(root, "Plinth", new Vector3(0f, 0.06f, 0.02f), new Vector3(1.16f, 0.12f, 0.94f), p.DarkWood);
            foreach (var side in new[] { -1f, 1f })
            {
                Trim(root, "Side Post", new Vector3(side * 0.525f, 1.1f, 0.47f), new Vector3(0.06f, 1.98f, 0.04f), p.DarkWood, turnGrain: true);
                // Solid lower doors, louvred above so a hidden player can peek out between the slats.
                Trim(root, "Door", new Vector3(side * 0.25f, 0.7f, 0.46f), new Vector3(0.485f, 1.16f, 0.03f), p.DarkWood, turnGrain: true);
                Trim(root, "Door Panel", new Vector3(side * 0.25f, 0.7f, 0.478f), new Vector3(0.33f, 0.95f, 0.012f), p.Panel, turnGrain: true);
                Round(root, "Knob", new Vector3(side * 0.045f, 1.15f, 0.475f), p.Brass,
                    new Vector2(0f, 0f), new Vector2(0.01f, 0f), new Vector2(0.01f, 0.015f), new Vector2(0.02f, 0.025f), new Vector2(0.016f, 0.04f), new Vector2(0f, 0.045f))
                    .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            Trim(root, "Centre Post", new Vector3(0f, 1.67f, 0.47f), new Vector3(0.05f, 0.8f, 0.03f), p.DarkWood, turnGrain: true);
            for (int i = 0; i < 6; i++)
            {
                Trim(root, "Slat", new Vector3(0f, 1.36f + i * 0.12f, 0.47f), new Vector3(1.0f, 0.02f, 0.03f), p.DarkWood);
            }
            var view = Group(root, "View", new Vector3(0f, 1.62f, -0.25f));
            var exit = Group(root, "Exit", new Vector3(0f, 0.05f, 1.1f));
            root.gameObject.AddComponent<HidingSpot>().Configure(HidingKind.Closet, label, view, exit);
        }

        /// <summary>The bed has a gap under its footboard, which is what a hidden player looks out through.</summary>
        static void Bed(Transform parent, HousePalette p, Vector3 floorCenter)
        {
            const float Scale = 1.15f;
            var root = Group(parent, "Bed", floorCenter);
            Model(root, p, "GothicBed_01", new Vector3(0f, 0.02f, 0f), 180f, Scale);
            Solid(root, "Mattress", new Vector3(0f, 0.6f, 0f), new Vector3(1.6f, 0.24f, 2.2f), GameLayers.Interactable);
            Solid(root, "Headboard", new Vector3(0f, 0.85f, 1.15f), new Vector3(1.7f, 1.7f, 0.12f));
            Solid(root, "Footboard", new Vector3(0f, 0.65f, -1.07f), new Vector3(1.7f, 0.65f, 0.1f));
            var view = Group(root, "View", new Vector3(0f, 0.16f, -0.75f), 180f);
            var exit = Group(root, "Exit", new Vector3(0f, 0.05f, -1.75f), 180f);
            root.gameObject.AddComponent<HidingSpot>().Configure(HidingKind.UnderBed, "Under the bed", view, exit);
        }
    }
}
