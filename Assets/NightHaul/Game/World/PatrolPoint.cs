using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace NightHaul.Game
{
    /// <summary>Where ghosts and the stand-in teammate walk between.</summary>
    public sealed class PatrolPoint : MonoBehaviour
    {
        const int Directions = 8;
        const float Farthest = 2.6f;
        const float Nearest = 1f;
        const float OffTheWall = 0.2f;

        /// <summary>
        /// Where a ghost can wander to while she stays here. Each is a straight walk away,
        /// so she never has to go round through another room to reach the far side of a wall.
        /// </summary>
        public List<System.Numerics.Vector3> SpotsAround()
        {
            var spots = new List<System.Numerics.Vector3>();
            if (!NavMesh.SamplePosition(transform.position, out var middle, 1f, NavMesh.AllAreas))
            {
                return spots;
            }
            for (int i = 0; i < Directions; i++)
            {
                var way = Quaternion.Euler(0f, 360f / Directions * i, 0f) * Vector3.forward;
                bool blocked = NavMesh.Raycast(middle.position, middle.position + way * Farthest, out var edge, NavMesh.AllAreas);
                float reach = blocked ? edge.distance - OffTheWall : Farthest;
                if (reach >= Nearest)
                {
                    spots.Add((middle.position + way * reach).ToNumerics());
                }
            }
            return spots;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.1f, 0.3f);
        }
    }
}
