using UnityEngine;
using static NightHaul.Game.HouseParts;

namespace NightHaul.Game
{
    /// <summary>
    /// The furniture the rooms are filled with. Models are visual only; invisible boxes give the nav mesh,
    /// sight checks and physics simple shapes to work with.
    /// </summary>
    static class FurniturePieces
    {
        public static Transform Room(Transform furniture, string name) =>
            Group(furniture, name, Vector3.up * HousePlan.Find(name).Y);

        /// <summary>A model and the plain box that stands in for it, both on the floor.</summary>
        public static void Furnish(Transform r, HousePalette p, string model, Vector3 position, float yaw, Vector3 size, float scale = 1f)
        {
            var piece = Group(r, model, position, yaw);
            Model(piece, p, model, new Vector3(0f, 0.02f, 0f), 0f, scale);
            Solid(piece, "Body", new Vector3(0f, size.y * 0.5f, 0f), size);
        }

        /// <summary>Coats and dresses on a rail, close together, some slipping off.</summary>
        public static void ClothesRail(Transform r, HousePalette p, Vector3 from, Vector3 to, int seed)
        {
            Rod(r, "Rail", from, to, 0.016f, p.Steel);
            var random = new System.Random(seed);
            float Next(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            var cloth = new[] { p.Curtain, p.Sheet, p.RugBorder, p.Canvas, p.Curtain };
            float length = Vector3.Distance(from, to);
            float turn = Quaternion.LookRotation(to - from).eulerAngles.y;
            for (float along = 0.12f; along < length - 0.1f; along += Next(0.11f, 0.3f))
            {
                var hanger = Group(r, "Clothes", Vector3.Lerp(from, to, along / length), turn);
                hanger.localRotation *= Quaternion.Euler(0f, Next(-14f, 14f), Next(-4f, 4f));
                Rod(hanger, "Hanger", new Vector3(-0.2f, -0.12f, 0f), new Vector3(0f, -0.03f, 0f), 0.006f, p.DarkWood);
                Rod(hanger, "Hanger", new Vector3(0.2f, -0.12f, 0f), new Vector3(0f, -0.03f, 0f), 0.006f, p.DarkWood);
                Part(hanger, "Garment", ProceduralMesh.Curtain(Next(0.4f, 0.5f), Next(0.7f, 1.25f), 3, 0.05f), new Vector3(0f, -0.1f, 0f), cloth[random.Next(cloth.Length)]);
            }
        }

        /// <summary>A long white sheet over a line. In a bad light it could be somebody.</summary>
        public static void HangingSheet(Transform r, HousePalette p, Vector3 top, float width, float drop, float yaw)
        {
            var sheet = Part(r, "Hanging Sheet", ProceduralMesh.Curtain(width, drop, 4, 0.045f), top, p.Sheet);
            sheet.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }

        public static void Pillar(Transform r, HousePalette p, Vector3 foot)
        {
            Box(r, "Pillar", foot + Vector3.up * HousePlan.WallHeight * 0.5f, new Vector3(0.44f, HousePlan.WallHeight, 0.44f), p.CellarWall);
        }

        // ---------- washing ----------

        public static void Bathtub(Transform r, HousePalette p, Vector3 position, float yaw)
        {
            var tub = Group(r, "Bathtub", position, yaw);
            Solid(tub, "Tub", new Vector3(0f, 0.3f, 0f), new Vector3(1.7f, 0.6f, 0.76f));
            foreach (var z in new[] { -0.34f, 0.34f })
            {
                Trim(tub, "Side", new Vector3(0f, 0.33f, z), new Vector3(1.7f, 0.5f, 0.07f), p.Enamel);
                Trim(tub, "Rim", new Vector3(0f, 0.59f, z), new Vector3(1.76f, 0.04f, 0.12f), p.Enamel);
            }
            foreach (var x in new[] { -0.82f, 0.82f })
            {
                Trim(tub, "End", new Vector3(x, 0.33f, 0f), new Vector3(0.07f, 0.5f, 0.66f), p.Enamel);
                Trim(tub, "Rim", new Vector3(x, 0.59f, 0f), new Vector3(0.12f, 0.04f, 0.7f), p.Enamel);
                foreach (var z in new[] { -0.3f, 0.3f })
                {
                    Round(tub, "Foot", new Vector3(x * 0.88f, 0f, z), p.Brass, new Vector2(0f, 0f), new Vector2(0.05f, 0f), new Vector2(0.035f, 0.05f), new Vector2(0.05f, 0.1f));
                }
            }
            Trim(tub, "Bottom", new Vector3(0f, 0.12f, 0f), new Vector3(1.62f, 0.05f, 0.66f), p.Enamel);
            Trim(tub, "Black Water", new Vector3(0f, 0.44f, 0f), new Vector3(1.58f, 0.01f, 0.62f), p.BlackWater);
            Tap(tub, p, new Vector3(-0.7f, 0.6f, 0f), 90f);
        }

        public static void Toilet(Transform r, HousePalette p, Vector3 position, float yaw)
        {
            var toilet = Group(r, "Toilet", position, yaw);
            Solid(toilet, "Toilet", new Vector3(0f, 0.4f, 0f), new Vector3(0.44f, 0.8f, 0.7f));
            Trim(toilet, "Cistern", new Vector3(0f, 0.6f, -0.26f), new Vector3(0.42f, 0.38f, 0.18f), p.Enamel);
            Trim(toilet, "Cistern Lid", new Vector3(0f, 0.81f, -0.26f), new Vector3(0.45f, 0.035f, 0.21f), p.Enamel);
            Round(toilet, "Bowl", new Vector3(0f, 0f, 0.1f), p.Enamel, new Vector2(0f, 0f), new Vector2(0.14f, 0f), new Vector2(0.11f, 0.08f), new Vector2(0.11f, 0.18f), new Vector2(0.2f, 0.36f),
                new Vector2(0.215f, 0.4f), new Vector2(0.16f, 0.4f), new Vector2(0.1f, 0.24f), new Vector2(0f, 0.22f));
            var seat = Trim(toilet, "Seat", new Vector3(0f, 0.6f, -0.13f), new Vector3(0.37f, 0.42f, 0.025f), p.DarkWood);
            seat.transform.localRotation = Quaternion.Euler(-12f, 0f, 4f);
        }

        public static void Basin(Transform r, HousePalette p, Vector3 position, float yaw)
        {
            var basin = Group(r, "Basin", position, yaw);
            Solid(basin, "Basin", new Vector3(0f, 0.42f, 0.24f), new Vector3(0.56f, 0.84f, 0.46f));
            Round(basin, "Pedestal", new Vector3(0f, 0f, 0.16f), p.Enamel, new Vector2(0f, 0f), new Vector2(0.12f, 0f), new Vector2(0.08f, 0.1f), new Vector2(0.07f, 0.55f), new Vector2(0.12f, 0.7f));
            Trim(basin, "Bowl", new Vector3(0f, 0.75f, 0.24f), new Vector3(0.56f, 0.15f, 0.44f), p.Enamel);
            Trim(basin, "Bowl Inside", new Vector3(0f, 0.822f, 0.27f), new Vector3(0.42f, 0.008f, 0.28f), p.Damp);
            Trim(basin, "Drain", new Vector3(0f, 0.827f, 0.27f), new Vector3(0.3f, 0.006f, 0.18f), p.Black);
            Tap(basin, p, new Vector3(0f, 0.82f, 0.07f), 0f);
        }

        static void Tap(Transform r, HousePalette p, Vector3 position, float yaw)
        {
            var tap = Group(r, "Tap", position, yaw);
            Rod(tap, "Tap", Vector3.zero, new Vector3(0f, 0.16f, 0f), 0.014f, p.Steel);
            Rod(tap, "Spout", new Vector3(0f, 0.15f, 0f), new Vector3(0f, 0.12f, 0.14f), 0.011f, p.Steel);
            foreach (var x in new[] { -0.09f, 0.09f })
            {
                Round(tap, "Handle", new Vector3(x, 0f, 0f), p.Steel, new Vector2(0f, 0f), new Vector2(0.012f, 0f), new Vector2(0.012f, 0.05f), new Vector2(0.03f, 0.055f), new Vector2(0.03f, 0.07f), new Vector2(0f, 0.075f));
            }
        }

        public static void WashingMachine(Transform r, HousePalette p, Vector3 position, float yaw, bool open)
        {
            var machine = Group(r, "Washing Machine", position, yaw);
            Solid(machine, "Machine", new Vector3(0f, 0.43f, 0f), new Vector3(0.6f, 0.86f, 0.58f));
            var outline = new[] { new Vector2(-0.3f, 0.02f), new Vector2(-0.3f, 0.86f), new Vector2(0.3f, 0.86f), new Vector2(0.3f, 0.02f) };
            Part(machine, "Case", ProceduralMesh.Extrude(outline, new Vector2(0f, 0.44f), 0.58f, 0.015f), Vector3.zero, p.Enamel);
            Trim(machine, "Panel", new Vector3(0f, 0.78f, 0.293f), new Vector3(0.56f, 0.1f, 0.01f), p.Steel);
            var hole = Round(machine, "Drum", new Vector3(0f, 0.42f, 0.29f), p.Black, new Vector2(0.18f, 0f), new Vector2(0f, 0.004f));
            hole.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var hinge = Group(machine, "Door", new Vector3(-0.19f, 0.42f, 0.3f), open ? -115f : 0f);
            var ring = Round(hinge, "Ring", new Vector3(0.19f, 0f, 0f), p.Steel, new Vector2(0.21f, 0f), new Vector2(0.2f, 0.035f), new Vector2(0.15f, 0.035f), new Vector2(0.15f, 0f));
            ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        /// <summary>A handmade cloth doll, sitting.</summary>
        public static void Doll(Transform r, HousePalette p, Vector3 position, float yaw)
        {
            var doll = Group(r, "Doll", position, yaw);
            Round(doll, "Dress", Vector3.zero, p.Curtain, new Vector2(0f, 0f), new Vector2(0.095f, 0.005f), new Vector2(0.085f, 0.05f), new Vector2(0.045f, 0.13f), new Vector2(0.05f, 0.17f), new Vector2(0.02f, 0.2f));
            var head = Group(doll, "Head", new Vector3(0f, 0.2f, 0.005f));
            // Tipped to one side, as if listening.
            head.localRotation = Quaternion.Euler(8f, 0f, 21f);
            Round(head, "Face", Vector3.zero, p.Candle, new Vector2(0f, 0f), new Vector2(0.035f, 0.012f), new Vector2(0.056f, 0.05f), new Vector2(0.05f, 0.09f), new Vector2(0.025f, 0.115f), new Vector2(0f, 0.12f));
            Round(head, "Hair", new Vector3(0f, 0.012f, -0.012f), p.Black, new Vector2(0.066f, 0f), new Vector2(0.066f, 0.06f), new Vector2(0.05f, 0.1f), new Vector2(0.02f, 0.122f), new Vector2(0f, 0.124f));
            foreach (var x in new[] { -0.02f, 0.02f })
            {
                Round(head, "Eye", new Vector3(x, 0.052f, 0.052f), p.Black, new Vector2(0f, 0f), new Vector2(0.009f, 0.002f), new Vector2(0.009f, 0.008f), new Vector2(0f, 0.012f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Rod(doll, "Leg", new Vector3(x * 1.8f, 0.025f, 0.05f), new Vector3(x * 2.6f, 0.02f, 0.2f), 0.016f, p.Candle);
                Rod(doll, "Arm", new Vector3(x * 2f, 0.16f, 0f), new Vector3(x * 4.6f, 0.05f, 0.05f), 0.012f, p.Candle);
            }
        }

                public static void Rug(Transform r, HousePalette p, Vector3 center, Vector2 size)
        {
            Trim(r, "Rug Border", center + Vector3.up * 0.025f, new Vector3(size.x, 0.01f, size.y), p.RugBorder);
            Trim(r, "Rug", center + Vector3.up * 0.027f, new Vector3(size.x - 0.24f, 0.012f, size.y - 0.24f), p.Rug);
        }

        /// <summary>A picture that has slipped on its nail.</summary>
        public static void Picture(Transform r, HousePalette p, Vector3 position, float yaw, float slip, float scale = 1f)
        {
            var nail = Group(r, "Picture", position, yaw);
            nail.localRotation *= Quaternion.Euler(0f, 0f, slip);
            Model(nail, p, "hanging_picture_frame_02", Vector3.zero, 0f, scale);
        }

        public static void Chair(Transform r, HousePalette p, Vector3 position, float yaw)
        {
            Model(r, p, "painted_wooden_chair_01", position, yaw);
            Solid(r, "Kitchen Chair", position + Vector3.up * 0.45f, new Vector3(0.42f, 0.9f, 0.42f));
        }

        public static void Fireplace(Transform r, HousePalette p, Vector3 position, float yaw)
        {
            var fire = Group(r, "Fireplace", position, yaw);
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

        public static void Bookshelf(Transform r, HousePalette p, Vector3 position, float yaw, int seed)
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

        public static void FloorLamp(Transform r, HousePalette p, Vector3 position)
        {
            var lamp = Group(r, "Floor Lamp", position);
            Solid(lamp, "Lamp", new Vector3(0f, 0.8f, 0f), new Vector3(0.16f, 1.6f, 0.16f));
            Round(lamp, "Foot", Vector3.zero, p.Brass, LampFoot);
            Rod(lamp, "Stem", new Vector3(0f, 0.05f, 0f), new Vector3(0f, 1.5f, 0f), 0.012f, p.Brass);
            LampShade(lamp, p, 1.4f, 0.24f, 0.15f, 0.3f);
        }

        public static void TableLamp(Transform r, HousePalette p, Vector3 position, float scale)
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

        public static void Cupboards(Transform r, HousePalette p, float x0, float x1)
        {
            float width = x1 - x0;
            float middle = (x0 + x1) * 0.5f;
            Trim(r, "Base Units", new Vector3(middle, 0.46f, -0.4f), new Vector3(width, 0.8f, 0.58f), p.KitchenWood);
            Trim(r, "Plinth", new Vector3(middle, 0.06f, -0.36f), new Vector3(width, 0.1f, 0.5f), p.Black);
            Trim(r, "Worktop", new Vector3(middle, 0.885f, -0.44f), new Vector3(width, 0.045f, 0.68f), p.Marble);
            Doors(r, p, x0, x1, 0.48f, 0.68f, -0.69f);
        }

        public static void WallCupboard(Transform r, HousePalette p, float x0, float x1)
        {
            Trim(r, "Wall Unit", new Vector3((x0 + x1) * 0.5f, 1.85f, -0.28f), new Vector3(x1 - x0, 0.75f, 0.34f), p.KitchenWood);
            Doors(r, p, x0, x1, 1.85f, 0.7f, -0.45f);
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

        public static void CupboardDoor(Transform r, HousePalette p, Vector3 center, Vector2 size, float facing)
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

        public static void Fridge(Transform r, HousePalette p, Vector3 position)
        {
            var fridge = Group(r, "Fridge", position, 180f);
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
        public static void Closet(Transform parent, HousePalette p, string label, Vector3 floorCenter, float yaw)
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
        public static void Bed(Transform parent, HousePalette p, Vector3 floorCenter)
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

        /// <summary>A narrow iron bed. Its foot faces <paramref name="yaw"/>, and so does whoever hides under it.</summary>
        public static void IronBed(Transform parent, HousePalette p, Vector3 floorCenter, float yaw)
        {
            const float HalfWidth = 0.46f;
            const float HalfLength = 0.98f;
            var root = Group(parent, "Iron Bed", floorCenter, yaw);
            foreach (var (z, height) in new[] { (-HalfLength, 1.12f), (HalfLength, 0.84f) })
            {
                foreach (var x in new[] { -HalfWidth, HalfWidth })
                {
                    Rod(root, "Post", new Vector3(x, 0f, z), new Vector3(x, height, z), 0.02f, p.Rust);
                }
                foreach (var y in new[] { 0.42f, height })
                {
                    Rod(root, "Bar", new Vector3(-HalfWidth, y, z), new Vector3(HalfWidth, y, z), 0.018f, p.Rust);
                }
                for (int i = 1; i < 6; i++)
                {
                    float x = Mathf.Lerp(-HalfWidth, HalfWidth, i / 6f);
                    Rod(root, "Spindle", new Vector3(x, 0.42f, z), new Vector3(x, height, z), 0.009f, p.Rust);
                }
            }
            Trim(root, "Frame", new Vector3(0f, 0.44f, 0f), new Vector3(HalfWidth * 2f, 0.05f, HalfLength * 2f), p.Rust);
            var mattress = new[] { new Vector2(-0.44f, 0.47f), new Vector2(-0.44f, 0.6f), new Vector2(0.44f, 0.6f), new Vector2(0.44f, 0.47f) };
            Part(root, "Mattress", ProceduralMesh.Extrude(mattress, new Vector2(0f, 0.535f), 1.9f, 0.04f), Vector3.zero, p.Sheet);
            var pillow = new[] { new Vector2(-0.27f, -0.05f), new Vector2(-0.24f, 0.05f), new Vector2(0.24f, 0.05f), new Vector2(0.27f, -0.05f) };
            Part(root, "Pillow", ProceduralMesh.Extrude(pillow, Vector2.zero, 0.34f, 0.045f), new Vector3(0.03f, 0.65f, -0.72f), p.Sheet).transform.localRotation = Quaternion.Euler(-8f, 7f, 0f);
            Solid(root, "Mattress", new Vector3(0f, 0.54f, 0f), new Vector3(0.94f, 0.24f, 2f), GameLayers.Interactable);
            var view = Group(root, "View", new Vector3(0f, 0.16f, 0.72f));
            var exit = Group(root, "Exit", new Vector3(0f, 0.05f, 1.65f));
            root.gameObject.AddComponent<HidingSpot>().Configure(HidingKind.UnderBed, "Under the bed", view, exit);
        }
    }
}
