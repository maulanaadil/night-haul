using System.Collections.Generic;
using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>
    /// The two leaves of the front door. They stand open until a ghost arrives, then slam shut and hold for a while.
    /// Shut, they stop players and loot and block the view; ghosts drift straight through.
    /// </summary>
    public sealed class FrontDoor : MonoBehaviour
    {
        const float SlamSeconds = 0.2f;
        const float OpenSeconds = 2.4f;
        const float ClearAhead = 1f;

        [SerializeField] Transform[] leaves;
        [SerializeField] BoxCollider barrier;

        AudioClip slam, creak;
        float shutUntil;
        bool wantsShut;
        float closed;

        /// <summary>True from the slam until it starts to open again.</summary>
        public bool IsShut => barrier.enabled;
        public float SecondsLeft => IsShut ? Mathf.Max(0f, shutUntil - Time.time) : 0f;

        /// <summary>Leaves are given left to right, each turning on its own origin.</summary>
        public void Configure(Transform[] hinged, BoxCollider block)
        {
            leaves = hinged;
            barrier = block;
            barrier.enabled = false;
            Pose();
        }

        public void UseSounds(HauntAudio audio)
        {
            slam = audio.DoorSlam;
            creak = audio.DoorCreak;
        }

        /// <summary>Slams as soon as nobody stands in the doorway.</summary>
        public void Shut(float seconds)
        {
            wantsShut = true;
            shutUntil = Time.time + seconds;
        }

        void Update()
        {
            if (wantsShut && Time.time >= shutUntil)
            {
                wantsShut = false;
                if (IsShut)
                {
                    barrier.enabled = false;
                    SoundBank.PlayAt(creak, barrier.bounds.center, 0.8f);
                }
            }
            else if (wantsShut && !IsShut && IsClear(PlayerAgent.All))
            {
                barrier.enabled = true;
                SoundBank.PlayAt(slam, transform.position + Vector3.up, 1f, 1f, 45f);
            }
            float goal = IsShut ? 1f : 0f;
            if (!Mathf.Approximately(closed, goal))
            {
                closed = Mathf.MoveTowards(closed, goal, Time.deltaTime / (IsShut ? SlamSeconds : OpenSeconds));
                Pose();
            }
        }

        static bool IsClear(IReadOnlyList<PlayerAgent> players)
        {
            foreach (var player in players)
            {
                var at = player.transform.position;
                if (Mathf.Abs(at.x) < HousePlan.DoorwayHalfWidth + 0.3f && Mathf.Abs(at.z) < ClearAhead)
                {
                    return false;
                }
            }
            return true;
        }

        void Pose()
        {
            // Speeds up as it slams, eases off as it swings back.
            float turned = 1f - (IsShut ? closed * closed : Mathf.SmoothStep(0f, 1f, closed));
            for (int i = 0; i < leaves.Length; i++)
            {
                float side = i == 0 ? 1f : -1f;
                // The right leaf has come loose from its top hinge and sags when it stands open.
                float sag = i == 0 ? 0f : turned;
                leaves[i].localRotation = Quaternion.Euler(0f, side * 178f * turned, 0f) * Quaternion.Euler(0f, 0f, sag);
            }
        }
    }
}
