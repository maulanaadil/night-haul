using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace NightHaul.Game
{
    /// <summary>Look sensitivity, volume, brightness and touch controls. Used by the main menu and the pause menu.</summary>
    public sealed class SettingsPanel : MonoBehaviour
    {
        const float RowHeight = 112f;
        const float RowGap = 18f;

        TouchControls touch;
        Text sensitivity, volume, brightness, touchState;

        public static SettingsPanel Build(RectTransform parent, TouchControls touch, Vector2 anchor, Vector2 position, float width)
        {
            var root = UiFactory.Rect(parent, "Settings", anchor, anchor, new Vector2(0.5f, 1f), position, new Vector2(width, RowHeight * 4f + RowGap * 3f));
            var panel = root.gameObject.AddComponent<SettingsPanel>();
            panel.touch = touch;
            panel.sensitivity = panel.Stepper(0, "Look sensitivity", () => ChangeSensitivity(-0.1f), () => ChangeSensitivity(0.1f));
            panel.volume = panel.Stepper(1, "Volume", () => ChangeVolume(-0.1f), () => ChangeVolume(0.1f));
            panel.brightness = panel.Stepper(2, "Brightness", () => GameSettings.Brightness--, () => GameSettings.Brightness++);
            var row = panel.Row(3, "Touch controls");
            var toggle = UiFactory.Button(row, "TouchToggle", "", 44, UiTheme.Blood, new Vector2(1f, 0.5f), new Vector2(-126f, 0f), new Vector2(220f, 88f), panel.ToggleTouch);
            panel.touchState = toggle.GetComponentInChildren<Text>();
            return panel;
        }

        RectTransform Row(int index, string title)
        {
            var row = UiFactory.Rect(transform, title, new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f),
                new Vector2(0f, -index * (RowHeight + RowGap)), new Vector2(0f, RowHeight));
            UiFactory.Glass(row, UiTheme.Glass);
            UiFactory.Label(row, "Title", title, 34, TextAnchor.MiddleLeft, UiTheme.Bone, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(-340f, 0f));
            return row;
        }

        Text Stepper(int index, string title, UnityAction less, UnityAction more)
        {
            var row = Row(index, title);
            var right = new Vector2(1f, 0.5f);
            var value = UiFactory.Heading(row, "Value", "", 46, TextAnchor.MiddleCenter, UiTheme.Gold, right, right, new Vector2(0.5f, 0.5f), new Vector2(-168f, 0f), new Vector2(130f, 80f));
            UiFactory.Button(row, "Less", "-", 60, UiTheme.Blood, right, new Vector2(-276f, 0f), new Vector2(88f, 88f), less);
            UiFactory.Button(row, "More", "+", 60, UiTheme.Blood, right, new Vector2(-60f, 0f), new Vector2(88f, 88f), more);
            return value;
        }

        static void ChangeSensitivity(float by) => InputHub.LookSensitivity = Mathf.Round((InputHub.LookSensitivity + by) * 10f) / 10f;

        static void ChangeVolume(float by) => GameSettings.Volume = Mathf.Round((GameSettings.Volume + by) * 10f) / 10f;

        void ToggleTouch()
        {
            bool on = !touch.gameObject.activeSelf;
            touch.gameObject.SetActive(on);
            PlayerPrefs.SetInt(TouchControls.PrefKey, on ? 1 : 0);
        }

        void Update()
        {
            sensitivity.text = $"{InputHub.LookSensitivity:0.0}";
            volume.text = $"{GameSettings.Volume * 100f:0}";
            brightness.text = GameSettings.Brightness.ToString("+0;-0;0");
            touchState.text = touch.gameObject.activeSelf ? "ON" : "OFF";
        }
    }
}
