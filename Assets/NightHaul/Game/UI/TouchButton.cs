using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NightHaul.Game
{
    /// <summary>A round on-screen button that reports a press on the frame the finger lands.</summary>
    public sealed class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        Image background;
        Text label;
        Color baseColor;
        bool pressed;
        bool held;
        bool interactable = true;
        bool toggledOn;

        public Text Label => label;

        public void Configure(Image image, Text text)
        {
            background = image;
            label = text;
            baseColor = image.color;
        }

        public void SetLabel(string text)
        {
            if (label.text != text)
            {
                label.text = text;
            }
        }

        public void SetInteractable(bool on)
        {
            interactable = on;
            Refresh();
        }

        public void SetToggled(bool on)
        {
            toggledOn = on;
            Refresh();
        }

        public void OnPointerDown(PointerEventData e)
        {
            held = true;
            if (interactable)
            {
                pressed = true;
            }
            Refresh();
        }

        public void OnPointerUp(PointerEventData e)
        {
            held = false;
            Refresh();
        }

        /// <summary>True once per press.</summary>
        public bool ConsumePress()
        {
            bool was = pressed;
            pressed = false;
            return was;
        }

        void Refresh()
        {
            var c = baseColor;
            if (toggledOn)
            {
                c = Color.Lerp(c, new Color(1f, 0.85f, 0.4f, c.a), 0.6f);
            }
            if (held)
            {
                c = Color.Lerp(c, Color.white, 0.35f);
            }
            if (!interactable)
            {
                c.a *= 0.35f;
            }
            background.color = c;
            label.color = interactable ? Color.white : new Color(1f, 1f, 1f, 0.45f);
        }
    }
}
