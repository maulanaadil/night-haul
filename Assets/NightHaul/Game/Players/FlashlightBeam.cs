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
        const float NearLight = 0.66f;
        const float FarLight = 1.65f;
        const float NearDistance = 1f;
        const float FarDistance = 5f;
        const float Dimmest = 0.4f;
        const float Brightest = 20f;
        const float AdjustSpeed = 7f;

        // The bright middle of the beam. Checking its edges too keeps a pale thing just off centre from burning out.
        static readonly Vector2[] Probes = { Vector2.zero, new Vector2(10f, 0f), new Vector2(-10f, 0f), new Vector2(0f, 10f), new Vector2(0f, -10f) };

        Light beam;
        PlayerAgent owner;

        void Awake()
        {
            beam = GetComponent<Light>();
            owner = GetComponentInParent<PlayerAgent>();
        }

        void LateUpdate()
        {
            float distance = NearestInBeam();
            float light = Mathf.Lerp(NearLight, FarLight, Mathf.InverseLerp(NearDistance, FarDistance, distance));
            float target = Mathf.Clamp(distance * distance * light, Dimmest, Brightest);
            beam.intensity = Mathf.Lerp(beam.intensity, target, 1f - Mathf.Exp(-AdjustSpeed * Time.deltaTime));
        }

        float NearestInBeam()
        {
            int solid = GameLayers.SightBlockers | (1 << GameLayers.Player);
            if (!owner.Carrier.HasItem)
            {
                // The carried item is lit by the hands' own light, so it must not dim the room.
                solid |= 1 << GameLayers.Item;
            }
            float nearest = beam.range;
            foreach (var probe in Probes)
            {
                var direction = transform.rotation * Quaternion.Euler(probe.y, probe.x, 0f) * Vector3.forward;
                if (Physics.Raycast(transform.position, direction, out var hit, nearest, solid, QueryTriggerInteraction.Ignore))
                {
                    nearest = hit.distance;
                }
            }
            return nearest;
        }
    }
}
