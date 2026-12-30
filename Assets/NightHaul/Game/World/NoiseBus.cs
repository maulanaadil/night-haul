using System.Collections.Generic;
using NightHaul.Core;
using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>Noises that ghosts can hear: footsteps, dropped and thrown items, shoves, and another ghost's shriek.</summary>
    public sealed class NoiseBus
    {
        struct Noise
        {
            public int Number;
            public Vector3 Position;
            public float Radius;
            public float Time;
            public GhostAgent By;
        }

        const float Lifetime = 1f;
        readonly List<Noise> noises = new List<Noise>();

        /// <summary>The number of the latest noise. A listener that starts from here hears only what comes after.</summary>
        public int Latest { get; private set; }

        /// <param name="by">The ghost that made it, which won't react to itself.</param>
        public void Emit(Vector3 position, float radius, GhostAgent by = null)
        {
            if (radius > 0f)
            {
                noises.Add(new Noise { Number = ++Latest, Position = position, Radius = radius, Time = Time.time, By = by });
            }
        }

        /// <summary>The closest noise this ghost could hear that came after number <paramref name="since"/>.</summary>
        public bool TryHear(GhostAgent listener, float hearing, int since, out Vector3 position)
        {
            position = default;
            float best = float.MaxValue;
            var ears = listener.transform.position.ToNumerics();
            noises.RemoveAll(n => Time.time - n.Time > Lifetime);
            foreach (var n in noises)
            {
                if (n.Number <= since || n.By == listener)
                {
                    continue;
                }
                float d = NoiseRules.Distance(ears, n.Position.ToNumerics());
                if (NoiseRules.Hears(d, n.Radius * hearing) && d < best)
                {
                    best = d;
                    position = n.Position;
                }
            }
            return best < float.MaxValue;
        }
    }
}
