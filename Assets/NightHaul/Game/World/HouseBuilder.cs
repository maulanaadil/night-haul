using System.Collections.Generic;
using NightHaul.Core;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace NightHaul.Game
{
    /// <summary>Materials the builder needs. Created as assets by the editor scene baker.</summary>
    public sealed class HousePalette
    {
        public Material Floor, Wall, Ceiling, Wood, DarkWood, Fabric, Metal, Tile;
        public Material Grass, Path, Hedge, Van, VanGlow, Window, Lamp, Black;
        public Material GhostBody, GhostEye, Teammate, TeammateDead, Visor;
        public readonly Dictionary<string, Material> Items = new Dictionary<string, Material>();
    }

    /// <summary>
    /// Builds the one-storey house, yard and van from primitives, and places the player, the stand-in
    /// teammate, loot, hiding spots, lights and ghost markers. Run by Night Haul/Rebuild Game Scene.
    /// </summary>
    public static class HouseBuilder
    {
        public const float WallHeight = 2.8f;
        const float WallThickness = 0.2f;
        const float DoorHeight = 2.2f;

        public static readonly Vector3 PlayerStart = new Vector3(0f, 0.05f, -4.6f);
        public static readonly Vector3 VanZoneCenter = new Vector3(0f, 1.25f, -7f);
        public static readonly Vector3 VanZoneSize = new Vector3(4.4f, 2.6f, 3f);

        public static GameObject Build(HousePalette p)
        {
            var level = new GameObject("Level");
            var world = new GameObject("World").transform;
            world.SetParent(level.transform);

            BuildGround(world, p);
            BuildWalls(world, p);
            var furniture = new GameObject("Furniture").transform;
            furniture.SetParent(world);
            var modifier = furniture.gameObject.AddComponent<NavMeshModifier>();
            modifier.overrideArea = true;
            modifier.area = 1;
            BuildFurniture(furniture, p);
            BuildVan(furniture, p);
            BuildLights(level.transform, p);
            BuildMarkers(level.transform);
            BuildItems(level.transform, p);

            var surface = world.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = GameLayers.NavGeometry;

            var zone = new GameObject("Extraction Point (Van)").AddComponent<DeliveryZone>();
            zone.transform.SetParent(level.transform);
            zone.transform.position = VanZoneCenter;
            zone.Configure(VanZoneSize);

            var player = BuildPlayer(level.transform);
            BuildTeammate(level.transform, p, new Vector3(1.6f, 0.05f, -4.6f));

            var session = new GameObject("Game Session").AddComponent<GameSession>();
            session.transform.SetParent(level.transform);
            session.Configure(surface, p.GhostBody, p.GhostEye, player, zone);
            return level;
        }

        // ---------- geometry ----------

        static GameObject Box(Transform parent, string name, Vector3 center, Vector3 size, Material material, int layer = GameLayers.Default)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        static GameObject Shape(Transform parent, PrimitiveType type, string name, Vector3 center, Vector3 scale, Material material, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider)
            {
                Object.DestroyImmediate(go.GetComponent<Collider>());
            }
            return go;
        }

        static void BuildGround(Transform parent, HousePalette p)
        {
            Box(parent, "Yard", new Vector3(0f, -0.05f, 2f), new Vector3(34f, 0.1f, 34f), p.Grass);
            Box(parent, "Floor", new Vector3(0f, -0.03f, 7f), new Vector3(20f, 0.1f, 14f), p.Floor);
            Box(parent, "Kitchen Tiles", new Vector3(-6f, -0.025f, 10.5f), new Vector3(7.8f, 0.1f, 6.8f), p.Tile);
            Box(parent, "Path", new Vector3(0f, -0.04f, -3f), new Vector3(1.8f, 0.1f, 6f), p.Path);
            var ceiling = Box(parent, "Ceiling", new Vector3(0f, WallHeight + 0.05f, 7f), new Vector3(20.4f, 0.1f, 14.4f), p.Ceiling, GameLayers.IgnoreRaycast);
            ceiling.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;

            var hedges = new GameObject("Hedges").transform;
            hedges.SetParent(parent, false);
            Box(hedges, "Hedge W", new Vector3(-16.7f, 0.9f, 2f), new Vector3(0.6f, 1.8f, 34f), p.Hedge);
            Box(hedges, "Hedge E", new Vector3(16.7f, 0.9f, 2f), new Vector3(0.6f, 1.8f, 34f), p.Hedge);
            Box(hedges, "Hedge S", new Vector3(0f, 0.9f, -14.7f), new Vector3(34f, 1.8f, 0.6f), p.Hedge);
            Box(hedges, "Hedge N", new Vector3(0f, 0.9f, 18.7f), new Vector3(34f, 1.8f, 0.6f), p.Hedge);
        }

        static void BuildWalls(Transform parent, HousePalette p)
        {
            var walls = new GameObject("Walls").transform;
            walls.SetParent(parent, false);
            // Outer walls; the front door faces the van.
            WallX(walls, p, 0f, -10f, 10f, new[] { new Vector2(-0.8f, 0.8f) });
            WallX(walls, p, 14f, -10f, 10f, null);
            WallZ(walls, p, -10f, 0f, 14f, null);
            WallZ(walls, p, 10f, 0f, 14f, null);
            // Hallway walls with a door into each room.
            WallZ(walls, p, -2f, 0f, 14f, new[] { new Vector2(2.8f, 4.4f), new Vector2(9.8f, 11.4f) });
            WallZ(walls, p, 2f, 0f, 14f, new[] { new Vector2(2.8f, 4.4f), new Vector2(9.8f, 11.4f) });
            // Between front and back rooms, so each side has a loop to run around.
            WallX(walls, p, 7f, -10f, -2f, new[] { new Vector2(-7.2f, -5.6f) });
            WallX(walls, p, 7f, 2f, 10f, new[] { new Vector2(5.6f, 7.2f) });

            var windows = new GameObject("Windows").transform;
            windows.SetParent(parent, false);
            Box(windows, "Window Living", new Vector3(-9.88f, 1.6f, 2.2f), new Vector3(0.04f, 1.1f, 1.4f), p.Window);
            Box(windows, "Window Kitchen", new Vector3(-5f, 1.6f, 13.88f), new Vector3(1.4f, 1.1f, 0.04f), p.Window);
            Box(windows, "Window Bedroom", new Vector3(4f, 1.6f, 13.88f), new Vector3(1.4f, 1.1f, 0.04f), p.Window);
            Box(windows, "Window Study", new Vector3(9.88f, 1.6f, 2.5f), new Vector3(0.04f, 1.1f, 1.4f), p.Window);
            Box(windows, "Window Front", new Vector3(-5f, 1.6f, -0.12f), new Vector3(1.4f, 1.1f, 0.04f), p.Window);
            Box(windows, "Window Front 2", new Vector3(5f, 1.6f, -0.12f), new Vector3(1.4f, 1.1f, 0.04f), p.Window);
        }

        /// <summary>A wall running along X at a fixed Z, with door openings given as X ranges.</summary>
        static void WallX(Transform parent, HousePalette p, float z, float x0, float x1, Vector2[] doors)
        {
            float cursor = x0;
            foreach (var d in doors ?? new Vector2[0])
            {
                SegmentX(parent, p, z, cursor, d.x, 0f, WallHeight);
                SegmentX(parent, p, z, d.x, d.y, DoorHeight, WallHeight);
                cursor = d.y;
            }
            SegmentX(parent, p, z, cursor, x1, 0f, WallHeight);
        }

        static void WallZ(Transform parent, HousePalette p, float x, float z0, float z1, Vector2[] doors)
        {
            float cursor = z0;
            foreach (var d in doors ?? new Vector2[0])
            {
                SegmentZ(parent, p, x, cursor, d.x, 0f, WallHeight);
                SegmentZ(parent, p, x, d.x, d.y, DoorHeight, WallHeight);
                cursor = d.y;
            }
            SegmentZ(parent, p, x, cursor, z1, 0f, WallHeight);
        }

        static void SegmentX(Transform parent, HousePalette p, float z, float x0, float x1, float y0, float y1)
        {
            if (x1 - x0 < 0.01f)
            {
                return;
            }
            Box(parent, "Wall", new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, z), new Vector3(x1 - x0 + WallThickness, y1 - y0, WallThickness), p.Wall);
        }

        static void SegmentZ(Transform parent, HousePalette p, float x, float z0, float z1, float y0, float y1)
        {
            if (z1 - z0 < 0.01f)
            {
                return;
            }
            Box(parent, "Wall", new Vector3(x, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f), new Vector3(WallThickness, y1 - y0, z1 - z0 + WallThickness), p.Wall);
        }

        // ---------- furniture and hiding spots ----------

        static void BuildFurniture(Transform f, HousePalette p)
        {
            // Living room (front left)
            Box(f, "Sofa", new Vector3(-6f, 0.4f, 1.0f), new Vector3(2.4f, 0.8f, 0.9f), p.Fabric);
            Box(f, "Sofa Back", new Vector3(-6f, 0.75f, 0.6f), new Vector3(2.4f, 0.7f, 0.2f), p.Fabric);
            Box(f, "Coffee Table", new Vector3(-6f, 0.225f, 2.8f), new Vector3(1.3f, 0.45f, 0.7f), p.Wood);
            Box(f, "Mantel", new Vector3(-9.65f, 0.6f, 4.5f), new Vector3(0.5f, 1.2f, 1.8f), p.DarkWood);
            Box(f, "Hearth", new Vector3(-9.6f, 0.35f, 4.5f), new Vector3(0.45f, 0.6f, 1.0f), p.Black);
            Box(f, "Bookshelf Living", new Vector3(-3.2f, 1f, 6.6f), new Vector3(1.6f, 2f, 0.4f), p.DarkWood);
            Shape(f, PrimitiveType.Cylinder, "Floor Lamp", new Vector3(-2.6f, 0.75f, 0.6f), new Vector3(0.08f, 0.75f, 0.08f), p.Metal);
            Shape(f, PrimitiveType.Sphere, "Lamp Shade", new Vector3(-2.6f, 1.6f, 0.6f), new Vector3(0.45f, 0.35f, 0.45f), p.Lamp, false);
            Closet(f, p, "Coat closet", new Vector3(-9.45f, 0f, 6.1f), 90f);

            // Kitchen (back left)
            Box(f, "Counter", new Vector3(-5.5f, 0.45f, 13.55f), new Vector3(6f, 0.9f, 0.7f), p.Tile);
            Box(f, "Island", new Vector3(-6f, 0.45f, 10.4f), new Vector3(2.2f, 0.9f, 1.1f), p.Wood);
            Box(f, "Fridge", new Vector3(-9.5f, 0.95f, 13.45f), new Vector3(0.8f, 1.9f, 0.8f), p.Metal);
            Box(f, "Table", new Vector3(-3.6f, 0.38f, 8.4f), new Vector3(1.2f, 0.76f, 0.9f), p.Wood);
            Closet(f, p, "Pantry", new Vector3(-9.45f, 0f, 8.2f), 90f);

            // Study (front right)
            Box(f, "Desk", new Vector3(6f, 0.375f, 6.3f), new Vector3(1.8f, 0.75f, 0.8f), p.Wood);
            Box(f, "Chair", new Vector3(6f, 0.25f, 5.5f), new Vector3(0.5f, 0.5f, 0.5f), p.Fabric);
            Box(f, "Bookshelf Study", new Vector3(9.7f, 1f, 4.5f), new Vector3(0.4f, 2f, 2f), p.DarkWood);
            Box(f, "Cabinet", new Vector3(3.2f, 0.5f, 0.5f), new Vector3(1.6f, 1f, 0.6f), p.DarkWood);

            // Bedroom (back right)
            Bed(f, p, new Vector3(6.5f, 0f, 11.8f));
            Box(f, "Dresser", new Vector3(2.5f, 0.45f, 8.4f), new Vector3(0.6f, 0.9f, 1.2f), p.DarkWood);
            Box(f, "Nightstand", new Vector3(8.0f, 0.3f, 12.6f), new Vector3(0.5f, 0.6f, 0.5f), p.Wood);
            Closet(f, p, "Wardrobe", new Vector3(9.45f, 0f, 8.2f), -90f);

            // Hallway
            Box(f, "Hall Table", new Vector3(-1.6f, 0.4f, 7f), new Vector3(0.5f, 0.8f, 1.2f), p.Wood);
        }

        /// <summary>A walk-in closet. Its front faces <paramref name="yaw"/>.</summary>
        static void Closet(Transform parent, HousePalette p, string label, Vector3 floorCenter, float yaw)
        {
            var root = new GameObject(label).transform;
            root.SetParent(parent, false);
            root.localPosition = floorCenter;
            root.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Box(root, "Body", new Vector3(0f, 1.05f, 0f), new Vector3(1.1f, 2.1f, 0.9f), p.DarkWood, GameLayers.Interactable);
            // Solid lower doors, louvred above so a hidden player can peek out between the slats.
            Box(root, "Door Left", new Vector3(-0.27f, 0.7f, 0.46f), new Vector3(0.5f, 1.2f, 0.03f), p.Wood).GetComponent<Collider>().enabled = false;
            Box(root, "Door Right", new Vector3(0.27f, 0.7f, 0.46f), new Vector3(0.5f, 1.2f, 0.03f), p.Wood).GetComponent<Collider>().enabled = false;
            for (int i = 0; i < 6; i++)
            {
                Box(root, "Slat", new Vector3(0f, 1.36f + i * 0.12f, 0.47f), new Vector3(1.0f, 0.02f, 0.02f), p.Wood).GetComponent<Collider>().enabled = false;
            }
            var view = new GameObject("View").transform;
            view.SetParent(root, false);
            view.localPosition = new Vector3(0f, 1.62f, -0.25f);
            var exit = new GameObject("Exit").transform;
            exit.SetParent(root, false);
            exit.localPosition = new Vector3(0f, 0.05f, 1.1f);
            var spot = root.gameObject.AddComponent<HidingSpot>();
            spot.Configure(HidingKind.Closet, label, view, exit);
        }

        static void Bed(Transform parent, HousePalette p, Vector3 floorCenter)
        {
            var root = new GameObject("Bed").transform;
            root.SetParent(parent, false);
            root.localPosition = floorCenter;
            Box(root, "Mattress", new Vector3(0f, 0.6f, 0f), new Vector3(2f, 0.3f, 2.3f), p.Fabric, GameLayers.Interactable);
            Box(root, "Pillow", new Vector3(0f, 0.8f, 0.85f), new Vector3(1.4f, 0.12f, 0.4f), p.Ceiling).GetComponent<Collider>().enabled = false;
            Box(root, "Headboard", new Vector3(0f, 0.6f, 1.15f), new Vector3(2f, 1.2f, 0.1f), p.DarkWood);
            foreach (var x in new[] { -0.9f, 0.9f })
            {
                foreach (var z in new[] { -1.05f, 1.05f })
                {
                    Box(root, "Leg", new Vector3(x, 0.225f, z), new Vector3(0.1f, 0.45f, 0.1f), p.DarkWood);
                }
            }
            var view = new GameObject("View").transform;
            view.SetParent(root, false);
            view.localPosition = new Vector3(0f, 0.22f, -0.6f);
            view.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var exit = new GameObject("Exit").transform;
            exit.SetParent(root, false);
            exit.localPosition = new Vector3(0f, 0.05f, -1.7f);
            exit.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var spot = root.gameObject.AddComponent<HidingSpot>();
            spot.Configure(HidingKind.UnderBed, "Under the bed", view, exit);
        }

        static void BuildVan(Transform parent, HousePalette p)
        {
            var van = new GameObject("Van").transform;
            van.SetParent(parent, false);
            van.localPosition = new Vector3(0f, 0f, -10f);
            Box(van, "Body", new Vector3(0f, 1.25f, 0f), new Vector3(5f, 1.8f, 2.2f), p.Van);
            Box(van, "Cab", new Vector3(3f, 0.95f, 0f), new Vector3(1.2f, 1.2f, 2.1f), p.Van);
            Box(van, "Windscreen", new Vector3(3.61f, 1.25f, 0f), new Vector3(0.04f, 0.5f, 1.8f), p.Window);
            Box(van, "Open Door", new Vector3(-0.4f, 1.15f, 1.11f), new Vector3(1.8f, 1.5f, 0.03f), p.Black).GetComponent<Collider>().enabled = false;
            Box(van, "Headlight L", new Vector3(3.62f, 0.75f, 0.75f), new Vector3(0.04f, 0.2f, 0.3f), p.Lamp).GetComponent<Collider>().enabled = false;
            Box(van, "Headlight R", new Vector3(3.62f, 0.75f, -0.75f), new Vector3(0.04f, 0.2f, 0.3f), p.Lamp).GetComponent<Collider>().enabled = false;
            foreach (var x in new[] { -1.6f, 2.6f })
            {
                foreach (var z in new[] { -1.05f, 1.05f })
                {
                    var wheel = Shape(van, PrimitiveType.Cylinder, "Wheel", new Vector3(x, 0.4f, z), new Vector3(0.8f, 0.12f, 0.8f), p.Black, false);
                    wheel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                }
            }
            // The glowing loading mat marks the extraction point.
            var mat = Box(van, "Loading Mat", new Vector3(0f, 0.012f, 3f), new Vector3(4.2f, 0.02f, 2.8f), p.VanGlow);
            mat.GetComponent<Collider>().enabled = false;
        }

        // ---------- lights ----------

        static void BuildLights(Transform parent, HousePalette p)
        {
            var lights = new GameObject("Lights").transform;
            lights.SetParent(parent, false);
            Point(lights, "Porch Light", new Vector3(0f, 2.5f, -0.6f), new Color(1f, 0.78f, 0.5f), 7f, 3f, 0f);
            Point(lights, "Van Light", new Vector3(0f, 2.4f, -7f), new Color(0.4f, 1f, 0.55f), 6.5f, 2.6f, 0f);
            Point(lights, "Living Lamp", new Vector3(-2.6f, 1.6f, 0.9f), new Color(1f, 0.7f, 0.4f), 6f, 2.2f, 0.06f);
            Point(lights, "Kitchen Tube", new Vector3(-6f, 2.55f, 10.5f), new Color(0.75f, 0.9f, 1f), 6f, 1.6f, 0.15f);
            Point(lights, "Hall Bulb", new Vector3(0f, 2.55f, 7f), new Color(1f, 0.85f, 0.6f), 5f, 1.1f, 0.1f);
            Point(lights, "Desk Lamp", new Vector3(6.6f, 1.1f, 6.2f), new Color(1f, 0.75f, 0.45f), 4f, 1.8f, 0.03f);
            Point(lights, "Bedside Lamp", new Vector3(8f, 0.95f, 12.6f), new Color(1f, 0.45f, 0.35f), 4f, 1.3f, 0.05f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.11f, 0.12f, 0.17f);
            RenderSettings.skybox = null;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.02f, 0.025f, 0.04f);
            RenderSettings.fogDensity = 0.045f;
        }

        static void Point(Transform parent, string name, Vector3 position, Color color, float range, float intensity, float flicker)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            if (flicker > 0f)
            {
                go.AddComponent<LightFlicker>().Configure(intensity, flicker);
            }
        }

        // ---------- gameplay markers ----------

        static void BuildMarkers(Transform parent)
        {
            var patrol = new GameObject("Patrol Points").transform;
            patrol.SetParent(parent, false);
            var points = new[]
            {
                new Vector3(-6f, 0f, 4.8f), new Vector3(-4f, 0f, 2f), new Vector3(-4.5f, 0f, 9.4f), new Vector3(-8f, 0f, 11.8f),
                new Vector3(0f, 0f, 1.5f), new Vector3(0f, 0f, 7f), new Vector3(0f, 0f, 12.6f),
                new Vector3(4.5f, 0f, 2.2f), new Vector3(8f, 0f, 2.5f), new Vector3(4.5f, 0f, 9.4f), new Vector3(8.8f, 0f, 10.2f),
                new Vector3(3f, 0f, -2f),
            };
            foreach (var point in points)
            {
                var go = new GameObject("Patrol Point");
                go.transform.SetParent(patrol, false);
                go.transform.localPosition = point;
                go.AddComponent<PatrolPoint>();
            }

            var spawns = new GameObject("Ghost Spawns").transform;
            spawns.SetParent(parent, false);
            foreach (var point in new[] { new Vector3(-8.3f, 0f, 12.2f), new Vector3(4f, 0f, 13f), new Vector3(8.8f, 0f, 1f) })
            {
                var go = new GameObject("Ghost Spawn");
                go.transform.SetParent(spawns, false);
                go.transform.localPosition = point;
                go.AddComponent<GhostSpawnPoint>();
            }
        }

        static readonly Dictionary<string, Vector3> ItemPlaces = new Dictionary<string, Vector3>
        {
            { "candlestick", new Vector3(-6f, 0.47f, 2.8f) },
            { "clock", new Vector3(-9.6f, 1.22f, 4.5f) },
            { "painting", new Vector3(-4.2f, 0.02f, 0.25f) },
            { "teapot", new Vector3(-6.3f, 0.92f, 10.4f) },
            { "radio", new Vector3(-4.6f, 0.92f, 13.5f) },
            { "jewellery-box", new Vector3(6.2f, 0.77f, 6.3f) },
            { "globe", new Vector3(8.2f, 0.02f, 1.4f) },
            { "safe", new Vector3(9.3f, 0.02f, 6.4f) },
            { "vase", new Vector3(2.5f, 0.92f, 8.4f) },
            { "gramophone", new Vector3(3f, 0.02f, 13.2f) },
        };

        static void BuildItems(Transform parent, HousePalette p)
        {
            var root = new GameObject("Loot").transform;
            root.SetParent(parent, false);
            int id = 1;
            foreach (var def in ItemCatalog.All)
            {
                var place = ItemPlaces[def.Id];
                var go = new GameObject(def.DisplayName);
                go.layer = GameLayers.Item;
                go.transform.SetParent(root, false);
                go.transform.localPosition = place + Vector3.up * (def.SizeY * 0.5f);
                var body = go.AddComponent<Rigidbody>();
                body.mass = Mathf.Max(0.5f, def.WeightKg);
                var item = go.AddComponent<LootItem>();
                item.Configure(def.Id, id++);

                var visual = GameObject.CreatePrimitive(ToPrimitive(def.Shape));
                visual.name = "Model";
                visual.layer = GameLayers.Item;
                visual.transform.SetParent(go.transform, false);
                visual.transform.localScale = def.Shape == ItemShape.Cylinder || def.Shape == ItemShape.Capsule
                    ? new Vector3(def.SizeX, def.SizeY * 0.5f, def.SizeZ)
                    : new Vector3(def.SizeX, def.SizeY, def.SizeZ);
                visual.GetComponent<Renderer>().sharedMaterial = p.Items.TryGetValue(def.Id, out var m) ? m : p.Wood;
            }
        }

        static PrimitiveType ToPrimitive(ItemShape shape)
        {
            switch (shape)
            {
                case ItemShape.Cylinder: return PrimitiveType.Cylinder;
                case ItemShape.Sphere: return PrimitiveType.Sphere;
                case ItemShape.Capsule: return PrimitiveType.Capsule;
                default: return PrimitiveType.Cube;
            }
        }

        // ---------- characters ----------

        static PlayerAgent BuildPlayer(Transform parent)
        {
            var go = new GameObject("Player");
            go.layer = GameLayers.Player;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = PlayerStart;
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.75f;
            cc.radius = 0.32f;
            cc.center = new Vector3(0f, 0.875f, 0f);
            cc.stepOffset = 0.35f;
            cc.slopeLimit = 50f;
            cc.skinWidth = 0.04f;
            cc.minMoveDistance = 0f;

            var head = new GameObject("Head").transform;
            head.SetParent(go.transform, false);
            head.localPosition = new Vector3(0f, 1.6f, 0f);
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(head, false);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 60f;
            cam.fieldOfView = 68f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.015f, 0.018f, 0.03f);
            camGo.AddComponent<AudioListener>();

            var flashGo = new GameObject("Flashlight");
            flashGo.transform.SetParent(camGo.transform, false);
            flashGo.transform.localPosition = new Vector3(0.15f, -0.15f, 0.1f);
            var flash = flashGo.AddComponent<Light>();
            flash.type = LightType.Spot;
            flash.range = 16f;
            flash.spotAngle = 62f;
            flash.innerSpotAngle = 30f;
            flash.intensity = 7f;
            flash.color = new Color(1f, 0.95f, 0.85f);
            flash.shadows = LightShadows.Hard;

            var hold = new GameObject("Hold Point").transform;
            hold.SetParent(camGo.transform, false);
            hold.localPosition = new Vector3(0f, -0.42f, 1.2f);

            var agent = go.AddComponent<PlayerAgent>();
            agent.Configure(GameSession.LocalPlayerId, "You", true, head);
            go.AddComponent<ItemCarrier>().Configure(hold, camGo.transform);
            go.AddComponent<Interactor>();
            go.AddComponent<Shover>();
            go.AddComponent<PlayerController>().Configure(head, cam, flash);
            go.AddComponent<KeyboardMouseInput>();
            go.AddComponent<ScriptedInput>();
            AddHitbox(go.transform, agent);
            return agent;
        }

        static void BuildTeammate(Transform parent, HousePalette p, Vector3 position)
        {
            var go = new GameObject("Teammate (stand-in)");
            go.layer = GameLayers.Player;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var capsule = go.AddComponent<CapsuleCollider>();
            capsule.height = 1.8f;
            capsule.radius = 0.3f;
            capsule.center = new Vector3(0f, 0.9f, 0f);
            var body = go.AddComponent<Rigidbody>();
            body.isKinematic = true;
            var nav = go.AddComponent<NavMeshAgent>();
            nav.enabled = false;

            var model = Shape(go.transform, PrimitiveType.Capsule, "Model", new Vector3(0f, 0.9f, 0f), new Vector3(0.6f, 0.9f, 0.6f), p.Teammate, false);
            Shape(go.transform, PrimitiveType.Cube, "Visor", new Vector3(0f, 1.5f, 0.24f), new Vector3(0.42f, 0.14f, 0.16f), p.Visor, false);
            Shape(go.transform, PrimitiveType.Cube, "Backpack", new Vector3(0f, 1.05f, -0.3f), new Vector3(0.4f, 0.5f, 0.2f), p.DarkWood, false);

            var head = new GameObject("Head").transform;
            head.SetParent(go.transform, false);
            head.localPosition = new Vector3(0f, 1.5f, 0f);
            var torch = new GameObject("Flashlight").AddComponent<Light>();
            torch.transform.SetParent(head, false);
            torch.transform.localPosition = new Vector3(0.2f, -0.1f, 0.3f);
            torch.type = LightType.Spot;
            torch.range = 9f;
            torch.spotAngle = 55f;
            torch.intensity = 3f;
            torch.shadows = LightShadows.None;

            var agent = go.AddComponent<PlayerAgent>();
            agent.Configure(GameSession.TeammateId, "Teammate", false, head);
            go.AddComponent<TeammateBot>().Configure(model.GetComponent<Renderer>(), p.TeammateDead);
            AddHitbox(go.transform, agent);
        }

        static void AddHitbox(Transform parent, PlayerAgent owner)
        {
            var go = new GameObject("Hitbox");
            go.layer = GameLayers.Hitbox;
            go.transform.SetParent(parent, false);
            var capsule = go.AddComponent<CapsuleCollider>();
            capsule.isTrigger = true;
            capsule.height = 1.8f;
            capsule.radius = 0.42f;
            capsule.center = new Vector3(0f, 0.9f, 0f);
            go.AddComponent<Hitbox>().Owner = owner;
        }
    }
}
