using UnityEngine;

namespace NightHaul.Game
{
    public enum ContextAction
    {
        None,
        Grab,
        Drop,
        Deliver,
        Hide,
        LeaveHiding,
    }

    /// <summary>
    /// Finds what the player is aiming at and decides what the context button does.
    /// Aiming is forgiving: anything close to the centre of the screen counts.
    /// </summary>
    public sealed class Interactor : MonoBehaviour
    {
        const float Reach = 2.6f;
        const float AimConeDegrees = 22f;

        readonly Collider[] overlap = new Collider[24];
        PlayerController controller;
        PlayerAgent agent;
        ItemCarrier carrier;
        LootItem highlighted;

        public ContextAction Action { get; private set; }
        public LootItem FocusedItem { get; private set; }
        public HidingSpot FocusedSpot { get; private set; }
        public bool AtVan { get; private set; }

        void Awake()
        {
            controller = GetComponent<PlayerController>();
            agent = GetComponent<PlayerAgent>();
            carrier = GetComponent<ItemCarrier>();
        }

        void Update()
        {
            var session = GameSession.Current;
            AtVan = session != null && session.Van != null && session.Van.Contains(transform.position + Vector3.up);
            FocusedItem = null;
            FocusedSpot = null;
            Action = ContextAction.None;

            if (agent.IsDead || session == null || !session.Round.IsPlaying)
            {
                SetHighlight(null);
                return;
            }
            if (controller.HidingIn != null)
            {
                Action = ContextAction.LeaveHiding;
                SetHighlight(null);
                return;
            }
            if (carrier.HasItem)
            {
                Action = AtVan ? ContextAction.Deliver : ContextAction.Drop;
                SetHighlight(null);
                return;
            }

            FindFocus();
            if (FocusedItem != null)
            {
                Action = ContextAction.Grab;
            }
            else if (FocusedSpot != null)
            {
                Action = ContextAction.Hide;
            }
            SetHighlight(FocusedItem);
        }

        public void Perform()
        {
            switch (Action)
            {
                case ContextAction.Grab:
                    carrier.Grab(FocusedItem);
                    break;
                case ContextAction.Drop:
                    carrier.Drop(controller.View.transform.forward * 0.5f);
                    break;
                case ContextAction.Deliver:
                    carrier.DeliverHeld();
                    break;
                case ContextAction.Hide:
                    controller.EnterHiding(FocusedSpot);
                    break;
                case ContextAction.LeaveHiding:
                    controller.ExitHiding();
                    break;
            }
        }

        void FindFocus()
        {
            var eye = controller.View.transform;
            var origin = eye.position;
            var forward = eye.forward;
            int count = Physics.OverlapSphereNonAlloc(origin + forward * (Reach * 0.5f), Reach * 0.6f, overlap,
                GameLayers.Interactables, QueryTriggerInteraction.Ignore);

            float bestScore = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var col = overlap[i];
                var item = col.GetComponentInParent<LootItem>();
                var spot = item == null ? col.GetComponentInParent<HidingSpot>() : null;
                if (item == null && (spot == null || !spot.IsFree))
                {
                    continue;
                }
                if (item != null && (item.IsHeld || item.Delivered))
                {
                    continue;
                }
                var point = col.ClosestPoint(origin);
                if (point == origin)
                {
                    point = col.bounds.center;
                }
                var toPoint = point - origin;
                float distance = toPoint.magnitude;
                if (distance > Reach)
                {
                    continue;
                }
                var toCenter = col.bounds.center - origin;
                float angle = Mathf.Min(Vector3.Angle(forward, toCenter), Vector3.Angle(forward, toPoint));
                if (angle > AimConeDegrees || !HasLineOfSight(origin, col))
                {
                    continue;
                }
                // Items win over hiding spots; then the one closest to the crosshair.
                float score = angle + distance * 2f + (item != null ? 0f : 30f);
                if (score < bestScore)
                {
                    bestScore = score;
                    FocusedItem = item;
                    FocusedSpot = spot;
                }
            }
        }

        static bool HasLineOfSight(Vector3 origin, Collider target)
        {
            var center = target.bounds.center;
            if (!Physics.Linecast(origin, center, out var hit, GameLayers.SightBlockers, QueryTriggerInteraction.Ignore))
            {
                return true;
            }
            if (hit.collider == target)
            {
                return true;
            }
            var spot = target.GetComponentInParent<HidingSpot>();
            return spot != null && hit.collider.GetComponentInParent<HidingSpot>() == spot;
        }

        void SetHighlight(LootItem item)
        {
            if (highlighted == item)
            {
                return;
            }
            if (highlighted != null)
            {
                highlighted.SetHighlighted(false);
            }
            highlighted = item;
            if (highlighted != null)
            {
                highlighted.SetHighlighted(true);
            }
        }
    }
}
