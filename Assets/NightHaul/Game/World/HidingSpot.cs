using NightHaul.Core;
using UnityEngine;

namespace NightHaul.Game
{
    public enum HidingKind
    {
        Closet,
        UnderBed,
    }

    /// <summary>A closet or a bed. While inside, ghosts cannot see or touch you, though one may stop in front and stare.</summary>
    public sealed class HidingSpot : MonoBehaviour
    {
        [SerializeField] HidingKind kind;
        [SerializeField] Transform viewPoint;
        [SerializeField] Transform exitPoint;
        [SerializeField] string label = "Closet";

        public HidingKind Kind => kind;
        public Transform ViewPoint => viewPoint;
        public Transform ExitPoint => exitPoint;
        public string Label => label;
        public PlayerAgent Occupant { get; private set; }
        public bool IsFree => Occupant == null;

        public void Configure(HidingKind hidingKind, string displayLabel, Transform view, Transform exit)
        {
            kind = hidingKind;
            label = displayLabel;
            viewPoint = view;
            exitPoint = exit;
        }

        /// <summary>A step back from where a player comes out, so she never stands on the way.</summary>
        public HidingPlace SeenByGhosts()
        {
            var away = (exitPoint.position - transform.position).Flat().normalized;
            return new HidingPlace((exitPoint.position + away * 0.7f).ToNumerics(), viewPoint.position.ToNumerics());
        }

        public bool TryOccupy(PlayerAgent agent)
        {
            if (!IsFree)
            {
                return false;
            }
            Occupant = agent;
            return true;
        }

        public void Vacate(PlayerAgent agent)
        {
            if (Occupant == agent)
            {
                Occupant = null;
            }
        }
    }
}
