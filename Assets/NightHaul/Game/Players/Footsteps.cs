using NightHaul.Core;
using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>
    /// The local player's footsteps: recordings that fit the floor, never the same one twice in a row.
    /// Every step is also a noise, so what you hear is what a ghost can hear.
    /// </summary>
    public sealed class Footsteps : MonoBehaviour
    {
        const float WalkVolume = 0.3f;
        const float RunVolume = 0.62f;
        const float CrouchVolume = 0.09f;
        const float BetweenFeet = 0.14f;

        AudioSource source;
        AudioClip lastClip;
        float untilNext;
        bool leftFoot;

        /// <summary>What the last step landed on.</summary>
        public Surface LastSurface { get; private set; }

        void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
        }

        public void Move(GameSession session, float speed, bool running, bool crouched, float carriedKg)
        {
            if (speed < 0.5f)
            {
                untilNext = 0f;
                return;
            }
            untilNext -= Time.deltaTime;
            if (untilNext > 0f)
            {
                return;
            }
            untilNext = running ? 0.32f : crouched ? 0.75f : 0.5f;
            Play(session.Audio, running, running ? RunVolume : crouched ? CrouchVolume : WalkVolume);
            session.Noise.Emit(transform.position, NoiseRules.Step(running, crouched, carriedKg));
        }

        /// <summary>One soft step, for getting into a hiding place.</summary>
        public void Shuffle(GameSession session) => Play(session.Audio, false, CrouchVolume * 2f);

        void Play(HauntAudio audio, bool running, float volume)
        {
            LastSurface = HousePlan.SurfaceAt(transform.position);
            var clips = audio.StepsOn(LastSurface, running);
            var clip = clips[Random.Range(0, clips.Length)];
            if (clip == lastClip)
            {
                clip = clips[(System.Array.IndexOf(clips, clip) + 1) % clips.Length];
            }
            lastClip = clip;
            leftFoot = !leftFoot;
            source.panStereo = leftFoot ? -BetweenFeet : BetweenFeet;
            source.pitch = Random.Range(0.95f, 1.05f);
            source.PlayOneShot(clip, volume * Random.Range(0.8f, 1f));
        }
    }
}
