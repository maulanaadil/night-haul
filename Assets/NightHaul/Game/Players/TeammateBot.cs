using UnityEngine;
using UnityEngine.AI;

namespace NightHaul.Game
{
    /// <summary>
    /// Offline stand-in for a friend. It wanders the house, can be shoved, hit and caught by ghosts,
    /// and heads for the van to leave once the local player is dead. Replaced by real players later.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(PlayerAgent))]
    public sealed class TeammateBot : MonoBehaviour
    {
        const float WalkSpeed = 1.8f;
        const float HurrySpeed = 3.2f;

        static readonly int SpeedId = Animator.StringToHash("Speed");

        [SerializeField] Animator animator;

        NavMeshAgent nav;
        PlayerAgent agent;
        Vector3[] waypoints;
        float waitUntil;
        Vector3 knockback;
        bool headingToVan;

        /// <summary>When false the bot stands still (used by tests).</summary>
        public bool Wander = true;

        public PlayerAgent Agent => agent;

        public void Configure(Animator figure)
        {
            animator = figure;
        }

        void Awake()
        {
            nav = GetComponent<NavMeshAgent>();
            agent = GetComponent<PlayerAgent>();
            nav.radius = 0.3f;
            nav.height = 1.8f;
            nav.speed = WalkSpeed;
            nav.acceleration = 10f;
            nav.angularSpeed = 360f;
            nav.stoppingDistance = 0.3f;
            agent.Knocked += v => knockback += v;
            agent.Died += OnDied;
            agent.FlashlightOn = true;
        }

        void Start()
        {
            // The agent is saved disabled because the nav mesh is built when the round starts.
            nav.enabled = true;
            nav.Warp(transform.position);
            var points = FindObjectsByType<PatrolPoint>(FindObjectsSortMode.InstanceID);
            waypoints = new Vector3[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                waypoints[i] = points[i].transform.position;
            }
            waitUntil = Time.time + 2f;
        }

        void Update()
        {
            var session = GameSession.Current;
            animator.SetFloat(SpeedId, nav.enabled ? nav.velocity.magnitude : 0f, 0.15f, Time.deltaTime);
            if (agent.IsDead || session == null || !nav.isOnNavMesh)
            {
                return;
            }
            if (!session.Round.IsPlaying)
            {
                nav.isStopped = true;
                return;
            }
            if (knockback.sqrMagnitude > 0.01f)
            {
                nav.Move(knockback * Time.deltaTime);
                knockback = Vector3.MoveTowards(knockback, Vector3.zero, 15f * Time.deltaTime);
            }

            var local = session.LocalPlayer;
            if (local != null && local.IsDead)
            {
                HeadForVan(session);
                return;
            }
            if (!Wander)
            {
                nav.isStopped = true;
                return;
            }
            nav.isStopped = false;
            if (Time.time >= waitUntil && !nav.pathPending && nav.remainingDistance <= nav.stoppingDistance + 0.1f && waypoints.Length > 0)
            {
                nav.SetDestination(waypoints[Random.Range(0, waypoints.Length)]);
                waitUntil = Time.time + Random.Range(1.5f, 4f);
            }
        }

        void HeadForVan(GameSession session)
        {
            nav.isStopped = false;
            nav.speed = HurrySpeed;
            if (!headingToVan)
            {
                headingToVan = true;
                nav.SetDestination(session.Van.transform.position);
            }
            if (session.Van.Contains(transform.position + Vector3.up))
            {
                session.RequestExtract(agent);
            }
        }

        void OnDied()
        {
            if (nav.isOnNavMesh)
            {
                nav.isStopped = true;
            }
            nav.enabled = false;
            animator.speed = 0f;
            // Lie flat on the back where they fell.
            transform.rotation = Quaternion.Euler(-90f, transform.eulerAngles.y, 0f);
            transform.position += Vector3.up * 0.14f;
        }
    }
}
