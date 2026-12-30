using System.Collections.Generic;
using NightHaul.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NightHaul.EditorTools
{
    /// <summary>Night sky, camera look, light probes and baked light. Baking needs a GPU, so don't pass -nographics.</summary>
    static class LightingBaker
    {
        public const float TexelsPerMetre = 20f;
        const string Generated = "Assets/NightHaul/Art/Generated/";
        const string SkyTexture = ArtImporter.ThirdParty + "PolyHaven/Sky/qwantani_moon_noon_puresky.hdr";

        public static void Prepare(GameObject level)
        {
            SetSky();
            AddVolume(level.transform);
            MarkStatic(level.transform);
            AddLightProbes(level.transform);
            AddReflectionProbes(level.transform);
            Lightmapping.lightingSettings = Settings();
        }

        public static void Bake()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                throw new System.InvalidOperationException("Baking light needs graphics. Run without -nographics.");
            }
            if (!Lightmapping.Bake())
            {
                throw new System.InvalidOperationException("The light bake failed.");
            }
            foreach (var map in LightmapSettings.lightmaps)
            {
                Debug.Log($"[NightHaul] Lightmap {map.lightmapColor.name} {map.lightmapColor.width}x{map.lightmapColor.height}");
            }
        }

        static void SetSky()
        {
            string path = Generated + "NightSky.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (sky == null)
            {
                sky = new Material(Shader.Find("Skybox/Panoramic"));
                AssetDatabase.CreateAsset(sky, path);
            }
            sky.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(SkyTexture));
            sky.SetFloat("_Exposure", 0.07f);
            sky.SetColor("_Tint", new Color(0.42f, 0.5f, 0.55f));
            sky.SetFloat("_Rotation", 200f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 0.8f;
        }

        static void AddVolume(Transform level)
        {
            string path = Generated + "NightLook.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            Add<Tonemapping>(profile).mode.Override(TonemappingMode.Neutral);
            var bloom = Add<Bloom>(profile);
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.45f);
            bloom.scatter.Override(0.6f);
            bloom.maxIterations.Override(4);
            var grade = Add<ColorAdjustments>(profile);
            grade.postExposure.Override(1.15f);
            grade.contrast.Override(10f);
            grade.saturation.Override(-28f);
            // A sickly green over everything.
            grade.colorFilter.Override(new Color(0.98f, 1f, 0.95f));
            var grain = Add<FilmGrain>(profile);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.28f);
            Add<Vignette>(profile).intensity.Override(0.46f);
            var volume = new GameObject("Night Look").AddComponent<Volume>();
            volume.transform.SetParent(level, false);
            volume.sharedProfile = profile;
        }

        static T Add<T>(VolumeProfile profile) where T : VolumeComponent
        {
            var component = profile.Add<T>();
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        static void MarkStatic(Transform level)
        {
            foreach (var root in new[] { level.Find("World"), level.Find("Light Fittings") })
            {
                foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
                {
                    if (IsLampPart(renderer) || renderer.GetComponentInParent<RockingChair>() != null)
                    {
                        continue;
                    }
                    var flags = StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.OccludeeStatic;
                    if (HidesWhatIsBehind(renderer))
                    {
                        flags |= StaticEditorFlags.OccluderStatic;
                    }
                    GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, flags);
                    bool cutout = renderer.sharedMaterial != null && renderer.sharedMaterial.IsKeywordEnabled("_ALPHATEST_ON");
                    float size = renderer.bounds.size.magnitude;
                    bool imported = !IsGenerated(renderer);
                    bool thin = renderer.transform.IsChildOf(level.Find("World/Balustrades")) || renderer.transform.parent.name == "Porch";
                    renderer.receiveGI = cutout || thin || (imported && size < 0.6f) ? ReceiveGI.LightProbes : ReceiveGI.Lightmaps;
                    renderer.scaleInLightmap = LightmapScale(renderer);
                }
            }
        }

        static bool HidesWhatIsBehind(Renderer renderer)
        {
            string part = renderer.transform.parent.name;
            string material = renderer.sharedMaterial.name;
            // Boards, curtains and glass belong to the walls too, but you can see past them.
            bool wallFace = part.EndsWith("Walls") && (material.EndsWith("Wall") || material == "Siding");
            return wallFace || part.EndsWith("Floor") || part.EndsWith("Ceiling") || part == "Stairs";
        }

        /// <summary>
        /// The flashlight is the only light that casts shadows during play, and it redraws everything that throws one.
        /// Small and finely modelled things keep the shadow that was baked and skip that. Call it after the bake.
        /// </summary>
        public static void LimitFlashlightShadows(Transform level)
        {
            const float Small = 0.9f;
            const int Detailed = 12000;
            foreach (var part in level.Find("World").GetComponentsInChildren<MeshRenderer>())
            {
                bool rail = part.transform.IsChildOf(level.Find("World/Balustrades"));
                bool small = part.bounds.size.magnitude < Small || part.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3 > Detailed;
                bool trim = part.sharedMaterial.name is "Paint" or "Brass" or "Steel" or "Glass" or "Candle" or "Leaf" or "Rubble" or "Cobweb" or "Damp"
                    or "Stain" or "Puddle" or "Scratches" or "PaperBack" or "Fungus" or "BloodTrail" or "BloodHands" or "Rug" or "RugBorder" or "Ceiling" or "Siding" or "Panel" or "Fence" or "Black" or "BlackWater" or "Embers" || part.sharedMaterial.name.StartsWith("Book");
                if (!rail && (small || trim))
                {
                    part.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
        }

        /// <summary>Works out which rooms can be seen from where, so a phone skips the other two storeys.</summary>
        public static void BakeOcclusion()
        {
            StaticOcclusionCulling.smallestOccluder = 0.5f;
            StaticOcclusionCulling.smallestHole = 0.1f;
            StaticOcclusionCulling.backfaceThreshold = 100f;
            if (!StaticOcclusionCulling.Compute())
            {
                throw new System.InvalidOperationException("The occlusion bake failed.");
            }
        }

        /// <summary>Surfaces right beside a lamp bake so bright that they speckle the whole room, so they stay out of the bake.</summary>
        static bool IsLampPart(Renderer renderer) =>
            renderer.sharedMaterial.name is "Brass" or "Shade" or "Flame" or "Candle" or "Embers" or "LitBulb" or "TvStatic"
            || renderer.transform.IsChildOf(renderer.transform.root.Find("Light Fittings"));

        static bool IsGenerated(Renderer renderer) =>
            AssetDatabase.GetAssetPath(renderer.GetComponent<MeshFilter>().sharedMesh).StartsWith(Generated);

        static float LightmapScale(Renderer renderer)
        {
            switch (renderer.sharedMaterial.name)
            {
                case "Grass":
                case "Asphalt":
                case "Fence":
                case "Roof":
                case "Bark":
                    return 0.3f;
                case "Leaf":
                case "Rubble":
                    return 0.5f;
                case "Ceiling" when renderer.transform.parent.name.EndsWith("Walls"):
                    // Cornices are a texel or two wide at normal scale, which shows as bright beads.
                    return 3f;
                case "GothicBed_01":
                    // Its sheet hangs in many small folds, which at normal scale share a texel and show jagged edges.
                    return 3f;
                case "DarkWood":
                case "Paint" when renderer.transform.parent.name.EndsWith("Walls"):
                    return 1.6f;
                default:
                    return 1f;
            }
        }

        static void AddLightProbes(Transform level)
        {
            Physics.SyncTransforms();
            var points = new List<Vector3>();
            foreach (var room in HousePlan.Rooms)
            {
                Fill(points, room.Floor, 1.15f, new[] { room.Y + 0.35f, room.Y + 1.25f, room.Y + 2.3f });
            }
            Fill(points, new Rect(-15f, -14f, 30f, 13.5f), 3f, new[] { 0.4f, 2f, 4.5f });
            var group = new GameObject("Light Probes").AddComponent<LightProbeGroup>();
            group.transform.SetParent(level, false);
            group.probePositions = points.ToArray();
        }

        static void Fill(List<Vector3> points, Rect area, float spacing, float[] heights)
        {
            const float Margin = 0.45f;
            int columns = Mathf.CeilToInt((area.width - Margin * 2f) / spacing);
            int rows = Mathf.CeilToInt((area.height - Margin * 2f) / spacing);
            for (int c = 0; c <= columns; c++)
            {
                for (int r = 0; r <= rows; r++)
                {
                    foreach (var y in heights)
                    {
                        var point = new Vector3(Mathf.Lerp(area.xMin + Margin, area.xMax - Margin, (float)c / columns), y,
                            Mathf.Lerp(area.yMin + Margin, area.yMax - Margin, (float)r / rows));
                        if (!Physics.CheckSphere(point, 0.12f))
                        {
                            points.Add(point);
                        }
                    }
                }
            }
        }

        static void AddReflectionProbes(Transform level)
        {
            var parent = new GameObject("Reflection Probes").transform;
            parent.SetParent(level, false);
            foreach (var room in HousePlan.Rooms)
            {
                var floor = room.Floor;
                var probe = new GameObject(room.Name).AddComponent<ReflectionProbe>();
                probe.transform.SetParent(parent, false);
                probe.transform.localPosition = new Vector3(floor.center.x, room.Y + 1.5f, floor.center.y);
                probe.mode = ReflectionProbeMode.Baked;
                probe.size = new Vector3(floor.width, HousePlan.StoreyHeight, floor.height);
                probe.center = new Vector3(0f, HousePlan.WallHeight * 0.5f - 1.5f, 0f);
                probe.boxProjection = true;
                probe.resolution = 128;
                probe.hdr = true;
                probe.nearClipPlane = 0.1f;
                probe.farClipPlane = 30f;
            }
        }

        static LightingSettings Settings()
        {
            string path = Generated + "NightHaul.lighting";
            var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
            if (settings == null)
            {
                settings = new LightingSettings();
                AssetDatabase.CreateAsset(settings, path);
            }
            settings.bakedGI = true;
            settings.realtimeGI = false;
            settings.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
            settings.mixedBakeMode = MixedLightingMode.IndirectOnly;
            settings.directionalityMode = LightmapsMode.CombinedDirectional;
            settings.lightmapResolution = TexelsPerMetre;
            settings.lightmapPadding = 4;
            settings.lightmapMaxSize = 1024;
            settings.lightmapCompression = LightmapCompression.HighQuality;
            settings.ao = true;
            settings.aoMaxDistance = 0.5f;
            settings.directSampleCount = 32;
            settings.indirectSampleCount = 512;
            settings.environmentSampleCount = 128;
            settings.maxBounces = 3;
            settings.filteringMode = LightingSettings.FilterMode.Auto;
            EditorUtility.SetDirty(settings);
            return settings;
        }
    }
}
