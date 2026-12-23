using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NightHaul.Game
{
    /// <summary>
    /// Phone controls from the brief: left thumb moves (floating joystick, edge to run), right thumb looks,
    /// and buttons on the right for the context action, shove/throw, crouch and flashlight.
    /// </summary>
    public sealed class TouchControls : MonoBehaviour, IIntentSource
    {
        public const string PrefKey = "nighthaul.touchControls";
        static readonly Color ButtonColor = new Color(0.12f, 0.14f, 0.2f, 0.62f);
        static readonly Color ContextColor = new Color(0.2f, 0.45f, 0.35f, 0.75f);
        static readonly Color LeaveColor = new Color(0.15f, 0.6f, 0.3f, 0.9f);

        /// <summary>True while the touch layout is on screen (affects run-at-edge).</summary>
        public static bool IsTouchActive { get; private set; }

        /// <summary>Forces the touch layout on, e.g. for screenshots in the Editor.</summary>
        public static bool ForceVisible;

        public FloatingJoystick Joystick { get; private set; }
        public LookPad LookPad { get; private set; }
        public TouchButton Context { get; private set; }
        public TouchButton Action { get; private set; }
        public TouchButton Crouch { get; private set; }
        public TouchButton Flashlight { get; private set; }
        public TouchButton Leave { get; private set; }
        public TouchButton NextSpectate { get; private set; }

        RectTransform gameplayRoot;

        public static bool ShouldShowByDefault =>
            ForceVisible || Application.isMobilePlatform || Touchscreen.current != null || PlayerPrefs.GetInt(PrefKey, 0) == 1;

        public static TouchControls Build(RectTransform parent)
        {
            var root = UiFactory.Stretch(parent, "TouchControls");
            var controls = root.gameObject.AddComponent<TouchControls>();
            controls.gameplayRoot = root;

            var moveArea = UiFactory.Rect(root, "MoveArea", new Vector2(0f, 0f), new Vector2(0.42f, 0.82f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Image(moveArea, new Color(0f, 0f, 0f, 0f), null, true);
            var ring = UiFactory.Rect(moveArea, "Ring", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260f, 260f));
            UiFactory.Image(ring, new Color(1f, 1f, 1f, 0.25f), UiFactory.Circle);
            var knob = UiFactory.Rect(moveArea, "Knob", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120f, 120f));
            UiFactory.Image(knob, new Color(1f, 1f, 1f, 0.55f), UiFactory.Circle);
            controls.Joystick = moveArea.gameObject.AddComponent<FloatingJoystick>();
            controls.Joystick.Configure(ring, knob, 130f);
            UiFactory.Label(moveArea, "Hint", "MOVE\nPush to the edge to run", 26, TextAnchor.LowerCenter, new Color(1f, 1f, 1f, 0.35f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(500f, 80f));

            var lookArea = UiFactory.Rect(root, "LookArea", new Vector2(0.42f, 0f), new Vector2(1f, 0.82f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Image(lookArea, new Color(0f, 0f, 0f, 0f), null, true);
            controls.LookPad = lookArea.gameObject.AddComponent<LookPad>();

            var br = new Vector2(1f, 0f);
            controls.Context = RoundButton(root, "Context", "GRAB", 40, ContextColor, br, new Vector2(-180f, 200f), 250f);
            controls.Action = RoundButton(root, "Action", "SHOVE", 30, ButtonColor, br, new Vector2(-445f, 120f), 170f);
            controls.Crouch = RoundButton(root, "Crouch", "CROUCH", 24, ButtonColor, br, new Vector2(-450f, 320f), 140f);
            controls.Flashlight = RoundButton(root, "Flashlight", "LIGHT", 24, ButtonColor, br, new Vector2(-205f, 440f), 140f);
            controls.Leave = PillButton(root, "Leave", "LEAVE IN VAN", 34, LeaveColor, br, new Vector2(-330f, 590f), new Vector2(330f, 110f));
            controls.NextSpectate = PillButton(root, "NextSpectate", "NEXT VIEW", 34, ButtonColor, br, new Vector2(-220f, 120f), new Vector2(300f, 110f));
            controls.NextSpectate.gameObject.SetActive(false);
            return controls;
        }

        static TouchButton RoundButton(Transform parent, string name, string text, int fontSize, Color color, Vector2 anchor, Vector2 position, float size)
        {
            var rt = UiFactory.Rect(parent, name, anchor, anchor, new Vector2(0.5f, 0.5f), position, new Vector2(size, size));
            var image = UiFactory.Image(rt, color, UiFactory.Circle, true);
            var outline = rt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, 0.35f);
            outline.effectDistance = new Vector2(2f, -2f);
            var label = UiFactory.CenteredLabel(rt, text, fontSize, Color.white);
            var button = rt.gameObject.AddComponent<TouchButton>();
            button.Configure(image, label);
            return button;
        }

        static TouchButton PillButton(Transform parent, string name, string text, int fontSize, Color color, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rt = UiFactory.Rect(parent, name, anchor, anchor, new Vector2(0.5f, 0.5f), position, size);
            var image = UiFactory.Image(rt, color, UiFactory.Rounded, true);
            var label = UiFactory.CenteredLabel(rt, text, fontSize, Color.white);
            var button = rt.gameObject.AddComponent<TouchButton>();
            button.Configure(image, label);
            return button;
        }

        void OnEnable()
        {
            InputHub.Register(this);
            IsTouchActive = true;
        }

        void OnDisable()
        {
            InputHub.Unregister(this);
            IsTouchActive = false;
            Joystick?.Release();
            LookPad?.Release();
        }

        /// <summary>Switches between the alive layout and the spectator layout.</summary>
        public void SetSpectating(bool spectating)
        {
            Joystick.gameObject.SetActive(!spectating);
            LookPad.gameObject.SetActive(!spectating);
            Context.gameObject.SetActive(!spectating);
            Action.gameObject.SetActive(!spectating);
            Crouch.gameObject.SetActive(!spectating);
            Flashlight.gameObject.SetActive(!spectating);
            Leave.gameObject.SetActive(false);
            NextSpectate.gameObject.SetActive(spectating);
        }

        public void Collect(ref PlayerIntent intent)
        {
            intent.Move += Joystick.Value;
            intent.Run |= Joystick.AtEdge;
            intent.LookDegrees += LookPad.ConsumeDegrees();
            intent.Context |= Context.ConsumePress();
            intent.Action |= Action.ConsumePress();
            intent.Crouch |= Crouch.ConsumePress();
            intent.Flashlight |= Flashlight.ConsumePress();
            intent.Leave |= Leave.ConsumePress();
            intent.NextSpectate |= NextSpectate.ConsumePress();
        }
    }
}
