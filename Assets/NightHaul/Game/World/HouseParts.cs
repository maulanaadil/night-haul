using System.Collections.Generic;
using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>Building blocks shared by the house builders: solid boxes, thin trim, invisible colliders and placed models.</summary>
    public static class HouseParts
    {
        /// <summary>A visible box that also blocks movement.</summary>
        public static GameObject Box(Transform parent, string name, Vector3 center, Vector3 size, Material material,
            int layer = GameLayers.Default, bool turnGrain = false, Vector3 place = default)
        {
            var go = Part(parent, name, ProceduralMesh.Box(size, turnGrain, place), center, material);
            go.layer = layer;
            go.AddComponent<BoxCollider>().size = size;
            return go;
        }

        /// <summary>A visible box with no collider.</summary>
        public static GameObject Trim(Transform parent, string name, Vector3 center, Vector3 size, Material material, bool turnGrain = false)
        {
            return Part(parent, name, ProceduralMesh.Box(size, turnGrain), center, material);
        }

        public static GameObject Part(Transform parent, string name, Mesh mesh, Vector3 position, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        /// <summary>A round part from a (radius, height) profile, bottom to top.</summary>
        public static GameObject Round(Transform parent, string name, Vector3 position, Material material, params Vector2[] profile)
        {
            return Part(parent, name, ProceduralMesh.Lathe(profile), position, material);
        }

        public static GameObject Rod(Transform parent, string name, Vector3 from, Vector3 to, float radius, Material material)
        {
            float length = Vector3.Distance(from, to);
            var go = Part(parent, name, ProceduralMesh.Lathe(new[]
            {
                new Vector2(0f, 0f), new Vector2(radius, 0f), new Vector2(radius, length), new Vector2(0f, length),
            }, 10), from, material);
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
            return go;
        }

        /// <summary>An invisible box that blocks movement and sight in place of a detailed model.</summary>
        public static GameObject Solid(Transform parent, string name, Vector3 center, Vector3 size, int layer = GameLayers.Default)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.AddComponent<BoxCollider>().size = size;
            return go;
        }

        /// <summary>Places a model by its own origin. It has no collider; pair it with <see cref="Solid"/>.</summary>
        public static GameObject Model(Transform parent, HousePalette p, string name, Vector3 position, float yaw = 0f, float scale = 1f)
        {
            if (!p.Models.TryGetValue(name, out var source) || source == null)
            {
                throw new KeyNotFoundException($"Model '{name}' is missing. Run Tools/fetch_assets.py.");
            }
            var go = Object.Instantiate(source, parent, false);
            go.name = name;
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * source.transform.localRotation;
            go.transform.localScale = source.transform.localScale * scale;
            return go;
        }

        /// <summary>Keeps only the named parts of a model that ships as a set.</summary>
        public static void KeepOnly(GameObject model, string partPrefix)
        {
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.name.StartsWith(partPrefix))
                {
                    Object.DestroyImmediate(renderer.gameObject);
                }
            }
        }

        public static Transform Group(Transform parent, string name, Vector3 position = default, float yaw = 0f)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.localPosition = position;
            group.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return group;
        }
    }
}
