using UnityEngine;
using UnityEngine.EventSystems;

namespace NightHaul.Game
{
    /// <summary>Left-thumb joystick that appears where the thumb lands. Pushing to the edge runs.</summary>
    public sealed class FloatingJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public const float RunThreshold = 0.92f;

        RectTransform area;
        RectTransform ring;
        RectTransform knob;
        float radius;
        int pointerId = int.MinValue;
        Vector2 origin;

        public Vector2 Value { get; private set; }
        public bool IsHeld => pointerId != int.MinValue;
        public bool AtEdge => Value.magnitude >= RunThreshold;

        public void Configure(RectTransform ringRect, RectTransform knobRect, float radiusPixels)
        {
            area = (RectTransform)transform;
            ring = ringRect;
            knob = knobRect;
            radius = radiusPixels;
            SetVisible(false);
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (IsHeld)
            {
                return;
            }
            pointerId = e.pointerId;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out origin);
            ring.anchoredPosition = origin;
            knob.anchoredPosition = origin;
            SetVisible(true);
            UpdateValue(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId == pointerId)
            {
                UpdateValue(e);
            }
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != pointerId)
            {
                return;
            }
            pointerId = int.MinValue;
            Value = Vector2.zero;
            SetVisible(false);
        }

        public void Release()
        {
            pointerId = int.MinValue;
            Value = Vector2.zero;
            SetVisible(false);
        }

        void UpdateValue(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out var local);
            var offset = Vector2.ClampMagnitude(local - origin, radius);
            knob.anchoredPosition = origin + offset;
            Value = offset / radius;
            ring.GetComponent<UnityEngine.UI.Image>().color = AtEdge ? new Color(1f, 0.7f, 0.3f, 0.5f) : new Color(1f, 1f, 1f, 0.25f);
        }

        void SetVisible(bool visible)
        {
            ring.gameObject.SetActive(visible);
            knob.gameObject.SetActive(visible);
        }
    }
}
