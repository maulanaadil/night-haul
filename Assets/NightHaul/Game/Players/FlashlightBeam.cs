using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>
    /// Eases the flashlight up when it points into the distance and down at things close by, the way eyes adjust.
    /// Without it, loot at arm's length burns out while the far end of the hall stays black.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public sealed class FlashlightBeam : MonoBehaviour
    {
        const float LightPerSquareMetre = 1.25f;
        const float Dimmest = 1.4f;
        const float Brightest = 20f;
        const float AdjustSpeed = 7f;

        Light beam;

        void Awake() => beam = GetComponent<Light>();

        void LateUpdate()
        {
            const int solid = GameLayers.SightBlockers | (1 << GameLayers.Item) | (1 << GameLayers.Player);
            float distance = Physics.Raycast(transform.position, transform.forward, out var hit, beam.range, solid, QueryTriggerInteraction.Ignore)
                ? hit.distance
                : beam.range;
            float target = Mathf.Clamp(distance * distance * LightPerSquareMetre, Dimmest, Brightest);
            beam.intensity = Mathf.Lerp(beam.intensity, target, 1f - Mathf.Exp(-AdjustSpeed * Time.deltaTime));
        }
    }
}
