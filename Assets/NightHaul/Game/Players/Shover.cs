using NightHaul.Core;
using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>Shoves a teammate in front of you, or knocks loose items around.</summary>
    public sealed class Shover : MonoBehaviour
    {
        PlayerAgent self;
        float readyAt;

        public float CooldownRemaining => Mathf.Max(0f, readyAt - Time.time);

        void Awake() => self = GetComponent<PlayerAgent>();

        public bool TryShove()
        {
            if (Time.time < readyAt || self.IsDead || GameSession.Current == null)
            {
                return false;
            }
            readyAt = Time.time + FriendlyFire.ShoveCooldownSeconds;
            SoundBank.PlayAt(SoundBank.Whoosh, transform.position, 0.5f, 1.3f);
            GameSession.Current.Noise.Emit(transform.position, NoiseRules.Shove);

            var target = FindTarget();
            var forward = transform.forward.Flat().normalized;
            if (target != null)
            {
                GameSession.Current.DamagePlayer(target, FriendlyFire.ShoveDamage, DamageSource.Shove(self.PlayerId));
                target.Knockback(forward * FriendlyFire.ShovePushSpeed + Vector3.up * 0.5f);
                return true;
            }
            PushItems(forward);
            return false;
        }

        PlayerAgent FindTarget()
        {
            PlayerAgent best = null;
            float bestDistance = float.MaxValue;
            var forward = transform.forward.Flat().normalized;
            foreach (var other in PlayerAgent.All)
            {
                if (other == self || other.IsDead || other.IsHidden)
                {
                    continue;
                }
                var to = (other.transform.position - transform.position).Flat();
                float distance = to.magnitude;
                if (distance > FriendlyFire.ShoveRange || distance < 0.01f)
                {
                    continue;
                }
                if (Vector3.Angle(forward, to) > FriendlyFire.ShoveHalfAngleDegrees)
                {
                    continue;
                }
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = other;
                }
            }
            return best;
        }

        void PushItems(Vector3 forward)
        {
            foreach (var item in LootItem.All)
            {
                if (item.IsHeld)
                {
                    continue;
                }
                var to = (item.transform.position - transform.position).Flat();
                if (to.magnitude <= FriendlyFire.ShoveRange && Vector3.Angle(forward, to) <= FriendlyFire.ShoveHalfAngleDegrees)
                {
                    item.Body.AddForce((forward + Vector3.up * 0.3f) * 4f, ForceMode.VelocityChange);
                }
            }
        }
    }
}
