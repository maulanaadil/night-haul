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
        readonly IReadOnlyList<IReadOnlyList<Vector3>> strolls;
        readonly GhostTuning tuning;
        readonly Random random;
        readonly Queue<int> recentStops = new Queue<int>();

        int patrolIndex;
        float stayFor;
        bool passingThrough;
        Vector3 clue;
        float clueAge = float.MaxValue;

        public PatrolRoute(IReadOnlyList<Vector3> patrolPoints, IReadOnlyList<IReadOnlyList<Vector3>> strolls, GhostTuning tuning, Random random)
        {
            if (patrolPoints == null || patrolPoints.Count == 0)
            {
                throw new ArgumentException("A ghost needs at least one patrol point.", nameof(patrolPoints));
            }
            this.patrolPoints = patrolPoints;
            this.strolls = strolls;
            this.tuning = tuning;
            this.random = random;
            GoTo(random.Next(patrolPoints.Count));
        }

        /// <summary>Where she is walking to: the next stop, or a spot near it once she is staying there.</summary>
        public Vector3 Heading { get; private set; }

        /// <summary>She has reached a stop and wanders around it for a while.</summary>
        public bool IsStaying { get; private set; }

        public void Tick(float deltaTime)
        {
            clueAge += deltaTime;
            stayFor -= deltaTime;
        }

        public void Remember(Vector3 where)
        {
            clue = where;
            clueAge = 0f;
        }

        /// <summary>Takes up the round again after a search. She has just been all over this place, so she only passes through.</summary>
        public void JoinAt(Vector3 from)
        {
            GoTo(NearestStop(from));
            passingThrough = true;
        }

        /// <summary>She has arrived and looked around: wander on in the same room, or leave for the next one.</summary>
        public void MoveOn()
        {
            if (!IsStaying)
            {
                IsStaying = true;
                stayFor = passingThrough ? 0f : tuning.StaySeconds * (0.6f + 0.8f * (float)random.NextDouble());
            }
            var near = strolls?[patrolIndex];
            if (stayFor <= 0f || near == null || near.Count == 0)
            {
                Advance();
                return;
            }
            Heading = near[random.Next(near.Count)];
        }

        void GoTo(int stop)
        {
            patrolIndex = stop;
            Heading = patrolPoints[stop];
            IsStaying = false;
            passingThrough = false;
        }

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
        void Advance()
        {
            if (patrolPoints.Count == 1)
            {
                GoTo(0);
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
                    GoTo(near);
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
            GoTo(choices[random.Next(choices.Count)]);
        }

        List<int> Choices(bool homeOnly, bool notRecent)
        {
            var choices = new List<int>();
            float home = tuning.HomeHeight ?? patrolPoints[patrolIndex].Y;
            for (int i = 0; i < patrolPoints.Count; i++)
            {
                bool atHome = Math.Abs(patrolPoints[i].Y - home) < SameFloor;
                if (i != patrolIndex && (atHome || !homeOnly) && !(notRecent && recentStops.Contains(i)))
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
