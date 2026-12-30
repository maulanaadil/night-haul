using System.IO;
using UnityEditor;
using UnityEngine;

namespace NightHaul.EditorTools
{
    /// <summary>Import settings for everything under Art/ThirdParty: phone-sized textures and clean static meshes.</summary>
    public sealed class ArtImporter : AssetPostprocessor
    {
        public const string ThirdParty = "Assets/NightHaul/Art/ThirdParty/";

        /// <summary>The platforms that get small ASTC textures. The browser version has to run on phones as well.</summary>
        public static readonly string[] CompactTexturePlatforms = { "Android", "iPhone", "WebGL" };

        public override uint GetVersion() => 4;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ThirdParty) || assetPath.EndsWith(".hdr"))
            {
                return;
            }
            var importer = (TextureImporter)assetImporter;
            string file = Path.GetFileNameWithoutExtension(assetPath);
            bool normal = file.EndsWith("_nor");
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = file.EndsWith("_diff");
            importer.mipmapEnabled = true;
            importer.streamingMipmaps = true;
            importer.anisoLevel = assetPath.Contains("/Textures/") ? 4 : 1;
            foreach (var platform in CompactTexturePlatforms)
            {
                importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                {
                    name = platform,
                    overridden = true,
                    maxTextureSize = 1024,
                    format = normal ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6,
                });
            }
        }

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(ThirdParty))
            {
                return;
            }
            var importer = (ModelImporter)assetImporter;
            if (assetPath == GhostFigureBuilder.SourceModel)
            {
                // Only read while building the ghost; the game uses the mesh made from it.
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.importAnimation = false;
                importer.isReadable = true;
                return;
            }
            importer.animationType = ModelImporterAnimationType.None;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.isReadable = false;
            importer.generateSecondaryUV = true;
            importer.generateMeshLods = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        }
    }
}
