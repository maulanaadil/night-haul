using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>Placeholder sounds synthesised at startup. No audio files are shipped.</summary>
    public static class SoundBank
    {
        const int Rate = 22050;

        static AudioClip footstep, thud, chime, whoosh, scream, death, hum, ambience, grab, hurt, spawn;

        public static AudioClip Footstep => footstep ??= Make("footstep", 0.12f, (t, r) => Noise(r) * Decay(t, 30f) * 0.5f);
        public static AudioClip Thud => thud ??= Make("thud", 0.3f, (t, r) => (Mathf.Sin(t * 2f * Mathf.PI * 70f) * 0.8f + Noise(r) * 0.4f) * Decay(t, 14f));
        public static AudioClip Chime => chime ??= Make("chime", 0.7f, (t, r) => (Tone(t, 880f) * Gate(t, 0f, 0.35f) + Tone(t, 1320f) * Gate(t, 0.15f, 0.7f)) * Decay(t, 4f) * 0.45f);
        public static AudioClip Whoosh => whoosh ??= Make("whoosh", 0.25f, (t, r) => Noise(r) * Mathf.Sin(t / 0.25f * Mathf.PI) * 0.5f);
        public static AudioClip Grab => grab ??= Make("grab", 0.1f, (t, r) => Tone(t, 520f + t * 3000f) * Decay(t, 25f) * 0.35f);
        public static AudioClip Hurt => hurt ??= Make("hurt", 0.25f, (t, r) => (Tone(t, 180f - t * 300f) + Noise(r) * 0.3f) * Decay(t, 10f) * 0.6f);
        public static AudioClip Scream => scream ??= Make("scream", 1.1f, (t, r) => (Saw(t, 620f - t * 380f) * 0.5f + Tone(t, 940f - t * 500f) * 0.3f + Noise(r) * 0.15f) * Decay(t, 2.2f) * 0.6f);
        public static AudioClip Death => death ??= Make("death", 1.6f, (t, r) => (Saw(t, 110f - t * 40f) * 0.6f + Noise(r) * 0.5f * Decay(t, 6f)) * Decay(t, 1.4f) * 0.8f);
        public static AudioClip Spawn => spawn ??= Make("spawn", 1.4f, (t, r) => Tone(t, 200f + Mathf.Sin(t * 9f) * 40f) * Mathf.Sin(t / 1.4f * Mathf.PI) * 0.4f);
        public static AudioClip GhostHum => hum ??= Make("ghost-hum", 2f, (t, r) => (Tone(t, 55f) * 0.6f + Tone(t, 82.5f) * 0.3f + Noise(r) * 0.08f) * (0.7f + 0.3f * Mathf.Sin(t * Mathf.PI)), true);
        public static AudioClip Ambience => ambience ??= Make("ambience", 4f, (t, r) => (Noise(r) * 0.12f + Tone(t, 41.25f) * 0.18f) * (0.6f + 0.4f * Mathf.Sin(t * Mathf.PI * 0.5f)), true);

        public static void PlayAt(AudioClip clip, Vector3 position, float volume = 1f, float pitch = 1f)
        {
            var go = new GameObject("Sfx " + clip.name);
            go.transform.position = position;
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.volume = volume;
            source.pitch = pitch;
            source.spatialBlend = 1f;
            source.minDistance = 1.5f;
            source.maxDistance = 25f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.Play();
            Object.Destroy(go, clip.length / Mathf.Max(0.1f, pitch) + 0.1f);
        }

        public static void Play2D(AudioClip clip, float volume = 1f)
        {
            var listener = Object.FindFirstObjectByType<AudioListener>();
            var source = listener != null ? listener.GetComponent<AudioSource>() : null;
            if (source == null && listener != null)
            {
                source = listener.gameObject.AddComponent<AudioSource>();
                source.spatialBlend = 0f;
            }
            if (source != null)
            {
                source.PlayOneShot(clip, volume);
            }
        }

        delegate float Synth(float t, System.Random random);

        static AudioClip Make(string name, float seconds, Synth synth, bool loop = false)
        {
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            var random = new System.Random(name.GetHashCode());
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float fade = loop ? 1f : Mathf.Clamp01((count - i) / (Rate * 0.01f));
                data[i] = Mathf.Clamp(synth(t, random), -1f, 1f) * fade;
            }
            var clip = AudioClip.Create(name, count, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Noise(System.Random r) => (float)(r.NextDouble() * 2.0 - 1.0);

        static float Tone(float t, float hz) => Mathf.Sin(t * 2f * Mathf.PI * hz);

        static float Saw(float t, float hz) => 2f * (t * hz - Mathf.Floor(t * hz + 0.5f));

        static float Decay(float t, float rate) => Mathf.Exp(-t * rate);

        static float Gate(float t, float from, float to) => t >= from && t < to ? 1f : 0f;
    }
}
