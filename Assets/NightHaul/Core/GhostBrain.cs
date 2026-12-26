using System;
using System.Collections.Generic;
using System.Numerics;

namespace NightHaul.Core
{
    public enum GhostState
    {
        Patrol,
        Notice,
        Chase,
        Search,
    }

    public sealed class GhostTuning
    {
        public float PatrolSpeed = 1.5f;
        public float SearchSpeed = 2.3f;
        public float ChaseSpeed = 3.7f;
        public float NoticeSeconds = 0.8f;
        public float LoseSightSeconds = 1.2f;
        public float SearchSeconds = 7f;
        public float SearchRadius = 3.5f;
        public float TouchRadius = 0.9f;

        public float SightRangeDark = 7f;
        public float SightRangeFlashlight = 14f;
        public float CrouchSightFactor = 0.6f;
        public float FieldOfViewDegrees = 120f;
        public float CloseSenseRange = 2.2f;

        /// <summary>How often a patrol moves on within the same storey instead of taking the stairs.</summary>
        public float StayOnFloorChance = 0.75f;
    }

    /// <summary>What a ghost sensed this tick. Built by the engine side (raycasts, distances).</summary>
    public struct GhostPercept
    {
        public float DeltaTime;
        public Vector3 Position;
        public bool ReachedDestination;

        public int VisibleTargetId;
        public Vector3 VisibleTargetPosition;

        public bool HeardNoise;
        public Vector3 NoisePosition;

        public int NearestTargetId;
        public float NearestTargetDistance;

        public static GhostPercept Empty(Vector3 position, float deltaTime) => new GhostPercept
        {
            DeltaTime = deltaTime,
            Position = position,
            VisibleTargetId = -1,
            NearestTargetId = -1,
            NearestTargetDistance = float.MaxValue,
        };
    }

    /// <summary>What the ghost wants to do this tick. The engine side moves it there.</summary>
    public struct GhostIntent
    {
        public GhostState State;
        public bool HasDestination;
        public Vector3 Destination;
        public float Speed;
        public bool HasLookTarget;
        public Vector3 LookTarget;
        public int ChaseTargetId;
        public int KillTargetId;
    }

    /// <summary>Whether a ghost can see a player. Line of sight is checked by the engine.</summary>
    public static class GhostSenses
    {
        public static float SightRange(GhostTuning tuning, bool targetFlashlightOn, bool targetCrouched)
        {
            float range = targetFlashlightOn ? tuning.SightRangeFlashlight : tuning.SightRangeDark;
            return targetCrouched ? range * tuning.CrouchSightFactor : range;
        }

        public static bool CanSee(GhostTuning tuning, Vector3 ghostPosition, Vector3 ghostForward, Vector3 targetPosition,
            bool targetFlashlightOn, bool targetCrouched, bool targetHidden, bool hasLineOfSight)
        {
            if (targetHidden || !hasLineOfSight)
            {
                return false;
            }
            var toTarget = targetPosition - ghostPosition;
            toTarget.Y = 0f;
            float distance = toTarget.Length();
            if (distance <= tuning.CloseSenseRange)
            {
                return true;
            }
            if (distance > SightRange(tuning, targetFlashlightOn, targetCrouched))
            {
                return false;
            }
            var forward = new Vector3(ghostForward.X, 0f, ghostForward.Z);
            if (forward.LengthSquared() < 1e-6f)
            {
                return true;
            }
            float cos = Vector3.Dot(Vector3.Normalize(forward), toTarget / distance);
            float halfFov = tuning.FieldOfViewDegrees * 0.5f * (float)Math.PI / 180f;
            return cos >= (float)Math.Cos(halfFov);
        }
    }

    /// <summary>
    /// Decision making for one ghost: patrol, notice, chase, search, and touch-kill.
    /// Deterministic for a given seed and percept sequence, so it can run on the master client only.
    /// </summary>
    public sealed class GhostBrain
    {
        /// <summary>Two places closer in height than this are on the same storey.</summary>
        const float SameFloor = 1.2f;

        readonly IReadOnlyList<Vector3> patrolPoints;
        readonly GhostTuning tuning;
        readonly Random random;

        int patrolIndex;
        float stateTime;
        bool noticedTarget;
        int targetId = -1;
        Vector3 stimulus;
        Vector3 lastKnownTargetPosition;
        float timeSinceSeen;
        Vector3 searchCenter;
        Vector3 searchPoint;

        public GhostBrain(IReadOnlyList<Vector3> patrolPoints, GhostTuning tuning, int seed)
        {
            if (patrolPoints == null || patrolPoints.Count == 0)
            {
                throw new ArgumentException("A ghost needs at least one patrol point.", nameof(patrolPoints));
            }
            this.patrolPoints = patrolPoints;
            this.tuning = tuning ?? new GhostTuning();
            random = new Random(seed);
            patrolIndex = random.Next(patrolPoints.Count);
        }

        public GhostState State { get; private set; } = GhostState.Patrol;
        public int TargetId => targetId;
        public GhostTuning Tuning => tuning;
        public Vector3 SearchCenter => searchCenter;

        public event Action<GhostState, GhostState> StateChanged;

        public GhostIntent Tick(in GhostPercept p)
        {
            stateTime += p.DeltaTime;
            bool sees = p.VisibleTargetId >= 0;

            switch (State)
            {
                case GhostState.Patrol:
                    TickPatrol(p, sees);
                    break;
                case GhostState.Notice:
                    TickNotice(p, sees);
                    break;
                case GhostState.Chase:
                    TickChase(p, sees);
                    break;
                case GhostState.Search:
                    TickSearch(p, sees);
                    break;
            }

            return BuildIntent(p);
        }

        void TickPatrol(in GhostPercept p, bool sees)
        {
            if (sees)
            {
                BeginNotice(true, p.VisibleTargetId, p.VisibleTargetPosition);
            }
            else if (p.HeardNoise)
            {
                BeginNotice(false, -1, p.NoisePosition);
            }
            else if (p.ReachedDestination || Apart(p.Position, patrolPoints[patrolIndex]) < 0.6f)
            {
                AdvancePatrol();
            }
        }

        void TickNotice(in GhostPercept p, bool sees)
        {
            if (sees)
            {
                noticedTarget = true;
                targetId = p.VisibleTargetId;
                stimulus = p.VisibleTargetPosition;
                lastKnownTargetPosition = p.VisibleTargetPosition;
            }
            else if (p.HeardNoise && !noticedTarget)
            {
                stimulus = p.NoisePosition;
            }

            if (stateTime < tuning.NoticeSeconds)
            {
                return;
            }
            if (noticedTarget && sees)
            {
                BeginChase(p.VisibleTargetId, p.VisibleTargetPosition);
            }
            else
            {
                BeginSearch(noticedTarget ? lastKnownTargetPosition : stimulus);
            }
        }

        void TickChase(in GhostPercept p, bool sees)
        {
            if (sees)
            {
                targetId = p.VisibleTargetId;
                lastKnownTargetPosition = p.VisibleTargetPosition;
                timeSinceSeen = 0f;
                return;
            }
            timeSinceSeen += p.DeltaTime;
            if (timeSinceSeen >= tuning.LoseSightSeconds || p.ReachedDestination)
            {
                BeginSearch(lastKnownTargetPosition);
            }
        }

        void TickSearch(in GhostPercept p, bool sees)
        {
            if (sees)
            {
                BeginChase(p.VisibleTargetId, p.VisibleTargetPosition);
                return;
            }
            if (p.HeardNoise)
            {
                searchCenter = p.NoisePosition;
                searchPoint = p.NoisePosition;
                stateTime = 0f;
                return;
            }
            if (stateTime >= tuning.SearchSeconds)
            {
                BeginPatrol(p.Position);
                return;
            }
            if (p.ReachedDestination || Apart(p.Position, searchPoint) < 0.5f)
            {
                searchPoint = searchCenter + RandomOffset(tuning.SearchRadius);
            }
        }

        GhostIntent BuildIntent(in GhostPercept p)
        {
            var intent = new GhostIntent
            {
                State = State,
                ChaseTargetId = State == GhostState.Chase ? targetId : -1,
                KillTargetId = p.NearestTargetId >= 0 && p.NearestTargetDistance <= tuning.TouchRadius ? p.NearestTargetId : -1,
            };
            switch (State)
            {
                case GhostState.Patrol:
                    intent.HasDestination = true;
                    intent.Destination = patrolPoints[patrolIndex];
                    intent.Speed = tuning.PatrolSpeed;
                    break;
                case GhostState.Notice:
                    intent.HasLookTarget = true;
                    intent.LookTarget = stimulus;
                    break;
                case GhostState.Chase:
                    intent.HasDestination = true;
                    intent.Destination = lastKnownTargetPosition;
                    intent.Speed = tuning.ChaseSpeed;
                    break;
                case GhostState.Search:
                    intent.HasDestination = true;
                    intent.Destination = searchPoint;
                    intent.Speed = tuning.SearchSpeed;
                    break;
            }
            return intent;
        }

        void BeginNotice(bool isTarget, int id, Vector3 where)
        {
            noticedTarget = isTarget;
            targetId = id;
            stimulus = where;
            lastKnownTargetPosition = where;
            Enter(GhostState.Notice);
        }

        void BeginChase(int id, Vector3 where)
        {
            targetId = id;
            lastKnownTargetPosition = where;
            timeSinceSeen = 0f;
            Enter(GhostState.Chase);
        }

        void BeginSearch(Vector3 center)
        {
            searchCenter = center;
            searchPoint = center;
            Enter(GhostState.Search);
        }

        void BeginPatrol(Vector3 from)
        {
            targetId = -1;
            float best = float.MaxValue;
            for (int i = 0; i < patrolPoints.Count; i++)
            {
                float d = Apart(from, patrolPoints[i]);
                if (d < best)
                {
                    best = d;
                    patrolIndex = i;
                }
            }
            Enter(GhostState.Patrol);
        }

        void AdvancePatrol()
        {
            if (patrolPoints.Count == 1)
            {
                return;
            }
            bool stay = random.NextDouble() < tuning.StayOnFloorChance;
            var choices = new List<int>();
            for (int pass = 0; pass < 2 && choices.Count == 0; pass++)
            {
                for (int i = 0; i < patrolPoints.Count; i++)
                {
                    bool here = Math.Abs(patrolPoints[i].Y - patrolPoints[patrolIndex].Y) < SameFloor;
                    if (i != patrolIndex && (here || !stay || pass > 0))
                    {
                        choices.Add(i);
                    }
                }
            }
            patrolIndex = choices[random.Next(choices.Count)];
        }

        void Enter(GhostState next)
        {
            var previous = State;
            State = next;
            stateTime = 0f;
            if (previous != next)
            {
                StateChanged?.Invoke(previous, next);
            }
        }

        Vector3 RandomOffset(float radius)
        {
            double angle = random.NextDouble() * Math.PI * 2.0;
            double r = radius * (0.4 + 0.6 * random.NextDouble());
            return new Vector3((float)(Math.Cos(angle) * r), 0f, (float)(Math.Sin(angle) * r));
        }

        /// <summary>Roughly how far there is to walk. A place one storey up or down is a trip by the stairs, not "here".</summary>
        static float Apart(Vector3 a, Vector3 b)
        {
            var v = a - b;
            float climb = Math.Max(0f, Math.Abs(v.Y) - SameFloor);
            return (float)Math.Sqrt(v.X * v.X + v.Z * v.Z) + climb * 5f;
        }
    }

    /// <summary>More ghosts over time, up to the configured cap.</summary>
    public static class GhostSpawnSchedule
    {
        public static int DesiredCount(RoundConfig config, float elapsedSeconds)
        {
            if (elapsedSeconds < config.FirstGhostDelaySeconds || config.MaxGhosts <= 0)
            {
                return 0;
            }
            if (config.GhostIntervalSeconds <= 0f)
            {
                return config.MaxGhosts;
            }
            int count = 1 + (int)((elapsedSeconds - config.FirstGhostDelaySeconds) / config.GhostIntervalSeconds);
            return Math.Min(count, config.MaxGhosts);
        }
    }
}
