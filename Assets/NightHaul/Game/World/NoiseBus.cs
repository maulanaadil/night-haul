using System.Collections.Generic;
using NightHaul.Core;
using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>Noises that ghosts can hear: running, dropped and thrown items, shoves.</summary>
    public sealed class NoiseBus
    {
        struct Noise
        {
            public Vector3 Position;
            public float Radius;
            public float Time;
        }

        const float Lifetime = 1f;
        readonly List<Noise> noises = new List<Noise>();

        public void Emit(Vector3 position, float radius)
        {
            noises.Add(new Noise { Position = position, Radius = radius, Time = UnityEngine.Time.time });
        }

        /// <summary>The closest noise this listener could hear that happened after <paramref name="since"/>.</summary>
        public bool TryHear(Vector3 listener, float since, out Vector3 position)
        {
            position = default;
            float best = float.MaxValue;
            float now = UnityEngine.Time.time;
            for (int i = noises.Count - 1; i >= 0; i--)
            {
                var n = noises[i];
                if (now - n.Time > Lifetime)
                {
                    noises.RemoveAt(i);
                    continue;
                }
                if (n.Time <= since)
                {
                    continue;
                }
                float d = Vector3.Distance(listener, n.Position);
                if (NoiseRules.Hears(d, n.Radius) && d < best)
                {
                    best = d;
                    position = n.Position;
                }
            }
            return best < float.MaxValue;
        }
    }
}
