using System.Collections;
using NightHaul.Core;
using NightHaul.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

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
    }
}
