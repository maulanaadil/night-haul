using NightHaul.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NightHaul.EditorTools
{
    /// <summary>
    /// Generates the Game scene from <see cref="HouseBuilder"/>: materials, merged meshes, probes and baked light.
    /// Batch mode (without -nographics): -executeMethod NightHaul.EditorTools.SceneBaker.Rebuild
    /// </summary>
    public static class SceneBaker
    {
        public const string ScenePath = "Assets/NightHaul/Scenes/Game.unity";

        [MenuItem("Night Haul/Rebuild Game Scene")]
        public static void Rebuild() => Rebuild(true);

        /// <summary>For trying out a layout: everything except the baked light. Don't ship the result.</summary>
        [MenuItem("Night Haul/Rebuild Without Baked Light")]
        public static void RebuildUnlit() => Rebuild(false);

        static void Rebuild(bool withLight)
        {
            if (!AssetDatabase.IsValidFolder("Assets/NightHaul/Art/Generated"))
            {
                AssetDatabase.CreateFolder("Assets/NightHaul/Art", "Generated");
            }
            ProjectSetup.Apply();
            var palette = PaletteBuilder.Create();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var level = HouseBuilder.Build(palette);
            MeshCombiner.Run(level);
            LightingBaker.Prepare(level);
            EditorSceneManager.SaveScene(scene, ScenePath);
            LightingBaker.BakeOcclusion();
            if (withLight)
            {
                LightingBaker.Bake();
            }
            LightingBaker.LimitFlashlightShadows(level.transform);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"[NightHaul] Rebuilt {ScenePath}");
        }
    }
}
