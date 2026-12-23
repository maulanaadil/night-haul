using UnityEngine;
using UnityEngine.AI;

namespace NightHaul.Game
{
    /// <summary>Builds the placeholder ghost: a floating pale shape with dark eyes and a coloured glow.</summary>
    public static class GhostFactory
    {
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

            Part(PrimitiveType.Capsule, visual, new Vector3(0f, 0.1f, 0f), new Vector3(0.75f, 0.8f, 0.6f), bodyMaterial);
            Part(PrimitiveType.Sphere, visual, new Vector3(0f, -0.55f, 0f), new Vector3(0.85f, 0.5f, 0.7f), bodyMaterial);
            Part(PrimitiveType.Sphere, visual, new Vector3(-0.15f, 0.45f, 0.27f), new Vector3(0.14f, 0.2f, 0.08f), eyeMaterial);
            Part(PrimitiveType.Sphere, visual, new Vector3(0.15f, 0.45f, 0.27f), new Vector3(0.14f, 0.2f, 0.08f), eyeMaterial);
            Part(PrimitiveType.Sphere, visual, new Vector3(0f, 0.15f, 0.29f), new Vector3(0.16f, 0.22f, 0.06f), eyeMaterial);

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

        static void Part(PrimitiveType type, Transform parent, Vector3 localPosition, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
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
