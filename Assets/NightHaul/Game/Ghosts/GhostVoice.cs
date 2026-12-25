using NightHaul.Core;
using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>
    /// A ghost's voice, which moves with it: a laugh when it arrives or loses you, weeping, snarling or humming
    /// while it wanders, a breath in when it notices something and a shriek when it comes for you.
    /// </summary>
    public sealed class GhostVoice : MonoBehaviour
    {
        const float WholeHouse = 45f;
        const float NextRooms = 17f;
        const float OpenAir = 22000f;
        const float ThroughWalls = 1500f;

        static float othersQuietUntil;

        [SerializeField] AudioClip gasp;

        GhostLook look;
        AudioSource source;
        AudioLowPassFilter muffle;
        Transform listener;
        float nextMurmur;

        public AudioClip Current => source != null && source.isPlaying ? source.clip : null;

        public void Configure(AudioClip gaspClip) => gasp = gaspClip;

        public void Begin(GhostLook ghostLook)
        {
            look = ghostLook;
            var mouth = new GameObject("Voice");
            mouth.transform.SetParent(transform, false);
            mouth.transform.localPosition = Vector3.up * 1.6f;
            source = mouth.AddComponent<AudioSource>();
            source.spatialBlend = 1f;
            source.minDistance = 2f;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            muffle = mouth.AddComponent<AudioLowPassFilter>();
            muffle.cutoffFrequency = OpenAir;
            Say(look.Laugh, WholeHouse, 0.9f);
        }

        public void React(GhostState next)
        {
            switch (next)
            {
                case GhostState.Notice:
                    Say(gasp, NextRooms, 0.9f);
                    break;
                case GhostState.Chase:
                    Say(look.Shriek, WholeHouse, 1f);
                    break;
                case GhostState.Search:
                    Say(look.Laugh, WholeHouse, 0.8f);
                    break;
            }
        }

        public void Tick(GhostState state)
        {
            Muffle();
            if (state != GhostState.Patrol || source.isPlaying || Time.time < nextMurmur || Time.time < othersQuietUntil)
            {
                return;
            }
            // One in four times it laughs to itself instead.
            bool laughs = Random.value < 0.25f;
            Say(laughs ? look.Laugh : look.Murmur, laughs ? WholeHouse : NextRooms, laughs ? 0.6f : 0.85f);
        }

        public void Stop() => source.Stop();

        void Say(AudioClip clip, float reach, float volume)
        {
            source.Stop();
            source.clip = clip;
            source.maxDistance = reach;
            source.volume = volume;
            source.pitch = Random.Range(0.96f, 1.04f);
            source.Play();
            nextMurmur = Time.time + clip.length + Random.Range(6f, 14f);
            othersQuietUntil = Time.time + clip.length + 1.5f;
        }

        void Muffle()
        {
            if (listener == null)
            {
                var ears = FindFirstObjectByType<AudioListener>();
                if (ears == null)
                {
                    return;
                }
                listener = ears.transform;
            }
            bool wall = Physics.Linecast(source.transform.position, listener.position, GameLayers.SightBlockers, QueryTriggerInteraction.Ignore);
            float goal = wall ? ThroughWalls : OpenAir;
            muffle.cutoffFrequency = Mathf.Lerp(muffle.cutoffFrequency, goal, 1f - Mathf.Exp(-6f * Time.deltaTime));
        }
    }
}
