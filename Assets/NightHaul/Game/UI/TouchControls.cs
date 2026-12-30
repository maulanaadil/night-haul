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
        static readonly Color ButtonColor = new Color(0.03f, 0.032f, 0.045f, 0.62f);
        static readonly Color ContextColor = new Color(0.45f, 0.04f, 0.045f, 0.82f);
        static readonly Color LeaveColor = new Color(0.07f, 0.36f, 0.18f, 0.95f);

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

        Text hint;

        // In a browser a touchscreen is always reported, even on a computer without one.
        static bool HasTouchscreen => Touchscreen.current != null && Application.platform != RuntimePlatform.WebGLPlayer;

        public static bool ShouldShowByDefault =>
            ForceVisible || Application.isMobilePlatform || HasTouchscreen || PlayerPrefs.GetInt(PrefKey, 0) == 1;

        public static TouchControls Build(RectTransform parent)
        {
            var root = UiFactory.Stretch(parent, "TouchControls");
            var controls = root.gameObject.AddComponent<TouchControls>();

            var moveArea = UiFactory.Rect(root, "MoveArea", new Vector2(0f, 0f), new Vector2(0.42f, 0.82f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Image(moveArea, new Color(0f, 0f, 0f, 0f), null, true);
            var ring = UiFactory.Rect(moveArea, "Ring", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260f, 260f));
            UiFactory.Image(ring, UiTheme.Faded, UiTheme.Ring);
            var knob = UiFactory.Rect(moveArea, "Knob", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120f, 120f));
            UiFactory.Image(knob, UiTheme.Faded, UiTheme.Circle);
            controls.Joystick = moveArea.gameObject.AddComponent<FloatingJoystick>();
            controls.Joystick.Configure(ring, knob, 130f);
            controls.hint = UiFactory.Label(moveArea, "Hint", "Move here. Push to the edge to run.", 26, TextAnchor.LowerCenter, new Color(0.93f, 0.89f, 0.8f, 0.45f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(500f, 80f));

            var lookArea = UiFactory.Rect(root, "LookArea", new Vector2(0.42f, 0f), new Vector2(1f, 0.82f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Image(lookArea, new Color(0f, 0f, 0f, 0f), null, true);
            controls.LookPad = lookArea.gameObject.AddComponent<LookPad>();

            var br = new Vector2(1f, 0f);
            controls.Context = RoundButton(root, "Context", "GRAB", Icon.Hand, 32, ContextColor, br, new Vector2(-180f, 200f), 250f);
            controls.Action = RoundButton(root, "Action", "SHOVE", Icon.Shove, 25, ButtonColor, br, new Vector2(-445f, 124f), 180f);
            controls.Crouch = RoundButton(root, "Crouch", "CROUCH", Icon.Crouch, 22, ButtonColor, br, new Vector2(-440f, 330f), 160f);
            controls.Flashlight = RoundButton(root, "Flashlight", "LIGHT", Icon.Flashlight, 22, ButtonColor, br, new Vector2(-205f, 440f), 160f);
            controls.Leave = PillButton(root, "Leave", "LEAVE IN VAN", Icon.Van, LeaveColor, br, new Vector2(-270f, 610f), new Vector2(430f, 116f));
            controls.NextSpectate = PillButton(root, "NextSpectate", "NEXT VIEW", Icon.Eye, ButtonColor, br, new Vector2(-240f, 120f), new Vector2(370f, 116f));
            controls.NextSpectate.gameObject.SetActive(false);
            return controls;
        }

        static TouchButton RoundButton(Transform parent, string name, string text, Icon icon, int fontSize, Color color, Vector2 anchor, Vector2 position, float size)
        {
            var c = new Vector2(0.5f, 0.5f);
            var rt = UiFactory.Rect(parent, name, anchor, anchor, c, position, new Vector2(size, size));
            var image = UiFactory.Image(rt, color, UiTheme.Circle, true);
            var ring = UiFactory.Image(UiFactory.Stretch(rt, "Ring"), UiTheme.Edge, UiTheme.Ring);
            var picture = UiFactory.Icon(rt, icon, UiTheme.Bone, c, new Vector2(0f, size * 0.11f), size * 0.46f);
            var label = UiFactory.Label(rt, "Label", text, fontSize, TextAnchor.MiddleCenter, UiTheme.Bone, c, c, c, new Vector2(0f, -size * 0.255f), new Vector2(size, 40f));
            var button = rt.gameObject.AddComponent<TouchButton>();
            button.Configure(image, ring, picture, label);
            return button;
        }

        static TouchButton PillButton(Transform parent, string name, string text, Icon icon, Color color, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var c = new Vector2(0.5f, 0.5f);
            var rt = UiFactory.Rect(parent, name, anchor, anchor, c, position, size);
            var image = UiFactory.Glass(rt, color, true);
            var picture = UiFactory.Icon(rt, icon, UiTheme.Bone, new Vector2(0f, 0.5f), new Vector2(70f, 0f), 76f);
            var label = UiFactory.Label(rt, "Label", text, 34, TextAnchor.MiddleCenter, UiTheme.Bone, Vector2.zero, Vector2.one, c, new Vector2(48f, 0f), new Vector2(-110f, 0f));
            var button = rt.gameObject.AddComponent<TouchButton>();
            button.Configure(image, null, picture, label);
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

        // Once a thumb has found the joystick, the hint has done its job.
        void Update() => hint.enabled &= !Joystick.IsHeld;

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
