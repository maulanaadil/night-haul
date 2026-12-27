using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>Input driven from code: used by tests and the screenshot tour.</summary>
    public sealed class ScriptedInput : MonoBehaviour, IIntentSource
    {
        public Vector2 HeldMove;
        public bool HeldRun;
        PlayerIntent pending;

        void OnEnable() => InputHub.Register(this);

        void OnDisable() => InputHub.Unregister(this);

        public void PressContext() => pending.Context = true;

        public void PressAction() => pending.Action = true;

        public void PressLeave() => pending.Leave = true;

        public void PressCrouch() => pending.Crouch = true;

        public void PressFlashlight() => pending.Flashlight = true;

        public void PressNextSpectate() => pending.NextSpectate = true;

        public void Look(Vector2 degrees) => pending.LookDegrees += degrees;

        public void Collect(ref PlayerIntent intent)
        {
            pending.Move += HeldMove;
            pending.Run |= HeldRun;
            intent.Merge(pending);
            pending = default;
        }
    }
}
