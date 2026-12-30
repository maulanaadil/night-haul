using System;
using System.Collections.Generic;
using System.Numerics;

namespace NightHaul.Core
{
    /// <summary>The round a ghost makes through the house while nothing has her attention.</summary>
    sealed class PatrolRoute
    {
        /// <summary>Two places closer in height than this are on the same storey.</summary>
        const float SameFloor = 1.2f;
        const int RememberedStops = 3;

        readonly IReadOnlyList<Vector3> patrolPoints;
        readonly GhostTuning tuning;
        readonly Random random;
        readonly Queue<int> recentStops = new Queue<int>();

        int patrolIndex;
        Vector3 clue;
        float clueAge = float.MaxValue;

        public PatrolRoute(IReadOnlyList<Vector3> patrolPoints, GhostTuning tuning, Random random)
        {
            if (patrolPoints == null || patrolPoints.Count == 0)
            {
                throw new ArgumentException("A ghost needs at least one patrol point.", nameof(patrolPoints));
            }
            this.patrolPoints = patrolPoints;
            this.tuning = tuning;
            this.random = random;
            patrolIndex = random.Next(patrolPoints.Count);
        }

        public Vector3 Stop => patrolPoints[patrolIndex];

        public void Tick(float deltaTime) => clueAge += deltaTime;

        public void Remember(Vector3 where)
        {
            clue = where;
            clueAge = 0f;
        }

        public void JoinAt(Vector3 from) => patrolIndex = NearestStop(from);

        int NearestStop(Vector3 to)
        {
            int nearest = 0;
            for (int i = 1; i < patrolPoints.Count; i++)
            {
                if (Apart(to, patrolPoints[i]) < Apart(to, patrolPoints[nearest]))
                {
                    nearest = i;
                }
            }
            return nearest;
        }

        /// <summary>Picks the next stop: sometimes back to the last clue, otherwise somewhere she hasn't just been.</summary>
        public void Advance()
        {
            if (patrolPoints.Count == 1)
            {
                return;
            }
            recentStops.Enqueue(patrolIndex);
            while (recentStops.Count > Math.Min(RememberedStops, patrolPoints.Count / 3))
            {
                recentStops.Dequeue();
            }
            if (clueAge < tuning.RemembersSeconds && random.NextDouble() < tuning.ReturnToClueChance)
            {
                int near = NearestStop(clue);
                if (near != patrolIndex && !recentStops.Contains(near))
                {
                    patrolIndex = near;
                    return;
                }
            }
            bool stay = random.NextDouble() < tuning.StayOnFloorChance;
            var choices = Choices(stay, true);
            if (choices.Count == 0)
            {
                choices = Choices(stay, false);
            }
            if (choices.Count == 0)
            {
                choices = Choices(false, false);
            }
            patrolIndex = choices[random.Next(choices.Count)];
        }

        List<int> Choices(bool sameFloor, bool notRecent)
        {
            var choices = new List<int>();
            for (int i = 0; i < patrolPoints.Count; i++)
            {
                bool here = Math.Abs(patrolPoints[i].Y - patrolPoints[patrolIndex].Y) < SameFloor;
                if (i != patrolIndex && (here || !sameFloor) && !(notRecent && recentStops.Contains(i)))
                {
                    choices.Add(i);
                }
            }
            return choices;
        }

        /// <summary>Roughly how far there is to walk. A place one storey up or down is a trip by the stairs, not "here".</summary>
        public static float Apart(Vector3 a, Vector3 b)
        {
            var v = a - b;
            float climb = Math.Max(0f, Math.Abs(v.Y) - SameFloor);
            return (float)Math.Sqrt(v.X * v.X + v.Z * v.Z) + climb * 5f;
        }
    }
}
