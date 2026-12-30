using System.Collections.Generic;
using System.Linq;
using NightHaul.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace NightHaul.EditorTools
{
    /// <summary>
    /// Merges the hundreds of generated boxes in each room into one mesh per material, gives them lightmap UVs
    /// and saves them as an asset. Colliders, imported models and gameplay components are left alone.
    /// </summary>
    static class MeshCombiner
    {
        const string BundlePath = "Assets/NightHaul/Art/Generated/HouseMeshes.asset";

        public static void Run(GameObject level)
        {
            AssetDatabase.DeleteAsset(BundlePath);
            var bundle = ScriptableObject.CreateInstance<MeshBundle>();
            AssetDatabase.CreateAsset(bundle, BundlePath);
            foreach (var root in Roots(level.transform))
            {
                bool moves = root.GetComponent<LootItem>() != null || root.GetComponent<Rat>() != null || root.IsChildOf(level.transform.Find("Front Door"));
                foreach (var group in Generated(root).GroupBy(f => (Material: f.GetComponent<Renderer>().sharedMaterial, f.GetComponent<Renderer>().shadowCastingMode)))
                {
                    var mesh = Merge(root, group.ToList(), group.Key.Material, group.Key.shadowCastingMode);
                    if (!moves)
                    {
                        Unwrap(mesh);
                    }
                    MeshUtility.Optimize(mesh);
                    AssetDatabase.AddObjectToAsset(mesh, bundle);
                }
                RemoveEmpty(root);
            }
            AssetDatabase.SaveAssets();
        }

        static IEnumerable<Transform> Roots(Transform level)
        {
            var roots = new List<Transform>();
            foreach (Transform section in level.Find("World"))
            {
                bool split = section.name is "Furniture" or "Floors" or "Ceilings" or "Walls" or "Balustrades" or "Webs" or "Candles";
                roots.AddRange(split ? section.Cast<Transform>() : new[] { section });
            }
            roots.Add(level.Find("Light Fittings"));
            roots.AddRange(level.Find("Loot").Cast<Transform>());
            roots.AddRange(level.Find("Rats").Cast<Transform>());
            roots.AddRange(level.Find("Front Door").Cast<Transform>().Where(part => part.GetComponent<Collider>() == null));
            return roots;
        }

        static IEnumerable<MeshFilter> Generated(Transform root)
        {
            // Each flickering lamp dims its own bulb, so those stay apart.
            var bulbs = Object.FindObjectsByType<LightFlicker>(FindObjectsSortMode.None).Select(lamp => lamp.Bulb).ToList();
            return root.GetComponentsInChildren<MeshFilter>()
                .Where(f => !AssetDatabase.Contains(f.sharedMesh) && !f.TryGetComponent<TvStatic>(out _) && !bulbs.Contains(f.GetComponent<Renderer>())).ToList();
        }

        static Mesh Merge(Transform root, List<MeshFilter> filters, Material material, ShadowCastingMode shadows)
        {
            var parts = filters.Select(f => new CombineInstance { mesh = f.sharedMesh, transform = root.worldToLocalMatrix * f.transform.localToWorldMatrix }).ToArray();
            bool large = filters.Sum(f => f.sharedMesh.vertexCount) > 40000;
            var mesh = new Mesh { name = $"{root.name} {material.name}", indexFormat = large ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.CombineMeshes(parts, true, true);
            int layer = filters[0].gameObject.layer;
            foreach (var filter in filters)
            {
                Object.DestroyImmediate(filter.GetComponent<MeshRenderer>());
                Object.DestroyImmediate(filter);
            }
            var go = HouseParts.Part(root, material.name, mesh, Vector3.zero, material);
            go.layer = layer;
            go.GetComponent<Renderer>().shadowCastingMode = shadows;
            return mesh;
        }

        /// <summary>Spaces the lightmap charts a few texels apart, so light can't bleed between rooms along thin trim.</summary>
        static void Unwrap(Mesh mesh)
        {
            var vertices = mesh.vertices;
            var triangles = mesh.triangles;
            float area = 0f;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                area += Vector3.Cross(vertices[triangles[i + 1]] - vertices[triangles[i]], vertices[triangles[i + 2]] - vertices[triangles[i]]).magnitude * 0.5f;
            }
            float texels = Mathf.Sqrt(area) * LightingBaker.TexelsPerMetre;
            UnwrapParam.SetDefaults(out var settings);
            settings.packMargin = Mathf.Clamp(7f / Mathf.Max(texels, 1f), 0.004f, 0.06f);
            Unwrapping.GenerateSecondaryUVSet(mesh, settings);
        }

        static void RemoveEmpty(Transform node)
        {
            foreach (var child in node.Cast<Transform>().ToList())
            {
                RemoveEmpty(child);
                bool marker = child.name == "View" || child.name == "Exit";
                if (child.childCount == 0 && child.GetComponents<Component>().Length == 1 && !marker)
                {
                    Object.DestroyImmediate(child.gameObject);
                }
            }
        }
    }
}
