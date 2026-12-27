using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>The van's loading area: the extraction point. Items left here are counted.</summary>
    public sealed class DeliveryZone : MonoBehaviour
    {
        const float MaxDeliverSpeedSqr = 4f;

        [SerializeField] Vector3 size = new Vector3(4.4f, 2.6f, 3.4f);

        public Bounds Bounds => new Bounds(transform.position, size);

        public void Configure(Vector3 zoneSize) => size = zoneSize;

        public bool Contains(Vector3 position) => Bounds.Contains(position);

        void Update()
        {
            var session = GameSession.Current;
            if (session == null || !session.Round.IsPlaying)
            {
                return;
            }
            var items = LootItem.All;
            for (int i = items.Count - 1; i >= 0; i--)
            {
                var item = items[i];
                if (item.IsHeld || item.Delivered || !Contains(item.transform.position))
                {
                    continue;
                }
                if (item.Body.linearVelocity.sqrMagnitude < MaxDeliverSpeedSqr)
                {
                    session.Deliver(item, PlayerAgent.Find(item.LastHolderId));
                }
            }
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.35f);
            Gizmos.DrawCube(transform.position, size);
        }
    }
}
