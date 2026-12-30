using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace NightHaul.EditorTools
{
    /// <summary>
    /// Command-line builds. Example:
    /// Unity -batchmode -quit -projectPath . -buildTarget iOS -executeMethod NightHaul.EditorTools.BuildScripts.BuildIOSSimulator
    /// </summary>
    public static class BuildScripts
    {
        public const string IOSSimulatorPath = "Builds/iOS-Simulator";
        public const string IOSDevicePath = "Builds/iOS-Device";
        public const string AndroidPath = "Builds/Android/NightHaul.apk";
        public const string WebPath = "Builds/Web";

        static string[] Scenes()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                throw new InvalidOperationException("No scenes in Build Settings. Run Night Haul/Rebuild Game Scene first.");
            }
            return scenes;
        }

        [MenuItem("Night Haul/Build/iOS Simulator (Xcode project)")]
        public static void BuildIOSSimulator()
        {
            var previous = PlayerSettings.iOS.sdkVersion;
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.SimulatorSDK;
            PlayerSettings.iOS.simulatorSdkArchitecture = AppleMobileArchitectureSimulator.ARM64;
            try
            {
                Build(BuildTarget.iOS, IOSSimulatorPath, BuildOptions.Development);
            }
            finally
            {
                PlayerSettings.iOS.sdkVersion = previous;
                AssetDatabase.SaveAssets();
            }
        }

        [MenuItem("Night Haul/Build/iOS Device (Xcode project)")]
        public static void BuildIOSDevice()
        {
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
            Build(BuildTarget.iOS, IOSDevicePath, BuildOptions.None);
        }

        [MenuItem("Night Haul/Build/Android APK")]
        public static void BuildAndroid()
        {
            EditorUserBuildSettings.buildAppBundle = false;
            Directory.CreateDirectory(Path.GetDirectoryName(AndroidPath));
            Build(BuildTarget.Android, AndroidPath, BuildOptions.Development);
        }

        [MenuItem("Night Haul/Build/Web")]
        public static void BuildWeb()
        {
            // Phones can't read the desktop texture formats; the browser would unpack every texture and run out of memory.
            EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.ASTC;
            Build(BuildTarget.WebGL, WebPath, BuildOptions.None);
        }

        static void Build(BuildTarget target, string path, BuildOptions options)
        {
            ProjectSetup.Apply();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = Scenes(),
                locationPathName = path,
                target = target,
                options = options,
            });
            var summary = report.summary;
            Debug.Log($"[NightHaul] Build {target} -> {path}: {summary.result}, {summary.totalErrors} errors, {summary.totalSize / (1024 * 1024)} MB, {summary.totalTime}");
            if (summary.result != BuildResult.Succeeded && Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
        }
    }
}
