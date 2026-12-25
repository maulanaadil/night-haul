using System;
using System.IO;
using NightHaul.Core;
using NightHaul.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace NightHaul.EditorTools
{
    /// <summary>Rebuilds the characters and photographs them under studio light, without baking the level.</summary>
    static class CharacterPreview
    {
        const int Size = 900;

        [MenuItem("Night Haul/Preview Characters")]
        public static void Render()
        {
            ProjectSetup.Apply();
            var palette = PaletteBuilder.Create();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.3f, 0.32f, 0.36f);
            AddLight(new Vector3(40f, 150f, 0f), 1f, LightShadows.Soft);
            AddLight(new Vector3(10f, -120f, 0f), 0.35f, LightShadows.None);
            Shoot(palette.Mover, "mover", 0.85f, 2.05f);
            foreach (GhostKind kind in Enum.GetValues(typeof(GhostKind)))
            {
                string name = $"ghost-{kind}".ToLowerInvariant();
                Shoot(palette.Ghost, name, 0.92f, 2.1f, figure => Pose(figure, kind, 0f, 0f, 0f));
                Shoot(palette.Ghost, name + "-face", 1.5f, 0.75f, figure => Pose(figure, kind, 0f, 1f, 0f));
                Shoot(palette.Ghost, name + "-chase", 0.95f, 2.2f, figure => Pose(figure, kind, 1f, 1f, 16f));
            }
        }

        static void Pose(GameObject ghost, GhostKind kind, float rage, float notice, float drag)
        {
            ghost.GetComponent<GhostAgent>().Wear(kind);
            ghost.GetComponentInChildren<GhostFigure>().Pose(rage, notice, drag, 1f);
        }

        static void AddLight(Vector3 angles, float intensity, LightShadows shadows)
        {
            var light = new GameObject("Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.eulerAngles = angles;
            light.intensity = intensity;
            light.shadows = shadows;
        }

        static void Shoot(GameObject prefab, string name, float middle, float height, Action<GameObject> pose = null)
        {
            var figure = Object.Instantiate(prefab);
            pose?.Invoke(figure);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.32f, 0.34f, 0.36f);
            camera.fieldOfView = 24f;
            float distance = height * 0.5f / Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            foreach (var (view, yaw) in new[] { ("a-front", 0f), ("b-angle", 38f), ("c-side", 90f), ("d-back", 155f) })
            {
                var direction = Quaternion.Euler(6f, yaw, 0f) * Vector3.forward;
                direction.y = Mathf.Abs(direction.y);
                camera.transform.position = new Vector3(0f, middle, 0f) + direction * distance;
                camera.transform.LookAt(new Vector3(0f, middle, 0f));
                Save(camera, $"character-{name}-{view}");
            }
            Object.DestroyImmediate(camera.gameObject);
            Object.DestroyImmediate(figure);
        }

        static void Save(Camera camera, string name)
        {
            var target = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            camera.targetTexture = target;
            RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = target });
            RenderTexture.active = target;
            var picture = new Texture2D(Size, Size, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            RenderTexture.active = null;
            camera.targetTexture = null;
            Directory.CreateDirectory(".context/screenshots");
            File.WriteAllBytes($".context/screenshots/{name}.png", picture.EncodeToPNG());
            Object.DestroyImmediate(picture);
            target.Release();
        }
    }
}
