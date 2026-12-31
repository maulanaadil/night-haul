using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>Jumps to another patch of snow many times a second. Costs one material property, and no light. It hisses, and now and then it surges.</summary>
    [RequireComponent(typeof(Renderer))]
    public sealed class TvStatic : MonoBehaviour
    {
        const float JumpsPerSecond = 18f;

        const float Quiet = 0.07f;
        const float Loud = 0.3f;

        static readonly int Snow = Shader.PropertyToID("_BaseMap_ST");
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        Material screen;
        AudioSource hiss;
        Color glow;
        float nextJump;
        float nextSurge;
        float surgeUntil;

        void Awake()
        {
            screen = GetComponent<Renderer>().material;
            glow = screen.GetColor(Emission);
            hiss = gameObject.AddComponent<AudioSource>();
            hiss.clip = SoundBank.Hiss;
            hiss.loop = true;
            hiss.spatialBlend = 1f;
            hiss.minDistance = 0.8f;
            hiss.maxDistance = 6f;
            hiss.rolloffMode = AudioRolloffMode.Linear;
            hiss.volume = Quiet;
            hiss.Play();
            nextSurge = Time.time + Random.Range(9f, 24f);
        }

        void OnDestroy() => Destroy(screen);

        void Update()
        {
            if (Time.time < nextJump)
            {
                return;
            }
            nextJump = Time.time + 1f / JumpsPerSecond;
            screen.SetVector(Snow, new Vector4(1f, 1f, Random.value, Random.value));
            if (Time.time >= nextSurge)
            {
                surgeUntil = Time.time + Random.Range(0.3f, 0.9f);
                nextSurge = surgeUntil + Random.Range(10f, 28f);
            }
            bool surges = Time.time < surgeUntil;
            hiss.volume = surges ? Loud : Quiet;
            screen.SetColor(Emission, glow * (surges ? 1.7f : Random.Range(0.85f, 1.05f)));
        }
    }
}
