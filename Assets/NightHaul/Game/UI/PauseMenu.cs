using UnityEngine;
using UnityEngine.UI;

namespace NightHaul.Game
{
    /// <summary>Pause: change colour or settings, carry on, start over or leave.</summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        const float Backdrop = 0.93f;
        const float PreviewSeconds = 2f;

        ColorPicker picker;
        Image backdrop, vignette;
        float previewUntil;
        RectTransform pickerPlace;

        public static PauseMenu Build(RectTransform parent, GameSession session, TouchControls touch, ColorPicker picker)
        {
            var root = UiFactory.Stretch(parent, "Pause");
            var menu = root.gameObject.AddComponent<PauseMenu>();
            menu.backdrop = UiFactory.Image(root, new Color(UiTheme.Night.r, UiTheme.Night.g, UiTheme.Night.b, Backdrop), null, true);
            menu.vignette = UiFactory.Image(UiFactory.Stretch(root, "Vignette"), new Color(0f, 0f, 0f, 0.7f), UiTheme.Vignette);
            menu.picker = picker;
            var safe = UiFactory.SafeArea(root, "SafeArea");

            var left = new Vector2(0.27f, 0.5f);
            var right = new Vector2(0.73f, 1f);
            var middle = new Vector2(0.5f, 0.5f);
            menu.pickerPlace = UiFactory.Rect(safe, "Picker", left, left, middle, Vector2.zero, new Vector2(ColorPicker.Width, ColorPicker.Height));
            UiFactory.Heading(safe, "Title", "Paused", 110, TextAnchor.MiddleCenter, UiTheme.Bone, right, right, middle, new Vector2(0f, -92f), new Vector2(660f, 130f));
            SettingsPanel.Build(safe, touch, right, new Vector2(0f, -178f), 660f);
            UiFactory.Button(safe, "Resume", "Resume", 56, UiTheme.Blood, right, new Vector2(0f, -780f), new Vector2(660f, 120f), () => session.SetPaused(false));
            UiFactory.Button(safe, "Restart", "Start over", 46, UiTheme.Glass, right, new Vector2(-170f, -914f), new Vector2(320f, 110f), session.PlayAgain);
            UiFactory.Button(safe, "MainMenu", "Main menu", 46, UiTheme.Glass, right, new Vector2(170f, -914f), new Vector2(320f, 110f), session.ReturnToMenu);
            root.gameObject.SetActive(false);
            return menu;
        }

        void OnEnable()
        {
            previewUntil = 0f;
            GameSettings.BrightnessChanged += Preview;
        }

        void OnDisable() => GameSettings.BrightnessChanged -= Preview;

        /// <summary>Lets the house show through for a moment, so the player sees what the brightness does.</summary>
        void Preview() => previewUntil = Time.unscaledTime + PreviewSeconds;

        void Update()
        {
            bool previewing = Time.unscaledTime < previewUntil;
            backdrop.color = new Color(UiTheme.Night.r, UiTheme.Night.g, UiTheme.Night.b, previewing ? 0f : Backdrop);
            vignette.enabled = !previewing;
        }

        public void Show(bool on)
        {
            if (on == gameObject.activeSelf)
            {
                return;
            }
            if (on)
            {
                picker.PlaceIn(pickerPlace);
            }
            gameObject.SetActive(on);
        }
    }
}
