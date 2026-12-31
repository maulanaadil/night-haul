using System;
using System.Collections.Generic;

namespace NightHaul.Core
{
    public enum Haunt
    {
        /// <summary>Someone runs across the floor above.</summary>
        StepsAbove,
        Knocking,
        Fall,

        /// <summary>A whisper right behind you.</summary>
        Whisper,
        LightsOut,

        /// <summary>A figure that is gone when you look twice.</summary>
        Figure,
    }

    /// <summary>
    /// Decides what the house does next and when. It never repeats either of the last two things while there is another choice,
    /// and it grows restless as the round goes on.
    /// </summary>
    public sealed class HauntDeck
    {
        const float CalmPause = 24f;
        const float RestlessPause = 12f;

        readonly Random random;
        Haunt? last, beforeLast;

        public HauntDeck(int seed) => random = new Random(seed);

        /// <summary>Null if nothing is possible right now.</summary>
        public Haunt? Draw(IReadOnlyList<Haunt> possible)
        {
            if (possible.Count == 0)
            {
                return null;
            }
            var fresh = new List<Haunt>();
            foreach (var haunt in possible)
            {
                if (haunt != last && haunt != beforeLast)
                {
                    fresh.Add(haunt);
                }
            }
            var from = fresh.Count > 0 ? fresh : possible;
            var drawn = from[random.Next(from.Count)];
            beforeLast = last;
            last = drawn;
            return drawn;
        }

        /// <param name="progress">How much of the round is over, from 0 to 1.</param>
        public float SecondsUntilNext(float progress)
        {
            float share = Math.Max(0f, Math.Min(1f, progress));
            float pause = CalmPause + (RestlessPause - CalmPause) * share;
            return pause * (0.7f + 0.6f * (float)random.NextDouble());
        }
    }
}
