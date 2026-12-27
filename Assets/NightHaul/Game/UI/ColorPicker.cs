using System.Collections.Generic;
using NightHaul.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace NightHaul.Game
{
    /// <summary>Colour swatches with a live picture of the player's figure, shared by the main menu and the pause menu.</summary>
    public sealed class ColorPicker : MonoBehaviour
    {
        public const float Width = 680f;
        public const float Height = 800f;

        const int Columns = 6;
        const float Spacing = 104f;

        // The figure being photographed stands far below the level, out of every other camera's reach.
        static readonly Vector3 Studio = new Vector3(0f, -80f, 0f);

        readonly List<Image> rings = new List<Image>();
        GameSession session;
        MoverFigure figure;
        Text nameText;
        Text swapNote;
        GameObject studio;

        public Camera Photographer { get; private set; }

        public static ColorPicker Build(RectTransform parent, GameSession session, GameObject figurePrefab)
        {
            var c = new Vector2(0.5f, 0.5f);
            var root = UiFactory.Rect(parent, "ColorPicker", c, c, c, Vector2.zero, new Vector2(Width, Height));
            var picker = root.gameObject.AddComponent<ColorPicker>();
            picker.session = session;
            picker.BuildStudio(figurePrefab);

            var picture = UiFactory.Rect(root, "Preview", c, c, c, new Vector2(0f, 168f), new Vector2(412f, 464f)).gameObject.AddComponent<RawImage>();
            picture.texture = picker.Photographer.targetTexture;
            picture.raycastTarget = false;
            UiFactory.Image(UiFactory.Stretch(picture.transform, "Edge"), UiTheme.Edge, UiTheme.Frame);
            picker.nameText = UiFactory.Heading(root, "ColorName", "", 50, TextAnchor.MiddleCenter, UiTheme.Bone, c, c, c, new Vector2(0f, -100f), new Vector2(Width, 60f));
            for (int i = 0; i < PlayerColors.Palette.Count; i++)
            {
                picker.AddSwatch(root, i);
            }
            picker.swapNote = UiFactory.Label(root, "SwapNote", "Pick a teammate's colour to swap with them.", 26, TextAnchor.MiddleCenter, UiTheme.Faded,
                c, c, c, new Vector2(0f, -376f), new Vector2(Width, 40f));
            picker.studio.SetActive(false);
            return picker;
        }

        /// <summary>There is one picker; whichever screen is open borrows it.</summary>
        public void PlaceIn(RectTransform place)
        {
            transform.SetParent(place, false);
            Refresh();
        }

        void AddSwatch(RectTransform root, int color)
        {
            var c = new Vector2(0.5f, 0.5f);
            var at = new Vector2((color % Columns - (Columns - 1) * 0.5f) * Spacing, -190f - color / Columns * Spacing);
            rings.Add(UiFactory.Image(UiFactory.Rect(root, "Ring", c, c, c, at, new Vector2(98f, 98f)), UiTheme.Bone, UiTheme.Circle));
            var swatch = UiFactory.Button(root, PlayerColors.Palette[color].Name, "", 20, PlayerColors.Palette[color].ToUnity(), c, at, new Vector2(82f, 82f),
                () => Choose(color));
            swatch.GetComponent<Image>().sprite = UiTheme.Circle;
            swatch.GetComponent<Image>().type = Image.Type.Simple;
            swatch.transform.Find("Edge").gameObject.SetActive(false);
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
            swapNote.enabled = session.Round.Players.Count > 1;
            nameText.text = PlayerColors.Palette[chosen].Name;
            for (int i = 0; i < rings.Count; i++)
            {
                rings[i].enabled = i == chosen;
            }
        }
    }
}
