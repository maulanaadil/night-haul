using System.Collections.Generic;
using System.Text;
using NightHaul.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace NightHaul.Game
{
    /// <summary>Everything on screen: score, timer, prompts, touch controls, death, pause and results.</summary>
    public sealed class Hud : MonoBehaviour
    {
        static readonly Color Panel = new Color(0.03f, 0.04f, 0.07f, 0.72f);
        static readonly Color Gold = new Color(1f, 0.84f, 0.4f);
        static readonly Color Danger = new Color(1f, 0.35f, 0.3f);
        static readonly Color Good = new Color(0.45f, 0.95f, 0.55f);

        struct ToastLine
        {
            public string Text;
            public float Until;
        }

        GameSession session;
        Canvas canvas;
        RectTransform safeArea;
        Rect appliedSafeArea;

        Text scoreText;
        Image scoreFill;
        Text timerText;
        Text ghostText;
        Text healthText;
        Text focusText;
        Text carryText;
        Text toastText;
        Text hintText;
        Image crosshair;
        Image damageFlash;
        RectTransform hiddenOverlay;
        RectTransform deathBanner;
        Text deathText;
        Text spectateText;
        RectTransform pausePanel;
        Text sensitivityText;
        Text touchToggleText;
        RectTransform resultsPanel;
        RectTransform gameplayRoot;

        readonly List<ToastLine> toasts = new List<ToastLine>();
        readonly StringBuilder builder = new StringBuilder();

        public TouchControls Touch { get; private set; }
        public Canvas Canvas => canvas;
        public bool ResultsVisible => resultsPanel != null && resultsPanel.gameObject.activeSelf;
        public Text ResultsTitle { get; private set; }
        public Text ResultsScore { get; private set; }
        public Button PlayAgainButton { get; private set; }
        public ColorPicker ColorPicker { get; private set; }
        public string LastToast => toasts.Count > 0 ? toasts[toasts.Count - 1].Text : string.Empty;

        public static Hud Create(GameSession session)
        {
            EnsureEventSystem();
            var go = new GameObject("HUD", typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            go.AddComponent<GraphicRaycaster>();
            var hud = go.AddComponent<Hud>();
            hud.session = session;
            hud.canvas = canvas;
            hud.Build();
            return hud;
        }

        static void EnsureEventSystem()
        {
            if (EventSystem.current != null || Object.FindFirstObjectByType<EventSystem>() != null)
            {
                return;
            }
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Object.DontDestroyOnLoad(es);
        }

        void Build()
        {
            var root = (RectTransform)transform;
            damageFlash = UiFactory.Image(UiFactory.Stretch(root, "DamageFlash"), new Color(0.8f, 0f, 0f, 0f));

            hiddenOverlay = UiFactory.Stretch(root, "HiddenOverlay");
            hiddenOverlay.gameObject.SetActive(false);

            safeArea = UiFactory.Stretch(root, "SafeArea");
            ApplySafeArea();

            gameplayRoot = UiFactory.Stretch(safeArea, "Gameplay");
            Touch = TouchControls.Build(gameplayRoot);
            Touch.gameObject.SetActive(TouchControls.ShouldShowByDefault);
            BuildTopBar(safeArea);
            BuildCenter(safeArea, root);
            BuildDeath(safeArea);
            BuildPause(root);
            BuildResults(root);
        }

        void BuildTopBar(RectTransform parent)
        {
            var scorePanel = UiFactory.Rect(parent, "Score", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -24f), new Vector2(470f, 112f));
            UiFactory.Image(scorePanel, Panel, UiFactory.Rounded);
            scoreText = UiFactory.Label(scorePanel, "ScoreText", "", 40, TextAnchor.UpperLeft, Gold,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(24f, -12f), new Vector2(-48f, 56f));
            var barBack = UiFactory.Rect(scorePanel, "Bar", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(24f, 18f), new Vector2(-48f, 18f));
            UiFactory.Image(barBack, new Color(1f, 1f, 1f, 0.15f), UiFactory.Rounded);
            var fill = UiFactory.Rect(barBack, "Fill", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            scoreFill = UiFactory.Image(fill, Gold, UiFactory.Rounded);

            var timerPanel = UiFactory.Rect(parent, "Timer", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(260f, 112f));
            UiFactory.Image(timerPanel, Panel, UiFactory.Rounded);
            timerText = UiFactory.Label(timerPanel, "TimerText", "", 52, TextAnchor.UpperCenter, Color.white,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(0f, 62f));
            ghostText = UiFactory.Label(timerPanel, "GhostText", "", 26, TextAnchor.LowerCenter, new Color(0.75f, 0.85f, 1f),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(0f, 34f));

            var healthPanel = UiFactory.Rect(parent, "Health", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-150f, -24f), new Vector2(250f, 112f));
            UiFactory.Image(healthPanel, Panel, UiFactory.Rounded);
            healthText = UiFactory.Label(healthPanel, "HealthText", "", 36, TextAnchor.MiddleCenter, Color.white,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Button(parent, "Pause", "II", 40, Panel, new Vector2(1f, 1f), new Vector2(-75f, -80f), new Vector2(112f, 112f), () => session.SetPaused(true));
        }

        void BuildCenter(RectTransform parent, RectTransform screen)
        {
            // The crosshair marks where the camera aims, so it centres on the whole screen, not the safe area.
            var c = new Vector2(0.5f, 0.5f);
            var cross = UiFactory.Rect(screen, "Crosshair", c, c, c, Vector2.zero, new Vector2(12f, 12f));
            crosshair = UiFactory.Image(cross, new Color(1f, 1f, 1f, 0.7f), UiFactory.Circle);
            focusText = UiFactory.Label(screen, "Focus", "", 36, TextAnchor.UpperCenter, Color.white, c, c, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(1100f, 100f));
            toastText = UiFactory.Label(parent, "Toasts", "", 34, TextAnchor.UpperCenter, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -160f), new Vector2(1200f, 200f));

            var carry = UiFactory.Rect(parent, "Carry", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(1060f, 80f));
            UiFactory.Image(carry, Panel, UiFactory.Rounded);
            carryText = UiFactory.CenteredLabel(carry, "", 32, Gold);

            hintText = UiFactory.Label(parent, "KeyboardHint",
                "WASD move · Shift run · C crouch · E / right-click grab, drop, hide, deliver · Left-click / Q shove, throw · F light · L leave · Tab next view · Esc pause cursor",
                22, TextAnchor.LowerLeft, new Color(1f, 1f, 1f, 0.55f),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(30f, 20f), new Vector2(760f, 120f));
        }

        void BuildDeath(RectTransform parent)
        {
            deathBanner = UiFactory.Rect(parent, "Death", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(1100f, 170f));
            UiFactory.Image(deathBanner, new Color(0.25f, 0.02f, 0.02f, 0.8f), UiFactory.Rounded);
            deathText = UiFactory.Label(deathBanner, "DeathText", "", 46, TextAnchor.UpperCenter, Danger,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(-40f, 60f));
            spectateText = UiFactory.Label(deathBanner, "Spectating", "", 30, TextAnchor.LowerCenter, Color.white,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(-40f, 80f));
            deathBanner.gameObject.SetActive(false);
        }

        void BuildPause(RectTransform parent)
        {
            pausePanel = UiFactory.Stretch(parent, "Pause");
            UiFactory.Image(pausePanel, new Color(0.01f, 0.012f, 0.02f, 0.94f), null, true);
            var c = new Vector2(0.5f, 0.5f);
            const float menu = 420f;
            ColorPicker = ColorPicker.Build(pausePanel, session, session.FigurePrefab, new Vector2(-430f, 0f));
            UiFactory.Label(pausePanel, "Title", "PAUSED", 80, TextAnchor.MiddleCenter, Color.white, c, c, c, new Vector2(menu, 300f), new Vector2(900f, 120f));
            sensitivityText = UiFactory.Label(pausePanel, "Sensitivity", "", 40, TextAnchor.MiddleCenter, Color.white, c, c, c, new Vector2(menu, 150f), new Vector2(900f, 80f));
            UiFactory.Button(pausePanel, "Slower", "-", 60, Panel, c, new Vector2(menu - 330f, 150f), new Vector2(120f, 110f), () => ChangeSensitivity(-0.1f));
            UiFactory.Button(pausePanel, "Faster", "+", 60, Panel, c, new Vector2(menu + 330f, 150f), new Vector2(120f, 110f), () => ChangeSensitivity(0.1f));
            var toggle = UiFactory.Button(pausePanel, "TouchToggle", "", 34, Panel, c, new Vector2(menu, 10f), new Vector2(560f, 110f), ToggleTouch);
            touchToggleText = toggle.GetComponentInChildren<Text>();
            UiFactory.Button(pausePanel, "Resume", "RESUME", 44, new Color(0.2f, 0.45f, 0.35f, 0.95f), c, new Vector2(menu - 160f, -170f), new Vector2(300f, 120f), () => session.SetPaused(false));
            UiFactory.Button(pausePanel, "Restart", "RESTART", 44, new Color(0.45f, 0.2f, 0.2f, 0.95f), c, new Vector2(menu + 160f, -170f), new Vector2(300f, 120f), session.PlayAgain);
            pausePanel.gameObject.SetActive(false);
        }

        void BuildResults(RectTransform parent)
        {
            resultsPanel = UiFactory.Stretch(parent, "Results");
            UiFactory.Image(resultsPanel, new Color(0.01f, 0.01f, 0.03f, 0.9f), null, true);
            var c = new Vector2(0.5f, 0.5f);
            ResultsTitle = UiFactory.Label(resultsPanel, "Title", "", 130, TextAnchor.MiddleCenter, Good, c, c, c, new Vector2(0f, 360f), new Vector2(1400f, 160f));
            UiFactory.Label(resultsPanel, "Reason", "", 40, TextAnchor.MiddleCenter, Color.white, c, c, c, new Vector2(0f, 250f), new Vector2(1500f, 70f));
            ResultsScore = UiFactory.Label(resultsPanel, "Score", "", 56, TextAnchor.MiddleCenter, Gold, c, c, c, new Vector2(0f, 150f), new Vector2(1500f, 90f));
            UiFactory.Label(resultsPanel, "Delivered", "", 32, TextAnchor.UpperCenter, new Color(0.85f, 0.85f, 0.9f), c, c, c, new Vector2(0f, 30f), new Vector2(1500f, 110f));
            UiFactory.Label(resultsPanel, "Team", "", 34, TextAnchor.UpperCenter, Color.white, c, c, c, new Vector2(0f, -110f), new Vector2(1500f, 170f));
            PlayAgainButton = UiFactory.Button(resultsPanel, "PlayAgain", "PLAY AGAIN", 52, new Color(0.2f, 0.45f, 0.35f, 0.95f), c, new Vector2(0f, -340f), new Vector2(480f, 130f), session.PlayAgain);
            resultsPanel.gameObject.SetActive(false);
        }

        void ApplySafeArea()
        {
            var area = Screen.safeArea;
            if (area == appliedSafeArea || Screen.width <= 0 || Screen.height <= 0)
            {
                return;
            }
            appliedSafeArea = area;
            safeArea.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            safeArea.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
        }

        void Update()
        {
            ApplySafeArea();
            var round = session.Round;
            var local = session.LocalPlayer;
            var record = round.GetPlayer(local.PlayerId);

            scoreText.text = $"LOOT ${round.Score:N0} / ${round.Target:N0}";
            scoreFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(round.Score / (float)Mathf.Max(1, round.Target)), 1f);
            scoreFill.color = round.TargetReached ? Good : Gold;
            timerText.text = RoundSummary.FormatTime(round.TimeRemaining);
            timerText.color = round.TimeRemaining <= 60f ? Danger : Color.white;
            int ghosts = session.Ghosts.Count;
            ghostText.text = ghosts == 0 ? "No ghosts yet" : ghosts == 1 ? "1 ghost" : $"{ghosts} ghosts";
            healthText.text = record != null ? $"HEALTH {record.Health}" : "";
            healthText.color = record != null && record.Health < 50 ? Danger : Color.white;

            var dmg = damageFlash.color;
            dmg.a = Mathf.MoveTowards(dmg.a, 0f, Time.unscaledDeltaTime * 1.5f);
            damageFlash.color = dmg;

            UpdateToasts();
            bool alive = !local.IsDead && round.IsPlaying;
            bool touchVisible = Touch.gameObject.activeSelf;
            hintText.gameObject.SetActive(!touchVisible && alive && !Application.isMobilePlatform);
            UpdatePrompts(alive, touchVisible);
            UpdateHidden(alive);
            if (deathBanner.gameObject.activeSelf && session.Spectator != null && session.Spectator.IsActive)
            {
                spectateText.text = $"Spectating {session.Spectator.TargetName}. {(touchVisible ? "Tap NEXT VIEW" : "Press Tab")} to switch.";
            }
            if (pausePanel.gameObject.activeSelf != session.IsPaused)
            {
                pausePanel.gameObject.SetActive(session.IsPaused);
                RefreshPause();
            }
        }

        void UpdatePrompts(bool alive, bool touchVisible)
        {
            var interactor = session.LocalController.GetComponent<Interactor>();
            var carrier = session.LocalPlayer.Carrier;
            crosshair.gameObject.SetActive(alive && session.LocalController.HidingIn == null);
            crosshair.rectTransform.sizeDelta = interactor.Action == ContextAction.Grab || interactor.Action == ContextAction.Hide ? new Vector2(22f, 22f) : new Vector2(12f, 12f);

            string focus = "";
            if (alive && interactor.FocusedItem != null)
            {
                var d = interactor.FocusedItem.Definition;
                focus = $"{d.DisplayName}   ${d.Value:N0} · {d.WeightKg:0.#} kg{(d.IsHeavy ? " · heavy" : "")}";
                if (!touchVisible)
                {
                    focus += "\n[E] Grab";
                }
            }
            else if (alive && interactor.FocusedSpot != null)
            {
                focus = touchVisible ? $"{interactor.FocusedSpot.Label}" : $"{interactor.FocusedSpot.Label}\n[E] Hide";
            }
            focusText.text = focus;

            var held = carrier.Held;
            carryText.transform.parent.gameObject.SetActive(alive && held != null);
            if (held != null)
            {
                var d = held.Definition;
                string note = !carrier.CanRun ? "too heavy to run" : (d.IsHeavy ? "heavy, slows you down" : "light");
                string where = interactor.AtVan ? "  ·  at the van: DELIVER" : "";
                carryText.text = $"Carrying {d.DisplayName}  ${d.Value:N0}  ({note}){where}";
            }

            bool canLeave = alive && interactor.AtVan;
            if (!touchVisible)
            {
                if (canLeave)
                {
                    focusText.text = (focus.Length > 0 ? focus + "\n" : "") + "[L] Leave in the van";
                }
                return;
            }
            Touch.Context.SetLabel(ContextLabel(interactor.Action));
            Touch.Context.SetInteractable(interactor.Action != ContextAction.None);
            bool free = session.LocalController.HidingIn == null;
            Touch.Action.SetLabel(carrier.HasItem ? "THROW" : "SHOVE");
            Touch.Action.SetInteractable(free);
            Touch.Crouch.SetInteractable(free);
            Touch.Flashlight.SetInteractable(free);
            Touch.Crouch.SetToggled(session.LocalPlayer.Crouched);
            Touch.Flashlight.SetToggled(session.LocalPlayer.FlashlightOn);
            Touch.Leave.gameObject.SetActive(canLeave);
        }

        static string ContextLabel(ContextAction action)
        {
            switch (action)
            {
                case ContextAction.Grab: return "GRAB";
                case ContextAction.Drop: return "DROP";
                case ContextAction.Deliver: return "DELIVER";
                case ContextAction.Hide: return "HIDE";
                case ContextAction.LeaveHiding: return "COME\nOUT";
                default: return "USE";
            }
        }

        void UpdateHidden(bool alive)
        {
            var spot = session.LocalController.HidingIn;
            bool show = alive && spot != null;
            if (hiddenOverlay.gameObject.activeSelf == show)
            {
                return;
            }
            hiddenOverlay.gameObject.SetActive(show);
            if (!show)
            {
                return;
            }
            foreach (Transform child in hiddenOverlay)
            {
                Destroy(child.gameObject);
            }
            var dark = new Color(0f, 0f, 0f, 0.7f);
            UiFactory.Image(UiFactory.Rect(hiddenOverlay, "Top", new Vector2(0f, 0.86f), Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero), dark);
            UiFactory.Image(UiFactory.Rect(hiddenOverlay, "Bottom", Vector2.zero, new Vector2(1f, 0.14f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero), dark);
            UiFactory.Label(hiddenOverlay, "HiddenText", "HIDDEN: ghosts can't see or touch you", 34, TextAnchor.MiddleCenter, Good,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(1200f, 60f));
        }

        void UpdateToasts()
        {
            float now = Time.unscaledTime;
            toasts.RemoveAll(t => t.Until < now);
            builder.Clear();
            int start = Mathf.Max(0, toasts.Count - 3);
            for (int i = start; i < toasts.Count; i++)
            {
                if (builder.Length > 0)
                {
                    builder.Append('\n');
                }
                builder.Append(toasts[i].Text);
            }
            toastText.text = builder.ToString();
        }

        public void Toast(string text, float seconds)
        {
            toasts.Add(new ToastLine { Text = text, Until = Time.unscaledTime + seconds });
        }

        public void FlashDamage()
        {
            damageFlash.color = new Color(0.8f, 0f, 0f, 0.35f);
        }

        public void ShowDeath(string cause)
        {
            deathBanner.gameObject.SetActive(true);
            deathText.text = $"YOU DIED: {cause}";
            spectateText.text = "";
            damageFlash.color = new Color(0.6f, 0f, 0f, 0.6f);
            Touch.SetSpectating(true);
        }

        public void ShowResults(RoundState round)
        {
            var summary = RoundSummary.Build(round);
            gameplayRoot.gameObject.SetActive(false);
            pausePanel.gameObject.SetActive(false);
            hiddenOverlay.gameObject.SetActive(false);
            deathBanner.gameObject.SetActive(false);
            focusText.text = "";
            toastText.gameObject.SetActive(false);
            resultsPanel.gameObject.SetActive(true);
            resultsPanel.SetAsLastSibling();
            ResultsTitle.text = summary.Title;
            ResultsTitle.color = summary.Success ? Good : Danger;
            resultsPanel.Find("Reason").GetComponent<Text>().text = summary.Reason;
            ResultsScore.text = summary.ScoreLine;
            resultsPanel.Find("Delivered").GetComponent<Text>().text = summary.DeliveredLine;
            resultsPanel.Find("Team").GetComponent<Text>().text = string.Join("\n", summary.PlayerLines);
        }

        void ChangeSensitivity(float delta)
        {
            InputHub.LookSensitivity = Mathf.Round((InputHub.LookSensitivity + delta) * 10f) / 10f;
            RefreshPause();
        }

        void ToggleTouch()
        {
            bool on = !Touch.gameObject.activeSelf;
            Touch.gameObject.SetActive(on);
            PlayerPrefs.SetInt(TouchControls.PrefKey, on ? 1 : 0);
            RefreshPause();
        }

        void RefreshPause()
        {
            sensitivityText.text = $"Look sensitivity  {InputHub.LookSensitivity:0.0}x";
            touchToggleText.text = Touch.gameObject.activeSelf ? "Touch controls: ON" : "Touch controls: OFF";
        }
    }
}
