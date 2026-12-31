using System.Collections.Generic;
using NightHaul.Core;
using UnityEngine;
using UnityEngine.AI;

namespace NightHaul.Game
{
    /// <summary>
    /// The engine side of a ghost: senses players with raycasts and noise, asks the plain C# brain
    /// what to do, and moves on the nav mesh. The brain makes every decision.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class GhostAgent : MonoBehaviour
    {
        const float EyeHeight = 1.5f;
        const float TouchHeight = 1.2f;
        const float RepathDistance = 0.4f;

        static readonly Color NoticeColor = new Color(1f, 0.85f, 0.3f);
        static readonly Color SearchColor = new Color(1f, 0.55f, 0.2f);
        static readonly Color ChaseColor = new Color(1f, 0.15f, 0.1f);

        [SerializeField] GhostFigure figure;
        [SerializeField] Light glow;
        [SerializeField] SkinnedMeshRenderer body;
        [SerializeField] GhostVoice voice;
        [SerializeField] GhostLook[] looks;

        NavMeshAgent agent;
        GhostBrain brain;
        GameSession session;
        AudioSource hum;
        int lastHeard;
        bool underWay;
        Vector3 lastDestination;

        public GhostKind Kind { get; private set; }
        public string DisplayName => GhostKinds.NameOf(Kind);
        public GhostVoice Voice => voice;
        public GhostState State => brain != null ? brain.State : GhostState.Patrol;
        public int ChaseTargetId => brain != null && brain.State == GhostState.Chase ? brain.TargetId : -1;
        public GhostBrain Brain => brain;
        public readonly List<GhostState> History = new List<GhostState>();

        /// <summary>Looks are in the order of <see cref="GhostKind"/>.</summary>
        public void Configure(GhostFigure pose, Light light, SkinnedMeshRenderer skin, GhostVoice mouth, GhostLook[] kinds)
        {
            figure = pose;
            glow = light;
            body = skin;
            voice = mouth;
            looks = kinds;
        }

        /// <summary>Puts on the skin, gown and glow of one kind.</summary>
        public void Wear(GhostKind kind)
        {
            Kind = kind;
            body.sharedMaterials = looks[(int)kind].Materials;
            glow.color = looks[(int)kind].Glow;
        }

        public void Init(GameSession owner, IReadOnlyList<System.Numerics.Vector3> patrolPoints, IReadOnlyList<HidingPlace> hidingPlaces, IReadOnlyList<IReadOnlyList<System.Numerics.Vector3>> strolls, GhostKind kind, int seed)
        {
            session = owner;
            Wear(kind);
            agent = GetComponent<NavMeshAgent>();
            agent.radius = 0.35f;
            agent.height = 1.9f;
            agent.acceleration = 14f;
            agent.angularSpeed = 540f;
            agent.stoppingDistance = 0.2f;
            agent.autoBraking = true;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;

            var tuning = GhostKinds.Tuning(kind);
            tuning.HomeHeight = GhostKinds.HomeStorey(kind) * HousePlan.StoreyHeight;
            brain = new GhostBrain(patrolPoints, tuning, seed, hidingPlaces, strolls);
            brain.StateChanged += OnStateChanged;
            History.Add(brain.State);

            hum = gameObject.AddComponent<AudioSource>();
            hum.clip = SoundBank.GhostHum;
            hum.loop = true;
            hum.spatialBlend = 1f;
            hum.minDistance = 1.5f;
            hum.maxDistance = 14f;
            hum.rolloffMode = AudioRolloffMode.Linear;
            hum.volume = 0.35f;
            hum.Play();
            voice.Begin(looks[(int)kind]);
            lastHeard = session.Noise.Latest;
        }

        /// <summary>She stands where she came in for a moment, then looks around a place.</summary>
        public void Arrive(Vector3 where, float pauseSeconds) => brain.Arrive(where.ToNumerics(), pauseSeconds);

        void Update()
        {
            if (brain == null || session == null)
            {
                return;
            }
            if (!session.Round.IsPlaying)
            {
                if (agent.isOnNavMesh)
                {
                    agent.isStopped = true;
                }
                hum.Stop();
                return;
            }

            var percept = Sense();
            var intent = brain.Tick(percept);
            Act(intent);
            Animate(intent);
            voice.Tick(brain.State);

            if (intent.KillTargetId >= 0)
            {
                var victim = PlayerAgent.Find(intent.KillTargetId);
                if (victim != null)
                {
                    session.GhostTouched(this, victim);
                }
            }
        }

        GhostPercept Sense()
        {
            var position = transform.position;
            var percept = GhostPercept.Empty(position.ToNumerics(), Time.deltaTime);
            percept.ReachedDestination = underWay && agent.isOnNavMesh && !agent.pathPending &&
                (agent.pathStatus == NavMeshPathStatus.PathInvalid || agent.remainingDistance <= agent.stoppingDistance + 0.15f);

            var eye = position + Vector3.up * EyeHeight;
            float bestSeen = float.MaxValue;
            foreach (var player in PlayerAgent.All)
            {
                if (!player.IsTargetable)
                {
                    continue;
                }
                var flat = (player.transform.position - position).Flat();
                float distance = flat.magnitude;
                float dy = Mathf.Abs(player.transform.position.y - position.y);
                if (dy < TouchHeight && distance < percept.NearestTargetDistance)
                {
                    percept.NearestTargetDistance = distance;
                    percept.NearestTargetId = player.PlayerId;
                }
                if (distance > brain.Tuning.SightRangeFlashlight + 1f)
                {
                    continue;
                }
                bool lineOfSight = !Physics.Linecast(eye, player.HeadPosition, GameLayers.SightBlockers, QueryTriggerInteraction.Ignore);
                bool sees = GhostSenses.CanSee(brain.Tuning, position.ToNumerics(), transform.forward.ToNumerics(),
                    player.transform.position.ToNumerics(), player.FlashlightOn, player.Crouched, player.IsHidden, lineOfSight);
                if (sees && distance < bestSeen)
                {
                    bestSeen = distance;
                    percept.VisibleTargetId = player.PlayerId;
                    percept.VisibleTargetPosition = player.transform.position.ToNumerics();
                }
            }

            if (session.Noise.TryHear(this, brain.Tuning.Hearing, lastHeard, out var noise))
            {
                percept.HeardNoise = true;
                percept.NoisePosition = noise.ToNumerics();
            }
            lastHeard = session.Noise.Latest;
            return percept;
        }

        void Act(in GhostIntent intent)
        {
            if (!agent.isOnNavMesh)
            {
                return;
            }
            if (!intent.HasDestination)
            {
                agent.isStopped = true;
                if (intent.HasLookTarget)
                {
                    var to = (intent.LookTarget.ToUnity() - transform.position).Flat();
                    if (to.sqrMagnitude > 0.01f)
                    {
                        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 360f * Time.deltaTime);
                    }
                }
                return;
            }
            agent.isStopped = false;
            agent.speed = intent.Speed;
            var destination = intent.Destination.ToUnity();
            if (!underWay || (destination - lastDestination).sqrMagnitude > RepathDistance * RepathDistance || !agent.hasPath && !agent.pathPending)
            {
                if (NavMesh.SamplePosition(destination, out var hit, 2f, NavMesh.AllAreas))
                {
                    destination = hit.position;
                }
                agent.SetDestination(destination);
                lastDestination = intent.Destination.ToUnity();
                underWay = true;
            }
        }

        void Animate(in GhostIntent intent)
        {
            figure.LookAt(intent.HasLookTarget ? intent.LookTarget.ToUnity() + Vector3.up * 1.2f : (Vector3?)null);
            figure.Animate(brain.State, Time.deltaTime);
            glow.color = Color.Lerp(glow.color, StateColor(brain.State), 6f * Time.deltaTime);
            glow.intensity = brain.State == GhostState.Chase ? 2.2f + Mathf.Sin(Time.time * 20f) * 0.6f : 1.1f;
            if (hum != null)
            {
                hum.pitch = brain.State == GhostState.Chase ? 1.35f : (brain.State == GhostState.Patrol ? 0.9f : 1.1f);
            }
        }

        Color StateColor(GhostState state)
        {
            switch (state)
            {
                case GhostState.Notice: return NoticeColor;
                case GhostState.Chase: return ChaseColor;
                case GhostState.Search: return SearchColor;
                default: return looks[(int)Kind].Glow;
            }
        }

        void OnStateChanged(GhostState previous, GhostState next)
        {
            History.Add(next);
            voice.React(next);
            session?.OnGhostStateChanged(this, previous, next);
        }

        /// <summary>Places the ghost; used by spawning and tests.</summary>
        public void Warp(Vector3 position, float yawDegrees)
        {
            agent.Warp(position);
            transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
        }
    }
}
