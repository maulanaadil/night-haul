using System;
using System.Collections;
using System.Linq;
using NightHaul.Core;
using NightHaul.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NightHaul.Tests
{
    /// <summary>Loads the real Game scene with a short, ghost-free round so each test controls what happens.</summary>
    public abstract class GameTestBase
    {
        protected GameSession Session;
        protected PlayerController Player;
        protected PlayerAgent PlayerAgent;
        protected ScriptedInput Input;
        protected Interactor Interactor;
        protected ItemCarrier Carrier;
        protected TeammateBot Bot;

        protected virtual RoundConfig Config => new RoundConfig { FirstGhostDelaySeconds = 100000f, TargetScore = 50, DurationSeconds = 600f };

        protected virtual bool ShowTouchControls => false;

        /// <summary>Most tests skip the menu and play with the computer-controlled teammate.</summary>
        protected virtual bool StartInMenu => false;

        protected virtual bool WithTeammate => true;

        /// <summary>The house keeps still unless a test is about what it does by itself.</summary>
        protected virtual bool Haunted => false;

        [UnitySetUp]
        public IEnumerator LoadGame()
        {
            GameSession.ConfigOverride = Config;
            TouchControls.ForceVisible = ShowTouchControls;
            GameSession.OpenMenu = StartInMenu;
            GameSession.WithStandIn = WithTeammate;
            GameSession.Haunted = Haunted;
            SceneManager.LoadScene("Game");
            yield return null;
            yield return null;
            Session = GameSession.Current;
            Assert.IsNotNull(Session, "Game scene did not start a session.");
            Player = Session.LocalController;
            PlayerAgent = Session.LocalPlayer;
            Input = Player.GetComponent<ScriptedInput>();
            Interactor = Player.GetComponent<Interactor>();
            Carrier = Player.GetComponent<ItemCarrier>();
            Bot = UnityEngine.Object.FindFirstObjectByType<TeammateBot>();
            if (Bot != null)
            {
                Bot.Wander = false;
            }
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                // Without a graphics device there is no texture for the colour picker's camera to draw into.
                Session.Hud.ColorPicker.Photographer.enabled = false;
            }
            yield return null;
        }

        [TearDown]
        public void ResetStatics()
        {
            GameSession.ConfigOverride = null;
            TouchControls.ForceVisible = false;
            GameSession.OpenMenu = true;
            GameSession.WithStandIn = false;
            GameSession.Haunted = true;
            Time.timeScale = 1f;
        }

        protected static LootItem Item(string id) => LootItem.All.First(i => i.Definition.Id == id);

        protected static HidingSpot Hideout(string label) =>
            UnityEngine.Object.FindObjectsByType<HidingSpot>(FindObjectsSortMode.None).First(h => h.Label == label);

        /// <summary>Where to stand and where to aim to use a hiding spot.</summary>
        protected static (Vector3 Front, Vector3 Aim) InFrontOf(HidingSpot spot)
        {
            float height = spot.Kind == HidingKind.Closet ? 1.05f : 0.6f;
            return (spot.ExitPoint.position + spot.transform.up * 0.02f, spot.transform.position + Vector3.up * height);
        }

        protected static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        protected static IEnumerator WaitFor(Func<bool> condition, float timeoutSeconds, string what)
        {
            float end = Time.time + timeoutSeconds;
            while (!condition())
            {
                if (Time.time > end)
                {
                    Assert.Fail($"Timed out after {timeoutSeconds}s waiting for: {what}");
                }
                yield return null;
            }
        }

        /// <summary>Stands the player near a point and aims at it.</summary>
        protected IEnumerator StandAndAim(Vector3 standAt, Vector3 aimAt)
        {
            Player.Teleport(standAt, 0f);
            Player.LookAt(aimAt);
            yield return Frames(3);
        }

        /// <summary>Walks the player through waypoints using the same input path as the controls.</summary>
        protected IEnumerator WalkRoute(params Vector3[] waypoints)
        {
            foreach (var point in waypoints)
            {
                float end = Time.time + 8f;
                while ((PlayerAgent.transform.position - point).Flat().magnitude > 0.35f)
                {
                    if (Time.time > end)
                    {
                        Assert.Fail($"Player got stuck walking to {point} (at {PlayerAgent.transform.position}).");
                    }
                    var to = (point - PlayerAgent.transform.position).Flat();
                    float targetYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                    float delta = Mathf.DeltaAngle(Player.Yaw, targetYaw);
                    Input.Look(new Vector2(delta, 0f));
                    Input.HeldMove = new Vector2(0f, 1f);
                    yield return null;
                }
            }
            Input.HeldMove = Vector2.zero;
            yield return null;
        }

        protected GhostAgent SpawnGhostFacing(Vector3 position, Vector3 lookAt)
        {
            var to = (lookAt - position).Flat();
            return Session.SpawnGhost(position, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
        }

        protected PlayerRecord Record(int id) => Session.Round.GetPlayer(id);
    }
}
