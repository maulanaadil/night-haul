using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace NightHaul.Game
{
    /// <summary>Keyboard and mouse controls for playing in the Editor or on a desktop.</summary>
    public sealed class KeyboardMouseInput : MonoBehaviour, IIntentSource
    {
        const float MouseDegreesPerPixel = 0.09f;

        public static bool CursorCaptured => Cursor.lockState == CursorLockMode.Locked;

        void OnEnable() => InputHub.Register(this);

        void OnDisable()
        {
            InputHub.Unregister(this);
            ReleaseCursor();
        }

        public static void ReleaseCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void Collect(ref PlayerIntent intent)
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard != null)
            {
                var move = Vector2.zero;
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) move.y += 1f;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) move.y -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) move.x += 1f;
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) move.x -= 1f;
                intent.Move += move;
                intent.Run |= keyboard.leftShiftKey.isPressed;
                intent.Crouch |= keyboard.cKey.wasPressedThisFrame || keyboard.leftCtrlKey.wasPressedThisFrame;
                intent.Context |= keyboard.eKey.wasPressedThisFrame;
                intent.Action |= keyboard.qKey.wasPressedThisFrame;
                intent.Flashlight |= keyboard.fKey.wasPressedThisFrame;
                intent.Leave |= keyboard.lKey.wasPressedThisFrame;
                intent.NextSpectate |= keyboard.tabKey.wasPressedThisFrame;
                if (keyboard.escapeKey.wasPressedThisFrame)
                {
                    ReleaseCursor();
                }
            }

            // Phone browsers report every tap as a mouse click too.
            bool clicksAreTaps = Application.platform == RuntimePlatform.WebGLPlayer && Application.isMobilePlatform;
            if (mouse == null || clicksAreTaps)
            {
                return;
            }
            if (!CursorCaptured)
            {
                bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                if (mouse.leftButton.wasPressedThisFrame && !overUi && GameSession.Current != null && GameSession.Current.WantsCursorCapture)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
                return;
            }
            intent.LookDegrees += mouse.delta.ReadValue() * (MouseDegreesPerPixel * InputHub.LookSensitivity);
            intent.Action |= mouse.leftButton.wasPressedThisFrame;
            intent.Context |= mouse.rightButton.wasPressedThisFrame;
        }
    }
}
