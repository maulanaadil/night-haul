using NightHaul.Core;
using NightHaul.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace NightHaul.EditorTools
{
    /// <summary>
    /// Generates the placeholder materials and the Game scene from <see cref="HouseBuilder"/>.
    /// Batch mode: -executeMethod NightHaul.EditorTools.SceneBaker.Rebuild
    /// </summary>
    public static class SceneBaker
    {
        public const string ScenePath = "Assets/NightHaul/Scenes/Game.unity";
        const string MaterialFolder = "Assets/NightHaul/Art/Materials";
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        [MenuItem("Night Haul/Rebuild Game Scene")]
        public static void Rebuild()
        {
            ProjectSetup.Apply();
            var palette = CreatePalette();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            HouseBuilder.Build(palette);
            Lightmapping.bakedGI = false;
            Lightmapping.realtimeGI = false;
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"[NightHaul] Rebuilt {ScenePath}");
        }

        static HousePalette CreatePalette()
        {
            var p = new HousePalette
            {
                Floor = Mat("Floor", Hex(0x5A4636), 0.25f),
                Wall = Mat("Wall", Hex(0x7D7A6E), 0.1f),
                Ceiling = Mat("Ceiling", Hex(0x8E8A80), 0.05f),
                Wood = Mat("Wood", Hex(0x7A5634), 0.3f),
                DarkWood = Mat("DarkWood", Hex(0x3F2A1C), 0.3f),
                Fabric = Mat("Fabric", Hex(0x5C3D4E), 0.05f),
                Metal = Mat("Metal", Hex(0x8C9099), 0.6f, metallic: 0.6f),
                Tile = Mat("Tile", Hex(0x6E7B80), 0.5f),
                Grass = Mat("Grass", Hex(0x22301F), 0.05f),
                Path = Mat("Path", Hex(0x4A4842), 0.1f),
                Hedge = Mat("Hedge", Hex(0x16261A), 0.05f),
                Van = Mat("Van", Hex(0x6F7C86), 0.45f, metallic: 0.3f),
                VanGlow = Mat("VanGlow", Hex(0x1E5A30), 0.2f, emission: new Color(0.2f, 0.9f, 0.4f) * 1.2f),
                Window = Mat("Window", Hex(0x1D2A3D), 0.8f, emission: new Color(0.25f, 0.33f, 0.5f) * 0.8f),
                Lamp = Mat("Lamp", Hex(0xFFE2B0), 0.2f, emission: new Color(1f, 0.8f, 0.55f) * 1.5f),
                Black = Mat("Black", Hex(0x111111), 0.2f),
                GhostBody = Mat("GhostBody", new Color(0.82f, 0.9f, 1f, 0.55f), 0.6f, emission: new Color(0.35f, 0.45f, 0.6f), transparent: true),
                GhostEye = Mat("GhostEye", Hex(0x050505), 0.9f),
                Teammate = Mat("Teammate", Hex(0x2C9A8C), 0.35f),
                TeammateDead = Mat("TeammateDead", Hex(0x3A3F44), 0.2f),
                Visor = Mat("Visor", Hex(0x0E1A22), 0.9f, emission: new Color(0.2f, 0.7f, 0.9f) * 0.6f),
            };
            foreach (var def in ItemCatalog.All)
            {
                bool shiny = def.Id == "teapot" || def.Id == "candlestick" || def.Id == "globe" || def.Id == "gramophone";
                p.Items[def.Id] = Mat("Item_" + def.Id, Hex(def.ColorRgb), shiny ? 0.75f : 0.35f, metallic: shiny ? 0.7f : 0f,
                    emission: Hex(def.ColorRgb) * 0.12f);
            }
            AssetDatabase.SaveAssets();
            return p;
        }

        static Material Mat(string name, Color color, float smoothness, float metallic = 0f, Color? emission = null, bool transparent = false)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = material == null;
            if (created)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            }
            material.SetColor(BaseColor, color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            if (emission.HasValue)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor(EmissionColor, emission.Value);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                material.DisableKeyword("_EMISSION");
                material.SetColor(EmissionColor, Color.black);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }
            if (transparent)
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 0f);
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.SetOverrideTag("RenderType", "Transparent");
                material.renderQueue = (int)RenderQueue.Transparent;
                material.SetShaderPassEnabled("DepthOnly", false);
                material.SetShaderPassEnabled("ShadowCaster", false);
            }
            if (created)
            {
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                EditorUtility.SetDirty(material);
            }
            return material;
        }

        static Color Hex(uint rgb) => new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);
    }
}
