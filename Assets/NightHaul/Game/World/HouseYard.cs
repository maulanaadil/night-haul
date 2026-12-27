using UnityEngine;
using static NightHaul.Game.HouseParts;

namespace NightHaul.Game
{
    /// <summary>The garden, fence and the van that serves as the extraction point.</summary>
    static class HouseYard
    {
        public static readonly Vector3 StreetLamp = new Vector3(-5.6f, 0f, -6.3f);

        public static void BuildGround(Transform parent, HousePalette p)
        {
            // Four strips round the house, reaching a little way under its walls: the cellar stairs go down through the middle.
            const float Under = 0.1f;
            foreach (var strip in new[]
            {
                Rect.MinMaxRect(-17f, -15f, 17f, Under), Rect.MinMaxRect(-17f, HousePlan.Back - Under, 17f, 19f),
                Rect.MinMaxRect(-17f, Under, HousePlan.Left + Under, HousePlan.Back - Under), Rect.MinMaxRect(HousePlan.Right - Under, Under, 17f, HousePlan.Back - Under),
            })
            {
                Box(parent, "Yard", new Vector3(strip.center.x, -0.05f, strip.center.y), new Vector3(strip.width, 0.1f, strip.height), p.Grass);
            }
            Box(parent, "Path", new Vector3(0f, -0.04f, -3f), new Vector3(1.8f, 0.1f, 6f), p.Path);
            Box(parent, "Drive", new Vector3(0f, -0.043f, -9.2f), new Vector3(33f, 0.1f, 6.4f), p.Asphalt);

            var fence = Group(parent, "Fence");
            FenceRun(fence, p, new Vector3(-16.7f, 0f, 2f), 34f, 90f);
            FenceRun(fence, p, new Vector3(16.7f, 0f, 2f), 34f, 90f);
            FenceRun(fence, p, new Vector3(0f, 0f, -14.7f), 34f, 0f);
            FenceRun(fence, p, new Vector3(0f, 0f, 18.7f), 34f, 0f);
        }

        static void FenceRun(Transform parent, HousePalette p, Vector3 center, float length, float yaw)
        {
            var run = Group(parent, "Fence Run", center, yaw);
            Solid(run, "Blocker", new Vector3(0f, 1.2f, 0f), new Vector3(length, 2.4f, 0.4f));
            Trim(run, "Boards", new Vector3(0f, 1f, 0f), new Vector3(length, 2f, 0.04f), p.Fence);
            Trim(run, "Top Rail", new Vector3(0f, 2.02f, 0f), new Vector3(length, 0.06f, 0.14f), p.DarkWood);
            for (float x = -length * 0.5f; x <= length * 0.5f; x += 2.43f)
            {
                Trim(run, "Post", new Vector3(x, 1.05f, 0f), new Vector3(0.12f, 2.1f, 0.12f), p.DarkWood, turnGrain: true);
            }
        }

        public static void BuildPlants(Transform parent, HousePalette p)
        {
            var plants = Group(parent, "Plants");
            foreach (var (x, z, yaw, scale) in new[]
            {
                (-3.4f, -1.5f, 0f, 0.8f), (-7.4f, -1.6f, 80f, 0.9f), (3.6f, -1.5f, 200f, 0.8f), (6.6f, -1.6f, 130f, 0.9f),
                (-9.2f, -1.5f, 300f, 0.8f), (11.6f, -1.4f, 20f, 0.9f), (-13.8f, -3f, 60f, 1.5f), (13.8f, -2.4f, 250f, 1.5f),
            })
            {
                Model(plants, p, "fern_02", new Vector3(x, 0f, z), yaw, scale);
            }
            Model(plants, p, "covered_car", new Vector3(10.4f, -0.02f, -8.6f), 82f);
            Solid(plants, "Covered Car", new Vector3(10.4f, 0.7f, -8.6f), new Vector3(4.4f, 1.4f, 1.9f));
            Lamppost(Group(plants, "Street Lamp", StreetLamp), p);
            Mailbox(Group(plants, "Mailbox", new Vector3(1.75f, 0f, -5.7f), 180f), p);
            Model(plants, p, "metal_trash_can", new Vector3(8.2f, 0f, -2.6f), 165f);
            Solid(plants, "Bins", new Vector3(8.2f, 0.45f, -2.6f), new Vector3(1.7f, 0.9f, 0.6f));
        }

        static void Lamppost(Transform post, HousePalette p)
        {
            Solid(post, "Post", new Vector3(0f, 1.5f, 0f), new Vector3(0.2f, 3f, 0.2f));
            Round(post, "Post", Vector3.zero, p.Steel, new Vector2(0.14f, 0f), new Vector2(0.14f, 0.35f), new Vector2(0.08f, 0.45f), new Vector2(0.055f, 4.2f), new Vector2(0f, 4.2f));
            Rod(post, "Arm", new Vector3(0f, 4.15f, 0f), new Vector3(0f, 4.4f, 0.9f), 0.03f, p.Steel);
            Trim(post, "Lamp Housing", new Vector3(0f, 4.4f, 1.0f), new Vector3(0.2f, 0.1f, 0.5f), p.Steel);
            Trim(post, "Lamp Glass", new Vector3(0f, 4.34f, 1.0f), new Vector3(0.15f, 0.03f, 0.4f), p.LitBulb);
        }

        static void Mailbox(Transform box, HousePalette p)
        {
            Solid(box, "Mailbox", new Vector3(0f, 0.6f, 0f), new Vector3(0.2f, 1.2f, 0.4f));
            Trim(box, "Post", new Vector3(0f, 0.5f, 0f), new Vector3(0.09f, 1f, 0.09f), p.Fence, turnGrain: true).transform.localRotation = Quaternion.Euler(0f, 0f, 5f);
            var outline = new[] { new Vector2(-0.1f, 0f), new Vector2(-0.1f, 0.14f), new Vector2(-0.06f, 0.21f), new Vector2(0.06f, 0.21f), new Vector2(0.1f, 0.14f), new Vector2(0.1f, 0f) };
            Part(box, "Box", ProceduralMesh.Extrude(outline, new Vector2(0f, 0.1f), 0.44f, 0.008f), new Vector3(-0.04f, 1f, 0f), p.Steel);
            var flap = Trim(box, "Flap", new Vector3(-0.04f, 0.98f, 0.3f), new Vector3(0.18f, 0.012f, 0.17f), p.Steel);
            flap.transform.localRotation = Quaternion.Euler(24f, 0f, 0f);
        }

        public static void BuildVan(Transform parent, HousePalette p)
        {
            var van = Group(parent, "Van", new Vector3(0f, 0f, -10f));
            Solid(van, "Body", new Vector3(0f, 1.25f, 0f), new Vector3(5f, 1.8f, 2.2f));
            Solid(van, "Cab", new Vector3(3f, 0.95f, 0f), new Vector3(1.2f, 1.2f, 2.1f));

            var outline = new[]
            {
                new Vector2(-2.5f, 0.42f), new Vector2(-2.52f, 1.5f), new Vector2(-2.42f, 2.28f), new Vector2(-2.2f, 2.38f), new Vector2(1.45f, 2.38f),
                new Vector2(1.8f, 2.28f), new Vector2(2.62f, 1.46f), new Vector2(3.35f, 1.26f), new Vector2(3.55f, 1.08f), new Vector2(3.6f, 0.42f),
            };
            Part(van, "Bodywork", ProceduralMesh.Extrude(outline, new Vector2(0.4f, 1.1f), 2.12f, 0.07f), Vector3.zero, p.VanPaint);
            Trim(van, "Underbody", new Vector3(0.5f, 0.42f, 0f), new Vector3(5.8f, 0.2f, 1.9f), p.Black);
            Trim(van, "Front Bumper", new Vector3(3.6f, 0.5f, 0f), new Vector3(0.16f, 0.24f, 2.1f), p.Rubber);
            Trim(van, "Rear Bumper", new Vector3(-2.54f, 0.48f, 0f), new Vector3(0.14f, 0.18f, 2.1f), p.Rubber);
            Trim(van, "Grille", new Vector3(3.585f, 0.86f, 0f), new Vector3(0.03f, 0.2f, 1.1f), p.Black);

            var screen = Trim(van, "Windscreen", new Vector3(2.22f, 1.885f, 0f), new Vector3(1.0f, 0.015f, 1.72f), p.Black);
            screen.transform.localRotation = Quaternion.Euler(0f, 0f, -45f);
            foreach (var z in new[] { -1f, 1f })
            {
                var window = new[] { new Vector2(1.05f, 1.45f), new Vector2(1.05f, 2.12f), new Vector2(1.62f, 2.12f), new Vector2(2.28f, 1.45f) };
                Part(van, "Cab Window", ProceduralMesh.Extrude(window, new Vector2(1.5f, 1.7f), 0.02f, 0.004f), new Vector3(0f, 0f, z * 1.062f), p.Black);
                Trim(van, "Rub Strip", new Vector3(0.45f, 0.82f, z * 1.065f), new Vector3(5.6f, 0.07f, 0.03f), p.Rubber);
                Trim(van, "Mirror", new Vector3(2.2f, 1.52f, z * 1.2f), new Vector3(0.1f, 0.26f, 0.18f), p.Rubber);
                Trim(van, "Headlight", new Vector3(3.6f, 0.88f, z * 0.8f), new Vector3(0.05f, 0.2f, 0.34f), p.HeadLamp);
                Trim(van, "Tail Light", new Vector3(-2.525f, 1.1f, z * 0.94f), new Vector3(0.04f, 0.4f, 0.12f), p.TailLamp);
                foreach (var x in new[] { -1.6f, 2.6f })
                {
                    Wheel(van, p, new Vector3(x, 0.4f, z * 0.98f), z);
                }
            }

            // The load bay stands open towards the house, with its sliding door pushed back.
            Trim(van, "Load Bay", new Vector3(-0.4f, 1.32f, 1.063f), new Vector3(1.7f, 1.62f, 0.012f), p.Black);
            foreach (var y in new[] { 0.5f, 2.14f })
            {
                Trim(van, "Door Track", new Vector3(-0.9f, y, 1.075f), new Vector3(3f, 0.04f, 0.04f), p.Steel);
            }
            Trim(van, "Sliding Door", new Vector3(-1.98f, 1.32f, 1.1f), new Vector3(0.98f, 1.62f, 0.05f), p.VanPaint);
            Trim(van, "Bay Floor", new Vector3(-0.4f, 0.53f, 1.08f), new Vector3(1.7f, 0.05f, 0.1f), p.Steel);

            // The glowing outline marks the extraction point.
            var mat = Group(van, "Loading Marks", new Vector3(0f, 0.016f, 3f));
            foreach (var side in new[] { -1f, 1f })
            {
                Trim(mat, "Glow Strip", new Vector3(0f, 0.008f, side * 1.36f), new Vector3(4.2f, 0.012f, 0.08f), p.VanGlow);
                Trim(mat, "Glow Strip", new Vector3(side * 2.06f, 0.008f, 0f), new Vector3(0.08f, 0.012f, 2.8f), p.VanGlow);
            }
        }

        static void Wheel(Transform van, HousePalette p, Vector3 center, float side)
        {
            var arch = Round(van, "Wheel Arch", center + new Vector3(0f, 0f, side * 0.083f), p.Black, new Vector2(0.44f, 0f), new Vector2(0f, 0.002f));
            arch.transform.localRotation = Quaternion.Euler(side * 90f, 0f, 0f);
            Model(van, p, "old_tyre", center + new Vector3(0f, 0f, side * 0.06f), 0f, 1.3f);
            var hub = Round(van, "Hub Cap", center + new Vector3(0f, 0f, side * 0.13f), p.Steel,
                new Vector2(0.27f, 0f), new Vector2(0.25f, 0.03f), new Vector2(0.1f, 0.035f), new Vector2(0.08f, 0.06f), new Vector2(0f, 0.065f));
            hub.transform.localRotation = Quaternion.Euler(side * 90f, 0f, 0f);
        }
    }
}
