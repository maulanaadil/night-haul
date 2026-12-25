using System;
using System.Collections.Generic;

namespace NightHaul.Core
{
    public enum RoundPhase
    {
        Waiting,
        Playing,
        Ended,
    }

    public enum RoundOutcome
    {
        None,
        Success,
        Failed,
    }

    public enum RoundEndReason
    {
        None,
        Extracted,
        TimeUp,
        AllDead,
    }

    public enum PlayerFate
    {
        Alive,
        Dead,
        Escaped,
        LeftBehind,
    }

    public enum DamageKind
    {
        Shove,
        ThrownItem,
        Ghost,
    }

    public readonly struct DamageSource
    {
        public readonly DamageKind Kind;
        public readonly int AttackerId;
        public readonly string ItemName;

        public readonly string GhostName;

        DamageSource(DamageKind kind, int attackerId, string itemName, string ghostName = null)
        {
            Kind = kind;
            AttackerId = attackerId;
            ItemName = itemName;
            GhostName = ghostName;
        }

        public static DamageSource Shove(int attackerId) => new DamageSource(DamageKind.Shove, attackerId, null);

        public static DamageSource Thrown(int attackerId, string itemName) => new DamageSource(DamageKind.ThrownItem, attackerId, itemName);

        public static DamageSource Ghost(string name) => new DamageSource(DamageKind.Ghost, -1, null, name);
    }

    public sealed class PlayerRecord
    {
        public readonly int Id;
        public readonly string Name;
        public int Health { get; internal set; }
        public PlayerFate Fate { get; internal set; }
        public string DeathCause { get; internal set; }
        public float DeathTime { get; internal set; }

        public bool Survived => Fate != PlayerFate.Dead;

        internal PlayerRecord(int id, string name, int health)
        {
            Id = id;
            Name = name;
            Health = health;
            Fate = PlayerFate.Alive;
        }
    }

    public readonly struct Delivery
    {
        public readonly int ItemId;
        public readonly string ItemName;
        public readonly int Value;
        public readonly int ByPlayerId;
        public readonly float Time;

        public Delivery(int itemId, string itemName, int value, int byPlayerId, float time)
        {
            ItemId = itemId;
            ItemName = itemName;
            Value = value;
            ByPlayerId = byPlayerId;
            Time = time;
        }
    }

    public readonly struct DamageResult
    {
        public readonly int Applied;
        public readonly bool Killed;

        public DamageResult(int applied, bool killed)
        {
            Applied = applied;
            Killed = killed;
        }

        public static readonly DamageResult None = new DamageResult(0, false);
    }

    /// <summary>
    /// The authoritative state of one round: timer, team score, players and the result.
    /// Plain C# so that one phone (the Photon master client) can own it later.
    /// </summary>
    public sealed class RoundState
    {
        readonly Dictionary<int, PlayerRecord> playersById = new Dictionary<int, PlayerRecord>();
        readonly List<PlayerRecord> players = new List<PlayerRecord>();
        readonly HashSet<int> deliveredItemIds = new HashSet<int>();
        readonly List<Delivery> deliveries = new List<Delivery>();

        public RoundState(RoundConfig config)
        {
            Config = config ?? throw new ArgumentNullException(nameof(config));
        }

        public RoundConfig Config { get; }
        public RoundPhase Phase { get; private set; } = RoundPhase.Waiting;
        public RoundOutcome Outcome { get; private set; } = RoundOutcome.None;
        public RoundEndReason EndReason { get; private set; } = RoundEndReason.None;
        public float Elapsed { get; private set; }
        public int Score { get; private set; }
        public int Target => Config.TargetScore;
        public float TimeRemaining => Math.Max(0f, Config.DurationSeconds - Elapsed);
        public bool IsPlaying => Phase == RoundPhase.Playing;
        public bool TargetReached => Score >= Target;
        public IReadOnlyList<PlayerRecord> Players => players;
        public IReadOnlyList<Delivery> Deliveries => deliveries;
        public int DesiredGhostCount => GhostSpawnSchedule.DesiredCount(Config, Elapsed);

        public event Action<Delivery> ItemDelivered;
        public event Action<PlayerRecord, DamageResult, DamageSource> PlayerDamaged;
        public event Action<PlayerRecord> PlayerDied;
        public event Action<RoundState> RoundEnded;

        public int LivingCount
        {
            get
            {
                int count = 0;
                foreach (var p in players)
                {
                    if (p.Fate == PlayerFate.Alive)
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        public PlayerRecord AddPlayer(int id, string name)
        {
            if (playersById.ContainsKey(id))
            {
                throw new ArgumentException($"Player {id} already joined.", nameof(id));
            }
            if (players.Count >= Config.MaxPlayers)
            {
                throw new InvalidOperationException($"The round is full ({Config.MaxPlayers} players).");
            }
            var record = new PlayerRecord(id, name, Config.MaxHealth);
            playersById.Add(id, record);
            players.Add(record);
            return record;
        }

        /// <summary>Starts the clock. Until then nothing counts: no time, no ghosts, no score.</summary>
        public void Begin()
        {
            if (Phase == RoundPhase.Waiting)
            {
                Phase = RoundPhase.Playing;
            }
        }

        public PlayerRecord GetPlayer(int id) => playersById.TryGetValue(id, out var p) ? p : null;

        public bool IsAlive(int id)
        {
            var p = GetPlayer(id);
            return p != null && p.Fate == PlayerFate.Alive;
        }

        public void Tick(float deltaTime)
        {
            if (!IsPlaying || deltaTime <= 0f)
            {
                return;
            }
            Elapsed += deltaTime;
            if (Elapsed >= Config.DurationSeconds)
            {
                Elapsed = Config.DurationSeconds;
                End(RoundEndReason.TimeUp, RoundOutcome.Failed);
            }
        }

        /// <summary>Counts an item that reached the van. Each item counts once.</summary>
        public bool TryDeliver(int itemId, string itemName, int value, int byPlayerId)
        {
            if (!IsPlaying || value < 0 || !deliveredItemIds.Add(itemId))
            {
                return false;
            }
            Score += value;
            var delivery = new Delivery(itemId, itemName, value, byPlayerId, Elapsed);
            deliveries.Add(delivery);
            ItemDelivered?.Invoke(delivery);
            return true;
        }

        public bool WasDelivered(int itemId) => deliveredItemIds.Contains(itemId);

        public DamageResult ApplyDamage(int targetId, int amount, DamageSource source)
        {
            var target = GetPlayer(targetId);
            if (!IsPlaying || target == null || target.Fate != PlayerFate.Alive || amount <= 0)
            {
                return DamageResult.None;
            }
            int applied = Math.Min(amount, target.Health);
            target.Health -= applied;
            bool killed = target.Health <= 0;
            var result = new DamageResult(applied, killed);
            PlayerDamaged?.Invoke(target, result, source);
            if (killed)
            {
                Die(target, source);
            }
            return result;
        }

        public bool KillByGhost(int targetId, string ghostName = null)
        {
            var target = GetPlayer(targetId);
            if (!IsPlaying || target == null || target.Fate != PlayerFate.Alive)
            {
                return false;
            }
            int applied = target.Health;
            target.Health = 0;
            var source = DamageSource.Ghost(ghostName);
            PlayerDamaged?.Invoke(target, new DamageResult(applied, true), source);
            Die(target, source);
            return true;
        }

        /// <summary>
        /// A living player at the van leaves. Living players in the van escape; the rest are left behind.
        /// The round succeeds only if the team reached the target.
        /// </summary>
        public bool TryExtract(int playerId, ICollection<int> playersAtVan)
        {
            if (!IsPlaying || !IsAlive(playerId))
            {
                return false;
            }
            foreach (var p in players)
            {
                if (p.Fate != PlayerFate.Alive)
                {
                    continue;
                }
                bool atVan = p.Id == playerId || (playersAtVan != null && playersAtVan.Contains(p.Id));
                p.Fate = atVan ? PlayerFate.Escaped : PlayerFate.LeftBehind;
            }
            End(RoundEndReason.Extracted, TargetReached ? RoundOutcome.Success : RoundOutcome.Failed);
            return true;
        }

        public string NameOf(int playerId) => GetPlayer(playerId)?.Name ?? "Someone";

        public string DescribeCause(DamageSource source)
        {
            switch (source.Kind)
            {
                case DamageKind.Ghost:
                    return $"Caught by {source.GhostName ?? "a ghost"}";
                case DamageKind.Shove:
                    return $"Shoved by {NameOf(source.AttackerId)}";
                case DamageKind.ThrownItem:
                    return $"Hit by a {source.ItemName ?? "thrown item"} thrown by {NameOf(source.AttackerId)}";
                default:
                    return "Unknown";
            }
        }

        void Die(PlayerRecord target, DamageSource source)
        {
            target.Fate = PlayerFate.Dead;
            target.DeathCause = DescribeCause(source);
            target.DeathTime = Elapsed;
            PlayerDied?.Invoke(target);
            if (LivingCount == 0)
            {
                End(RoundEndReason.AllDead, RoundOutcome.Failed);
            }
        }

        void End(RoundEndReason reason, RoundOutcome outcome)
        {
            if (!IsPlaying)
            {
                return;
            }
            Phase = RoundPhase.Ended;
            EndReason = reason;
            Outcome = outcome;
            RoundEnded?.Invoke(this);
        }
    }
}
