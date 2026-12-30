using System.Collections.Generic;
using UnityEngine;
using static NightHaul.Game.HouseParts;

namespace NightHaul.Game
{
    /// <summary>Floors, ceilings and two-sided walls with real windows and doorways, on three storeys.</summary>
    public static class HouseShell
    {
        const float WallHeight = HousePlan.WallHeight;
        const float Half = 0.1f;
        const float DoorHeight = 2.2f;
        const float SillHeight = 1.05f;
        const float WindowTop = 2.15f;

        readonly struct Opening
        {
            public readonly float From, To, Bottom, Top;

            Opening(float from, float to, float bottom, float top)
            {
                From = from;
                To = to;
                Bottom = bottom;
                Top = top;
            }

            public bool IsDoor => Bottom <= 0f;
            public float Middle => (From + To) * 0.5f;
            public float Width => To - From;

            public static Opening Door(float from, float to) => new Opening(from, to, 0f, DoorHeight);
            public static Opening Window(float center) => new Opening(center - 0.7f, center + 0.7f, SillHeight, WindowTop);
        }

        public static void Build(Transform parent, HousePalette p)
        {
            var floors = Group(parent, "Floors");
            foreach (var room in HousePlan.Rooms)
            {
                Floor(floors, p, room);
            }
            var walls = Group(parent, "Walls");
            BasementWalls(walls, p);
            GroundWalls(walls, p);
            UpstairsWalls(walls, p);
            Ceilings(Group(parent, "Ceilings"), p);
            HouseStairs.Build(Group(parent, "Stairs"), Group(parent, "Balustrades"), p);
        }

        static void Floor(Transform floors, HousePalette p, HousePlan.Room room)
        {
            var parent = Group(floors, room.Name + " Floor", Vector3.up * room.Y);
            switch (room.Name)
            {
                case "Hallway":
                case "Landing":
                    foreach (var part in AroundStairs(room.Floor))
                    {
                        Plane(parent, "Floor", part, -0.03f, p.WoodFloor, GameLayers.Default, turnGrain: true);
                    }
                    break;
                case "Kitchen":
                    Plane(parent, "Floor", room.Floor, -0.03f, p.KitchenFloor);
                    break;
                case "Washroom":
                case "Bathroom":
                    Plane(parent, "Floor", room.Floor, -0.03f, p.BathFloor);
                    break;
                case "Laundry":
                    Plane(parent, "Floor", room.Floor, -0.03f, p.Linoleum);
                    break;
                case "Office":
                case "Dining Room":
                    Plane(parent, "Floor", room.Floor, -0.03f, p.Parquet);
                    break;
                default:
                    Plane(parent, "Floor", room.Floor, -0.03f, room.Level == HousePlan.Basement ? p.Concrete : p.WoodFloor);
                    break;
            }
        }

        static void Plane(Transform parent, string name, Rect area, float y, Material material, int layer = GameLayers.Default, bool turnGrain = false) =>
            Box(parent, name, new Vector3(area.center.x, y, area.center.y), new Vector3(area.width, 0.1f, area.height), material, layer, turnGrain);

        /// <summary>The pieces of a hall that are left once the stairwell is cut out of it.</summary>
        static Rect[] AroundStairs(Rect hall)
        {
            var well = HousePlan.Stairs;
            return new[]
            {
                Rect.MinMaxRect(hall.xMin, hall.yMin, well.xMin, hall.yMax),
                Rect.MinMaxRect(well.xMin, hall.yMin, hall.xMax, well.yMin),
                Rect.MinMaxRect(well.xMin, well.yMax, hall.xMax, hall.yMax),
            };
        }

        static void Ceilings(Transform parent, HousePalette p)
        {
            var well = HousePlan.Stairs;
            foreach (int level in new[] { HousePlan.Basement, HousePlan.Ground, HousePlan.Upstairs })
            {
                var storey = Group(parent, HousePlan.NameOf(level) + " Ceiling", Vector3.up * HousePlan.HeightOf(level));
                var whole = level == HousePlan.Basement ? Rect.MinMaxRect(-6.1f, -0.1f, 6.6f, 12.1f) : Rect.MinMaxRect(HousePlan.Left - 0.1f, -0.1f, HousePlan.Right + 0.1f, HousePlan.Back + 0.1f);
                var parts = level == HousePlan.Upstairs ? new[] { whole } : new[]
                {
                    Rect.MinMaxRect(whole.xMin, whole.yMin, well.xMin, whole.yMax), Rect.MinMaxRect(well.xMax, whole.yMin, whole.xMax, whole.yMax),
                    Rect.MinMaxRect(well.xMin, whole.yMin, well.xMax, well.yMin), Rect.MinMaxRect(well.xMin, well.yMax, well.xMax, whole.yMax),
                };
                foreach (var part in parts)
                {
                    Plane(storey, "Ceiling", part, WallHeight + 0.05f, p.Ceiling, GameLayers.IgnoreRaycast);
                }
            }
        }

        // Each wall: along X or Z, its fixed position, its span, then the finish on the low and high side.
        // A missing finish leaves that face out, because nobody can ever see it.

        static Transform Wing(Transform walls, int level, string side) =>
            Group(walls, $"{HousePlan.NameOf(level)} {side} Walls", Vector3.up * HousePlan.HeightOf(level));

        static void BasementWalls(Transform walls, HousePalette p)
        {
            var left = Wing(walls, HousePlan.Basement, "Left");
            var right = Wing(walls, HousePlan.Basement, "Right");
            var brick = p.CellarWall;
            Wall(left, p, true, 0f, -6f, 2f, null, brick);
            Wall(left, p, false, -6f, 0f, 12f, null, brick);
            Wall(left, p, true, 12f, -6f, 2f, brick, null);
            Wall(left, p, true, 7.6f, -6f, 2f, brick, brick, Opening.Door(-3.8f, -2.2f));
            Wall(left, p, false, HousePlan.Stairs.xMin, HousePlan.Stairs.yMin, HousePlan.Stairs.yMax, brick, brick);
            Wall(right, p, true, 0f, 2f, 6.5f, null, brick);
            Wall(right, p, false, 6.5f, 0f, 12f, brick, null);
            Wall(right, p, true, 12f, 2f, 6.5f, brick, null);
            Wall(right, p, false, 2f, 0f, 12f, brick, brick, Opening.Door(1f, 2.6f), Opening.Door(9f, 10.6f));
        }

        static void GroundWalls(Transform walls, HousePalette p)
        {
            var left = Wing(walls, HousePlan.Ground, "Left");
            Wall(left, p, true, 0f, -8f, -2f, p.Siding, p.LivingWall, Opening.Window(-6.2f), Opening.Window(-3.8f));
            Wall(left, p, true, 12f, -8f, -2f, p.KitchenWall, p.Siding, Opening.Window(-5f));
            Wall(left, p, false, -8f, 0f, 7f, p.Siding, p.LivingWall, Opening.Window(1.6f));
            Wall(left, p, false, -8f, 7f, 12f, p.Siding, p.KitchenWall);
            Wall(left, p, true, 7f, -8f, -2f, p.LivingWall, p.KitchenWall, Opening.Door(-4.8f, -3.2f));

            var middle = Wing(walls, HousePlan.Ground, "Hall");
            Wall(middle, p, true, 0f, -2f, 2f, p.Siding, p.HallWall, Opening.Door(-0.8f, 0.8f));
            Wall(middle, p, true, 12f, -2f, 2f, p.HallWall, p.Siding);
            Wall(middle, p, false, -2f, 0f, 7f, p.LivingWall, p.HallWall, Opening.Door(2f, 3.6f));
            Wall(middle, p, false, -2f, 7f, 12f, p.KitchenWall, p.HallWall, Opening.Door(8.8f, 10.4f));
            Wall(middle, p, false, 2f, 0f, 3.4f, p.HallWall, p.DiningWall, Opening.Door(1f, 2.6f));
            Wall(middle, p, false, 2f, 3.4f, 7f, p.StairWall, p.DiningWall);
            Wall(middle, p, false, 2f, 7f, 7.6f, p.StairWall, p.LaundryWall);
            Wall(middle, p, false, 2f, 7.6f, 12f, p.HallWall, p.LaundryWall, Opening.Door(8.8f, 10.4f));
            // The way down to the cellar, under the stairs.
            Wall(middle, p, true, 7.6f, 0.3f, 2f, p.StairWall, p.HallWall, Opening.Door(0.45f, 1.85f));

            var right = Wing(walls, HousePlan.Ground, "Right");
            Wall(right, p, true, 0f, 2f, 8f, p.Siding, p.DiningWall, Opening.Window(3.8f), Opening.Window(6.2f));
            Wall(right, p, false, 8f, 0f, 7f, p.DiningWall, p.Siding, Opening.Window(3.5f));
            Wall(right, p, false, 8f, 7f, 12f, p.BathWall, p.Siding);
            Wall(right, p, true, 12f, 2f, 5.6f, p.LaundryWall, p.Siding, Opening.Window(3.8f));
            Wall(right, p, true, 12f, 5.6f, 8f, p.BathWall, p.Siding);
            Wall(right, p, true, 7f, 2f, 5.6f, p.DiningWall, p.LaundryWall, Opening.Door(3f, 4.6f));
            Wall(right, p, true, 7f, 5.6f, 8f, p.DiningWall, p.BathWall);
            Wall(right, p, false, 5.6f, 7f, 12f, p.LaundryWall, p.BathWall, Opening.Door(9.4f, 11f));
        }

        static void UpstairsWalls(Transform walls, HousePalette p)
        {
            var left = Wing(walls, HousePlan.Upstairs, "Left");
            Wall(left, p, true, 0f, -8f, -2f, p.Siding, p.MasterWall, Opening.Window(-6.2f), Opening.Window(-3.8f));
            Wall(left, p, true, 12f, -8f, -2f, p.ChildWall, p.Siding, Opening.Window(-5f));
            Wall(left, p, false, -8f, 0f, 6f, p.Siding, p.MasterWall, Opening.Window(1.6f));
            Wall(left, p, false, -8f, 6f, 8f, p.Siding, p.ClosetWall);
            Wall(left, p, false, -8f, 8f, 12f, p.Siding, p.ChildWall, Opening.Window(10f));
            Wall(left, p, true, 6f, -8f, -2f, p.MasterWall, p.ClosetWall, Opening.Door(-7.6f, -6f));
            Wall(left, p, true, 8f, -8f, -2f, p.ClosetWall, p.ChildWall, Opening.Door(-4.2f, -2.6f));

            var middle = Wing(walls, HousePlan.Upstairs, "Landing");
            Wall(middle, p, true, 0f, -2f, 2f, p.Siding, p.LandingWall, Opening.Window(0f));
            Wall(middle, p, true, 12f, -2f, 2f, p.LandingWall, p.Siding, Opening.Window(-0.8f));
            Wall(middle, p, false, -2f, 0f, 6f, p.MasterWall, p.LandingWall, Opening.Door(2f, 3.6f));
            Wall(middle, p, false, -2f, 6f, 8f, p.ClosetWall, p.LandingWall);
            Wall(middle, p, false, -2f, 8f, 12f, p.ChildWall, p.LandingWall, Opening.Door(9.4f, 11f));
            Wall(middle, p, false, 2f, 0f, 7f, p.LandingWall, p.StudyWall, Opening.Door(1f, 2.6f));
            Wall(middle, p, false, 2f, 7f, 12f, p.LandingWall, p.BathWall, Opening.Door(8.8f, 10.4f));

            var right = Wing(walls, HousePlan.Upstairs, "Right");
            Wall(right, p, true, 0f, 2f, 8f, p.Siding, p.StudyWall, Opening.Window(3.8f), Opening.Window(6.2f));
            Wall(right, p, false, 8f, 0f, 7f, p.StudyWall, p.Siding, Opening.Window(3.5f));
            Wall(right, p, false, 8f, 7f, 12f, p.LaundryWall, p.Siding);
            Wall(right, p, true, 12f, 2f, 5.6f, p.BathWall, p.Siding, Opening.Window(3.8f));
            Wall(right, p, true, 12f, 5.6f, 8f, p.LaundryWall, p.Siding);
            Wall(right, p, true, 7f, 2f, 5.6f, p.StudyWall, p.BathWall);
            Wall(right, p, true, 7f, 5.6f, 8f, p.StudyWall, p.LaundryWall, Opening.Door(6f, 7.6f));
            Wall(right, p, false, 5.6f, 7f, 12f, p.BathWall, p.LaundryWall, Opening.Door(9.4f, 11f));
        }

        // Everything below is laid out in "wall space": x runs along the wall, z points to its high side.
        static void Wall(Transform parent, HousePalette p, bool alongX, float at, float from, float to, Material low, Material high, params Opening[] openings)
        {
            var wall = Group(parent, "Wall", alongX ? new Vector3(0f, 0f, at) : new Vector3(at, 0f, 0f), alongX ? 0f : -90f);
            // Rotating by -90 degrees maps local x to world z and local z to world -x, so the sides swap.
            var back = alongX ? low : high;
            var front = alongX ? high : low;
            float cursor = from;
            foreach (var o in openings)
            {
                Slab(wall, p, cursor, o.From, 0f, WallHeight, back, front);
                Slab(wall, p, o.From, o.To, o.Top, WallHeight, back, front);
                if (o.IsDoor)
                {
                    Frame(wall, o, low == p.CellarWall || high == p.CellarWall ? p.DarkWood : p.Paint);
                }
                else
                {
                    Slab(wall, p, o.From, o.To, 0f, o.Bottom, back, front);
                    Window(wall, p, o, back == p.Siding ? 1f : -1f);
                }
                cursor = o.To;
            }
            Slab(wall, p, cursor, to, 0f, WallHeight, back, front);
        }

        static void Slab(Transform wall, HousePalette p, float x0, float x1, float y0, float y1, Material back, Material front)
        {
            if (x1 - x0 < 0.01f)
            {
                return;
            }
            float middle = (x0 + x1) * 0.5f;
            float width = x1 - x0;
            foreach (var (material, side) in new[] { (back, -1f), (front, 1f) })
            {
                if (material == null)
                {
                    continue;
                }
                var centre = new Vector3(middle, (y0 + y1) * 0.5f, side * Half * 0.5f);
                // Paper and mould run on past windows and doors, and no two walls start at the same spot.
                float start = (wall.position.x + wall.position.z) * 1.7f + side;
                Box(wall, "Wall Face", centre, new Vector3(width, y1 - y0, Half), material, place: centre + Vector3.right * start);
                bool bare = material == p.Siding || material == p.CellarWall || material == p.StairWall;
                if (bare)
                {
                    continue;
                }
                float face = side * (Half + 0.012f);
                if (y0 <= 0f)
                {
                    Trim(wall, "Skirting", new Vector3(middle, 0.08f, face), new Vector3(width, 0.16f, 0.024f), p.Paint);
                }
                if (y1 >= WallHeight)
                {
                    Trim(wall, "Cornice", new Vector3(middle, WallHeight - 0.04f, side * (Half + 0.03f)), new Vector3(width, 0.08f, 0.06f), p.Ceiling);
                }
                bool panelled = material == p.HallWall || material == p.StudyWall;
                if (panelled && y0 <= 0f)
                {
                    Trim(wall, "Panelling", new Vector3(middle, 0.53f, side * (Half + 0.006f)), new Vector3(width, 0.74f, 0.012f), p.Panel);
                    Trim(wall, "Dado Rail", new Vector3(middle, 0.92f, side * (Half + 0.02f)), new Vector3(width, 0.05f, 0.04f), p.Paint);
                }
            }
        }

        static void Frame(Transform wall, Opening o, Material wood)
        {
            const float Depth = 0.28f;
            const float Face = 0.1f;
            foreach (var x in new[] { o.From, o.To })
            {
                float outward = x < o.Middle ? -1f : 1f;
                Trim(wall, "Door Jamb", new Vector3(x + outward * (Face * 0.5f - 0.025f), DoorHeight * 0.5f, 0f), new Vector3(Face, DoorHeight, Depth), wood, turnGrain: true);
            }
            Trim(wall, "Door Head", new Vector3(o.Middle, DoorHeight + Face * 0.5f - 0.025f, 0f), new Vector3(o.Width + Face * 2f - 0.05f, Face, Depth), wood);
        }

        /// <param name="inward">+1 when the room is on the wall's front side.</param>
        static void Window(Transform wall, HousePalette p, Opening o, float inward)
        {
            float height = o.Top - o.Bottom;
            float y = (o.Top + o.Bottom) * 0.5f;
            Solid(wall, "Window Glass", new Vector3(o.Middle, y, 0f), new Vector3(o.Width, height, 0.02f));
            var random = new System.Random(Mathf.RoundToInt(o.Middle * 10f + wall.position.x + wall.position.z * 3f + wall.position.y * 7f));
            float Next(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            BrokenGlass(wall, p, o, Next);
            if (wall.position.y < 1f)
            {
                Boards(wall, p, o, -inward * (Half + 0.045f), Next);
            }

            foreach (var x in new[] { o.From, o.To })
            {
                Trim(wall, "Window Side", new Vector3(x, y, 0f), new Vector3(0.08f, height + 0.16f, 0.26f), p.Paint, turnGrain: true);
            }
            Trim(wall, "Window Head", new Vector3(o.Middle, o.Top, 0f), new Vector3(o.Width, 0.08f, 0.26f), p.Paint);
            Trim(wall, "Window Sill", new Vector3(o.Middle, o.Bottom, 0f), new Vector3(o.Width + 0.2f, 0.06f, 0.36f), p.Paint);
            Trim(wall, "Mullion", new Vector3(o.Middle, y, 0f), new Vector3(0.05f, height, 0.06f), p.Paint);
            Trim(wall, "Transom", new Vector3(o.Middle, y + 0.12f, 0f), new Vector3(o.Width, 0.04f, 0.06f), p.Paint);

            float z = inward * (Half + 0.12f);
            Rod(wall, "Curtain Rail", new Vector3(o.From - 0.35f, o.Top + 0.16f, z), new Vector3(o.To + 0.35f, o.Top + 0.16f, z), 0.014f, p.Brass);
            foreach (var x in new[] { o.From - 0.08f, o.To + 0.08f })
            {
                // Each curtain has lost some of its length and hangs from fewer rings than it should.
                Part(wall, "Curtain", ProceduralMesh.Curtain(Next(0.28f, 0.55f), Next(0.95f, 1.8f), 4, 0.035f), new Vector3(x, o.Top + 0.13f, z), p.Curtain)
                    .transform.localRotation = Quaternion.Euler(0f, inward > 0f ? 0f : 180f, Next(-9f, 9f));
            }
        }

        /// <summary>Shards still held by the frame.</summary>
        static void BrokenGlass(Transform wall, HousePalette p, Opening o, System.Func<float, float, float> next)
        {
            var corners = new[] { new Vector2(o.From, o.Bottom), new Vector2(o.From, o.Top), new Vector2(o.To, o.Top), new Vector2(o.To, o.Bottom) };
            for (int i = 0; i < 4; i++)
            {
                var corner = corners[i];
                var along = (corners[(i + 1) % 4] - corner) * next(0.2f, 0.62f);
                var other = (corners[(i + 3) % 4] - corner) * next(0.2f, 0.62f);
                var outline = new[] { other, Vector2.zero, along, (along + other) * next(0.3f, 0.45f) };
                Part(wall, "Shard", ProceduralMesh.Extrude(outline, (along + other) * 0.25f, 0.008f, 0.001f), new Vector3(corner.x, corner.y, 0f), p.Glass)
                    .GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        /// <summary>Planks nailed across the outside, with gaps that let the moon through.</summary>
        static void Boards(Transform wall, HousePalette p, Opening o, float z, System.Func<float, float, float> next)
        {
            for (int i = 0; i < 4; i++)
            {
                float y = Mathf.Lerp(o.Bottom + 0.1f, o.Top - 0.08f, i / 3f) + next(-0.06f, 0.06f);
                var board = Trim(wall, "Board", new Vector3(o.Middle + next(-0.08f, 0.08f), y, z + (i % 2) * Mathf.Sign(z) * 0.022f), new Vector3(o.Width + next(0.25f, 0.55f), next(0.12f, 0.17f), 0.022f), p.Fence);
                board.transform.localRotation = Quaternion.Euler(0f, 0f, i == 2 ? next(-19f, -10f) : next(-5f, 7f));
            }
        }

        /// <summary>Two leaves that swing out against the front of the house, and the block that holds players in while they are shut.</summary>
        public static void BuildFrontDoor(Transform parent, HousePalette p)
        {
            const float Height = 2.13f;
            const float AboveDeck = 0.04f;
            const float Outside = -0.17f;
            const float Hinge = HousePlan.DoorwayHalfWidth + 0.02f;
            var door = Group(parent, "Front Door");
            var leaves = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                // Built shut: each leaf reaches from its hinge to the middle.
                float inward = i == 0 ? 1f : -1f;
                var leaf = leaves[i] = Group(door, "Front Door Leaf", new Vector3(-inward * Hinge, 0f, Outside));
                float middle = inward * 0.405f;
                Trim(leaf, "Leaf", new Vector3(middle, AboveDeck + Height * 0.5f, 0f), new Vector3(0.8f, Height, 0.05f), p.DarkWood, turnGrain: true);
                foreach (var face in new[] { -1f, 1f })
                {
                    foreach (var (y, height) in new[] { (0.53f, 0.7f), (1.56f, 0.95f) })
                    {
                        Trim(leaf, "Door Panel", new Vector3(middle, y, face * 0.032f), new Vector3(0.5f, height, 0.02f), p.Panel, turnGrain: true);
                    }
                    Round(leaf, "Door Knob", new Vector3(inward * 0.74f, 1.02f, face * 0.025f), p.Brass,
                        new Vector2(0f, 0f), new Vector2(0.03f, 0.005f), new Vector2(0.012f, 0.02f), new Vector2(0.03f, 0.045f), new Vector2(0.025f, 0.065f), new Vector2(0f, 0.072f))
                        .transform.localRotation = Quaternion.Euler(face * 90f, 0f, 0f);
                }
            }
            var block = Solid(door, "Barrier", new Vector3(0f, 1.2f, -0.08f), new Vector3(1.8f, 2.4f, 0.2f)).GetComponent<BoxCollider>();
            door.gameObject.AddComponent<FrontDoor>().Configure(leaves, block);
        }
    }
}
