using UnityEngine;
using static NightHaul.Game.HouseParts;

namespace NightHaul.Game
{
    /// <summary>
    /// Two flights, one above the other. People and ghosts walk on a smooth ramp through the step edges;
    /// the steps themselves are only for show.
    /// </summary>
    static class HouseStairs
    {
        const int Steps = 15;
        const float Rise = HousePlan.StoreyHeight / Steps;

        /// <summary>Where the balustrade stops and the hall wall closes the flight in.</summary>
        const float WallFrom = 5.9f;
        const float RailHeight = 0.92f;

        static Rect Well => HousePlan.Stairs;
        static float Going => Well.height / Steps;
        static float LineAt(float z) => (z - Well.yMin) / Well.height * HousePlan.StoreyHeight;

        /// <param name="rails">Kept apart from the steps: spindles are too thin to hold baked light.</param>
        public static void Build(Transform stairs, Transform rails, HousePalette p)
        {
            foreach (int level in new[] { HousePlan.Basement, HousePlan.Ground })
            {
                var flight = Group(stairs, HousePlan.NameOf(level) + " Flight", Vector3.up * HousePlan.HeightOf(level));
                Flight(flight, p, level == HousePlan.Ground);
                Edge(Group(stairs, HousePlan.NameOf(level + 1) + " Stairwell", Vector3.up * HousePlan.HeightOf(level + 1)), p);
            }
            Stringer(Group(stairs, "Stringer"), p);
            FlightRail(Group(rails, "Stair Rail"), p);
            LandingRail(Group(rails, "Landing Rail", Vector3.up * HousePlan.StoreyHeight), p);
        }

        static void Flight(Transform r, HousePalette p, bool finished)
        {
            float x = Well.center.x;
            float width = Well.width - 0.2f;
            var tread = finished ? p.WoodFloor : p.Fence;
            for (int i = 1; i <= Steps; i++)
            {
                float z = Well.yMin + i * Going;
                Trim(r, "Riser", new Vector3(x, (i - 0.5f) * Rise - 0.02f, z), new Vector3(width, Rise, 0.02f), finished ? p.Paint : p.Fence);
                if (i < Steps)
                {
                    Trim(r, "Tread", new Vector3(x, i * Rise - 0.02f, z + Going * 0.5f - 0.02f), new Vector3(width, 0.04f, Going + 0.04f), tread);
                }
            }
            if (finished)
            {
                for (int i = 1; i < Steps; i++)
                {
                    Trim(r, "Runner", new Vector3(x, i * Rise + 0.004f, Well.yMin + (i + 0.5f) * Going - 0.02f), new Vector3(0.8f, 0.012f, Going + 0.05f), p.Rug);
                }
            }

            float length = new Vector2(Well.height, HousePlan.StoreyHeight).magnitude;
            var slope = Group(r, "Slope", new Vector3(x, HousePlan.StoreyHeight * 0.5f, Well.center.y));
            slope.localRotation = Quaternion.Euler(-Mathf.Atan2(HousePlan.StoreyHeight, Well.height) * Mathf.Rad2Deg, 0f, 0f);
            Solid(slope, "Ramp", new Vector3(0f, -0.1f, 0f), new Vector3(width, 0.2f, length));
            Trim(slope, "Soffit", new Vector3(0f, -0.23f, 0f), new Vector3(width, 0.04f, length), p.Ceiling);
        }

        /// <summary>Boards that hide the cut edge of the floor around the opening.</summary>
        static void Edge(Transform r, HousePalette p)
        {
            const float Depth = 0.21f;
            const float Width = 0.22f;
            foreach (var x in new[] { Well.xMin, Well.xMax })
            {
                Trim(r, "Edge", new Vector3(x, -Depth * 0.5f, Well.center.y), new Vector3(Width, Depth, Well.height + Width), p.Paint);
            }
            foreach (var z in new[] { Well.yMin, Well.yMax })
            {
                Trim(r, "Edge", new Vector3(Well.center.x, -Depth * 0.5f, z), new Vector3(Well.width - Width, Depth, Width), p.Paint);
            }
        }

        /// <summary>The panelled side of the flight in the hall. Behind it the cellar steps go down.</summary>
        static void Stringer(Transform r, HousePalette p)
        {
            var side = Group(r, "Side", new Vector3(Well.xMin, 0f, 0f), -90f);
            var outline = new[]
            {
                new Vector2(Well.yMin, 0f), new Vector2(Well.yMin, 0.12f), new Vector2(WallFrom, LineAt(WallFrom) + 0.12f),
                new Vector2(WallFrom, HousePlan.WallHeight), new Vector2(Well.yMax + 0.1f, HousePlan.WallHeight), new Vector2(Well.yMax + 0.1f, 0f),
            };
            Part(side, "Panelling", ProceduralMesh.Extrude(outline, new Vector2(6.6f, 1.2f), 0.2f, 0.004f), Vector3.zero, p.Panel);
            Trim(side, "Skirting", new Vector3(5.55f, 0.08f, 0.112f), new Vector3(4.3f, 0.16f, 0.024f), p.Paint);
            for (float z = Well.yMin; z < WallFrom - 0.01f; z += 0.5f)
            {
                float top = LineAt(z + 0.5f) + 0.15f;
                Solid(side, "Side", new Vector3(z + 0.25f, top * 0.5f, 0f), new Vector3(0.5f, top, 0.2f));
            }
            Solid(side, "Side", new Vector3((WallFrom + Well.yMax) * 0.5f, HousePlan.WallHeight * 0.5f, 0f), new Vector3(Well.yMax - WallFrom, HousePlan.WallHeight, 0.2f));
        }

        static void FlightRail(Transform r, HousePalette p)
        {
            Post(r, p, new Vector3(Well.xMin, 0f, Well.yMin + 0.02f), 1.18f);
            for (int i = 0; i < 17; i++)
            {
                float z = Well.yMin + 0.16f + i * 0.14f;
                float foot = LineAt(z) + 0.1f;
                float top = LineAt(z) + RailHeight;
                Trim(r, "Spindle", new Vector3(Well.xMin, (foot + top) * 0.5f, z), new Vector3(0.028f, top - foot, 0.028f), p.Paint);
            }
            var from = new Vector3(Well.xMin, RailHeight, Well.yMin);
            var to = new Vector3(Well.xMin, LineAt(WallFrom) + RailHeight, WallFrom);
            var rail = Trim(r, "Handrail", (from + to) * 0.5f, new Vector3(0.07f, 0.055f, Vector3.Distance(from, to)), p.DarkWood);
            rail.transform.localRotation = Quaternion.LookRotation(to - from);
            for (float z = Well.yMin; z < WallFrom - 0.01f; z += 0.5f)
            {
                // Stops bodies but not sight, so it is on the layer rays ignore.
                Solid(r, "Rail Blocker", new Vector3(Well.xMin, LineAt(z) + 0.6f, z + 0.25f), new Vector3(0.1f, 1.2f, 0.5f), GameLayers.IgnoreRaycast);
            }
        }

        static void LandingRail(Transform r, HousePalette p)
        {
            var corner = new Vector3(Well.xMin, 0f, Well.yMin);
            RailRun(r, p, corner, new Vector3(Well.xMin, 0f, Well.yMax));
            RailRun(r, p, corner, new Vector3(Well.xMax - 0.1f, 0f, Well.yMin));
            Post(r, p, corner, 1.12f);
            Post(r, p, new Vector3(Well.xMin, 0f, Well.yMax), 1.12f);
        }

        static void RailRun(Transform r, HousePalette p, Vector3 from, Vector3 to)
        {
            float length = Vector3.Distance(from, to);
            var run = Group(r, "Run", from);
            run.localRotation = Quaternion.LookRotation(to - from);
            Trim(run, "Handrail", new Vector3(0f, RailHeight, length * 0.5f), new Vector3(0.07f, 0.055f, length), p.DarkWood);
            Trim(run, "Foot Rail", new Vector3(0f, 0.09f, length * 0.5f), new Vector3(0.05f, 0.04f, length), p.Paint);
            int count = Mathf.RoundToInt(length / 0.14f);
            for (int i = 1; i < count; i++)
            {
                Trim(run, "Spindle", new Vector3(0f, 0.5f, length * i / count), new Vector3(0.028f, 0.8f, 0.028f), p.Paint);
            }
            // Low enough to see over, high enough that the nav mesh never steps across.
            Solid(run, "Kerb", new Vector3(0f, 0.2f, length * 0.5f), new Vector3(0.1f, 0.4f, length));
            Solid(run, "Rail Blocker", new Vector3(0f, 0.6f, length * 0.5f), new Vector3(0.1f, 1.2f, length), GameLayers.IgnoreRaycast);
        }

        static void Post(Transform r, HousePalette p, Vector3 foot, float height)
        {
            Trim(r, "Newel", foot + Vector3.up * height * 0.5f, new Vector3(0.12f, height, 0.12f), p.DarkWood, turnGrain: true);
            Round(r, "Newel Cap", foot + Vector3.up * height, p.DarkWood,
                new Vector2(0f, 0f), new Vector2(0.075f, 0f), new Vector2(0.075f, 0.02f), new Vector2(0.03f, 0.035f), new Vector2(0.055f, 0.075f), new Vector2(0.04f, 0.115f), new Vector2(0f, 0.13f));
        }
    }
}
