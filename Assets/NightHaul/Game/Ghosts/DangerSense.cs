using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>How close the local player is to being caught, felt as a heartbeat that quickens.</summary>
    public sealed class DangerSense : MonoBehaviour
    {
        const float FeltFrom = 10f;
        const float WorstAt = 2f;

        GameSession session;
        AudioClip beat;
        AudioSource source;
        float nextBeat;

        /// <summary>0 is safe, 1 is about to be caught.</summary>
        public float Level { get; private set; }

        public static DangerSense Create(GameSession owner, AudioClip heartbeat)
        {
            var sense = owner.gameObject.AddComponent<DangerSense>();
            sense.session = owner;
            sense.beat = heartbeat;
            sense.source = owner.gameObject.AddComponent<AudioSource>();
            return sense;
        }

        void Update()
        {
            Level = Mathf.MoveTowards(Level, Measure(), Time.deltaTime * 1.4f);
            if (Level < 0.08f || Time.time < nextBeat)
            {
                return;
            }
            source.PlayOneShot(beat, Mathf.Lerp(0.3f, 1f, Level));
            nextBeat = Time.time + Mathf.Lerp(1.05f, 0.44f, Level);
        }

        float Measure()
        {
            var player = session.LocalPlayer;
            if (!session.Round.IsPlaying || player.IsDead)
            {
                return 0f;
            }
            float worst = 0f;
            foreach (var ghost in session.Ghosts)
            {
                // A floor in between counts for more than the few metres it measures.
                var apart = ghost.transform.position - player.transform.position;
                apart.y *= 2.5f;
                float distance = apart.magnitude;
                float near = Mathf.InverseLerp(FeltFrom, WorstAt, distance);
                worst = Mathf.Max(worst, ghost.ChaseTargetId == player.PlayerId ? 0.7f + near * 0.3f : near * 0.6f);
            }
            return worst;
        }
    }
}
