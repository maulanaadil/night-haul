using NightHaul.Core;
using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>Holds one item in front of the player. The item follows with physics so it bumps into walls.</summary>
    public sealed class ItemCarrier : MonoBehaviour
    {
        const float FollowGain = 14f;
        const float MaxFollowSpeed = 14f;
        const float SnagDistance = 2.2f;

        [SerializeField] Transform holdPoint;
        [SerializeField] Transform aim;

        PlayerAgent owner;
        Collider[] ownerColliders;

        public LootItem Held { get; private set; }
        public bool HasItem => Held != null;
        public float SpeedMultiplier => Held != null ? CarryRules.SpeedMultiplier(Held.Definition.WeightKg) : 1f;
        public bool CanRun => Held == null || CarryRules.CanRun(Held.Definition.WeightKg);

        public void Configure(Transform hold, Transform aimTransform)
        {
            holdPoint = hold;
            aim = aimTransform;
        }

        void Awake()
        {
            owner = GetComponent<PlayerAgent>();
            ownerColliders = GetComponentsInChildren<Collider>(true);
        }

        public bool Grab(LootItem item)
        {
            if (Held != null || item == null || item.IsHeld || item.Delivered || owner.IsDead)
            {
                return false;
            }
            Held = item;
            SetIgnoreOwner(item, true);
            item.OnGrabbed(owner);
            return true;
        }

        public void Drop(Vector3 extraVelocity)
        {
            Release(extraVelocity, false);
        }

        public void Throw()
        {
            if (Held == null)
            {
                return;
            }
            float speed = CarryRules.ThrowSpeed(Held.Definition.WeightKg);
            var velocity = aim.forward * speed + Vector3.up * 1.2f;
            Release(velocity, true);
            SoundBank.PlayAt(SoundBank.Whoosh, transform.position, 0.7f);
        }

        /// <summary>Hands the held item to the van. Returns false if it wasn't counted.</summary>
        public bool DeliverHeld()
        {
            if (Held == null || GameSession.Current == null)
            {
                return false;
            }
            var item = Held;
            if (!GameSession.Current.Deliver(item, owner))
            {
                return false;
            }
            Held = null;
            return true;
        }

        /// <summary>Moves the held item straight to the hands, e.g. after a teleport.</summary>
        public void SnapHeldToHands()
        {
            if (Held == null)
            {
                return;
            }
            var target = HoldTarget();
            Held.Body.position = target;
            Held.transform.position = target;
            Held.Body.linearVelocity = Vector3.zero;
        }

        /// <summary>Bigger items hang lower and further out so they don't cover the crosshair.</summary>
        Vector3 HoldTarget()
        {
            var def = Held.Definition;
            float extent = Mathf.Max(def.SizeX, def.SizeZ);
            return holdPoint.position + aim.forward * (extent * 0.6f) - aim.up * (def.SizeY * 0.5f);
        }

        void Release(Vector3 velocity, bool thrown)
        {
            if (Held == null)
            {
                return;
            }
            var item = Held;
            Held = null;
            item.OnReleased(velocity, thrown);
            if (isActiveAndEnabled)
            {
                StartCoroutine(RestoreCollisions(item, thrown ? 0.35f : 0.6f));
            }
            else
            {
                SetIgnoreOwner(item, false);
            }
        }

        System.Collections.IEnumerator RestoreCollisions(LootItem item, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (item != null)
            {
                SetIgnoreOwner(item, false);
            }
        }

        void SetIgnoreOwner(LootItem item, bool ignore)
        {
            var itemColliders = item.GetComponentsInChildren<Collider>(true);
            foreach (var a in itemColliders)
            {
                foreach (var b in ownerColliders)
                {
                    if (a != null && b != null && a.enabled && b.enabled && !b.isTrigger)
                    {
                        Physics.IgnoreCollision(a, b, ignore);
                    }
                }
            }
        }

        void FixedUpdate()
        {
            if (Held == null)
            {
                return;
            }
            if (Held.Delivered || !Held.gameObject.activeInHierarchy)
            {
                Held = null;
                return;
            }
            var body = Held.Body;
            var offset = HoldTarget() - body.position;
            if (offset.magnitude > SnagDistance)
            {
                Drop(Vector3.zero);
                return;
            }
            body.linearVelocity = Vector3.ClampMagnitude(offset * FollowGain, MaxFollowSpeed);
            var targetRotation = Quaternion.Euler(0f, holdPoint.eulerAngles.y, 0f);
            body.MoveRotation(Quaternion.Slerp(body.rotation, targetRotation, 0.2f));
        }
    }
}
