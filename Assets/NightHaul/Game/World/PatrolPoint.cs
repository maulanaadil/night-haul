using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>Where ghosts and the stand-in teammate walk between.</summary>
    public sealed class PatrolPoint : MonoBehaviour
    {
        void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.1f, 0.3f);
        }
    }
}
