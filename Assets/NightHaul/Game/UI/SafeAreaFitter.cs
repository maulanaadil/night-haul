using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>Keeps this area inside the part of the screen that notches and rounded corners leave free.</summary>
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        Rect applied;

        void OnEnable() => Fit();

        void Update() => Fit();

        void Fit()
        {
            var area = Screen.safeArea;
            if (area == applied || Screen.width <= 0 || Screen.height <= 0)
            {
                return;
            }
            applied = area;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            rt.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
        }
    }
}
