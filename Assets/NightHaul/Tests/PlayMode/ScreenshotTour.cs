using System.Collections;
using System.IO;
using System.Linq;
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

        public static void Render(Camera camera, RenderTexture target) =>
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
            Player.Teleport(new Vector3(-0.85f, 0.05f, 2.6f), 0f, 3f);
            var kinds = new[] { (GhostKind.Hitam, -0.6f, 7f), (GhostKind.Putih, 0f, 5.6f), (GhostKind.Merah, 0.62f, 7f) };
            foreach (var (kind, x, z) in kinds)
            {
                var ghost = Session.SpawnGhost(new Vector3(x - 0.85f, 0f, z), 180f, kind);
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
            const float Up = HousePlan.StoreyHeight;
            var views = new[]
            {
                ("house-front", new Vector3(-7.4f, 0.05f, -8.6f), new Vector3(0f, 3.1f, 0f)),
                ("house-front-close", new Vector3(3.6f, 0.05f, -7.2f), new Vector3(-0.8f, 2.4f, 0f)),
                ("yard-back", new Vector3(12f, 0.05f, 17.6f), new Vector3(0f, 2.8f, 9f)),
                ("yard-van", new Vector3(-3.6f, 0.05f, -4.6f), new Vector3(0.4f, 1f, -10f)),
                ("g-hall", new Vector3(-0.6f, 0.05f, 0.5f), new Vector3(0.1f, 1.5f, 7f)),
                ("g-hall-back", new Vector3(-0.9f, 0.05f, 11.2f), new Vector3(0.6f, 1.2f, 6f)),
                ("g-living", new Vector3(-2.5f, 0.05f, 1.6f), new Vector3(-6.4f, 0.8f, 5.6f)),
                ("g-living-front", new Vector3(-4f, 0.05f, 6.3f), new Vector3(-5.6f, 0.9f, 0.6f)),
                ("g-kitchen", new Vector3(-2.6f, 0.05f, 9f), new Vector3(-6f, 0.9f, 11.4f)),
                ("g-kitchen-back", new Vector3(-3f, 0.05f, 10.9f), new Vector3(-6.4f, 0.8f, 7.8f)),
                ("g-dining", new Vector3(2.5f, 0.05f, 1.4f), new Vector3(6f, 0.8f, 4.6f)),
                ("g-dining-front", new Vector3(7.4f, 0.05f, 6f), new Vector3(3.8f, 0.8f, 1f)),
                ("g-laundry", new Vector3(3.7f, 0.05f, 7.5f), new Vector3(3.8f, 0.9f, 11.5f)),
                ("g-washroom", new Vector3(6.2f, 0.05f, 7.6f), new Vector3(7.1f, 0.7f, 11.2f)),
                ("g-cellar-door", new Vector3(0.2f, 0.05f, 9.6f), new Vector3(1.2f, 0.7f, 7f)),
                ("u-stairs-down", new Vector3(1.15f, Up + 0.05f, 8.2f), new Vector3(1f, Up - 1.4f, 4f)),
                ("u-landing", new Vector3(-0.8f, Up + 0.05f, 10.9f), new Vector3(-0.5f, Up + 1.1f, 3f)),
                ("u-landing-front", new Vector3(-0.9f, Up + 0.05f, 2f), new Vector3(0.4f, Up + 1f, 8f)),
                ("u-master", new Vector3(-2.5f, Up + 0.05f, 2.4f), new Vector3(-6f, Up + 0.7f, 4.8f)),
                ("u-master-front", new Vector3(-6.8f, Up + 0.05f, 5.4f), new Vector3(-3.4f, Up + 0.9f, 0.6f)),
                ("u-dressing", new Vector3(-3.4f, Up + 0.05f, 7f), new Vector3(-7.4f, Up + 1.1f, 7.1f)),
                ("u-child", new Vector3(-2.6f, Up + 0.05f, 10.2f), new Vector3(-6.4f, Up + 0.6f, 9.4f)),
                ("u-child-back", new Vector3(-7.2f, Up + 0.05f, 11.2f), new Vector3(-3.6f, Up + 0.6f, 9.2f)),
                ("u-office", new Vector3(2.6f, Up + 0.05f, 1.2f), new Vector3(5f, Up + 1f, 6f)),
                ("u-office-front", new Vector3(3f, Up + 0.05f, 5.2f), new Vector3(7.4f, Up + 0.8f, 1.2f)),
                ("u-bathroom", new Vector3(5.1f, Up + 0.05f, 8.3f), new Vector3(2.9f, Up + 0.7f, 11.3f)),
                ("u-linen", new Vector3(6.3f, Up + 0.05f, 7.5f), new Vector3(7.2f, Up + 1f, 11f)),
                ("b-foot", new Vector3(1.1f, 0.05f - Up, 2.2f), new Vector3(1.1f, 1.3f - Up, 6f)),
                ("b-cellar", new Vector3(-0.6f, 0.05f - Up, 1.2f), new Vector3(-5f, 0.7f - Up, 5f)),
                ("b-cellar-locker", new Vector3(-4.6f, 0.05f - Up, 5f), new Vector3(-0.6f, 0.9f - Up, 5.4f)),
                ("b-boiler", new Vector3(0.8f, 0.05f - Up, 9f), new Vector3(-4f, 0.9f - Up, 11f)),
                ("b-long", new Vector3(4.4f, 0.05f - Up, 0.6f), new Vector3(4.2f, 1.1f - Up, 11f)),
                ("b-long-end", new Vector3(3.4f, 0.05f - Up, 8.6f), new Vector3(4.6f, 0.5f - Up, 11.2f)),
            };
            foreach (var (name, from, to) in views)
            {
                Player.Teleport(from, 0f, 0f);
                Player.LookAt(to);
                yield return new WaitForSeconds(0.6f);
                yield return Capture(name);
            }

            // Without the flashlight a player still has to find the doorways.
            Player.SetFlashlight(false);
            foreach (var (name, from, to) in views.Where(v => v.Item1 is "g-hall" or "g-living" or "g-dining" or "u-landing" or "u-child" or "b-cellar" or "b-long"))
            {
                Player.Teleport(from, 0f, 0f);
                Player.LookAt(to);
                yield return new WaitForSeconds(0.6f);
                yield return Capture(name + "-dark");
            }
            Player.SetFlashlight(true);

            var (foot, mattress) = InFrontOf(Hideout("Under the bed"));
            yield return StandAndAim(foot, mattress);
            Input.PressContext();
            yield return new WaitForSeconds(0.8f);
            yield return Capture("hiding-under-bed");
            var ghost = SpawnGhostFacing(foot + PlayerAgent.transform.forward * 0.6f + new Vector3(-0.4f, 0f, 0f), foot + Vector3.right * 4f);
            ghost.enabled = false;
            ghost.GetComponentInChildren<GhostFigure>().Pose(0f, 0f, 0.4f, 1f);
            yield return new WaitForSeconds(0.3f);
            yield return Capture("hiding-under-bed-ghost");
        }

        [UnityTest]
        public IEnumerator FrontDoor()
        {
            var outside = (new Vector3(0.9f, 0.05f, -3.6f), new Vector3(0f, 1.2f, 0f));
            var inside = (new Vector3(-0.6f, 0.05f, 3.6f), new Vector3(0f, 1.1f, 0f));
            yield return StandAndAim(outside.Item1, outside.Item2);
            yield return new WaitForSeconds(0.6f);
            yield return Capture("door-open-outside");
            Player.Teleport(inside.Item1, 0f);
            Player.LookAt(inside.Item2);
            yield return new WaitForSeconds(0.6f);
            yield return Capture("door-open-inside");
            Session.FrontDoor.Shut(20f);
            yield return new WaitForSeconds(0.8f);
            yield return Capture("door-shut-inside");
            Player.Teleport(outside.Item1, 0f);
            Player.LookAt(outside.Item2);
            yield return new WaitForSeconds(0.6f);
            yield return Capture("door-shut-outside");
        }

        [UnityTest]
        public IEnumerator GhostMoods()
        {
            Player.Teleport(new Vector3(-0.85f, 0.05f, 2.4f), 0f, 3f);
            var ghost = Session.SpawnGhost(new Vector3(-0.85f, 0f, 5f), 180f);
            yield return null;
            ghost.enabled = false;
            var figure = ghost.GetComponentInChildren<GhostFigure>();
            foreach (var (name, state, look) in new[]
            {
                ("patrol", GhostState.Patrol, new Vector3(-6f, 1.4f, 4f)), ("search", GhostState.Search, new Vector3(4f, 1f, 3.4f)), ("chase", GhostState.Chase, new Vector3(-0.85f, 1.4f, 2.4f)),
            })
            {
                figure.LookAt(look);
                for (int i = 0; i < 40; i++)
                {
                    figure.Animate(state, 0.04f);
                }
                yield return Capture("ghost-" + name);
            }
        }

        [UnityTest]
        public IEnumerator Haunts()
        {
            Player.Teleport(new Vector3(-0.85f, 0.05f, 1.6f), 0f, 3f);
            var haunting = Haunting.Create(Session, GhostPrefab());
            haunting.enabled = false;
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(haunting.Play(Haunt.Figure));
            yield return new WaitForSeconds(0.5f);
            yield return Capture("haunt-figure");

            haunting.Play(Haunt.LightsOut);
            Player.SetFlashlight(false);
            yield return new WaitForSeconds(0.5f);
            yield return Capture("haunt-lights-out");
            Player.SetFlashlight(true);

            yield return StandAndAim(new Vector3(-4.9f, 3.05f, 1.6f), new Vector3(-7.1f, 3.5f, 3.4f));
            yield return new WaitForSeconds(0.6f);
            yield return Capture("haunt-chair-still");
            // The flashlight has settled again after the lights went out.
            yield return new WaitForSeconds(1f);
            GameSession.Haunted = true;
            yield return new WaitForSeconds(0.45f);
            yield return Capture("haunt-chair-rocking");

            // Last, because it takes the camera out of the player's hands.
            var rat = Object.FindObjectsByType<Rat>(FindObjectsSortMode.InstanceID).First(r => Mathf.Abs(r.transform.position.y) < 1f);
            rat.enabled = false;
            rat.transform.position = new Vector3(-4.6f, rat.transform.position.y, 4.7f);
            var at = rat.transform.position;
            Player.enabled = false;
            Player.View.transform.position = at + new Vector3(0.75f, 0.5f, 0.55f);
            Player.View.transform.LookAt(at);
            yield return new WaitForSeconds(0.6f);
            yield return Capture("haunt-rat");
        }

        GameObject GhostPrefab()
        {
            var ghost = Session.SpawnGhost(new Vector3(4.2f, -3f, 11f), 0f);
            ghost.enabled = false;
            return ghost.gameObject;
        }

        [UnityTest]
        public IEnumerator Brightness()
        {
            int saved = GameSettings.Brightness;
            const float Down = -HousePlan.StoreyHeight;
            var views = new[]
            {
                ("hall", new Vector3(-0.6f, 0.05f, 0.5f), new Vector3(0.1f, 1.5f, 7f)),
                ("living", new Vector3(-2.5f, 0.05f, 1.6f), new Vector3(-6.4f, 0.8f, 5.6f)),
                ("cellar", new Vector3(-0.6f, 0.05f + Down, 1.2f), new Vector3(-5f, 0.7f + Down, 5f)),
            };
            foreach (int level in new[] { GameSettings.DarkestLevel, 0, GameSettings.BrightestLevel })
            {
                GameSettings.Brightness = level;
                foreach (var (name, from, to) in views)
                {
                    Player.Teleport(from, 0f, 0f);
                    Player.LookAt(to);
                    foreach (bool light in new[] { true, false })
                    {
                        Player.SetFlashlight(light);
                        yield return new WaitForSeconds(0.5f);
                        yield return Capture($"brightness{level:+0;-0;0}-{name}{(light ? "" : "-dark")}");
                    }
                }
            }
            Session.SetPaused(true);
            yield return null;
            yield return Capture("brightness-pause");
            GameSettings.Brightness = saved;
            yield return null;
            yield return Capture("brightness-pause-preview");
        }

        [UnityTest]
        public IEnumerator Loot()
        {
            Session.Hud.Canvas.gameObject.SetActive(false);
            Player.View.GetComponentInChildren<FirstPersonHands>().gameObject.SetActive(false);
            foreach (var item in new System.Collections.Generic.List<LootItem>(LootItem.All))
            {
                var target = item.transform.position;
                var room = HousePlan.Rooms.First(r => r.Floor.Contains(new Vector2(target.x, target.z)) && target.y > r.Y - 0.1f && target.y < r.Y + HousePlan.WallHeight);
                var side = new Vector3(room.Floor.center.x, 0f, room.Floor.center.y) - target;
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
            yield return StandAndAim(new Vector3(-0.5f, 3.05f, 7.2f), vase.transform.position);
            Input.PressContext();
            yield return new WaitForSeconds(0.3f);
            Player.Teleport(new Vector3(-0.8f, 3.05f, 8.6f), 180f, 8f);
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
            Player.Teleport(new Vector3(-0.7f, 0.05f, 0.8f), 12f, 2f);
            yield return new WaitForSeconds(0.5f);
            yield return Capture("02-in-the-house");

            // 3. Carrying the gramophone out of the child's room.
            var gramophone = Item("gramophone");
            yield return StandAndAim(new Vector3(-3.4f, 3.05f, 10.6f), gramophone.transform.position);
            Input.PressContext();
            yield return new WaitForSeconds(0.3f);
            Player.Teleport(new Vector3(-0.8f, 3.05f, 9.4f), 170f, 8f);
            yield return new WaitForSeconds(0.6f);
            yield return Capture("03-carrying");

            // 4. Being chased in the hallway.
            Input.PressContext();
            yield return new WaitForSeconds(0.3f);
            // The teammate stays upstairs, or she would go for them first.
            Bot.Agent.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(new Vector3(4.4f, 3f, 2.6f));
            Player.Teleport(new Vector3(-0.8f, 0.05f, 2.5f), 0f, 2f);
            var ghost = SpawnGhostFacing(new Vector3(-0.8f, 0f, 9f), PlayerAgent.transform.position);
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
            Bot.Agent.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(new Vector3(-0.6f, 0f, 4.2f));
            Bot.transform.rotation = Quaternion.Euler(0f, 200f, 0f);
            yield return StandAndAim(new Vector3(-1.1f, 0.05f, 1.9f), new Vector3(-0.6f, 0.95f, 4.2f));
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
            yield return StandAndAim(new Vector3(5f, 0.05f, -0.9f), new Vector3(5f, 1.5f, 2f));
            Player.GetComponent<CharacterController>().Move(Vector3.forward);
            yield return new WaitForSeconds(0.6f);
            yield return Capture("char-at-wall");

            // A clear view of the ghost, then of it lunging.
            Bot.Agent.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(new Vector3(-3.4f, 0f, 9.4f));
            var ghost = SpawnGhostFacing(new Vector3(-0.7f, 0f, 5.2f), new Vector3(-0.7f, 0f, 12f));
            ghost.enabled = false;
            ghost.transform.rotation = Quaternion.Euler(0f, 190f, 0f);
            ghost.GetComponentInChildren<GhostFigure>().Pose(0f, 0.6f, 0f, 1f);
            yield return StandAndAim(new Vector3(-1.1f, 0.05f, 2.9f), new Vector3(-0.7f, 1.05f, 5.2f));
            yield return new WaitForSeconds(0.6f);
            yield return Capture("char-ghost");

            ghost.gameObject.SetActive(false);
            Bot.Agent.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(new Vector3(-0.5f, 0f, 4.4f));
            Bot.transform.rotation = Quaternion.Euler(0f, 120f, 0f);
            Session.GhostTouched(null, Bot.Agent);
            yield return StandAndAim(new Vector3(-1.1f, 0.05f, 2.4f), new Vector3(-0.7f, 0.2f, 4.4f));
            yield return new WaitForSeconds(0.6f);
            yield return Capture("char-fallen");
        }

        [UnityTest]
        public IEnumerator HidingAndSuccess()
        {
            var (front, closet) = InFrontOf(Hideout("Coat closet"));
            yield return StandAndAim(front, closet);
            Input.PressContext();
            yield return new WaitForSeconds(0.3f);
            SpawnGhostFacing(front.Flat() + new Vector3(1.5f, 0f, -0.6f), closet);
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
