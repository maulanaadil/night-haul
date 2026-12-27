using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NightHaul.Core;
using NightHaul.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace NightHaul.Tests
{
    /// <summary>The main menu, and the solo round it starts.</summary>
    public class MenuTests : GameTestBase
    {
        protected override bool StartInMenu => true;

        protected override bool WithTeammate => false;

        [UnityTest]
        public IEnumerator Nothing_happens_in_the_house_while_the_menu_is_open()
        {
            Session.Round.Config.FirstGhostDelaySeconds = 0f;
            var start = PlayerAgent.transform.position;
            Input.HeldMove = Vector2.up;
            Input.PressContext();
            yield return new WaitForSeconds(0.5f);

            Assert.IsTrue(Session.InMenu);
            Assert.IsTrue(Session.Hud.Menu.IsOpen);
            Assert.AreEqual(0f, Session.Round.Elapsed);
            Assert.AreEqual(0, Session.Ghosts.Count);
            Assert.Less((PlayerAgent.transform.position - start).magnitude, 0.01f);
            Assert.IsFalse(Session.Hud.Touch.isActiveAndEnabled);
            Assert.IsFalse(Player.View.enabled);
            Assert.IsTrue(Session.Stage.View.enabled);
        }

        [UnityTest]
        public IEnumerator Single_player_starts_a_round_with_only_you_in_it()
        {
            Session.Hud.Menu.SinglePlayerButton.onClick.Invoke();
            yield return Frames(2);
            Assert.IsTrue(Session.Round.IsPlaying);
            Assert.AreEqual(1, Session.Round.Players.Count);
            Assert.AreEqual(1, PlayerAgent.All.Count);
            Assert.IsFalse(Session.Hud.Menu.IsOpen);
            Assert.IsTrue(Player.View.enabled);
            Assert.AreEqual(1, Camera.allCamerasCount, "The menu's camera is gone.");
            Assert.IsTrue(PlayerAgent.FlashlightOn);

            Input.HeldMove = Vector2.up;
            yield return new WaitForSeconds(0.4f);
            Assert.Greater(PlayerAgent.transform.position.z, -4.4f, "You can walk.");
        }

        [UnityTest]
        public IEnumerator Dying_alone_ends_the_round_and_play_again_skips_the_menu()
        {
            Session.BeginRound();
            yield return null;
            Session.GhostTouched(null, PlayerAgent);
            yield return Frames(2);
            Assert.AreEqual(RoundEndReason.AllDead, Session.Round.EndReason);
            Assert.IsTrue(Session.Hud.ResultsVisible);

            var old = Session;
            Session.Hud.PlayAgainButton.onClick.Invoke();
            yield return WaitFor(() => GameSession.Current != null && GameSession.Current != old, 5f, "a new round to load");
            yield return Frames(2);
            Assert.IsTrue(GameSession.Current.Round.IsPlaying);

            old = GameSession.Current;
            GameSession.Current.Hud.MainMenuButton.onClick.Invoke();
            yield return WaitFor(() => GameSession.Current != null && GameSession.Current != old, 5f, "the menu to load");
            yield return Frames(2);
            Assert.IsTrue(GameSession.Current.InMenu);
            Assert.IsTrue(GameSession.Current.Hud.Menu.IsOpen);
        }

        [UnityTest]
        public IEnumerator Leaving_alone_ends_the_round()
        {
            Session.BeginRound();
            yield return Frames(2);
            Assert.IsTrue(Session.Deliver(Item("teapot"), PlayerAgent));
            Player.Teleport(Session.Van.transform.position.Flat(), 0f);
            yield return Frames(3);
            Input.PressLeave();
            yield return Frames(2);
            Assert.AreEqual(RoundEndReason.Extracted, Session.Round.EndReason);
            Assert.AreEqual(RoundOutcome.Success, Session.Round.Outcome);
            Assert.AreEqual(PlayerFate.Escaped, Session.Round.Players[0].Fate);
            Assert.IsTrue(Session.Hud.ResultsVisible);
        }

        [UnityTest]
        public IEnumerator One_person_can_reach_the_real_target_in_time_without_running()
        {
            const float walkSpeed = 3f;
            const float handlingSeconds = 4f;
            Session.BeginRound();
            yield return Frames(2);

            var trips = new List<(int Value, float Seconds)>();
            foreach (var item in LootItem.All)
            {
                float metres = WalkingDistance(Session.Van.transform.position, item.transform.position);
                float back = walkSpeed * CarryRules.SpeedMultiplier(item.Definition.WeightKg);
                trips.Add((item.Definition.Value, metres / walkSpeed + metres / back + handlingSeconds));
            }

            var real = new RoundConfig();
            int score = 0;
            float seconds = 0f;
            foreach (var trip in trips.OrderByDescending(t => t.Value / t.Seconds))
            {
                if (score >= real.TargetScore)
                {
                    break;
                }
                score += trip.Value;
                seconds += trip.Seconds;
            }
            TestContext.WriteLine($"Solo: ${score} in {seconds:0} s of {real.DurationSeconds:0} s");
            Assert.GreaterOrEqual(score, real.TargetScore);
            Assert.Less(seconds, real.DurationSeconds * 0.6f, "Leaves time to search, hide and take detours.");
        }

        static Vector3 FloorUnder(Vector3 place) =>
            new Vector3(place.x, Mathf.Floor((place.y + 0.2f) / HousePlan.StoreyHeight) * HousePlan.StoreyHeight, place.z);

        static float WalkingDistance(Vector3 from, Vector3 to)
        {
            Assert.IsTrue(NavMesh.SamplePosition(FloorUnder(from), out var start, 1.5f, NavMesh.AllAreas), $"No floor near {from}");
            Assert.IsTrue(NavMesh.SamplePosition(FloorUnder(to), out var end, 1.5f, NavMesh.AllAreas), $"No floor near {to}");
            var path = new NavMeshPath();
            NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path);
            Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, $"No way to {to}");
            float metres = 0f;
            for (int i = 1; i < path.corners.Length; i++)
            {
                metres += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            }
            return metres;
        }

        [UnityTest]
        public IEnumerator Multiplayer_page_does_not_offer_rooms_before_they_work()
        {
            var menu = Session.Hud.Menu;
            menu.MultiplayerButton.onClick.Invoke();
            yield return null;
            Assert.IsTrue(menu.CreateRoomButton.isActiveAndEnabled);
            Assert.IsFalse(menu.CreateRoomButton.interactable);
            Assert.IsFalse(menu.JoinRoomButton.interactable);
            menu.BackButton.onClick.Invoke();
            yield return null;
            Assert.IsTrue(menu.SinglePlayerButton.isActiveAndEnabled);
        }

        [UnityTest]
        public IEnumerator The_colour_picked_in_the_menu_is_worn_in_the_round()
        {
            int saved = PlayerPrefs.GetInt(GameSession.ColorPrefKey, 0);
            try
            {
                Session.Hud.Menu.CharacterButton.onClick.Invoke();
                yield return null;
                Assert.IsTrue(Session.Hud.ColorPicker.isActiveAndEnabled);
                Session.Hud.ColorPicker.Choose(5);
                Session.BeginRound();
                yield return null;
                Assert.AreEqual(5, Session.Colors.Of(GameSession.LocalPlayerId));
            }
            finally
            {
                PlayerPrefs.SetInt(GameSession.ColorPrefKey, saved);
            }
        }

        [UnityTest]
        public IEnumerator Brightness_is_changed_in_the_menu_remembered_and_applied()
        {
            bool had = PlayerPrefs.HasKey(GameSettings.BrightnessKey);
            int saved = GameSettings.Brightness;
            try
            {
                PlayerPrefs.DeleteKey(GameSettings.BrightnessKey);
                GameSettings.Brightness = GameSettings.Brightness;
                Assert.AreEqual(0, GameSettings.Brightness);
                Assert.IsFalse(Screen().IsChangingPicture, "The default leaves the picture alone.");

                Session.Hud.Menu.SettingsButton.onClick.Invoke();
                yield return null;
                Press("More");
                Assert.AreEqual(1, PlayerPrefs.GetInt(GameSettings.BrightnessKey));
                Assert.IsTrue(Screen().IsChangingPicture);
                Assert.Greater(ShadowLift(), 0f);

                Session.BeginRound();
                yield return null;
                Session.SetPaused(true);
                yield return null;
                for (int i = 0; i < 12; i++)
                {
                    Press("Less");
                }
                Assert.AreEqual(GameSettings.DarkestLevel, GameSettings.Brightness);
                yield return null;
                Assert.Less(ShadowLift(), 0f);
                for (int i = 0; i < 12; i++)
                {
                    Press("More");
                }
                Assert.AreEqual(GameSettings.BrightestLevel, GameSettings.Brightness);

                var old = Session;
                Session.ReturnToMenu();
                yield return WaitFor(() => GameSession.Current != null && GameSession.Current != old, 5f, "the menu to load again");
                Session = GameSession.Current;
                yield return Frames(2);
                Assert.AreEqual(GameSettings.BrightestLevel, GameSettings.Brightness, "The choice is kept.");
                Assert.IsTrue(Screen().IsChangingPicture);
                Assert.Greater(ShadowLift(), 0f);
            }
            finally
            {
                GameSettings.Brightness = saved;
                if (!had)
                {
                    PlayerPrefs.DeleteKey(GameSettings.BrightnessKey);
                }
            }
        }

        ScreenBrightness Screen() => Session.GetComponent<ScreenBrightness>();

        /// <summary>How far the dark tones are raised for the camera in use. Below 0 they are lowered.</summary>
        float ShadowLift()
        {
            var volume = Session.GetComponent<Volume>();
            var view = Session.Stage != null ? Session.Stage.View : Player.View;
            Assert.IsTrue(volume.isGlobal);
            Assert.AreNotEqual(0, view.GetUniversalAdditionalCameraData().volumeLayerMask & (1 << volume.gameObject.layer), "The camera sees it.");
            Assert.IsTrue(volume.sharedProfile.TryGet(out LiftGammaGain grade));
            return grade.gamma.value.w;
        }

        /// <summary>Presses a button in the brightness row of the settings that are on screen.</summary>
        static void Press(string button) =>
            Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b => b.name == button && b.transform.parent.name == "Brightness").onClick.Invoke();
    }
}
