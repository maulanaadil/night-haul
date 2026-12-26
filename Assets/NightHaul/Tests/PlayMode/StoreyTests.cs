using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NightHaul.Core;
using NightHaul.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace NightHaul.Tests
{
    /// <summary>The basement, ground floor and upstairs are joined up for people and for ghosts.</summary>
    public class StoreyTests : GameTestBase
    {
        static readonly Vector3 HallFoot = new Vector3(1.15f, 0f, 2.7f);
        static readonly Vector3 LandingTop = new Vector3(1.15f, 3f, 8.3f);
        static readonly Vector3 CellarDoor = new Vector3(1.15f, 0f, 8.3f);
        static readonly Vector3 CellarFoot = new Vector3(1.15f, -3f, 2.7f);

        [UnityTest]
        public IEnumerator Everything_can_be_reached_on_foot_from_the_van()
        {
            var places = new List<(string Name, Vector3 At, float Slack)>();
            places.AddRange(LootItem.All.Select(i => (i.name, i.transform.position, 1.4f)));
            places.AddRange(Object.FindObjectsByType<PatrolPoint>(FindObjectsSortMode.None).Select(m => ("patrol point", m.transform.position, 0.3f)));
            places.AddRange(Object.FindObjectsByType<GhostSpawnPoint>(FindObjectsSortMode.None).Select(m => ("ghost spawn", m.transform.position, 0.3f)));
            places.AddRange(Object.FindObjectsByType<HidingSpot>(FindObjectsSortMode.None).Select(h => (h.Label, h.ExitPoint.position, 0.3f)));
            places.AddRange(HousePlan.Rooms.Select(r => (r.Name, CentreOf(r), 0.3f)));
            yield return null;

            Assert.IsTrue(NavMesh.SamplePosition(Session.Van.transform.position.Flat(), out var van, 1.5f, NavMesh.AllAreas));
            var problems = new List<string>();
            foreach (var (name, at, slack) in places)
            {
                var floor = new Vector3(at.x, Mathf.Floor((at.y + 0.2f) / HousePlan.StoreyHeight) * HousePlan.StoreyHeight, at.z);
                if (!NavMesh.SamplePosition(floor, out var near, slack, NavMesh.AllAreas) || Mathf.Abs(near.position.y - floor.y) > 0.3f)
                {
                    problems.Add($"{name}: no floor to stand on near {at}");
                    continue;
                }
                var path = new NavMeshPath();
                NavMesh.CalculatePath(van.position, near.position, NavMesh.AllAreas, path);
                if (path.status != NavMeshPathStatus.PathComplete)
                {
                    problems.Add($"{name}: no way to {at}");
                }
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        /// <summary>A room is only reachable if its middle is; furniture may fill the exact centre, so look round it.</summary>
        static Vector3 CentreOf(HousePlan.Room room)
        {
            for (float reach = 0f; reach < 2f; reach += 0.25f)
            {
                foreach (var side in new[] { Vector2.zero, Vector2.up, Vector2.down, Vector2.left, Vector2.right })
                {
                    var at = room.Floor.center + side * reach;
                    var place = new Vector3(at.x, room.Y, at.y);
                    if (NavMesh.SamplePosition(place, out var hit, 0.2f, NavMesh.AllAreas) && Mathf.Abs(hit.position.y - room.Y) < 0.2f)
                    {
                        return place;
                    }
                }
            }
            return new Vector3(room.Floor.center.x, room.Y, room.Floor.center.y);
        }

        [UnityTest]
        public IEnumerator You_can_walk_and_run_up_and_down_both_flights()
        {
            foreach (bool run in new[] { false, true })
            {
                yield return Climb(HallFoot, LandingTop, run);
                yield return Climb(LandingTop, HallFoot, run);
                yield return Climb(CellarDoor, CellarFoot, run);
                yield return Climb(CellarFoot, CellarDoor, run);
            }
        }

        [UnityTest]
        public IEnumerator Loot_can_be_carried_on_the_stairs([Values("vase", "painting", "safe")] string id)
        {
            var item = Item(id);
            yield return Lift(item, LandingTop + new Vector3(0f, 0f, 1f));
            yield return Climb(LandingTop, HallFoot, false);
            Assert.AreSame(item, Carrier.Held, "Still in hand at the bottom of the stairs.");
            yield return Climb(CellarFoot, CellarDoor, false);
            Assert.AreSame(item, Carrier.Held, "Still in hand at the top of the cellar steps.");
        }

        IEnumerator Lift(LootItem item, Vector3 from)
        {
            item.Body.position = from + Vector3.up * item.Definition.SizeY * 0.5f;
            item.transform.position = item.Body.position;
            yield return new WaitForSeconds(0.3f);
            yield return StandAndAim(from + new Vector3(-1f, 0.05f, 0f), item.transform.position);
            Input.PressContext();
            yield return Frames(3);
            Assert.AreSame(item, Carrier.Held);
        }

        IEnumerator Climb(Vector3 from, Vector3 to, bool run)
        {
            var start = (to - from).Flat();
            Player.Teleport(from + Vector3.up * 0.05f, Mathf.Atan2(start.x, start.z) * Mathf.Rad2Deg);
            Input.HeldRun = run;
            yield return Frames(3);
            var body = Player.GetComponent<CharacterController>();
            int frames = 0, airborne = 0;
            float end = Time.time + 8f;
            while ((PlayerAgent.transform.position - to).Flat().magnitude > 0.35f)
            {
                Assert.Less(Time.time, end, $"Stuck at {PlayerAgent.transform.position} on the way from {from} to {to} (run: {run}).");
                var way = (to - PlayerAgent.transform.position).Flat();
                Input.Look(new Vector2(Mathf.DeltaAngle(Player.Yaw, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg), 0f));
                Input.HeldMove = Vector2.up;
                yield return null;
                frames++;
                airborne += body.isGrounded ? 0 : 1;
            }
            Input.HeldMove = Vector2.zero;
            Input.HeldRun = false;
            yield return Frames(2);
            Assert.AreEqual(to.y, PlayerAgent.transform.position.y, 0.15f, $"Ended on the wrong floor (from {from} to {to}).");
            Assert.Less(airborne, frames * 0.1f + 2f, $"Hopping instead of walking (from {from} to {to}, run: {run}).");
        }

        [UnityTest]
        public IEnumerator A_ghost_follows_you_up_the_stairs()
        {
            Player.Teleport(new Vector3(1.15f, 0.05f, 2.7f), 0f);
            yield return Frames(2);
            var ghost = SpawnGhostFacing(new Vector3(-1f, 0f, 0.9f), PlayerAgent.transform.position);
            yield return WaitFor(() => ghost.State == GhostState.Chase, 3f, "ghost to start chasing");
            Player.Teleport(new Vector3(1.15f, 2.6f, 6.9f), 0f);
            yield return WaitFor(() => ghost.transform.position.y > 1.5f || PlayerAgent.IsDead, 6f, "ghost to climb the stairs");
        }

        [UnityTest]
        public IEnumerator A_ghost_on_the_floor_above_neither_sees_nor_touches_you()
        {
            Player.Teleport(new Vector3(-5f, 0.05f, 4.8f), 0f);
            yield return Frames(2);
            var ghost = SpawnGhostFacing(new Vector3(-5f, 3f, 4.4f), new Vector3(-5f, 3f, 8f));
            yield return Frames(2);
            Assert.AreEqual(3f, ghost.transform.position.y, 0.2f, "It stands upstairs.");
            float end = Time.time + 2f;
            while (Time.time < end)
            {
                Assert.AreNotEqual(GhostState.Chase, ghost.State);
                Assert.IsFalse(PlayerAgent.IsDead);
                yield return null;
            }
        }
    }
}
