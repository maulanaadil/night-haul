using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace NightHaul.Game
{
    /// <summary>Small helpers for building the UI in code. Sizes are in canvas units, 1080 high.</summary>
    public static class UiFactory
    {
        static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

        public static RectTransform Rect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPosition, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>A box placed from one point of its parent, by the same point of its own.</summary>
        public static RectTransform Pinned(Transform parent, string name, Vector2 corner, Vector2 position, Vector2 size) =>
            Rect(parent, name, corner, corner, corner, position, size);

        public static RectTransform Stretch(Transform parent, string name) =>
            Rect(parent, name, Vector2.zero, Vector2.one, Middle, Vector2.zero, Vector2.zero);

        /// <summary>A full-screen area that keeps clear of notches and rounded corners.</summary>
        public static RectTransform SafeArea(Transform parent, string name)
        {
            var rt = Stretch(parent, name);
            rt.gameObject.AddComponent<SafeAreaFitter>();
            return rt;
        }

        public static Image Image(RectTransform rt, Color color, Sprite sprite = null, bool raycast = false)
        {
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.sprite = sprite;
            image.type = sprite != null && sprite.border != Vector4.zero ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            image.raycastTarget = raycast;
            return image;
        }

        /// <summary>Dark glass with a thin bone edge.</summary>
        public static Image Glass(RectTransform rt, Color color, bool raycast = false)
        {
            var image = Image(rt, color, UiTheme.Panel, raycast);
            Image(Stretch(rt, "Edge"), UiTheme.Edge, UiTheme.Frame);
            return image;
        }

        public static Image Icon(Transform parent, Icon icon, Color color, Vector2 anchor, Vector2 position, float size) =>
            Image(Rect(parent, icon.ToString(), anchor, anchor, Middle, position, new Vector2(size, size)), color, UiIcons.Get(icon));

        public static Text Label(Transform parent, string name, string text, int size, TextAnchor align, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 boxSize) =>
            Write(Rect(parent, name, anchorMin, anchorMax, pivot, position, boxSize), text, size, align, color, UiTheme.Body);

        public static Text Heading(Transform parent, string name, string text, int size, TextAnchor align, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 boxSize) =>
            Write(Rect(parent, name, anchorMin, anchorMax, pivot, position, boxSize), text, size, align, color, UiTheme.Heading);

        static Text Write(RectTransform rt, string text, int size, TextAnchor align, Color color, Font font)
        {
            var label = rt.gameObject.AddComponent<Text>();
            label.font = font;
            label.text = text;
            label.fontSize = size;
            label.alignment = align;
            label.color = color;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            var shadow = rt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            shadow.effectDistance = new Vector2(2f, -2f);
            return label;
        }

        /// <summary>A framed button with a centred word on it.</summary>
        public static Button Button(Transform parent, string name, string text, int fontSize, Color color,
            Vector2 anchor, Vector2 position, Vector2 size, UnityAction onClick)
        {
            var rt = Rect(parent, name, anchor, anchor, Middle, position, size);
            var button = Pressable(rt, Glass(rt, color, true), onClick);
            Heading(rt, "Label", text, fontSize, TextAnchor.MiddleCenter, UiTheme.Bone, Vector2.zero, Vector2.one, Middle, Vector2.zero, Vector2.zero);
            return button;
        }

        public static Button IconButton(Transform parent, string name, Icon icon, Vector2 anchor, Vector2 position, float size, UnityAction onClick)
        {
            var rt = Rect(parent, name, anchor, anchor, Middle, position, new Vector2(size, size));
            var button = Pressable(rt, Glass(rt, UiTheme.Glass, true), onClick);
            Icon(rt, icon, UiTheme.Bone, Middle, Vector2.zero, size * 0.56f);
            return button;
        }

        /// <summary>A line of the main menu: a big word with a small note under it, on a stroke that fades out to the right.</summary>
        public static Button MenuButton(Transform parent, string name, string text, string note, Color stroke, Vector2 position, Vector2 size, UnityAction onClick)
        {
            var corner = new Vector2(0f, 1f);
            var rt = Pinned(parent, name, corner, position, size);
            var button = Pressable(rt, Image(rt, stroke, UiTheme.Fade, true), onClick);
            Image(Rect(rt, "Mark", Vector2.zero, corner, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(7f, 0f)), UiTheme.Danger);
            Heading(rt, "Label", text, 62, TextAnchor.MiddleLeft, UiTheme.Bone, Vector2.zero, Vector2.one, Middle, new Vector2(20f, 16f), new Vector2(-40f, 0f));
            Label(rt, "Note", note, 26, TextAnchor.LowerLeft, UiTheme.Faded, Vector2.zero, Vector2.one, Middle, new Vector2(20f, 4f), new Vector2(-40f, -20f));
            return button;
        }

        static Button Pressable(RectTransform rt, Image image, UnityAction onClick)
        {
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            colors.disabledColor = Color.white;
            colors.fadeDuration = 0.06f;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            rt.gameObject.AddComponent<PressFeedback>();
            button.onClick.AddListener(onClick);
            return button;
        }

        /// <summary>Greys out a button that can't be used yet.</summary>
        public static void Disable(Button button)
        {
            button.interactable = false;
            button.gameObject.AddComponent<CanvasGroup>().alpha = 0.45f;
        }
    }
}
