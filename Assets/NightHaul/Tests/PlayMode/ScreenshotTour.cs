using System.Collections;
using System.IO;
using NightHaul.Core;
using NightHaul.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace NightHaul.Tests
{
    /// <summary>
    /// Not part of the normal test run. Plays through the key moments and saves phone-shaped (20:9)
    /// screenshots of the real scene with the touch HUD. Needs graphics (no -nographics).
    /// Run: -runTests -testPlatform PlayMode -testCategory Screenshots
    /// </summary>
    [Explicit, Category("Screenshots")]
    public class ScreenshotTour : GameTestBase
    {
        const int Height = 1080;

        /// <summary>A long phone unless a shot asks for something else.</summary>
        int Width = 2400;

        protected override bool ShowTouchControls => true;

        // Real target and timer so the shots show what a player sees; ghosts only appear when a shot spawns one.
        protected override RoundConfig Config => new RoundConfig { FirstGhostDelaySeconds = 100000f };

        static string OutputFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".context", "screenshots"));

        IEnumerator Capture(string name)
        {
            yield return null;
            var camera = Session.Stage != null ? Session.Stage.View : Player.View;
            var view = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = view;
            Render(camera, view);

            // The HUD is drawn over the finished picture, so bloom and colour grading leave it alone, as on a phone.
            var canvas = Session.Hud.Canvas;
            var picture = new GameObject("Picture", typeof(RectTransform)).AddComponent<RawImage>();
            picture.texture = view;
            picture.raycastTarget = false;
            picture.transform.SetParent(canvas.transform, false);
            picture.transform.SetAsFirstSibling();
            picture.rectTransform.anchorMin = Vector2.zero;
            picture.rectTransform.anchorMax = Vector2.one;
            picture.rectTransform.sizeDelta = Vector2.zero;

            var output = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            var hudCamera = new GameObject("HUD Camera").AddComponent<Camera>();
            hudCamera.transform.position = Vector3.down * 100f;
            hudCamera.nearClipPlane = 0.05f;
            hudCamera.farClipPlane = 1f;
            hudCamera.targetTexture = output;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = hudCamera;
            canvas.planeDistance = 0.2f;
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            bool hudVisible = canvas.gameObject.activeSelf;
            if (hudVisible)
            {
                Render(hudCamera, output);
            }

            RenderTexture.active = hudVisible ? output : view;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            Directory.CreateDirectory(OutputFolder);
            File.WriteAllBytes(Path.Combine(OutputFolder, name + ".png"), tex.EncodeToPNG());

            camera.targetTexture = null;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Object.Destroy(picture.gameObject);
            Object.Destroy(hudCamera.gameObject);
            Object.Destroy(tex);
            view.Release();
            output.Release();
            Debug.Log($"[NightHaul] Saved screenshot {name}");
        }

        static void Render(Camera camera, RenderTexture target) =>
            RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = target });

        void PhotographPlayer()
        {
            var photographer = Session.Hud.ColorPicker.Photographer;
            Render(photographer, photographer.targetTexture);
        }

        [UnityTest]
        public IEnumerator Menus()
        {
            Session.ReturnToMenu();
            yield return null;
            yield return null;
            Session = GameSession.Current;
            var menu = Session.Hud.Menu;
            yield return new WaitForSeconds(2.5f);
            yield return Capture("menu-home");
            menu.MultiplayerButton.onClick.Invoke();
            yield return Capture("menu-multiplayer");
            menu.CharacterButton.onClick.Invoke();
            yield return null;
            PhotographPlayer();
            yield return Capture("menu-character");
            menu.SettingsButton.onClick.Invoke();
            yield return Capture("menu-settings");

            Width = 1440;
            menu.BackButton.onClick.Invoke();
            yield return Capture("menu-home-tablet");
            menu.MultiplayerButton.onClick.Invoke();
            yield return Capture("menu-multiplayer-tablet");
            Width = 2400;
        }

        [UnityTest]
        public IEnumerator ThreeGhosts()
        {
            Player.Teleport(new Vector3(0f, 0.05f, 2.4f), 0f, 3f);
            var kinds = new[] { (GhostKind.Hitam, -1.15f, 7f), (GhostKind.Putih, 0f, 6.2f), (GhostKind.Merah, 1.15f, 7f) };
            foreach (var (kind, x, z) in kinds)
            {
                var ghost = Session.SpawnGhost(new Vector3(x, 0f, z), 180f, kind);
                yield return null;
                ghost.enabled = false;
                ghost.GetComponentInChildren<GhostFigure>().Pose(0f, 0.6f, 0f, 1f + x);
            }
            yield return new WaitForSeconds(0.6f);
            yield return Capture("ghosts-lit");
            Player.SetFlashlight(false);
            yield return new WaitForSeconds(0.4f);
            yield return Capture("ghosts-dark");
        }

        [UnityTest]
        public IEnumerator Rooms()
        {
            Session.Hud.Canvas.gameObject.SetActive(false);
            var views = new[]
            {
                ("room-living", new Vector3(-2.7f, 0.05f, 6.3f), new Vector3(-7.5f, 0.9f, 2f)),
                ("room-living-fire", new Vector3(-4.6f, 0.05f, 3.6f), new Vector3(-9.6f, 1.1f, 4.5f)),
                ("room-kitchen", new Vector3(-9f, 0.05f, 9.2f), new Vector3(-4.5f, 0.9f, 13f)),
                ("room-kitchen-back", new Vector3(-3f, 0.05f, 11.6f), new Vector3(-8f, 0.9f, 8f)),
                ("room-hall", new Vector3(0.4f, 0.05f, 0.7f), new Vector3(-0.2f, 1.3f, 9f)),
                ("room-study", new Vector3(2.8f, 0.05f, 1.6f), new Vector3(7.5f, 0.8f, 5.8f)),
                ("room-bedroom", new Vector3(3f, 0.05f, 9.2f), new Vector3(7.5f, 0.8f, 12.6f)),
                ("room-bedroom-back", new Vector3(8.6f, 0.05f, 9.7f), new Vector3(2.2f, 1f, 8.7f)),
                ("yard-van", new Vector3(-3.6f, 0.05f, -4.6f), new Vector3(0.4f, 1f, -10f)),
                ("yard-tyre", new Vector3(-1.4f, 0.05f, -7.6f), new Vector3(-1.6f, 0.4f, -9f)),
                ("yard-house", new Vector3(4.6f, 0.05f, -6.8f), new Vector3(-1f, 1.8f, 0f)),
            };
            foreach (var (name, from, to) in views)
            {
                Player.Teleport(from, 0f, 0f);
                Player.LookAt(to);
                yield return new WaitForSeconds(0.6f);
                yield return Capture(name);
            }

            yield return StandAndAim(new Vector3(6.5f, 0.05f, 9.9f), new Vector3(6.5f, 0.6f, 11.4f));
            Input.PressContext();
            yield return new WaitForSeconds(0.8f);
            yield return Capture("hiding-under-bed");
            var ghost = SpawnGhostFacing(new Vector3(6.1f, 0f, 8.8f), new Vector3(9f, 0f, 9.2f));
            ghost.enabled = false;
            ghost.GetComponentInChildren<GhostFigure>().Pose(0f, 0f, 0.4f, 1f);
            yield return new WaitForSeconds(0.3f);
            yield return Capture("hiding-under-bed-ghost");
        }

        [UnityTest]
        public IEnumerator Loot()
        {
            Session.Hud.Canvas.gameObject.SetActive(false);
            Player.View.GetComponentInChildren<FirstPersonHands>().gameObject.SetActive(false);
            foreach (var item in new System.Collections.Generic.List<LootItem>(LootItem.All))
            {
                var target = item.transform.position;
                var side = new Vector3(target.x < 0f ? -6f : 6f, 0f, target.z < 7f ? 3.5f : 10f) - target;
                side.y = 0f;
                Player.enabled = false;
                Player.View.transform.position = target + side.normalized * 0.95f + Vector3.up * 0.35f;
                Player.View.transform.LookAt(target);
                yield return new WaitForSeconds(0.6f);
                yield return Capture("loot-" + item.Definition.Id);
            }
        }

        [UnityTest]
        public IEnumerator CarryingPaleLoot()
        {
            var vase = Item("vase");
            yield return StandAndAim(new Vector3(3.6f, 0.05f, 8.6f), vase.transform.position);
            Input.PressContext();
            yield return new WaitForSeconds(0.3f);
            Player.Teleport(new Vector3(4.2f, 0.05f, 9f), 100f, 6f);
            yield return new WaitForSeconds(0.8f);
            yield return Capture("carry-vase");
        }

        [UnityTest]
        public IEnumerator Tour()
        {
            // 1. Arriving at the van, looking at the house.
            Player.Teleport(new Vector3(-1.2f, 0.05f, -5.2f), 12f, 4f);
            yield return new WaitForSeconds(1f);
            yield return Capture("01-van-and-house");

            // 2. Inside the living room.
            Player.Teleport(new Vector3(-2.6f, 0.05f, 4.6f), -118f, 8f);
            yield return new WaitForSeconds(0.5f);
            yield return Capture("02-in-the-house");

            // 3. Carrying the gramophone through the bedroom.
            var gramophone = Item("gramophone");
            yield return StandAndAim(gramophone.transform.position + new Vector3(1.3f, 0.05f, -1.3f), gramophone.transform.position);
            Input.PressContext();
            yield return new WaitForSeconds(0.3f);
            Player.Teleport(new Vector3(4.2f, 0.05f, 9f), 100f, 6f);
            yield return new WaitForSeconds(0.6f);
            yield return Capture("03-carrying");

            // 4. Being chased in the hallway.
            Input.PressContext();
            yield return new WaitForSeconds(0.3f);
            Bot.Wander = true;
            Bot.Agent.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(new Vector3(-6f, 0f, 9.5f));
            Player.Teleport(new Vector3(0f, 0.05f, 2.5f), 0f, 2f);
            var ghost = SpawnGhostFacing(new Vector3(0f, 0f, 9f), PlayerAgent.transform.position);
            float end = Time.time + 6f;
            while (Time.time < end && !(ghost.State == GhostState.Chase && Vector3.Distance(ghost.transform.position, PlayerAgent.transform.position) < 3.6f))
            {
                Player.LookAt(ghost.transform.position + Vector3.up * 1.2f);
                yield return null;
            }
            yield return Capture("04-chased");

            // 5. Caught, then spectating the teammate.
            yield return WaitForDeathOrTimeout(3f);
            if (!PlayerAgent.IsDead)
            {
                Session.GhostTouched(ghost, PlayerAgent);
            }
            yield return new WaitForSeconds(1.2f);
            yield return Capture("05-spectating");

            // 6. Results.
            Session.GhostTouched(ghost, Bot.Agent);
            yield return new WaitForSeconds(0.5f);
            yield return Capture("06-results");
        }

        [UnityTest]
        public IEnumerator Characters()
        {
            // The teammate up close, in the hall and lit by the player's flashlight.
            Bot.Agent.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(new Vector3(0.2f, 0f, 4.2f));
            Bot.transform.rotation = Quaternion.Euler(0f, 200f, 0f);
            yield return StandAndAim(new Vector3(-0.3f, 0.05f, 1.9f), new Vector3(0.2f, 0.95f, 4.2f));
            yield return new WaitForSeconds(0.6f);
            yield return Capture("char-teammate");

            Session.SetPaused(true);
            yield return null;
            Session.Hud.ColorPicker.Choose(6);
            yield return null;
            yield return null;
            PhotographPlayer();
            yield return Capture("char-picker");
            Session.Hud.ColorPicker.Choose(0);
            Session.SetPaused(false);

            // Nose against the front wall: the hand has to stay in view.
            yield return StandAndAim(new Vector3(3f, 0.05f, -0.9f), new Vector3(3f, 1.5f, 2f));
            Player.GetComponent<CharacterController>().Move(Vector3.forward);
            yield return new WaitForSeconds(0.6f);
            yield return Capture("char-at-wall");

            // A clear view of the ghost, then of it lunging.
            Bot.Agent.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(new Vector3(-6f, 0f, 9.5f));
            var ghost = SpawnGhostFacing(new Vector3(0.1f, 0f, 5.2f), new Vector3(0f, 0f, 12f));
            ghost.enabled = false;
            ghost.transform.rotation = Quaternion.Euler(0f, 190f, 0f);
            ghost.GetComponentInChildren<GhostFigure>().Pose(0f, 0.6f, 0f, 1f);
            yield return StandAndAim(new Vector3(-0.3f, 0.05f, 2.9f), new Vector3(0.1f, 1.05f, 5.2f));
            yield return new WaitForSeconds(0.6f);
            yield return Capture("char-ghost");

            ghost.gameObject.SetActive(false);
            Bot.Agent.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(new Vector3(0.3f, 0f, 4.4f));
            Bot.transform.rotation = Quaternion.Euler(0f, 120f, 0f);
            Session.GhostTouched(null, Bot.Agent);
            yield return StandAndAim(new Vector3(-0.3f, 0.05f, 2.4f), new Vector3(0.1f, 0.2f, 4.4f));
            yield return new WaitForSeconds(0.6f);
            yield return Capture("char-fallen");
        }

        [UnityTest]
        public IEnumerator HidingAndSuccess()
        {
            yield return StandAndAim(new Vector3(-8.1f, 0.05f, 6.1f), new Vector3(-9.45f, 1.05f, 6.1f));
            Input.PressContext();
            yield return new WaitForSeconds(0.3f);
            SpawnGhostFacing(new Vector3(-6.2f, 0f, 5.6f), new Vector3(-9f, 0f, 6.1f));
            yield return new WaitForSeconds(0.6f);
            yield return Capture("07-hiding");

            Input.PressContext();
            Session.Deliver(Item("safe"), PlayerAgent);
            Session.Deliver(Item("gramophone"), PlayerAgent);
            Session.Deliver(Item("painting"), PlayerAgent);
            Session.Deliver(Item("jewellery-box"), PlayerAgent);
            Player.Teleport(new Vector3(0f, 0.05f, -7f), 0f);
            yield return null;
            Input.PressLeave();
            yield return new WaitForSeconds(0.3f);
            yield return Capture("08-results-success");
        }

        IEnumerator WaitForDeathOrTimeout(float seconds)
        {
            float end = Time.time + seconds;
            while (!PlayerAgent.IsDead && Time.time < end)
            {
                yield return null;
            }
        }
    }
}
