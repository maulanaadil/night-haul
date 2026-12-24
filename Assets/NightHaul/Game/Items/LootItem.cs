using System.Collections.Generic;
using NightHaul.Core;
using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>A valuable that can be grabbed, carried, dropped, thrown and delivered to the van.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class LootItem : MonoBehaviour
    {
        static readonly List<LootItem> all = new List<LootItem>();
        public static IReadOnlyList<LootItem> All => all;

        const float ThrowDangerSeconds = 2f;
        const float MinImpactNoiseSpeed = 2f;
        static readonly Color HighlightGlow = new Color(0.1f, 0.085f, 0.04f);
        const float HighlightGain = 1.6f;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] string definitionId;
        [SerializeField] int itemId;

        ItemDefinition definition;
        Rigidbody body;
        Renderer[] renderers;
        MaterialPropertyBlock block;
        bool highlighted;
        float dangerousUntil;
        int throwerId = -1;
        float flightSpeed;
        readonly HashSet<PlayerAgent> hitThisThrow = new HashSet<PlayerAgent>();

        public int ItemId => itemId;
        public ItemDefinition Definition => definition ??= ItemCatalog.Find(definitionId);
        public Rigidbody Body => body;
        public PlayerAgent Holder { get; private set; }
        public int LastHolderId { get; private set; } = -1;
        public bool IsHeld => Holder != null;
        public bool Delivered { get; private set; }

        public void Configure(string id, int uniqueId)
        {
            definitionId = id;
            itemId = uniqueId;
            definition = null;
        }

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            renderers = GetComponentsInChildren<Renderer>();
            block = new MaterialPropertyBlock();
            body.mass = Mathf.Max(0.5f, Definition.WeightKg);
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.interpolation = RigidbodyInterpolation.Interpolate;
        }

        void OnEnable() => all.Add(this);

        void OnDisable() => all.Remove(this);

        public void SetHighlighted(bool on)
        {
            if (highlighted == on || renderers == null)
            {
                return;
            }
            highlighted = on;
            foreach (var r in renderers)
            {
                if (on)
                {
                    block.SetColor(BaseColorId, r.sharedMaterial.GetColor(BaseColorId) * HighlightGain + HighlightGlow);
                    r.SetPropertyBlock(block);
                }
                else
                {
                    r.SetPropertyBlock(null);
                }
            }
        }

        public void OnGrabbed(PlayerAgent holder)
        {
            Holder = holder;
            LastHolderId = holder.PlayerId;
            body.useGravity = false;
            body.linearDamping = 4f;
            body.angularDamping = 6f;
            SetHighlighted(false);
            if (holder.IsLocal)
            {
                // Held this close, the flashlight would burn it out. The hands' own light takes over.
                ShowOnLayer(GameLayers.FirstPerson);
            }
            SoundBank.PlayAt(SoundBank.Grab, transform.position, 0.6f);
        }

        public void OnReleased(Vector3 velocity, bool thrown)
        {
            var thrower = Holder;
            Holder = null;
            ShowOnLayer(GameLayers.Item);
            body.useGravity = true;
            body.linearDamping = 0.05f;
            body.angularDamping = 0.3f;
            body.linearVelocity = velocity;
            hitThisThrow.Clear();
            if (thrown && thrower != null)
            {
                throwerId = thrower.PlayerId;
                dangerousUntil = Time.time + ThrowDangerSeconds;
                body.angularVelocity = Random.insideUnitSphere * 4f;
            }
            else
            {
                throwerId = -1;
                dangerousUntil = 0f;
            }
        }

        void ShowOnLayer(int layer)
        {
            foreach (var r in renderers)
            {
                r.gameObject.layer = layer;
            }
        }

        public void OnDelivered()
        {
            Delivered = true;
            Holder = null;
            SoundBank.PlayAt(SoundBank.Chime, transform.position, 0.9f);
            gameObject.SetActive(false);
        }

        void FixedUpdate()
        {
            // Remember the speed before contacts are solved; collision callbacks see the speed after.
            flightSpeed = body.linearVelocity.magnitude;
        }

        void OnCollisionEnter(Collision collision)
        {
            float speed = Mathf.Max(collision.relativeVelocity.magnitude, flightSpeed);
            var agent = collision.collider.GetComponentInParent<PlayerAgent>();
            if (agent != null)
            {
                TryHit(agent, speed);
            }
            if (IsHeld || speed < MinImpactNoiseSpeed)
            {
                return;
            }
            float volume = Mathf.Clamp01(speed / 8f) * Mathf.Clamp(Definition.WeightKg / 6f, 0.4f, 1.2f);
            SoundBank.PlayAt(SoundBank.Thud, transform.position, volume, Random.Range(0.85f, 1.15f));
            GameSession.Current?.Noise.Emit(transform.position, NoiseRules.ItemImpact(speed));
            if (dangerousUntil > 0f && agent == null)
            {
                dangerousUntil = Mathf.Min(dangerousUntil, Time.time + 0.15f);
            }
        }

        void OnTriggerEnter(Collider other)
        {
            var hitbox = other.GetComponent<Hitbox>();
            if (hitbox != null && hitbox.Owner != null)
            {
                TryHit(hitbox.Owner, Mathf.Max(flightSpeed, body.linearVelocity.magnitude));
            }
        }

        void TryHit(PlayerAgent target, float speed)
        {
            if (Time.time > dangerousUntil || target.PlayerId == throwerId || target.IsDead || !hitThisThrow.Add(target))
            {
                return;
            }
            int damage = FriendlyFire.ThrownItemDamage(Definition.WeightKg, speed);
            if (damage <= 0 || GameSession.Current == null)
            {
                return;
            }
            GameSession.Current.DamagePlayer(target, damage, DamageSource.Thrown(throwerId, Definition.DisplayName));
            var push = body.linearVelocity.Flat().normalized * Mathf.Min(4f, speed * 0.4f);
            target.Knockback(push);
        }
    }
}
