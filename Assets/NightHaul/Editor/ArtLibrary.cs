using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace NightHaul.EditorTools
{
    /// <summary>Turns the files fetched by Tools/fetch_assets.py into URP materials and ready-to-place models.</summary>
    public static class ArtLibrary
    {
        const string Root = ArtImporter.ThirdParty + "PolyHaven/";

        [Serializable]
        sealed class MaterialList
        {
            public Entry[] materials;
        }

        [Serializable]
        sealed class Entry
        {
            public string name;
            public string diffuse;
            public string mask;
            public string normal;
            public string alpha;
        }

        [Serializable]
        sealed class SurfaceSize
        {
            public float width;
            public float height;
        }

        /// <summary>Every model by asset name, with its materials assigned.</summary>
        public static Dictionary<string, GameObject> LoadModels()
        {
            var models = new Dictionary<string, GameObject>();
            foreach (var folder in AssetDatabase.GetSubFolders(Root + "Models"))
            {
                string name = Path.GetFileName(folder);
                string path = $"{folder}/{name}.fbx";
                AssignMaterials(folder, path);
                models[name] = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            return models;
        }

        static void AssignMaterials(string folder, string modelPath)
        {
            var list = JsonUtility.FromJson<MaterialList>(File.ReadAllText(folder + "/materials.json"));
            var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            var known = importer.GetExternalObjectMap();
            bool changed = false;
            foreach (var entry in list.materials)
            {
                var material = LoadOrCreate($"{folder}/{entry.name}.mat");
                SetMaps(material, Load(folder, entry.diffuse), Load(folder, entry.mask), Load(folder, entry.normal));
                if (entry.alpha == "MASK")
                {
                    MaterialModes.Cutout(material);
                }
                else if (entry.alpha == "BLEND")
                {
                    MaterialModes.Glass(material);
                }
                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), entry.name);
                if (!known.TryGetValue(id, out var current) || current != material)
                {
                    importer.AddRemap(id, material);
                    changed = true;
                }
            }
            if (changed)
            {
                importer.SaveAndReimport();
            }
        }

        /// <summary>A tiling surface. Meshes carry UVs in metres, so the tiling is one over the real texture size.</summary>
        public static void ApplySurface(Material material, string surface)
        {
            string folder = $"{Root}Textures/{surface}";
            var size = JsonUtility.FromJson<SurfaceSize>(File.ReadAllText(folder + "/surface.json"));
            SetMaps(material, Load(folder, surface + "_diff.jpg"), Load(folder, surface + "_mask.png"), Load(folder, surface + "_nor.jpg"));
            material.SetTextureScale("_BaseMap", new Vector2(1f / size.width, 1f / size.height));
        }

        public static Material LoadOrCreate(string path)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        static Texture2D Load(string folder, string file)
        {
            if (string.IsNullOrEmpty(file))
            {
                return null;
            }
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/{file}");
            if (texture == null)
            {
                throw new FileNotFoundException($"Missing texture {folder}/{file}. Run Tools/fetch_assets.py.");
            }
            return texture;
        }

        public static void SetMaps(Material material, Texture2D diffuse, Texture2D mask, Texture2D normal)
        {
            material.SetTexture("_BaseMap", diffuse);
            material.SetTexture("_MetallicGlossMap", mask);
            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_Smoothness", mask != null ? 1f : 0.3f);
            SetKeyword(material, "_METALLICSPECGLOSSMAP", mask != null);
            SetKeyword(material, "_NORMALMAP", normal != null);
            EditorUtility.SetDirty(material);
        }

        static void SetKeyword(Material material, string keyword, bool on)
        {
            if (on)
            {
                material.EnableKeyword(keyword);
            }
            else
            {
                material.DisableKeyword(keyword);
            }
        }

        [MenuItem("Night Haul/Report Model Sizes")]
        public static void Report()
        {
            foreach (var pair in LoadModels())
            {
                var renderers = pair.Value.GetComponentsInChildren<Renderer>();
                var bounds = renderers[0].bounds;
                long triangles = 0;
                var parts = new List<string>();
                foreach (var r in renderers)
                {
                    bounds.Encapsulate(r.bounds);
                    var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                    for (int i = 0; i < mesh.subMeshCount; i++)
                    {
                        triangles += mesh.GetIndexCount(i) / 3;
                    }
                    parts.Add($"{r.name}{r.bounds.center:F2}{r.bounds.size:F2}");
                }
                Debug.Log($"SIZE {pair.Key} size={bounds.size:F2} min={bounds.min:F2} tris={triangles} parts={renderers.Length} {(renderers.Length < 9 ? string.Join(";", parts) : "")}");
            }
            AssetDatabase.SaveAssets();
        }
    }
}
