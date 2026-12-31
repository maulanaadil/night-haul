using System.Collections;
using System.Linq;
using NightHaul.Core;
using NightHaul.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace NightHaul.Tests
{
    /// <summary>What the house does by itself, and that none of it can hurt or give away a player.</summary>
    public class HauntingTests : GameTestBase
    {
        static readonly Vector3 Hall = new Vector3(-0.85f, 0.05f, 1.6f);

        protected override bool WithTeammate => false;
        protected override bool Haunted => true;

        static LightFlicker Lamp(string name) => Object.FindObjectsByType<LightFlicker>(FindObjectsSortMode.None).First(l => l.name == name);

        [UnityTest]
        public IEnumerator The_figure_vanishes_and_touches_nobody()
        {
            Player.Teleport(Hall, 0f);
            Session.Haunting.enabled = false;
            yield return Frames(3);
            Assert.IsTrue(Session.Haunting.Play(Haunt.Figure), "The hall is long enough for her to stand in.");
            var figure = Session.Haunting.Figure;
            Assert.IsTrue(figure.IsShowing);
            Assert.IsEmpty(Session.Ghosts, "She is not one of the round's ghosts.");
            yield return WaitFor(() => !figure.IsShowing, 4f, "her to vanish");
            Assert.IsFalse(PlayerAgent.IsDead);
        }

        [UnityTest]
        public IEnumerator Nothing_the_house_does_is_a_noise_ghosts_hear()
        {
            Player.Teleport(Hall, 0f);
            Session.Haunting.enabled = false;
            yield return Frames(3);
            int before = Session.Noise.Latest;
            foreach (Haunt haunt in System.Enum.GetValues(typeof(Haunt)))
            {
                Session.Haunting.Play(haunt);
                yield return new WaitForSeconds(0.2f);
            }
            Assert.AreEqual(before, Session.Noise.Latest);
        }

        [UnityTest]
        public IEnumerator The_lamps_die_and_come_back()
        {
            var lamp = Lamp("Hall Light").GetComponent<Light>();
            LightFlicker.Fail(0.6f);
            yield return Frames(2);
            Assert.AreEqual(0f, lamp.intensity);
            yield return WaitFor(() => lamp.intensity > 0.5f, 3f, "the lamp to come back");
        }

        [UnityTest]
        public IEnumerator A_lamp_feels_a_ghost_close_to_it_and_not_one_far_away()
        {
            var ghost = Session.SpawnGhost(new Vector3(-0.85f, 0f, 6.2f), 0f);
            ghost.enabled = false;
            yield return WaitFor(() => Lamp("Hall Light").IsDisturbed, 2f, "the hall lamp to flicker");
            Assert.IsFalse(Lamp("Landing Light").IsDisturbed, "A floor in between is enough.");
        }

        [UnityTest]
        public IEnumerator Rats_run_from_you_and_stay_on_their_floor()
        {
            var rat = Object.FindObjectsByType<Rat>(FindObjectsSortMode.None).First(r => Mathf.Abs(r.transform.position.y) < 1f);
            var home = rat.transform.position;
            Assert.IsTrue(NavMesh.SamplePosition(home, out var near, 1.6f, NavMesh.AllAreas));
            Player.Teleport(near.position + Vector3.up * 0.05f, 0f);
            yield return WaitFor(() => rat.IsRunning, 6f, "the rat to bolt");
            yield return WaitFor(() => (rat.transform.position - home).Flat().magnitude > 2f, 6f, "the rat to get away");
            Assert.AreEqual(home.y, rat.transform.position.y, 0.001f);
        }

        [UnityTest]
        public IEnumerator The_chair_rocks_by_itself_when_someone_is_in_the_room()
        {
            var chair = Object.FindFirstObjectByType<RockingChair>();
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(chair.IsRocking);
            Player.Teleport(new Vector3(-4.9f, 3.05f, 1.6f), 0f);
            yield return WaitFor(() => chair.IsRocking, 1f, "the chair to rock");
        }

        [UnityTest]
        public IEnumerator The_flashlight_only_cuts_out_when_danger_is_close()
        {
            var beam = Player.GetComponentInChildren<FlashlightBeam>().GetComponent<Light>();
            Player.Teleport(new Vector3(-5f, 0.05f, 4.8f), 0f);
            Session.Haunting.enabled = false;
            yield return new WaitForSeconds(1f);
            float dimmest = float.MaxValue;
            for (float end = Time.time + 1.5f; Time.time < end;)
            {
                dimmest = Mathf.Min(dimmest, beam.intensity);
                yield return null;
            }
            float steady = beam.intensity;
            Assert.Greater(dimmest, steady * 0.8f);
            beam.GetComponent<FlashlightBeam>().Falter(1.5f);
            yield return WaitFor(() => beam.intensity < steady * 0.3f, 1.5f, "the beam to cut out");
            yield return WaitFor(() => beam.intensity > steady * 0.8f, 1f, "the beam to come back");
        }
    }
}
