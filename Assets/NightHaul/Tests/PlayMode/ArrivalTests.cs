using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NightHaul.Core;
using NightHaul.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NightHaul.Tests
{
    /// <summary>What happens when a ghost comes in: the front door, the hunt, and what she can hear.</summary>
    public class ArrivalTests : GameTestBase
    {
        static readonly Vector3 LivingRoom = new Vector3(-5f, 0.05f, 4.8f);

        protected override bool WithTeammate => false;

        void LetOneGhostIn(float doorSeconds)
        {
            var config = Session.Round.Config;
            config.FrontDoorShutSeconds = doorSeconds;
            config.GhostIntervalSeconds = 100000f;
            config.FirstGhostDelaySeconds = 0f;
            config.ArrivalPauseSeconds = 0.5f;
        }

        [UnityTest]
        public IEnumerator The_front_door_slams_behind_a_ghost_and_opens_again()
        {
            Player.Teleport(LivingRoom, 0f);
            yield return Frames(2);
            Assert.IsFalse(Session.FrontDoor.IsShut);
            LetOneGhostIn(4.5f);
            yield return WaitFor(() => Session.FrontDoor.IsShut, 1f, "the front door to shut");
            var ghost = Session.Ghosts.Single();
            Assert.Less((ghost.transform.position - new Vector3(0f, 0f, 0.7f)).magnitude, 1f, "She comes in through the front door.");
            Assert.AreEqual(GhostState.Notice, ghost.State, "She stands there first, so you can hide.");
            StringAssert.Contains("Hide", Session.Hud.LastToast);
            yield return WaitFor(() => ghost.State != GhostState.Notice, 3f, "her to come after you");
            ghost.enabled = false;

            Player.Teleport(new Vector3(0f, 0.05f, 1.6f), 180f);
            Input.HeldMove = Vector2.up;
            yield return new WaitForSeconds(1f);
            Assert.Greater(PlayerAgent.transform.position.z, 0f, "Nobody gets out while it is shut.");
            yield return WaitFor(() => !Session.FrontDoor.IsShut, 4f, "the front door to open");
            yield return WaitFor(() => PlayerAgent.transform.position.z < -1f, 3f, "the player to walk out");
            Input.HeldMove = Vector2.zero;
        }

        [UnityTest]
        public IEnumerator The_front_door_waits_until_the_doorway_is_clear()
        {
            Player.Teleport(new Vector3(0f, 0.05f, 0f), 0f);
            Session.FrontDoor.Shut(10f);
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(Session.FrontDoor.IsShut, "It never shuts on someone.");
            Player.Teleport(LivingRoom, 0f);
            yield return Frames(3);
            Assert.IsTrue(Session.FrontDoor.IsShut);
        }

        [UnityTest]
        public IEnumerator The_front_door_stays_open_when_nobody_is_inside()
        {
            LetOneGhostIn(5f);
            yield return WaitFor(() => Session.Ghosts.Count == 1, 1f, "a ghost to arrive");
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(Session.FrontDoor.IsShut);
        }

        [UnityTest]
        public IEnumerator She_never_arrives_right_next_to_you()
        {
            Player.Teleport(new Vector3(-0.8f, 0.05f, 2.4f), 180f);
            yield return Frames(2);
            LetOneGhostIn(5f);
            yield return WaitFor(() => Session.Ghosts.Count == 1, 1f, "a ghost to arrive");
            Assert.Greater(Vector3.Distance(Session.Ghosts[0].transform.position, PlayerAgent.transform.position), 5f);
        }

        [UnityTest]
        public IEnumerator Hiding_in_time_saves_you_while_she_searches_the_room()
        {
            var (front, closet) = InFrontOf(Hideout("Coat closet"));
            yield return StandAndAim(front, closet);
            LetOneGhostIn(20f);
            yield return WaitFor(() => Session.Ghosts.Count == 1, 1f, "a ghost to arrive");
            var ghost = Session.Ghosts[0];
            Input.PressContext();
            yield return Frames(2);
            Assert.IsTrue(PlayerAgent.IsHidden);

            float closest = float.MaxValue;
            float end = Time.time + 16f;
            while (Time.time < end)
            {
                closest = Mathf.Min(closest, (ghost.transform.position - PlayerAgent.transform.position).Flat().magnitude);
                Assert.AreNotEqual(GhostState.Chase, ghost.State);
                Assert.IsFalse(PlayerAgent.IsDead);
                yield return null;
            }
            Assert.Less(closest, 2.6f, "She stops right in front of the closet.");
        }

        [UnityTest]
        public IEnumerator She_hears_you_walk_behind_her_but_not_crouch([Values(false, true)] bool crouch)
        {
            Player.Teleport(new Vector3(-0.9f, 0.05f, 1.4f), 90f);
            Player.SetFlashlight(false);
            PlayerAgent.Crouched = crouch;
            var ghost = Session.SpawnGhost(new Vector3(-0.9f, 0f, 4.3f), 0f);
            ghost.GetComponent<UnityEngine.AI.NavMeshAgent>().speed = 0f;
            yield return null;
            // Up and down on the spot, just out of the reach of her other senses.
            float end = Time.time + 1.6f;
            bool noticed = false;
            while (Time.time < end && !noticed)
            {
                ghost.Warp(new Vector3(-0.9f, 0f, 4.3f), 0f);
                Input.HeldMove = new Vector2(0f, Mathf.Sin(Time.time * 9f) > 0f ? 1f : -1f);
                yield return null;
                noticed = ghost.History.Contains(GhostState.Notice);
            }
            Input.HeldMove = Vector2.zero;
            Assert.AreEqual(!crouch, noticed);
        }

        [UnityTest]
        public IEnumerator One_ghosts_shriek_brings_another()
        {
            Player.Teleport(new Vector3(-0.8f, 0.05f, 4.6f), 0f);
            yield return Frames(2);
            var far = Session.SpawnGhost(new Vector3(-6.4f, 0f, 9.6f), 180f);
            var finder = SpawnGhostFacing(new Vector3(-0.8f, 0f, 8.6f), PlayerAgent.transform.position);
            yield return WaitFor(() => finder.State == GhostState.Chase, 3f, "the first ghost to find the player");
            yield return WaitFor(() => far.State != GhostState.Patrol, 1f, "the second ghost to hear it");
        }

        [UnityTest]
        public IEnumerator Her_face_follows_what_she_is_after()
        {
            Player.Teleport(LivingRoom, 0f);
            var ghost = Session.SpawnGhost(new Vector3(-0.9f, 0f, 9f), 0f);
            yield return null;
            ghost.enabled = false;
            var figure = ghost.GetComponentInChildren<GhostFigure>();
            var head = figure.GetComponentsInChildren<Transform>().First(t => t.name.EndsWith("Head"));
            float TurnOf(Vector3 place)
            {
                figure.LookAt(place);
                for (int i = 0; i < 60; i++)
                {
                    figure.Animate(GhostState.Search, 0.05f);
                }
                return head.eulerAngles.y;
            }
            var side = ghost.transform.right * 3f + Vector3.up * 1.5f + ghost.transform.forward * 3f;
            float right = TurnOf(ghost.transform.position + side);
            float left = TurnOf(ghost.transform.position + Vector3.Scale(side, new Vector3(-1f, 1f, 1f)));
            Assert.Greater(Mathf.DeltaAngle(left, right), 50f);
        }

        [UnityTest]
        public IEnumerator Steps_sound_like_the_floor_you_are_on()
        {
            var floors = new Dictionary<Surface, Vector3>
            {
                { Surface.Wood, new Vector3(-4.6f, 0.05f, 1.6f) }, { Surface.Hard, new Vector3(-3.2f, 0.05f, 9.4f) },
                { Surface.Stairs, new Vector3(1.15f, 1.7f, 5.2f) }, { Surface.Garden, new Vector3(-5f, 0.05f, -3.6f) },
            };
            foreach (var (surface, place) in floors)
            {
                Player.Teleport(place, 0f);
                yield return Frames(2);
                Input.HeldMove = Vector2.up;
                yield return new WaitForSeconds(0.2f);
                Input.HeldMove = Vector2.zero;
                yield return Frames(2);
                Assert.AreEqual(surface, Player.GetComponent<Footsteps>().LastSurface);
                foreach (bool running in new[] { false, true })
                {
                    var clips = Session.Audio.StepsOn(surface, running);
                    Assert.GreaterOrEqual(clips.Length, 5);
                    CollectionAssert.AllItemsAreNotNull(clips);
                }
            }
        }
    }
}
