using System.Collections.Generic;
using System.Linq;
using NightHaul.Core;
using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>Lets the next kuntilanak into the house.</summary>
    static class GhostArrival
    {
        /// <summary>No closer than this to anyone, or she would catch them at once.</summary>
        const float SafeDistance = 5.5f;

        static readonly Vector3 JustInside = new Vector3(0f, 0f, 0.7f);

        /// <summary>
        /// If someone is inside, she walks in through the front door, it slams behind her,
        /// and she goes to look in a room near theirs. Going straight to them would leave no way out.
        /// </summary>
        public static void Next(GameSession session, IReadOnlyList<Transform> spawnPoints)
        {
            var prey = AnyoneInside();
            var config = session.Round.Config;
            if (!FrontDoorRules.ShouldShut(config, session.Round.TimeRemaining, prey != null))
            {
                var arrived = session.SpawnGhost(FarthestFromAll(session, spawnPoints), 0f);
                session.Hud.Toast($"{arrived.DisplayName} is in the house.", 3.5f);
                return;
            }
            bool byTheDoor = DistanceToPlayers(JustInside) >= SafeDistance;
            var ghost = session.SpawnGhost(byTheDoor ? JustInside : FarthestFromAll(session, spawnPoints), 0f);
            ghost.Arrive(NextRoomTo(prey.transform.position, session.PatrolPoints), config.ArrivalPauseSeconds);
            session.FrontDoor.Shut(config.FrontDoorShutSeconds);
            session.Hud.Toast($"{ghost.DisplayName} is in the house and the front door slams shut. Hide!", 5f);
        }

        static PlayerAgent AnyoneInside()
        {
            foreach (var player in PlayerAgent.All)
            {
                if (!player.IsDead && HousePlan.IsInside(player.transform.position))
                {
                    return player;
                }
            }
            return null;
        }

        /// <summary>The patrol point nearest to someone is most likely in the room they are in, so this takes the one after it.</summary>
        static Vector3 NextRoomTo(Vector3 prey, IReadOnlyList<System.Numerics.Vector3> patrolPoints) =>
            patrolPoints.OrderBy(p => NoiseRules.Distance(p, prey.ToNumerics())).Skip(1).First().ToUnity();

        static float DistanceToPlayers(Vector3 place)
        {
            float nearest = float.MaxValue;
            foreach (var player in PlayerAgent.All)
            {
                if (!player.IsDead)
                {
                    nearest = Mathf.Min(nearest, Vector3.Distance(place, player.transform.position));
                }
            }
            return nearest;
        }

        static Vector3 FarthestFromAll(GameSession session, IReadOnlyList<Transform> spawnPoints)
        {
            var best = spawnPoints[0].position;
            float bestDistance = -1f;
            foreach (var point in spawnPoints)
            {
                float nearest = DistanceToPlayers(point.position);
                foreach (var ghost in session.Ghosts)
                {
                    nearest = Mathf.Min(nearest, Vector3.Distance(point.position, ghost.transform.position) * 1.5f);
                }
                if (nearest > bestDistance)
                {
                    bestDistance = nearest;
                    best = point.position;
                }
            }
            return best;
        }
    }
}
