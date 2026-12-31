using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>A chair that starts to rock by itself while someone is in the room, and slowly comes to rest.</summary>
    public sealed class RockingChair : MonoBehaviour
    {
        const float NoticesFrom = 5.5f;
        const float Push = 8f;
        const float SwingSeconds = 1.9f;
        const float LosesPerSecond = 0.16f;
        const float RunnerRadius = 1f;

        Vector3 restPosition;
        Quaternion restRotation;
        float swing;
        float phase;
        float nextPush;

        public bool IsRocking => swing > 0.4f;

        void Awake()
        {
            restPosition = transform.localPosition;
            restRotation = transform.localRotation;
        }

        void Update()
        {
            var session = GameSession.Current;
            if (session == null)
            {
                return;
            }
            if (!IsRocking)
            {
                if (GameSession.Haunted && Time.time >= nextPush && IsWatched(session))
                {
                    swing = Push;
                    phase = 0f;
                }
                return;
            }
            float before = phase;
            phase += Time.deltaTime / SwingSeconds;
            swing *= Mathf.Exp(-LosesPerSecond * Time.deltaTime);
            if (Mathf.Floor(phase * 2f) > Mathf.Floor(before * 2f))
            {
                var creaks = session.Audio.Rocking;
                SoundBank.PlayAt(creaks[Random.Range(0, creaks.Length)], transform.position + Vector3.up * 0.3f, Mathf.Lerp(0.2f, 0.8f, swing / Push), Random.Range(0.94f, 1.05f), 12f);
            }
            if (!IsRocking)
            {
                nextPush = Time.time + Random.Range(18f, 40f);
            }
            Pose(IsRocking ? Mathf.Sin(phase * Mathf.PI * 2f) * swing : 0f);
        }

        bool IsWatched(GameSession session)
        {
            var apart = session.LocalPlayer.transform.position - transform.position;
            return session.Round.IsPlaying && Mathf.Abs(apart.y) < 1.5f && apart.Flat().magnitude < NoticesFrom;
        }

        /// <summary>It rolls on its curved runners, so it turns about a point above the seat and stays on the floor.</summary>
        void Pose(float degrees)
        {
            var turn = Quaternion.AngleAxis(degrees, Vector3.right);
            var middle = restPosition + Vector3.up * RunnerRadius;
            transform.localPosition = middle + turn * (restPosition - middle) + Vector3.forward * (degrees * Mathf.Deg2Rad * RunnerRadius);
            transform.localRotation = turn * restRotation;
        }
    }
}
