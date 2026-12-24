using System.Collections.Generic;
using UnityEngine;
using static NightHaul.Game.HouseParts;

namespace NightHaul.Game
{
    /// <summary>Floors, two-sided walls with real windows and doorways, trim, ceiling and roof.</summary>
    public static class HouseShell
    {
        public const float WallHeight = 2.8f;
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
            Box(floors, "Living Floor", new Vector3(-6f, -0.03f, 3.5f), new Vector3(8f, 0.1f, 7f), p.WoodFloor);
            Box(floors, "Kitchen Floor", new Vector3(-6f, -0.03f, 10.5f), new Vector3(8f, 0.1f, 7f), p.KitchenFloor);
            Box(floors, "Hall Floor", new Vector3(0f, -0.03f, 7f), new Vector3(4f, 0.1f, 14f), p.WoodFloor, turnGrain: true);
            Box(floors, "Study Floor", new Vector3(6f, -0.03f, 3.5f), new Vector3(8f, 0.1f, 7f), p.Parquet);
            Box(floors, "Bedroom Floor", new Vector3(6f, -0.03f, 10.5f), new Vector3(8f, 0.1f, 7f), p.WoodFloor);

            var walls = Group(parent, "Walls");
            // Each wall: along X or Z, its fixed position, its span, then the finish on the low and high side.
            Wall(walls, p, true, 0f, -10f, -2f, p.Siding, p.LivingWall, Opening.Window(-5f));
            Wall(walls, p, true, 0f, -2f, 2f, p.Siding, p.HallWall, Opening.Door(-0.8f, 0.8f));
            Wall(walls, p, true, 0f, 2f, 10f, p.Siding, p.StudyWall, Opening.Window(5f));
            Wall(walls, p, true, 14f, -10f, -2f, p.KitchenWall, p.Siding, Opening.Window(-5f));
            Wall(walls, p, true, 14f, -2f, 2f, p.HallWall, p.Siding);
            Wall(walls, p, true, 14f, 2f, 10f, p.BedroomWall, p.Siding, Opening.Window(4f));
            Wall(walls, p, false, -10f, 0f, 7f, p.Siding, p.LivingWall, Opening.Window(2.2f));
            Wall(walls, p, false, -10f, 7f, 14f, p.Siding, p.KitchenWall);
            Wall(walls, p, false, 10f, 0f, 7f, p.StudyWall, p.Siding, Opening.Window(2.5f));
            Wall(walls, p, false, 10f, 7f, 14f, p.BedroomWall, p.Siding);
            Wall(walls, p, false, -2f, 0f, 7f, p.LivingWall, p.HallWall, Opening.Door(2.8f, 4.4f));
            Wall(walls, p, false, -2f, 7f, 14f, p.KitchenWall, p.HallWall, Opening.Door(9.8f, 11.4f));
            Wall(walls, p, false, 2f, 0f, 7f, p.HallWall, p.StudyWall, Opening.Door(2.8f, 4.4f));
            Wall(walls, p, false, 2f, 7f, 14f, p.HallWall, p.BedroomWall, Opening.Door(9.8f, 11.4f));
            Wall(walls, p, true, 7f, -10f, -2f, p.LivingWall, p.KitchenWall, Opening.Door(-7.2f, -5.6f));
            Wall(walls, p, true, 7f, 2f, 10f, p.StudyWall, p.BedroomWall, Opening.Door(5.6f, 7.2f));
            foreach (var x in new[] { -10f, 10f })
            {
                foreach (var z in new[] { 0f, 14f })
                {
                    Trim(walls, "Corner Board", new Vector3(x + Mathf.Sign(x) * 0.04f, WallHeight * 0.5f, z + (z > 7f ? 0.04f : -0.04f)), new Vector3(0.26f, WallHeight, 0.26f), p.DarkWood, turnGrain: true);
                }
            }

            Box(parent, "Ceiling", new Vector3(0f, WallHeight + 0.05f, 7f), new Vector3(20.4f, 0.1f, 14.4f), p.Ceiling, GameLayers.IgnoreRaycast);
            FrontDoor(walls, p);
            BuildRoof(parent, p);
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
                    Frame(wall, p, o);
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
                Box(wall, "Wall Face", new Vector3(middle, (y0 + y1) * 0.5f, side * Half * 0.5f), new Vector3(width, y1 - y0, Half), material);
                if (material == p.Siding)
                {
                    continue;
                }
                float face = side * (Half + 0.012f);
                if (y0 <= 0f)
                {
                    Trim(wall, "Skirting", new Vector3(middle, 0.08f, face), new Vector3(width, 0.16f, 0.024f), p.DarkWood);
                }
                if (y1 >= WallHeight)
                {
                    Trim(wall, "Cornice", new Vector3(middle, WallHeight - 0.04f, side * (Half + 0.03f)), new Vector3(width, 0.08f, 0.06f), p.Ceiling);
                }
                bool panelled = material == p.HallWall || material == p.StudyWall;
                if (panelled && y0 <= 0f)
                {
                    Trim(wall, "Panelling", new Vector3(middle, 0.53f, side * (Half + 0.006f)), new Vector3(width, 0.74f, 0.012f), p.Panel);
                    Trim(wall, "Dado Rail", new Vector3(middle, 0.92f, side * (Half + 0.02f)), new Vector3(width, 0.05f, 0.04f), p.DarkWood);
                }
            }
        }

        static void Frame(Transform wall, HousePalette p, Opening o)
        {
            const float Depth = 0.28f;
            const float Face = 0.1f;
            foreach (var x in new[] { o.From, o.To })
            {
                float outward = x < o.Middle ? -1f : 1f;
                Trim(wall, "Door Jamb", new Vector3(x + outward * (Face * 0.5f - 0.025f), DoorHeight * 0.5f, 0f), new Vector3(Face, DoorHeight, Depth), p.DarkWood, turnGrain: true);
            }
            Trim(wall, "Door Head", new Vector3(o.Middle, DoorHeight + Face * 0.5f - 0.025f, 0f), new Vector3(o.Width + Face * 2f - 0.05f, Face, Depth), p.DarkWood);
        }

        /// <param name="inward">+1 when the room is on the wall's front side.</param>
        static void Window(Transform wall, HousePalette p, Opening o, float inward)
        {
            float height = o.Top - o.Bottom;
            float y = (o.Top + o.Bottom) * 0.5f;
            Solid(wall, "Window Glass", new Vector3(o.Middle, y, 0f), new Vector3(o.Width, height, 0.02f));
            var random = new System.Random(Mathf.RoundToInt(o.Middle * 10f + wall.position.x + wall.position.z * 3f));
            float Next(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            BrokenGlass(wall, p, o, Next);
            Boards(wall, p, o, -inward * (Half + 0.045f), Next);

            foreach (var x in new[] { o.From, o.To })
            {
                Trim(wall, "Window Side", new Vector3(x, y, 0f), new Vector3(0.08f, height + 0.16f, 0.26f), p.DarkWood, turnGrain: true);
            }
            Trim(wall, "Window Head", new Vector3(o.Middle, o.Top, 0f), new Vector3(o.Width, 0.08f, 0.26f), p.DarkWood);
            Trim(wall, "Window Sill", new Vector3(o.Middle, o.Bottom, 0f), new Vector3(o.Width + 0.2f, 0.06f, 0.36f), p.DarkWood);
            Trim(wall, "Mullion", new Vector3(o.Middle, y, 0f), new Vector3(0.05f, height, 0.06f), p.DarkWood);
            Trim(wall, "Transom", new Vector3(o.Middle, y + 0.12f, 0f), new Vector3(o.Width, 0.04f, 0.06f), p.DarkWood);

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

        static void FrontDoor(Transform walls, HousePalette p)
        {
            foreach (var side in new[] { -1f, 1f })
            {
                // Both leaves stand open, folded back against the front of the house.
                var leaf = Group(walls, "Front Door Leaf", new Vector3(side * 1.24f, 1.08f, -0.17f));
                // One of them has come off its top hinge.
                leaf.localRotation = Quaternion.Euler(0f, 0f, side > 0f ? -6f : 0f);
                Trim(leaf, "Leaf", Vector3.zero, new Vector3(0.76f, 2.12f, 0.05f), p.DarkWood, turnGrain: true);
                foreach (var y in new[] { -0.55f, 0.48f })
                {
                    Trim(leaf, "Door Panel", new Vector3(0f, y, -0.032f), new Vector3(0.5f, y < 0f ? 0.7f : 0.95f, 0.02f), p.Panel, turnGrain: true);
                }
                Round(leaf, "Door Knob", new Vector3(side * 0.31f, -0.06f, -0.025f), p.Brass,
                    new Vector2(0f, 0f), new Vector2(0.03f, 0.005f), new Vector2(0.012f, 0.02f), new Vector2(0.03f, 0.045f), new Vector2(0.025f, 0.065f), new Vector2(0f, 0.072f))
                    .transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            }
            Trim(walls, "Doorstep", new Vector3(0f, 0.012f, -0.45f), new Vector3(2f, 0.05f, 0.9f), p.Path);
        }

        static void BuildRoof(Transform parent, HousePalette p)
        {
            const float Rise = 2.6f;
            const float HalfSpan = 7.7f;
            var roof = Group(parent, "Roof", new Vector3(0f, WallHeight + 0.1f, 7f));
            float pitch = Mathf.Atan2(Rise, HalfSpan) * Mathf.Rad2Deg;
            float slope = Mathf.Sqrt(Rise * Rise + HalfSpan * HalfSpan);
            foreach (var side in new[] { -1f, 1f })
            {
                var slab = Trim(roof, "Roof Slope", new Vector3(0f, Rise * 0.5f, side * HalfSpan * 0.5f), new Vector3(21.2f, 0.12f, slope), p.Roof);
                slab.transform.localRotation = Quaternion.Euler(side * pitch, 0f, 0f);
                Trim(roof, "Gutter", new Vector3(0f, -0.02f, side * (HalfSpan + 0.04f)), new Vector3(21.2f, 0.14f, 0.12f), p.DarkWood);
            }
            foreach (var side in new[] { -1f, 1f })
            {
                var gable = Part(roof, "Gable", ProceduralMesh.Extrude(
                    new[] { new Vector2(-7.1f, 0f), new Vector2(0f, 2.4f), new Vector2(7.1f, 0f) }, new Vector2(0f, 0.8f), 0.2f, 0.01f),
                    new Vector3(side * 10f, 0f, 0f), p.Siding);
                gable.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            }
        }
    }
}
