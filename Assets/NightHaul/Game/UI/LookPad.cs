using UnityEngine;
using UnityEngine.EventSystems;

namespace NightHaul.Game
{
    /// <summary>Right-thumb drag area for looking around.</summary>
    public sealed class LookPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        /// <summary>Degrees turned for a drag across the full screen height at sensitivity 1.</summary>
        const float DegreesPerScreenHeight = 170f;

        int pointerId = int.MinValue;
        Vector2 accumulated;

        public bool IsHeld => pointerId != int.MinValue;

        public void OnPointerDown(PointerEventData e)
        {
            if (!IsHeld)
            {
                pointerId = e.pointerId;
            }
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId == pointerId)
            {
                accumulated += e.delta;
            }
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId == pointerId)
            {
                pointerId = int.MinValue;
            }
        }

        public void Release() => pointerId = int.MinValue;

        public Vector2 ConsumeDegrees()
        {
            float scale = DegreesPerScreenHeight / Mathf.Max(1f, Screen.height) * InputHub.LookSensitivity;
            var degrees = accumulated * scale;
            accumulated = Vector2.zero;
            return degrees;
        }
    }
}
