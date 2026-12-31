using System.Collections.Generic;
using NightHaul.Core;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;

namespace NightHaul.Game
{
    /// <summary>
    /// Assembles the level: house, garden and van, then the player, the stand-in teammate, loot and
    /// ghost markers. Run by Night Haul/Rebuild Game Scene.
    /// </summary>
    public static class HouseBuilder
    {
        public static readonly Vector3 PlayerStart = new Vector3(0f, 0.05f, -4.6f);
        public static readonly Vector3 VanZoneCenter = new Vector3(0f, 1.25f, -7f);
        public static readonly Vector3 VanZoneSize = new Vector3(4.4f, 2.6f, 3f);

        public static GameObject Build(HousePalette p)
        {
            var level = new GameObject("Level");
            var world = new GameObject("World").transform;
            world.SetParent(level.transform);

            HouseYard.BuildGround(world, p);
            HouseShell.Build(world, p);
            HouseExterior.Build(world, p);
            var furniture = new GameObject("Furniture").transform;
            furniture.SetParent(world);
            var modifier = furniture.gameObject.AddComponent<NavMeshModifier>();
            modifier.overrideArea = true;
            modifier.area = 1;
            HouseFurniture.Build(furniture, p);
            HouseUpstairs.Build(furniture, p);
            HouseBasement.Build(furniture, p);
            HouseDecay.Build(furniture, p);
            HouseYard.BuildPlants(furniture, p);
            HouseYard.BuildVan(furniture, p);
            HouseLighting.Build(level.transform, p);
            HouseShell.BuildFrontDoor(level.transform, p);
            BuildMarkers(level.transform);
            BuildItems(level.transform, p);
            BuildRats(level.transform, p);

            var surface = world.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = GameLayers.NavGeometry;

            var zone = new GameObject("Extraction Point (Van)").AddComponent<DeliveryZone>();
            zone.transform.SetParent(level.transform);
            zone.transform.position = VanZoneCenter;
            zone.Configure(VanZoneSize);

            var player = BuildPlayer(level.transform, p);
            BuildTeammate(level.transform, p, new Vector3(1.6f, 0.05f, -4.6f));

            var session = new GameObject("Game Session").AddComponent<GameSession>();
            session.transform.SetParent(level.transform);
            session.Configure(surface, p.Ghost, p.Mover, player, zone, p.Audio, p.Logo);
            return level;
        }

        static void BuildMarkers(Transform parent)
        {
            var patrol = new GameObject("Patrol Points").transform;
            patrol.SetParent(parent, false);
            var points = new[]
            {
                new Vector3(-5f, 0f, 4.6f), new Vector3(-3.4f, 0f, 9.4f), new Vector3(-1f, 0f, 1.6f), new Vector3(-0.9f, 0f, 10.4f), new Vector3(3.2f, 0f, 2.2f), new Vector3(4.4f, 0f, 9.8f),
                new Vector3(-3.4f, 3f, 3.4f), new Vector3(-5f, 3f, 7f), new Vector3(-4f, 3f, 10f), new Vector3(-1f, 3f, 2.4f), new Vector3(-0.6f, 3f, 10f), new Vector3(4.4f, 3f, 2.6f), new Vector3(3.6f, 3f, 9.4f),
                new Vector3(-3f, -3f, 3f), new Vector3(-2.6f, -3f, 9.6f), new Vector3(4.2f, -3f, 2.4f), new Vector3(4.2f, -3f, 9.4f),
                new Vector3(4.2f, 0f, -3f),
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
            foreach (var point in new[] { new Vector3(-6.8f, 0f, 8.4f), new Vector3(-6.6f, 3f, 11f), new Vector3(4.2f, -3f, 11f) })
            {
                var go = new GameObject("Ghost Spawn");
                go.transform.SetParent(spawns, false);
                go.transform.localPosition = point;
                go.AddComponent<GhostSpawnPoint>();
            }
        }

        static void BuildRats(Transform parent, HousePalette p)
        {
            const float OnTheFloor = 0.022f;
            var rats = HouseParts.Group(parent, "Rats");
            foreach (var (x, level, z) in new[] { (-6.4f, HousePlan.Ground, 7.6f), (4.6f, HousePlan.Ground, 11.4f), (-4.8f, HousePlan.Basement, 0.8f), (3f, HousePlan.Basement, 6f), (-0.6f, HousePlan.Upstairs, 11.3f) })
            {
                Rat.Build(rats, p, new Vector3(x, HousePlan.HeightOf(level) + OnTheFloor, z), x * 40f);
            }
        }

        static readonly Dictionary<string, (Vector3 Position, float Yaw)> ItemPlaces = new Dictionary<string, (Vector3, float)>
        {
            { "candlestick", (new Vector3(-5f, 0.47f, 3f), 0f) },
            { "clock", (new Vector3(-7.6f, 1.22f, 4.2f), 90f) },
            { "radio", (new Vector3(-3.2f, 0.92f, 11.5f), 165f) },
            { "teapot", (new Vector3(5.2f, 0.9f, 3.8f), 20f) },
            { "painting", (new Vector3(5f, 0.02f, 0.36f), 0f) },
            { "jewellery-box", (new Vector3(-2.42f, 3.92f, 0.95f), -90f) },
            { "vase", (new Vector3(-1.62f, 3.8f, 7.1f), 90f) },
            { "globe", (new Vector3(2.65f, 3.02f, 6.45f), 60f) },
            { "gramophone", (new Vector3(-2.5f, 3.02f, 11.5f), 200f) },
            { "safe", (new Vector3(5.9f, -2.98f, 11.4f), 200f) },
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
                go.transform.localPosition = place.Position + Vector3.up * (def.SizeY * 0.5f);
                go.transform.localRotation = Quaternion.Euler(0f, place.Yaw, 0f);
                var body = go.AddComponent<Rigidbody>();
                body.mass = Mathf.Max(0.5f, def.WeightKg);
                var item = go.AddComponent<LootItem>();
                item.Configure(def.Id, id++);

                AddCollider(go, def);
                LootVisuals.Build(go.transform, def, p);
            }
        }

        static void AddCollider(GameObject go, ItemDefinition def)
        {
            switch (def.Shape)
            {
                case ItemShape.Sphere:
                    go.AddComponent<SphereCollider>().radius = def.SizeY * 0.5f;
                    break;
                case ItemShape.Capsule:
                    var capsule = go.AddComponent<CapsuleCollider>();
                    capsule.height = def.SizeY;
                    capsule.radius = def.SizeX * 0.5f;
                    break;
                default:
                    go.AddComponent<BoxCollider>().size = new Vector3(def.SizeX, def.SizeY, def.SizeZ);
                    break;
            }
        }

        static PlayerAgent BuildPlayer(Transform parent, HousePalette p)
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
            cam.clearFlags = CameraClearFlags.Skybox;
            var urp = camGo.AddComponent<UniversalAdditionalCameraData>();
            urp.renderPostProcessing = true;
            urp.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            camGo.AddComponent<AudioListener>();

            var flashGo = new GameObject("Flashlight");
            flashGo.transform.SetParent(camGo.transform, false);
            flashGo.transform.localPosition = new Vector3(0.15f, -0.15f, 0.1f);
            var flash = flashGo.AddComponent<Light>();
            flash.type = LightType.Spot;
            flash.range = 14f;
            flash.spotAngle = 54f;
            flash.innerSpotAngle = 10f;
            flash.intensity = 6f;
            flash.color = new Color(1f, 0.95f, 0.85f);
            flash.shadows = LightShadows.Hard;
            flash.cullingMask = ~(1 << GameLayers.FirstPerson);
            flashGo.AddComponent<FlashlightBeam>();
            DustInBeam.Create(flashGo.transform, flash.spotAngle, p.Dust);
            BuildHands(camGo.transform, p);
            var eyes = new GameObject("Dark-adapted Eyes");
            eyes.transform.SetParent(camGo.transform, false);
            eyes.AddComponent<DarkAdaptedEyes>();

            var hold = new GameObject("Hold Point").transform;
            hold.SetParent(camGo.transform, false);
            hold.localPosition = new Vector3(0f, -0.42f, 1.2f);

            var agent = go.AddComponent<PlayerAgent>();
            agent.Configure(GameSession.LocalPlayerId, "You", true, head, AddFigure(go.transform, p));
            go.AddComponent<ItemCarrier>().Configure(hold, camGo.transform);
            go.AddComponent<Interactor>();
            go.AddComponent<Shover>();
            go.AddComponent<PlayerController>().Configure(head, cam, flash);
            go.AddComponent<KeyboardMouseInput>();
            go.AddComponent<ScriptedInput>();
            AddHitbox(go.transform, agent);
            return agent;
        }

        static void BuildHands(Transform view, HousePalette p)
        {
            var root = new GameObject("Hands").transform;
            root.SetParent(view, false);
            var skin = new List<Renderer>();
            Transform Limb(string name, Mesh mesh, bool mirrored)
            {
                var pivot = new GameObject(name).transform;
                pivot.SetParent(root, false);
                var limb = HouseParts.Part(pivot, "Skin", mesh, Vector3.zero, p.Skin);
                limb.transform.localScale = new Vector3(mirrored ? -1f : 1f, 1f, 1f);
                skin.Add(limb.GetComponent<Renderer>());
                return pivot;
            }
            var parts = new[]
            {
                Limb("Left Hand", p.HandMesh, true), Limb("Left Arm", p.ArmMesh, false),
                Limb("Right Hand", p.HandMesh, false), Limb("Right Arm", p.ArmMesh, false),
                Limb("Torch Hand", p.FistMesh, false), Limb("Torch Arm", p.ArmMesh, false),
            };
            parts[4].localScale = Vector3.one * 0.78f;
            var alongZ = Quaternion.Euler(90f, 0f, 0f);
            Barrel(parts[4], "Barrel", new Vector3(0f, 0f, 0.05f), new Vector3(0.05f, 0.1f, 0.05f), p.Black);
            Barrel(parts[4], "Rim", new Vector3(0f, 0f, 0.155f), new Vector3(0.074f, 0.025f, 0.074f), p.Rubber);
            var lens = Barrel(parts[4], "Lens", new Vector3(0f, 0f, 0.181f), new Vector3(0.062f, 0.002f, 0.062f), p.HeadTorch);
            GameObject Barrel(Transform parent, string name, Vector3 position, Vector3 size, Material material)
            {
                var part = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.DestroyImmediate(part.GetComponent<Collider>());
                part.name = name;
                part.transform.SetParent(parent, false);
                part.transform.localPosition = position;
                part.transform.localRotation = alongZ;
                part.transform.localScale = size;
                part.GetComponent<Renderer>().sharedMaterial = material;
                return part;
            }

            // The flashlight would burn out hands this close, so they get a small light of their own.
            var glow = new GameObject("Hand Light").AddComponent<Light>();
            glow.transform.SetParent(root, false);
            glow.transform.localPosition = new Vector3(0f, 0.25f, 0.1f);
            glow.type = LightType.Point;
            glow.range = 2f;
            glow.intensity = 0.13f;
            glow.color = new Color(1f, 0.95f, 0.88f);
            glow.cullingMask = 1 << GameLayers.FirstPerson;
            foreach (var part in root.GetComponentsInChildren<Renderer>())
            {
                part.gameObject.layer = GameLayers.FirstPerson;
                part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            root.gameObject.AddComponent<FirstPersonHands>().Configure(parts, lens, skin.ToArray(), glow);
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

            var figure = AddFigure(go.transform, p);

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
            agent.Configure(GameSession.TeammateId, "Teammate", false, head, figure);
            go.AddComponent<TeammateBot>();
            AddHitbox(go.transform, agent);
        }

        static MoverFigure AddFigure(Transform parent, HousePalette p)
        {
            var figure = Object.Instantiate(p.Mover, parent, false);
            figure.name = "Figure";
            return figure.GetComponent<MoverFigure>();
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
