using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>Pause: change colour or settings, carry on, start over or leave.</summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        ColorPicker picker;
        RectTransform pickerPlace;

        public static PauseMenu Build(RectTransform parent, GameSession session, TouchControls touch, ColorPicker picker)
        {
            var root = UiFactory.Stretch(parent, "Pause");
            UiFactory.Image(root, new Color(UiTheme.Night.r, UiTheme.Night.g, UiTheme.Night.b, 0.93f), null, true);
            UiFactory.Image(UiFactory.Stretch(root, "Vignette"), new Color(0f, 0f, 0f, 0.7f), UiTheme.Vignette);
            var menu = root.gameObject.AddComponent<PauseMenu>();
            menu.picker = picker;
            var safe = UiFactory.SafeArea(root, "SafeArea");

            var left = new Vector2(0.27f, 0.5f);
            var right = new Vector2(0.73f, 1f);
            var middle = new Vector2(0.5f, 0.5f);
            menu.pickerPlace = UiFactory.Rect(safe, "Picker", left, left, middle, Vector2.zero, new Vector2(ColorPicker.Width, ColorPicker.Height));
            UiFactory.Heading(safe, "Title", "Paused", 110, TextAnchor.MiddleCenter, UiTheme.Bone, right, right, middle, new Vector2(0f, -120f), new Vector2(660f, 130f));
            SettingsPanel.Build(safe, touch, right, new Vector2(0f, -218f), 660f);
            UiFactory.Button(safe, "Resume", "Resume", 56, UiTheme.Blood, right, new Vector2(0f, -696f), new Vector2(660f, 120f), () => session.SetPaused(false));
            UiFactory.Button(safe, "Restart", "Start over", 46, UiTheme.Glass, right, new Vector2(-170f, -832f), new Vector2(320f, 110f), session.PlayAgain);
            UiFactory.Button(safe, "MainMenu", "Main menu", 46, UiTheme.Glass, right, new Vector2(170f, -832f), new Vector2(320f, 110f), session.ReturnToMenu);
            root.gameObject.SetActive(false);
            return menu;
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
