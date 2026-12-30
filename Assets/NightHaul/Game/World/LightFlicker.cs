using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>An old lamp that flickers now and then, and nearly dies while a ghost is close to it. Its bulb glows as bright as it shines.</summary>
    [RequireComponent(typeof(Light))]
    public sealed class LightFlicker : MonoBehaviour
    {
        const float FeelsGhost = 6.5f;

        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        static float failUntil;

        [SerializeField] float baseIntensity = 1.5f;
        [SerializeField] float flickerChance = 0.08f;
        [SerializeField] Renderer bulb;

        Light lamp;
        Material filament;
        Color glow;
        float nextChange;

        public Renderer Bulb => bulb;

        /// <summary>True while a ghost disturbs this lamp.</summary>
        public bool IsDisturbed { get; private set; }

        public void Configure(float intensity, float chance, Renderer glass)
        {
            baseIntensity = intensity;
            flickerChance = chance;
            bulb = glass;
        }

        /// <summary>Every lamp in the house goes out for a while.</summary>
        public static void Fail(float seconds) => failUntil = Mathf.Max(failUntil, Time.time + seconds);

        void Awake()
        {
            // The clock starts again with each play in the editor, so an old value could keep the lamps out.
            failUntil = 0f;
            lamp = GetComponent<Light>();
            if (bulb != null)
            {
                filament = bulb.material;
                glow = filament.GetColor(Emission);
            }
        }

        void OnDestroy() => Destroy(filament);

        void Update()
        {
            if (Time.time < failUntil)
            {
                Shine(0f);
                nextChange = 0f;
                return;
            }
            if (Time.time < nextChange)
            {
                return;
            }
            IsDisturbed = GhostNearby();
            if (IsDisturbed)
            {
                // Mostly out, with a weak surge now and then. Slow enough not to strobe.
                Shine(Random.value < 0.3f ? Random.Range(0.4f, 0.8f) : Random.Range(0f, 0.12f));
                nextChange = Time.time + Random.Range(0.18f, 0.6f);
                return;
            }
            bool flicker = Random.value < flickerChance;
            Shine(flicker ? Random.Range(0.05f, 0.5f) : Random.Range(0.9f, 1.05f));
            nextChange = Time.time + (flicker ? Random.Range(0.04f, 0.12f) : Random.Range(0.15f, 0.6f));
        }

        void Shine(float share)
        {
            lamp.intensity = baseIntensity * share;
            if (filament != null)
            {
                filament.SetColor(Emission, glow * Mathf.Max(share, 0.02f));
            }
        }

        bool GhostNearby()
        {
            var session = GameSession.Current;
            if (session == null)
            {
                return false;
            }
            foreach (var ghost in session.Ghosts)
            {
                var apart = ghost.transform.position + Vector3.up * 1.5f - transform.position;
                apart.y *= 2.5f;
                if (apart.sqrMagnitude < FeelsGhost * FeelsGhost)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
