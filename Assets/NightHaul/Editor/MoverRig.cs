using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NightHaul.EditorTools
{
    /// <summary>Sets up the teammate's figure: a Rocketbox worker with an idle and a walk clip blended by speed.</summary>
    public static class MoverRig
    {
        public const string Folder = ArtImporter.ThirdParty + "Rocketbox/";
        const string ControllerPath = "Assets/NightHaul/Art/Generated/Mover.controller";
        const float ClipWalkSpeed = 1.35f;

        public static void ConfigureImport(ModelImporter importer, string path)
        {
            bool isClip = !path.EndsWith("/Mover.fbx");
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = isClip;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.materialImportMode = isClip ? ModelImporterMaterialImportMode.None : ModelImporterMaterialImportMode.ImportStandard;
        }

        public static GameObject LoadFigure()
        {
            string path = Folder + "Mover.fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            var known = importer.GetExternalObjectMap();
            bool changed = false;
            foreach (var material in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>().ToArray())
            {
                var part = new[] { "helmet", "head", "body" }.FirstOrDefault(material.name.ToLowerInvariant().Contains);
                if (part == null)
                {
                    Debug.LogWarning($"[NightHaul] Unknown worker material '{material.name}'");
                    continue;
                }
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(material), PartMaterial(part));
                changed = true;
            }
            if (changed)
            {
                importer.SaveAndReimport();
            }
            else if (known.Count == 0)
            {
                throw new System.InvalidOperationException($"{path} has no materials to assign.");
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        static Material PartMaterial(string part)
        {
            var material = ArtLibrary.LoadOrCreate($"{Folder}{part}.mat");
            ArtLibrary.SetMaps(material, AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}{part}_diff.jpg"), null,
                AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}{part}_nor.jpg"));
            material.SetColor("_BaseColor", part == "body" ? new Color(0.62f, 0.6f, 0.56f) : new Color(0.85f, 0.82f, 0.78f));
            material.SetFloat("_Smoothness", part == "helmet" ? 0.55f : 0.25f);
            return material;
        }

        public static RuntimeAnimatorController CreateController()
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.CreateBlendTreeInController("Move", out var tree);
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(LoopingClip("Idle"), 0f);
            tree.AddChild(LoopingClip("Walk"), 1.2f);
            tree.AddChild(LoopingClip("Walk"), 3.2f);
            var children = tree.children;
            children[1].timeScale = 1.2f / ClipWalkSpeed;
            children[2].timeScale = 3.2f / ClipWalkSpeed;
            tree.children = children;
            return controller;
        }

        static AnimationClip LoopingClip(string file)
        {
            string path = $"{Folder}{file}.fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (importer.clipAnimations.Length == 0)
            {
                var clip = importer.defaultClipAnimations[0];
                clip.name = file;
                clip.loopTime = true;
                clip.loopPose = true;
                clip.lockRootRotation = true;
                clip.lockRootHeightY = true;
                clip.keepOriginalPositionY = false;
                clip.heightFromFeet = true;
                importer.clipAnimations = new[] { clip };
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => c.name == file);
        }
    }
}
