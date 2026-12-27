using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NightHaul.Game
{
    /// <summary>A round on-screen button that reports a press on the frame the finger lands.</summary>
    public sealed class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        Image background;
        Image ring;
        Image picture;
        Text label;
        Color baseColor;
        bool pressed;
        bool held;
        bool interactable = true;
        bool toggledOn;

        public Text Label => label;

        public void Configure(Image image, Image outline, Image icon, Text text)
        {
            background = image;
            ring = outline;
            picture = icon;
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

        public void SetIcon(Icon icon) => picture.sprite = UiIcons.Get(icon);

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

        void Update()
        {
            float goal = held && interactable ? 0.93f : 1f;
            float scale = Mathf.Lerp(transform.localScale.x, goal, 1f - Mathf.Exp(-28f * Time.unscaledDeltaTime));
            transform.localScale = new Vector3(scale, scale, 1f);
        }

        void Refresh()
        {
            var c = baseColor;
            if (toggledOn)
            {
                c = Color.Lerp(c, new Color(UiTheme.Gold.r, UiTheme.Gold.g, UiTheme.Gold.b, c.a), 0.32f);
            }
            if (held)
            {
                c = Color.Lerp(c, UiTheme.Bone, 0.3f);
            }
            if (!interactable)
            {
                c.a *= 0.35f;
            }
            background.color = c;
            var ink = toggledOn ? UiTheme.Gold : UiTheme.Bone;
            ink.a = interactable ? 1f : 0.4f;
            label.color = ink;
            picture.color = ink;
            if (ring != null)
            {
                ring.color = toggledOn ? UiTheme.Gold : UiTheme.Edge;
            }
        }
    }
}
