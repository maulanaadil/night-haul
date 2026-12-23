using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>Makes an old lamp flicker now and then.</summary>
    [RequireComponent(typeof(Light))]
    public sealed class LightFlicker : MonoBehaviour
    {
        [SerializeField] float baseIntensity = 1.5f;
        [SerializeField] float flickerChance = 0.08f;

        Light lamp;
        float nextChange;

        public void Configure(float intensity, float chance)
        {
            baseIntensity = intensity;
            flickerChance = chance;
        }

        void Awake() => lamp = GetComponent<Light>();

        void Update()
        {
            if (Time.time < nextChange)
            {
                return;
            }
            bool flicker = Random.value < flickerChance;
            lamp.intensity = flicker ? baseIntensity * Random.Range(0.05f, 0.5f) : baseIntensity * Random.Range(0.9f, 1.05f);
            nextChange = Time.time + (flicker ? Random.Range(0.04f, 0.12f) : Random.Range(0.15f, 0.6f));
        }
    }
}
