using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

namespace NightHaul.EditorTools
{
    /// <summary>
    /// Applies the project-wide settings this game depends on. Safe to run repeatedly.
    /// Batch mode: -executeMethod NightHaul.EditorTools.ProjectSetup.Apply
    /// </summary>
    public static class ProjectSetup
    {
        public const string BundleId = "com.example.nighthaul";
        const string RenderPipelinePath = "Assets/Settings/Mobile_RPAsset.asset";

        public static readonly string[] Layers = { "Item", "Interactable", "Hitbox", "Player", "FirstPerson" };

        [MenuItem("Night Haul/Apply Project Settings")]
        public static void Apply()
        {
            ApplyRenderPipeline();
            ApplyPlayerSettings();
            ApplyLayers();
            ApplyNavMeshAgent();
            EditorSettings.serializationMode = SerializationMode.ForceText;
            AssetDatabase.SaveAssets();
            Debug.Log("[NightHaul] Project settings applied.");
        }

        static void ApplyRenderPipeline()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(RenderPipelinePath);
            if (pipeline == null)
            {
                throw new BuildFailedException($"Missing render pipeline asset at {RenderPipelinePath}");
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(current, false);

            var so = new SerializedObject(pipeline);
            so.FindProperty("m_SupportsHDR").boolValue = true;
            so.FindProperty("m_RenderScale").floatValue = 0.85f;
            so.FindProperty("m_MainLightShadowsSupported").boolValue = false;
            so.FindProperty("m_AdditionalLightsRenderingMode").intValue = 1;
            so.FindProperty("m_AdditionalLightsPerObjectLimit").intValue = 8;
            so.FindProperty("m_AdditionalLightShadowsSupported").boolValue = true;
            so.FindProperty("m_AdditionalLightsShadowmapResolution").intValue = 1024;
            so.FindProperty("m_ShadowDistance").floatValue = 9f;
            so.FindProperty("m_SoftShadowsSupported").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);
        }

        static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "Prototype";
            PlayerSettings.productName = "Night Haul";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BundleId);
            PlayerSettings.colorSpace = ColorSpace.Linear;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.bundleVersionCode = 1;

            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.iOS.appleEnableAutomaticSigning = false;
            PlayerSettings.iOS.appleDeveloperTeamID = string.Empty;

            PlayerSettings.WebGL.template = "PROJECT:NightHaul";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        }

        static void ApplyLayers()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            for (int i = 0; i < Layers.Length; i++)
            {
                layers.GetArrayElementAtIndex(8 + i).stringValue = Layers[i];
            }
            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        static void ApplyNavMeshAgent()
        {
            var navSettings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset")[0]);
            var humanoid = navSettings.FindProperty("m_Settings").GetArrayElementAtIndex(0);
            // Narrow enough to pass furniture and 1.6 m doorways comfortably.
            humanoid.FindPropertyRelative("agentRadius").floatValue = 0.35f;
            humanoid.FindPropertyRelative("agentHeight").floatValue = 1.8f;
            humanoid.FindPropertyRelative("agentClimb").floatValue = 0.3f;
            navSettings.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
