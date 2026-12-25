using System.Collections;
using System.Linq;
using NightHaul.Core;
using NightHaul.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NightHaul.Tests
{
    public class GameplayTests : GameTestBase
    {
        static readonly Vector3 CandlestickApproach = new Vector3(-6f, 0.05f, 4.1f);
        static readonly Vector3 VanCenter = new Vector3(0f, 0.05f, -7f);
        static readonly Vector3 ClosetFront = new Vector3(-8.1f, 0.05f, 6.1f);
        static readonly Vector3 ClosetCenter = new Vector3(-9.45f, 1.05f, 6.1f);

        IEnumerator GrabCandlestick()
        {
            var item = Item("candlestick");
            yield return StandAndAim(CandlestickApproach, item.transform.position);
            Assert.AreEqual(ContextAction.Grab, Interactor.Action, "Aiming at the candlestick should offer Grab.");
            Assert.AreSame(item, Interactor.FocusedItem);
            Input.PressContext();
            yield return Frames(3);
            Assert.AreSame(item, Carrier.Held);
        }

        [UnityTest]
        public IEnumerator Picking_up_and_delivering_an_item_scores_its_value()
        {
            yield return GrabCandlestick();
            var item = Carrier.Held;
            Assert.AreEqual(ContextAction.Drop, Interactor.Action);

            Player.Teleport(VanCenter, 0f);
            yield return Frames(3);
            Assert.AreSame(item, Carrier.Held, "Teleporting keeps the item in hand.");
            Assert.IsTrue(Interactor.AtVan);
            Assert.AreEqual(ContextAction.Deliver, Interactor.Action);

            Input.PressContext();
            yield return Frames(2);
            Assert.AreEqual(60, Session.Round.Score);
            Assert.IsTrue(item.Delivered);
            Assert.IsFalse(item.gameObject.activeSelf);
            Assert.IsFalse(Carrier.HasItem);
        }

        [UnityTest]
        public IEnumerator The_flashlight_skips_what_you_carry_and_lights_it_again_once_dropped()
        {
            var flashlight = Player.GetComponentInChildren<FlashlightBeam>().GetComponent<Light>();
            yield return GrabCandlestick();
            var model = Carrier.Held.GetComponentInChildren<Renderer>().gameObject;
            Assert.AreEqual(0, flashlight.cullingMask & (1 << model.layer), "Up this close the flashlight would burn it out.");
            Input.PressContext();
            yield return Frames(2);
            Assert.AreNotEqual(0, flashlight.cullingMask & (1 << model.layer));
        }

        [UnityTest]
        public IEnumerator Dropping_an_item_then_picking_it_up_again_works()
        {
            yield return GrabCandlestick();
            var item = Carrier.Held;
            Input.PressContext();
            yield return Frames(2);
            Assert.IsFalse(Carrier.HasItem);
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(item.IsHeld);
            Player.LookAt(item.transform.position);
            yield return Frames(3);
            Assert.AreEqual(ContextAction.Grab, Interactor.Action);
        }

        [UnityTest]
        public IEnumerator Items_left_in_the_van_area_are_delivered()
        {
            var item = Item("teapot");
            item.Body.position = VanCenter + Vector3.up * 0.6f;
            item.transform.position = item.Body.position;
            yield return WaitFor(() => item.Delivered, 3f, "teapot dropped at the van to count");
            Assert.AreEqual(item.Definition.Value, Session.Round.Score);
        }

        [UnityTest]
        public IEnumerator A_ghost_that_sees_you_chases_and_kills_you_then_you_spectate()
        {
            Player.Teleport(new Vector3(0f, 0.05f, 2f), 0f);
            yield return Frames(2);
            var ghost = SpawnGhostFacing(new Vector3(0f, 0f, 6f), PlayerAgent.transform.position);

            yield return WaitFor(() => ghost.State == GhostState.Chase, 3f, "ghost to start chasing");
            yield return WaitFor(() => PlayerAgent.IsDead, 5f, "ghost to catch the player");

            CollectionAssert.IsSubsetOf(new[] { GhostState.Notice, GhostState.Chase }, ghost.History);
            var me = Record(GameSession.LocalPlayerId);
            Assert.AreEqual(PlayerFate.Dead, me.Fate);
            Assert.AreEqual("Caught by Kuntilanak Putih", me.DeathCause);
            Assert.IsTrue(Session.Spectator.IsActive, "Dead players spectate.");
            Assert.IsTrue(Session.Round.IsPlaying, "The teammate is still alive.");

            // Spectators can't touch anything.
            var startScore = Session.Round.Score;
            Input.PressContext();
            Input.PressAction();
            yield return Frames(2);
            Assert.IsFalse(Carrier.HasItem);
            Assert.AreEqual(startScore, Session.Round.Score);

            Input.PressNextSpectate();
            yield return Frames(2);
            Assert.IsNotNull(Session.Spectator.Target);
        }

        [UnityTest]
        public IEnumerator Hiding_in_a_closet_keeps_a_ghost_from_seeing_or_touching_you()
        {
            yield return StandAndAim(ClosetFront, ClosetCenter);
            Assert.AreEqual(ContextAction.Hide, Interactor.Action);
            Input.PressContext();
            yield return Frames(2);
            Assert.IsTrue(PlayerAgent.IsHidden);
            Assert.AreEqual(ContextAction.LeaveHiding, Interactor.Action);

            var ghost = SpawnGhostFacing(new Vector3(-7.2f, 0f, 6.1f), ClosetCenter);
            yield return new WaitForSeconds(3f);

            Assert.IsFalse(PlayerAgent.IsDead);
            Assert.IsFalse(ghost.History.Contains(GhostState.Chase), "A hidden player is never chased.");

            Input.PressContext();
            yield return Frames(2);
            Assert.IsFalse(PlayerAgent.IsHidden);
        }

        [UnityTest]
        public IEnumerator Hiding_during_a_chase_makes_the_ghost_lose_you_and_search()
        {
            yield return StandAndAim(ClosetFront, ClosetCenter);
            var ghost = SpawnGhostFacing(new Vector3(-4.5f, 0f, 4f), PlayerAgent.transform.position);
            yield return WaitFor(() => ghost.State == GhostState.Chase, 3f, "ghost to start chasing");

            Player.LookAt(ClosetCenter);
            Input.PressContext();
            yield return Frames(2);
            Assert.IsTrue(PlayerAgent.IsHidden, "The player got into the closet.");

            yield return WaitFor(() => ghost.State == GhostState.Search, 4f, "ghost to give up the chase and search");
            yield return new WaitForSeconds(2f);
            Assert.IsFalse(PlayerAgent.IsDead);
            Assert.AreNotEqual(GhostState.Chase, ghost.State);
        }

        [UnityTest]
        public IEnumerator Shoving_hurts_the_teammate_without_changing_the_score()
        {
            var mate = Bot.Agent;
            var front = mate.transform.position + new Vector3(0f, 0f, 1.2f);
            yield return StandAndAim(front, mate.HeadPosition);
            Input.PressAction();
            yield return Frames(2);
            Assert.AreEqual(100 - FriendlyFire.ShoveDamage, Record(GameSession.TeammateId).Health);
            Assert.AreEqual(0, Session.Round.Score);
            Assert.AreEqual(100, Record(GameSession.LocalPlayerId).Health);
        }

        [UnityTest]
        public IEnumerator Throwing_an_item_at_the_teammate_hurts_them()
        {
            yield return GrabCandlestick();
            var mate = Bot.Agent;
            Player.Teleport(mate.transform.position + new Vector3(0f, 0f, 3f), 180f);
            Player.LookAt(mate.HeadPosition + Vector3.down * 0.4f);
            yield return Frames(5);
            Assert.IsTrue(Carrier.HasItem, "Still carrying before the throw.");

            Input.PressAction();
            yield return WaitFor(() => Record(GameSession.TeammateId).Health < 100, 2f, "thrown candlestick to hit the teammate");
            Assert.LessOrEqual(Record(GameSession.TeammateId).Health, 80, "A fast throw does real damage.");
            Assert.IsFalse(Carrier.HasItem);
            Assert.AreEqual(0, Session.Round.Score);
        }

        [UnityTest]
        public IEnumerator Full_round_carry_loot_to_the_van_leave_and_play_again()
        {
            yield return GrabCandlestick();
            yield return WalkRoute(
                new Vector3(-4f, 0f, 3.6f), new Vector3(-1f, 0f, 3.6f), new Vector3(0f, 0f, 1.2f),
                new Vector3(0f, 0f, -1f), new Vector3(0f, 0f, -6.6f));
            Assert.IsTrue(Carrier.HasItem, "The item was carried all the way.");
            Assert.AreEqual(ContextAction.Deliver, Interactor.Action);
            Input.PressContext();
            yield return Frames(2);
            Assert.AreEqual(60, Session.Round.Score);
            Assert.IsTrue(Session.Round.TargetReached);

            Input.PressLeave();
            yield return Frames(2);
            Assert.IsFalse(Session.Round.IsPlaying);
            Assert.AreEqual(RoundOutcome.Success, Session.Round.Outcome);
            Assert.IsTrue(Session.Hud.ResultsVisible);
            Assert.AreEqual("SUCCESS", Session.Hud.ResultsTitle.text);
            StringAssert.Contains("$60", Session.Hud.ResultsScore.text);

            var old = Session;
            Session.Hud.PlayAgainButton.onClick.Invoke();
            yield return WaitFor(() => GameSession.Current != null && GameSession.Current != old, 5f, "a new round to load");
            yield return Frames(2);
            Assert.IsTrue(GameSession.Current.Round.IsPlaying);
            Assert.AreEqual(0, GameSession.Current.Round.Score);
            Assert.IsFalse(GameSession.Current.Hud.ResultsVisible);
        }

        [UnityTest]
        public IEnumerator Everyone_dying_ends_the_round_as_failed_but_keeps_delivered_loot()
        {
            var item = Item("teapot");
            Assert.IsTrue(Session.Deliver(item, PlayerAgent));
            var ghost = Session.SpawnGhost(new Vector3(0f, 0f, 12f), 0f);
            Session.GhostTouched(ghost, PlayerAgent);
            yield return Frames(2);
            Assert.IsTrue(Session.Round.IsPlaying);
            Assert.IsTrue(Session.Spectator.IsActive);
            Session.GhostTouched(ghost, Bot.Agent);
            yield return Frames(2);

            Assert.AreEqual(RoundEndReason.AllDead, Session.Round.EndReason);
            Assert.AreEqual(RoundOutcome.Failed, Session.Round.Outcome);
            Assert.IsTrue(Session.Hud.ResultsVisible);
            Assert.AreEqual("FAILED", Session.Hud.ResultsTitle.text);
            StringAssert.Contains("$120", Session.Hud.ResultsScore.text);
        }

        [UnityTest]
        public IEnumerator After_you_die_the_teammate_goes_to_the_van_and_the_round_ends()
        {
            var ghost = Session.SpawnGhost(new Vector3(0f, 0f, 12f), 0f);
            Session.GhostTouched(ghost, PlayerAgent);
            yield return WaitFor(() => !Session.Round.IsPlaying, 20f, "the round to end");
            Assert.IsTrue(Session.Hud.ResultsVisible);
            Assert.AreEqual(RoundEndReason.Extracted, Session.Round.EndReason);
            Assert.AreEqual(PlayerFate.Escaped, Record(GameSession.TeammateId).Fate);
        }

        [UnityTest]
        public IEnumerator Walking_into_a_teammate_never_puts_the_camera_inside_them()
        {
            // Slow phones take big steps per frame, which is when a kinematic teammate can end up overlapping us.
            var nav = Bot.Agent.GetComponent<UnityEngine.AI.NavMeshAgent>();
            Player.Teleport(Bot.Agent.transform.position + new Vector3(0f, 0f, 1.5f), 180f);
            yield return Frames(2);
            var recorder = new GameObject("Distance recorder").AddComponent<RenderTimeDistance>();
            recorder.A = PlayerAgent.transform;
            recorder.B = Bot.Agent.transform;
            Time.captureDeltaTime = 0.1f;
            try
            {
                Input.HeldMove = Vector2.up;
                for (int frame = 0; frame < 8; frame++)
                {
                    var toPlayer = Vector3.ProjectOnPlane(PlayerAgent.transform.position - Bot.Agent.transform.position, Vector3.up);
                    nav.Move(toPlayer.normalized * 2f * Time.deltaTime);
                    yield return null;
                }
            }
            finally
            {
                Input.HeldMove = Vector2.zero;
                Time.captureDeltaTime = 0f;
            }
            Debug.Log($"[NightHaul] Closest teammate distance at render time {recorder.Closest:F3}");
            Assert.Greater(recorder.Closest, 0.55f, "The camera stays outside the teammate's body.");
        }

        /// <summary>Measures the gap between two bodies after every other script has run, i.e. what the camera renders.</summary>
        [DefaultExecutionOrder(10000)]
        sealed class RenderTimeDistance : MonoBehaviour
        {
            public Transform A;
            public Transform B;
            public float Closest = float.MaxValue;

            void LateUpdate()
            {
                Closest = Mathf.Min(Closest, Vector3.ProjectOnPlane(A.position - B.position, Vector3.up).magnitude);
            }
        }

        [UnityTest]
        public IEnumerator Picking_the_teammates_colour_swaps_and_is_remembered()
        {
            int saved = PlayerPrefs.GetInt(GameSession.ColorPrefKey, 0);
            try
            {
                int mine = Session.Colors.Of(GameSession.LocalPlayerId);
                int theirs = Session.Colors.Of(GameSession.TeammateId);
                Assert.AreNotEqual(mine, theirs);

                Session.SetPaused(true);
                yield return null;
                Session.Hud.ColorPicker.Choose(theirs);
                Assert.AreEqual(theirs, Session.Colors.Of(GameSession.LocalPlayerId));
                Assert.AreEqual(mine, Session.Colors.Of(GameSession.TeammateId));
                var worn = Bot.Agent.Figure.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterials[0].GetColor("_BaseColor");
                Assert.IsTrue(PlayerColors.Palette[mine].ToUnity() == worn, $"The teammate should wear {PlayerColors.Palette[mine].Name}, not {worn}.");

                Session.PlayAgain();
                yield return null;
                yield return null;
                Assert.AreEqual(theirs, GameSession.Current.Colors.Of(GameSession.LocalPlayerId), "The choice is kept for the next round.");
            }
            finally
            {
                PlayerPrefs.SetInt(GameSession.ColorPrefKey, saved);
            }
        }

        [UnityTest]
        public IEnumerator The_flashlight_hand_stays_inside_your_own_space()
        {
            yield return null;
            var body = Player.GetComponent<CharacterController>();
            var hand = Player.GetComponentInChildren<FirstPersonHands>();
            var tip = hand.GetComponentsInChildren<Renderer>().First(r => r.name == "Rim").transform.position;
            float reach = Vector3.ProjectOnPlane(tip - body.transform.position, Vector3.up).magnitude;
            Assert.Less(reach, body.radius, "A hand that reaches further disappears into walls.");
        }

        [UnityTest]
        public IEnumerator Your_body_appears_when_you_die()
        {
            Assert.IsFalse(PlayerAgent.Figure.gameObject.activeInHierarchy, "Your own body would block the first-person view.");
            Session.GhostTouched(null, PlayerAgent);
            yield return null;
            Assert.IsTrue(PlayerAgent.Figure.gameObject.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator Each_ghost_wears_its_own_gown_and_uses_its_own_voice()
        {
            var ghosts = new[] { new Vector3(0f, 0f, 12f), new Vector3(-6f, 0f, 4.8f), new Vector3(4.5f, 0f, 9.4f) }
                .Select(place => Session.SpawnGhost(place, 0f)).ToArray();
            yield return null;
            Assert.AreEqual(3, ghosts.Select(g => g.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterials[2]).Distinct().Count());
            Assert.AreEqual(3, ghosts.Select(g => g.Voice.Current).Distinct().Count());
            CollectionAssert.AreEqual(new[] { "LaughPutih", "LaughMerah", "LaughHitam" }, ghosts.Select(g => g.Voice.Current.name));

            Session.SetPaused(true);
            Assert.IsTrue(AudioListener.pause, "Pausing silences the house.");
            Session.SetPaused(false);
            Assert.IsFalse(AudioListener.pause);
        }

        [UnityTest]
        public IEnumerator Ghosts_appear_over_time()
        {
            Assert.AreEqual(0, Session.Ghosts.Count);
            Session.Round.Config.FirstGhostDelaySeconds = 0.2f;
            Session.Round.Config.GhostIntervalSeconds = 0.2f;
            yield return WaitFor(() => Session.Ghosts.Count == 3, 3f, "three ghosts to spawn");
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(3, Session.Ghosts.Count, "The cap holds.");
            CollectionAssert.AreEqual(new[] { GhostKind.Putih, GhostKind.Merah, GhostKind.Hitam }, Session.Ghosts.Select(g => g.Kind), "One of each.");
            Assert.IsTrue(Session.Ghosts.All(g => g.GetComponent<UnityEngine.AI.NavMeshAgent>().isOnNavMesh));
        }
    }
}
