using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>
    /// Eases the flashlight up when it points into the distance and down at things close by, the way eyes adjust.
    /// It only goes so far: loot within a few steps is clear, and the far end of a room stays dark.
    /// The closer a ghost is, the more often it cuts out.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public sealed class FlashlightBeam : MonoBehaviour
    {
        const float NearLight = 0.66f;
        const float FarLight = 0.62f;
        const float NearDistance = 1f;
        const float FarDistance = 5f;
        const float Dimmest = 0.4f;
        const float Brightest = 9f;
        const float AdjustSpeed = 7f;
        const float Uneasy = 0.3f;
        const float Cut = 0.1f;

        // The bright middle of the beam. Checking its edges too keeps a pale thing just off centre from burning out.
        static readonly Vector2[] Probes = { Vector2.zero, new Vector2(10f, 0f), new Vector2(-10f, 0f), new Vector2(0f, 10f), new Vector2(0f, -10f) };

        Light beam;
        PlayerAgent owner;
        float steady;
        float falterUntil;
        float outUntil;
        float nextChange;
        bool cut;

        void Awake()
        {
            beam = GetComponent<Light>();
            steady = beam.intensity;
            owner = GetComponentInParent<PlayerAgent>();
        }

        void LateUpdate()
        {
            float distance = NearestInBeam();
            float light = Mathf.Lerp(NearLight, FarLight, Mathf.InverseLerp(NearDistance, FarDistance, distance));
            float target = Mathf.Clamp(distance * distance * light, Dimmest, Brightest);
            steady = Mathf.Lerp(steady, target, 1f - Mathf.Exp(-AdjustSpeed * Time.deltaTime));
            beam.intensity = steady * Share();
        }

        /// <summary>A bad contact: it cuts out again and again for a while.</summary>
        public void Falter(float seconds) => falterUntil = Time.time + seconds;

        /// <summary>Goes out completely for a moment.</summary>
        public void Drop(float seconds) => outUntil = Time.time + seconds;

        float Share()
        {
            if (Time.time < outUntil)
            {
                return 0f;
            }
            var session = GameSession.Current;
            float danger = GameSession.Haunted && session != null && session.Danger != null ? session.Danger.Level : 0f;
            bool faltering = Time.time < falterUntil;
            if (!faltering && danger < Uneasy)
            {
                cut = false;
                return 1f;
            }
            if (Time.time >= nextChange)
            {
                cut = !cut;
                // Never more than about three cuts a second: fast flashing can hurt people.
                nextChange = Time.time + (cut ? Random.Range(0.05f, 0.12f) : faltering ? Random.Range(0.28f, 0.5f) : Mathf.Lerp(2.6f, 0.7f, danger) * Random.Range(0.6f, 1.4f));
            }
            return cut ? Cut : 1f;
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
