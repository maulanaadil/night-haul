using System.Collections.Generic;
using NightHaul.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace NightHaul.Game
{
    /// <summary>Colour swatches with a live picture of the player's figure, shown in the pause menu.</summary>
    public sealed class ColorPicker : MonoBehaviour
    {
        const int Columns = 6;
        const float Spacing = 104f;

        // The figure being photographed stands far below the level, out of every other camera's reach.
        static readonly Vector3 Studio = new Vector3(0f, -80f, 0f);

        readonly List<Image> rings = new List<Image>();
        GameSession session;
        MoverFigure figure;
        Text nameText;
        GameObject studio;

        public Camera Photographer { get; private set; }

        public static ColorPicker Build(RectTransform parent, GameSession session, GameObject figurePrefab, Vector2 position)
        {
            var c = new Vector2(0.5f, 0.5f);
            var root = UiFactory.Rect(parent, "ColorPicker", c, c, c, position, new Vector2(680f, 900f));
            var picker = root.gameObject.AddComponent<ColorPicker>();
            picker.session = session;
            picker.BuildStudio(figurePrefab);

            var picture = UiFactory.Rect(root, "Preview", c, c, c, new Vector2(0f, 150f), new Vector2(480f, 540f)).gameObject.AddComponent<RawImage>();
            picture.texture = picker.Photographer.targetTexture;
            picture.raycastTarget = false;
            picker.nameText = UiFactory.Label(root, "ColorName", "", 42, TextAnchor.MiddleCenter, Color.white, c, c, c, new Vector2(0f, -155f), new Vector2(680f, 60f));
            for (int i = 0; i < PlayerColors.Palette.Count; i++)
            {
                picker.AddSwatch(root, i);
            }
            UiFactory.Label(root, "SwapNote", "Pick a teammate's colour to swap with them.", 26, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.65f),
                c, c, c, new Vector2(0f, -425f), new Vector2(680f, 40f));
            return picker;
        }

        void AddSwatch(RectTransform root, int color)
        {
            var c = new Vector2(0.5f, 0.5f);
            var at = new Vector2((color % Columns - (Columns - 1) * 0.5f) * Spacing, -245f - color / Columns * Spacing);
            rings.Add(UiFactory.Image(UiFactory.Rect(root, "Ring", c, c, c, at, new Vector2(98f, 98f)), Color.white, UiFactory.Circle));
            var swatch = UiFactory.Button(root, PlayerColors.Palette[color].Name, "", 20, PlayerColors.Palette[color].ToUnity(), c, at, new Vector2(82f, 82f),
                () => Choose(color));
            swatch.GetComponent<Image>().sprite = UiFactory.Circle;
            swatch.GetComponent<Image>().type = Image.Type.Simple;
        }

        void BuildStudio(GameObject figurePrefab)
        {
            studio = new GameObject("Colour Picker Studio");
            studio.transform.position = Studio;
            figure = Instantiate(figurePrefab, studio.transform, false).GetComponent<MoverFigure>();
            figure.IgnorePause = true;

            Photographer = new GameObject("Camera").AddComponent<Camera>();
            Photographer.transform.SetParent(studio.transform, false);
            Photographer.transform.localPosition = new Vector3(0f, 1.15f, 4.4f);
            Photographer.transform.localRotation = Quaternion.Euler(4f, 180f, 0f);
            Photographer.fieldOfView = 25f;
            Photographer.farClipPlane = 8f;
            Photographer.clearFlags = CameraClearFlags.SolidColor;
            Photographer.backgroundColor = new Color(0.03f, 0.036f, 0.05f);
            Photographer.targetTexture = new RenderTexture(640, 720, 24) { antiAliasing = 4 };
            Photographer.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            AddLight(new Vector3(-1.6f, 2.6f, 2.4f), new Color(1f, 0.95f, 0.88f), 14f);
            AddLight(new Vector3(2f, 1.4f, -1.2f), new Color(0.5f, 0.65f, 1f), 9f);
        }

        void AddLight(Vector3 position, Color color, float intensity)
        {
            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(studio.transform, false);
            light.transform.localPosition = position;
            light.type = LightType.Point;
            light.range = 7f;
            light.color = color;
            light.intensity = intensity;
        }

        void OnEnable()
        {
            if (studio != null)
            {
                studio.SetActive(true);
                Refresh();
            }
        }

        void OnDisable()
        {
            if (studio != null)
            {
                studio.SetActive(false);
            }
        }

        void OnDestroy()
        {
            if (Photographer != null)
            {
                Photographer.targetTexture.Release();
            }
        }

        void Update()
        {
            figure.transform.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.unscaledTime * 0.7f) * 32f, 0f);
        }

        public void Choose(int color)
        {
            session.ChooseColor(color);
            Refresh();
        }

        void Refresh()
        {
            int chosen = session.Colors.Of(session.LocalPlayer.PlayerId);
            figure.SetColor(PlayerColors.Palette[chosen]);
            nameText.text = PlayerColors.Palette[chosen].Name;
            for (int i = 0; i < rings.Count; i++)
            {
                rings[i].enabled = i == chosen;
            }
        }
    }
}
