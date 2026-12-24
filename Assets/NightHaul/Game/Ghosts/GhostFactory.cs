using UnityEngine;
using UnityEngine.AI;

namespace NightHaul.Game
{
    /// <summary>Builds the ghost: a floating burial shroud with hollow eyes, an open mouth and a coloured glow.</summary>
    public static class GhostFactory
    {
        // Dark hollows sitting in the dents of the shroud's face: position, then size.
        static readonly (Vector3 Position, Vector3 Size)[] Hollows =
        {
            (new Vector3(-0.056f, 0.645f, 0.112f), new Vector3(0.06f, 0.066f, 0.03f)),
            (new Vector3(0.056f, 0.645f, 0.112f), new Vector3(0.06f, 0.066f, 0.03f)),
            (new Vector3(0f, 0.525f, 0.112f), new Vector3(0.056f, 0.1f, 0.03f)),
        };

        static Mesh shroudMesh;

        public static GameObject Create(Vector3 position, float yawDegrees, Material bodyMaterial, Material eyeMaterial,
            out Transform visual, out Light glow)
        {
            var root = new GameObject("Ghost");
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yawDegrees, 0f));
            root.AddComponent<NavMeshAgent>();
            root.AddComponent<GhostAgent>();

            visual = new GameObject("Body").transform;
            visual.SetParent(root.transform, false);
            visual.localPosition = new Vector3(0f, 1.05f, 0f);

            if (shroudMesh == null)
            {
                shroudMesh = ProceduralMesh.Shroud(7);
            }
            HouseParts.Part(visual, "Shroud", shroudMesh, Vector3.zero, bodyMaterial)
                .GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var (hollow, size) in Hollows)
            {
                AddHollow(visual, hollow, size, eyeMaterial);
            }

            var lightGo = new GameObject("Glow");
            lightGo.transform.SetParent(visual, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.2f, 0.5f);
            glow = lightGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.range = 4.5f;
            glow.intensity = 2.2f;
            glow.color = new Color(0.55f, 0.75f, 1f);
            glow.shadows = LightShadows.None;
            return root;
        }

        static void AddHollow(Transform parent, Vector3 localPosition, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
