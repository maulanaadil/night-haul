using System.Collections;
using System.IO;
using NightHaul.Core;
using NightHaul.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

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
        const int Width = 2400;
        const int Height = 1080;

        protected override bool ShowTouchControls => true;

        // Real target and timer so the shots show what a player sees; ghosts only appear when a shot spawns one.
        protected override RoundConfig Config => new RoundConfig { FirstGhostDelaySeconds = 100000f };

        static string OutputFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".context", "screenshots"));

        IEnumerator Capture(string name)
        {
            var camera = Player.View;
            var canvas = Session.Hud.Canvas;
            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 0.2f;
            camera.targetTexture = rt;
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            camera.Render();

            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;
            Directory.CreateDirectory(OutputFolder);
            File.WriteAllBytes(Path.Combine(OutputFolder, name + ".png"), tex.EncodeToPNG());

            camera.targetTexture = null;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Object.Destroy(tex);
            rt.Release();
            Debug.Log($"[NightHaul] Saved screenshot {name}");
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
