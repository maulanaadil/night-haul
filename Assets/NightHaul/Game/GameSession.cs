using System.Collections.Generic;
using NightHaul.Core;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace NightHaul.Game
{
    /// <summary>
    /// Runs one offline round. Owns the plain C# <see cref="RoundState"/> and routes every rule-changing
    /// event (delivery, damage, ghost touch, leaving) through it. In multiplayer this is the master client's job.
    /// </summary>
    public sealed class GameSession : MonoBehaviour
    {
        public const int LocalPlayerId = 1;
        public const int TeammateId = 2;
        public const string ColorPrefKey = "night-haul.color";
        const int TeammateColor = 7;

        /// <summary>Set before loading the scene to change the round rules (tests use short rounds).</summary>
        public static RoundConfig ConfigOverride;
        public static GameSession Current { get; private set; }

        [SerializeField] NavMeshSurface navSurface;
        [SerializeField] GameObject ghostPrefab;
        [SerializeField] GameObject figurePrefab;
        [SerializeField] PlayerAgent localPlayer;
        [SerializeField] DeliveryZone van;

        readonly List<GhostAgent> ghosts = new List<GhostAgent>();
        readonly List<System.Numerics.Vector3> patrolPoints = new List<System.Numerics.Vector3>();
        readonly List<Transform> spawnPoints = new List<Transform>();
        int ghostSeed = 1;

        public RoundState Round { get; private set; }
        public NoiseBus Noise { get; } = new NoiseBus();
        public PlayerColors Colors { get; } = new PlayerColors();
        public GameObject FigurePrefab => figurePrefab;
        public PlayerAgent LocalPlayer => localPlayer;
        public PlayerController LocalController { get; private set; }
        public DeliveryZone Van => van;
        public IReadOnlyList<GhostAgent> Ghosts => ghosts;
        public Hud Hud { get; private set; }
        public SpectatorCamera Spectator { get; private set; }
        public bool IsPaused { get; private set; }
        public bool WantsCursorCapture => Round != null && Round.IsPlaying && !IsPaused && !localPlayer.IsDead;

        public void Configure(NavMeshSurface surface, GameObject ghost, GameObject figure, PlayerAgent local, DeliveryZone zone)
        {
            navSurface = surface;
            ghostPrefab = ghost;
            figurePrefab = figure;
            localPlayer = local;
            van = zone;
        }

        void Awake()
        {
            Current = this;
            Time.timeScale = 1f;
            Application.targetFrameRate = 60;
            for (int layer = 0; layer < 32; layer++)
            {
                // Hitboxes only exist to catch thrown items.
                Physics.IgnoreLayerCollision(GameLayers.Hitbox, layer, layer != GameLayers.Item);
            }
            if (navSurface != null)
            {
                navSurface.BuildNavMesh();
            }
            Round = new RoundState(ConfigOverride ?? new RoundConfig());
            Round.ItemDelivered += OnItemDelivered;
            Round.PlayerDamaged += OnPlayerDamaged;
            Round.PlayerDied += OnPlayerDied;
            Round.RoundEnded += OnRoundEnded;
            LocalController = localPlayer.GetComponent<PlayerController>();
        }

        void Start()
        {
            Round.AddPlayer(localPlayer.PlayerId, localPlayer.DisplayName);
            Colors.Join(localPlayer.PlayerId, PlayerPrefs.GetInt(ColorPrefKey, 0));
            foreach (var agent in PlayerAgent.All)
            {
                if (agent != localPlayer && Round.GetPlayer(agent.PlayerId) == null)
                {
                    Round.AddPlayer(agent.PlayerId, agent.DisplayName);
                    Colors.Join(agent.PlayerId, TeammateColor);
                }
            }
            ShowColors();
            foreach (var p in FindObjectsByType<PatrolPoint>(FindObjectsSortMode.InstanceID))
            {
                patrolPoints.Add(p.transform.position.ToNumerics());
            }
            foreach (var s in FindObjectsByType<GhostSpawnPoint>(FindObjectsSortMode.InstanceID))
            {
                spawnPoints.Add(s.transform);
            }

            Spectator = LocalController.View.gameObject.AddComponent<SpectatorCamera>();
            Spectator.enabled = false;
            Hud = Hud.Create(this);
            Hud.Toast($"Haul ${Round.Target:N0} of loot to the van. Ghosts kill on touch: hide, run or distract them.", 6f);

            var ambience = gameObject.AddComponent<AudioSource>();
            ambience.clip = SoundBank.Ambience;
            ambience.loop = true;
            ambience.volume = 0.35f;
            ambience.Play();
        }

        void OnDestroy()
        {
            if (Current == this)
            {
                Current = null;
            }
            Time.timeScale = 1f;
        }

        void Update()
        {
            if (!Round.IsPlaying || IsPaused)
            {
                return;
            }
            Round.Tick(Time.deltaTime);
            while (Round.IsPlaying && ghosts.Count < Round.DesiredGhostCount && spawnPoints.Count > 0)
            {
                SpawnGhost(PickSpawnPoint(), 0f);
                Hud.Toast(ghosts.Count == 1 ? "Something is in the house..." : "Another ghost has appeared.", 3f);
            }
        }

        Vector3 PickSpawnPoint()
        {
            Transform best = spawnPoints[0];
            float bestDistance = -1f;
            foreach (var point in spawnPoints)
            {
                float nearest = float.MaxValue;
                foreach (var player in PlayerAgent.All)
                {
                    if (!player.IsDead)
                    {
                        nearest = Mathf.Min(nearest, Vector3.Distance(point.position, player.transform.position));
                    }
                }
                foreach (var ghost in ghosts)
                {
                    nearest = Mathf.Min(nearest, Vector3.Distance(point.position, ghost.transform.position) * 1.5f);
                }
                if (nearest > bestDistance)
                {
                    bestDistance = nearest;
                    best = point;
                }
            }
            return best.position;
        }

        public GhostAgent SpawnGhost(Vector3 position, float yawDegrees)
        {
            if (NavMesh.SamplePosition(position, out var hit, 3f, NavMesh.AllAreas))
            {
                position = hit.position;
            }
            var agent = Instantiate(ghostPrefab, position, Quaternion.Euler(0f, yawDegrees, 0f)).GetComponent<GhostAgent>();
            agent.Init(this, patrolPoints, ghostSeed++);
            ghosts.Add(agent);
            return agent;
        }

        public bool Deliver(LootItem item, PlayerAgent by)
        {
            if (item == null || item.Delivered)
            {
                return false;
            }
            var def = item.Definition;
            if (!Round.TryDeliver(item.ItemId, def.DisplayName, def.Value, by != null ? by.PlayerId : -1))
            {
                return false;
            }
            item.OnDelivered();
            return true;
        }

        public void DamagePlayer(PlayerAgent target, int amount, DamageSource source)
        {
            Round.ApplyDamage(target.PlayerId, amount, source);
        }

        public void GhostTouched(GhostAgent ghost, PlayerAgent victim)
        {
            if (Round.KillByGhost(victim.PlayerId))
            {
                SoundBank.PlayAt(SoundBank.Death, victim.transform.position, 1f);
            }
        }

        public bool RequestExtract(PlayerAgent player)
        {
            if (!van.Contains(player.transform.position + Vector3.up))
            {
                if (player.IsLocal)
                {
                    Hud.Toast("Get to the van to leave.", 2f);
                }
                return false;
            }
            var atVan = new List<int>();
            foreach (var agent in PlayerAgent.All)
            {
                if (!agent.IsDead && van.Contains(agent.transform.position + Vector3.up))
                {
                    atVan.Add(agent.PlayerId);
                }
            }
            return Round.TryExtract(player.PlayerId, atVan);
        }

        public void OnGhostStateChanged(GhostAgent ghost, GhostState previous, GhostState next)
        {
            if (next == GhostState.Chase && ghost.ChaseTargetId == localPlayer.PlayerId && !localPlayer.IsDead)
            {
                Hud.Toast("It sees you! Run or hide!", 2f);
            }
        }

        /// <summary>Changes the local player's colour and remembers it for the next round.</summary>
        public void ChooseColor(int color)
        {
            if (Colors.Change(localPlayer.PlayerId, color))
            {
                PlayerPrefs.SetInt(ColorPrefKey, color);
                ShowColors();
            }
        }

        void ShowColors()
        {
            foreach (var agent in PlayerAgent.All)
            {
                agent.SetColor(PlayerColors.Palette[Colors.Of(agent.PlayerId)]);
            }
        }

        public void SetPaused(bool paused)
        {
            IsPaused = paused && Round.IsPlaying;
            Time.timeScale = IsPaused ? 0f : 1f;
            if (IsPaused)
            {
                KeyboardMouseInput.ReleaseCursor();
            }
        }

        public void PlayAgain()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        void OnItemDelivered(Delivery delivery)
        {
            Hud.Toast($"+${delivery.Value:N0}  {delivery.ItemName} delivered", 2.5f);
            if (Round.TargetReached && Round.Score - delivery.Value < Round.Target)
            {
                Hud.Toast("Target reached! Get in the van and leave.", 4f);
            }
        }

        void OnPlayerDamaged(PlayerRecord player, DamageResult result, DamageSource source)
        {
            var agent = PlayerAgent.Find(player.Id);
            if (agent != null && source.Kind != DamageKind.Ghost)
            {
                SoundBank.PlayAt(SoundBank.Hurt, agent.transform.position, 0.8f);
            }
            if (source.Kind == DamageKind.Ghost)
            {
                return;
            }
            string verb = source.Kind == DamageKind.Shove ? "shoved" : "hit";
            if (player.Id == localPlayer.PlayerId)
            {
                Hud.Toast($"{Round.NameOf(source.AttackerId)} {verb} you (-{result.Applied})", 2f);
                Hud.FlashDamage();
            }
            else
            {
                Hud.Toast($"You {verb} {player.Name} (-{result.Applied}, {player.Health} left)", 2f);
            }
        }

        void OnPlayerDied(PlayerRecord player)
        {
            var agent = PlayerAgent.Find(player.Id);
            if (agent != null)
            {
                agent.MarkDead();
            }
            if (player.Id == localPlayer.PlayerId)
            {
                KeyboardMouseInput.ReleaseCursor();
                if (Round.IsPlaying)
                {
                    Spectator.Begin(this);
                }
                Hud.ShowDeath(player.DeathCause);
            }
            else
            {
                Hud.Toast($"{player.Name} died: {player.DeathCause}", 3f);
            }
        }

        void OnRoundEnded(RoundState round)
        {
            KeyboardMouseInput.ReleaseCursor();
            Hud.ShowResults(round);
        }
    }
}
