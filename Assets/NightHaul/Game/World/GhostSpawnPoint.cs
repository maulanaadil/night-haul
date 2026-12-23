using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>Where new ghosts appear. The one furthest from living players is used.</summary>
    public sealed class GhostSpawnPoint : MonoBehaviour
    {
        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.3f, 0.3f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up, 0.5f);
        }
    }
}
