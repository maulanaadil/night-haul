using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>Something that hangs from the ceiling and never quite stops: a fan that still creeps round, a chandelier that sways.</summary>
    public sealed class Restless : MonoBehaviour
    {
        [SerializeField] float turnPerSecond;
        [SerializeField] float sway;
        [SerializeField] float period = 4f;

        Quaternion rest;

        public void Turn(float degreesPerSecond) => turnPerSecond = degreesPerSecond;

        public void Sway(float degrees, float seconds)
        {
            sway = degrees;
            period = seconds;
        }

        void Awake() => rest = transform.localRotation;

        void Update()
        {
            float time = Time.time;
            float swing = time * Mathf.PI * 2f / period;
            // Two slightly different speeds, so it traces a slow loop instead of ticking like a pendulum.
            var lean = Quaternion.Euler(Mathf.Sin(swing) * sway, 0f, Mathf.Sin(swing * 0.83f) * sway * 0.7f);
            transform.localRotation = lean * Quaternion.Euler(0f, time * turnPerSecond, 0f) * rest;
        }
    }
}
