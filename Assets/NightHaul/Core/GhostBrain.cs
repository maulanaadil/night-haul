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

    /// <summary>
    /// Decision making for one ghost: patrol, notice, chase, search, and the touch that kills during a chase.
    /// She guesses where someone she lost was heading, follows what she hears, stops to stare at hiding places
    /// near by, and comes back later to where she last had a clue.
    /// Deterministic for a given seed and percept sequence, so it can run on the master client only.
    /// </summary>
    public sealed class GhostBrain
    {
        /// <summary>Faster than anyone can run: a jump like that says nothing about where they are heading.</summary>
        const float FastestMove = 8f;

        readonly PatrolRoute route;
        readonly IReadOnlyList<HidingPlace> hidingPlaces;
        readonly GhostTuning tuning;
        readonly Random random;
        readonly Queue<HidingPlace> toCheck = new Queue<HidingPlace>();

        float stateTime;
        bool noticedTarget;
        int targetId = -1;
        Vector3 stimulus;
        Vector3 lastKnownTargetPosition;
        Vector3 heading;
        float timeSinceSeen;
        Vector3 searchCenter;
        Vector3 searchPoint;
        float searchLimit;
        bool checking;
        Vector3 checkedPlace;

        // While this runs she stands still and looks about.
        float standingFor;
        float lookAngle;
        float lookSide;

        /// <param name="strolls">For each patrol point, the spots around it she can wander to while she stays there.</param>
        public GhostBrain(IReadOnlyList<Vector3> patrolPoints, GhostTuning tuning, int seed, IReadOnlyList<HidingPlace> hidingPlaces = null,
            IReadOnlyList<IReadOnlyList<Vector3>> strolls = null)
        {
            this.tuning = tuning ?? new GhostTuning();
            this.hidingPlaces = hidingPlaces ?? Array.Empty<HidingPlace>();
            random = new Random(seed);
            route = new PatrolRoute(patrolPoints, strolls, this.tuning, random);
        }

        public GhostState State { get; private set; } = GhostState.Patrol;
        public int TargetId => targetId;
        public GhostTuning Tuning => tuning;
        public Vector3 SearchCenter => searchCenter;

        public event Action<GhostState, GhostState> StateChanged;

        /// <summary>
        /// She has just come in and stands there for a moment before she goes looking, which is the time to hide.
        /// Raises no event: she laughs as she arrives, and the gasp of noticing something would cut that off.
        /// </summary>
        public void Arrive(Vector3 where, float pauseSeconds)
        {
            targetId = -1;
            noticedTarget = false;
            stimulus = lastKnownTargetPosition = where;
            State = GhostState.Notice;
            stateTime = -pauseSeconds;
        }

        public GhostIntent Tick(in GhostPercept p)
        {
            stateTime += p.DeltaTime;
            route.Tick(p.DeltaTime);
            standingFor = Math.Max(0f, standingFor - p.DeltaTime);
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
            else if (checking)
            {
                if (standingFor <= 0f)
                {
                    checking = false;
                    route.MoveOn();
                }
            }
            else if (p.ReachedDestination || PatrolRoute.Apart(p.Position, route.Heading) < 0.6f)
            {
                checking = true;
                Stand(tuning.LookAroundSeconds * (0.6f + 0.8f * (float)random.NextDouble()));
            }
        }

        void TickNotice(in GhostPercept p, bool sees)
        {
            if (sees)
            {
                noticedTarget = true;
                Follow(p);
                stimulus = p.VisibleTargetPosition;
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
                BeginChase();
            }
            else
            {
                BeginSearch(p.Position, noticedTarget ? Guess() : stimulus);
            }
        }

        void TickChase(in GhostPercept p, bool sees)
        {
            if (sees)
            {
                Follow(p);
                return;
            }
            if (p.HeardNoise && PatrolRoute.Apart(p.Position, p.NoisePosition) <= tuning.ChaseHearingRange)
            {
                // Out of sight, but she can hear where you went.
                lastKnownTargetPosition = p.NoisePosition;
                heading = Vector3.Zero;
                timeSinceSeen = 0f;
                return;
            }
            timeSinceSeen += p.DeltaTime;
            if (timeSinceSeen >= tuning.LoseSightSeconds || p.ReachedDestination)
            {
                BeginSearch(p.Position, Guess());
            }
        }

        void TickSearch(in GhostPercept p, bool sees)
        {
            if (sees && targetId < 0)
            {
                // She was only following a sound, so finding someone still takes her a moment.
                BeginNotice(true, p.VisibleTargetId, p.VisibleTargetPosition);
                return;
            }
            if (sees)
            {
                heading = Vector3.Zero;
                Follow(p);
                BeginChase();
                return;
            }
            if (p.HeardNoise)
            {
                PlanSearch(p.Position, p.NoisePosition);
                return;
            }
            if (standingFor > 0f)
            {
                return;
            }
            if (stateTime >= searchLimit)
            {
                BeginPatrol(p.Position);
                return;
            }
            if (p.ReachedDestination || PatrolRoute.Apart(p.Position, searchPoint) < 0.5f)
            {
                SearchOn();
            }
        }

        /// <summary>At each stop she first stares, then moves on: hiding places near the clue, then anywhere around it.</summary>
        void SearchOn()
        {
            if (checking)
            {
                checking = false;
                Stand(tuning.StareSeconds);
                return;
            }
            if (toCheck.Count > 0)
            {
                var place = toCheck.Dequeue();
                searchPoint = place.Stand;
                checkedPlace = place.Inside;
                checking = true;
                return;
            }
            checkedPlace = searchCenter;
            searchPoint = searchCenter + RandomOffset(tuning.SearchRadius);
        }

        GhostIntent BuildIntent(in GhostPercept p)
        {
            var intent = new GhostIntent
            {
                State = State,
                ChaseTargetId = State == GhostState.Chase ? targetId : -1,
                // Bumping into her in the dark only makes her notice; that moment is the chance to run.
                KillTargetId = State == GhostState.Chase && p.NearestTargetId >= 0 && p.NearestTargetDistance <= tuning.TouchRadius ? p.NearestTargetId : -1,
            };
            switch (State)
            {
                case GhostState.Patrol:
                    intent.HasDestination = !checking;
                    intent.Destination = route.Heading;
                    intent.Speed = route.IsStaying ? tuning.StrollSpeed : tuning.PatrolSpeed;
                    intent.HasLookTarget = checking;
                    intent.LookTarget = LookAbout(p.Position);
                    break;
                case GhostState.Notice:
                    intent.HasLookTarget = true;
                    intent.LookTarget = stimulus;
                    break;
                case GhostState.Chase:
                    intent.HasDestination = true;
                    intent.Destination = Guess();
                    intent.Speed = tuning.ChaseSpeed;
                    intent.HasLookTarget = true;
                    intent.LookTarget = lastKnownTargetPosition;
                    break;
                case GhostState.Search:
                    intent.HasDestination = standingFor <= 0f;
                    intent.Destination = searchPoint;
                    intent.Speed = tuning.SearchSpeed;
                    intent.HasLookTarget = true;
                    intent.LookTarget = checkedPlace;
                    break;
            }
            return intent;
        }

        /// <summary>Where the target is by now. Someone out of sight probably kept going for a moment.</summary>
        Vector3 Guess() => lastKnownTargetPosition + heading * Math.Min(timeSinceSeen, tuning.GuessSeconds);

        void Follow(in GhostPercept p)
        {
            var step = p.VisibleTargetPosition - lastKnownTargetPosition;
            bool sameTarget = targetId == p.VisibleTargetId && p.DeltaTime > 0f;
            var speed = sameTarget ? step / p.DeltaTime : Vector3.Zero;
            speed.Y = 0f;
            heading = speed.Length() > FastestMove ? Vector3.Zero : Vector3.Lerp(heading, speed, 0.3f);
            targetId = p.VisibleTargetId;
            lastKnownTargetPosition = p.VisibleTargetPosition;
            timeSinceSeen = 0f;
        }

        void BeginNotice(bool isTarget, int id, Vector3 where)
        {
            noticedTarget = isTarget;
            targetId = id;
            stimulus = where;
            lastKnownTargetPosition = where;
            heading = Vector3.Zero;
            timeSinceSeen = 0f;
            Enter(GhostState.Notice);
        }

        void BeginChase()
        {
            timeSinceSeen = 0f;
            Enter(GhostState.Chase);
        }

        void BeginSearch(Vector3 from, Vector3 center)
        {
            PlanSearch(from, center);
            Enter(GhostState.Search);
        }

        void PlanSearch(Vector3 from, Vector3 center)
        {
            searchCenter = searchPoint = checkedPlace = center;
            route.Remember(center);
            stateTime = 0f;
            standingFor = 0f;
            checking = false;
            // The search itself starts once she gets there.
            searchLimit = tuning.SearchSeconds + Math.Min(PatrolRoute.Apart(from, center) / tuning.SearchSpeed, tuning.LongestWalkSeconds);
            toCheck.Clear();
            foreach (var place in Nearest(hidingPlaces, center, tuning.CheckRadius, tuning.PlacesToCheck))
            {
                toCheck.Enqueue(place);
            }
        }

        static List<HidingPlace> Nearest(IReadOnlyList<HidingPlace> places, Vector3 to, float within, int most)
        {
            var near = new List<HidingPlace>();
            foreach (var place in places)
            {
                if (PatrolRoute.Apart(place.Stand, to) <= within)
                {
                    near.Add(place);
                }
            }
            near.Sort((a, b) => PatrolRoute.Apart(a.Stand, to).CompareTo(PatrolRoute.Apart(b.Stand, to)));
            return near.Count > most ? near.GetRange(0, most) : near;
        }

        void BeginPatrol(Vector3 from)
        {
            targetId = -1;
            route.JoinAt(from);
            Enter(GhostState.Patrol);
        }

        void Enter(GhostState next)
        {
            var previous = State;
            State = next;
            stateTime = 0f;
            standingFor = 0f;
            checking = false;
            if (previous != next)
            {
                StateChanged?.Invoke(previous, next);
            }
        }

        void Stand(float seconds)
        {
            standingFor = seconds;
            lookSide = random.NextDouble() < 0.5 ? -1f : 1f;
            lookAngle = (float)(random.NextDouble() * Math.PI * 2.0);
        }

        /// <summary>Turns slowly through about a quarter circle while she stands.</summary>
        Vector3 LookAbout(Vector3 from)
        {
            float angle = lookAngle + lookSide * standingFor * 0.9f;
            return from + new Vector3((float)Math.Cos(angle), 0f, (float)Math.Sin(angle)) * 4f;
        }

        Vector3 RandomOffset(float radius)
        {
            double angle = random.NextDouble() * Math.PI * 2.0;
            double r = radius * (0.4 + 0.6 * random.NextDouble());
            return new Vector3((float)(Math.Cos(angle) * r), 0f, (float)(Math.Sin(angle) * r));
        }
    }
}
