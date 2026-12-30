using System.Collections.Generic;
using System.Text;
using NightHaul.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace NightHaul.Game
{
    /// <summary>What you see while playing: loot, time, ghosts, health, prompts and touch controls. Also owns the other screens.</summary>
    public sealed class Hud : MonoBehaviour
    {
        static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);
        static readonly Vector2 Top = new Vector2(0.5f, 1f);

        // Outline colours for the three ghosts at the top of the screen, in order of GhostKind.
        static readonly Color[] KindColors = { UiTheme.Bone, new Color(0.95f, 0.22f, 0.2f), new Color(0.62f, 0.5f, 0.98f) };

        struct ToastLine
        {
            public string Text;
            public float Until;
        }

        readonly List<ToastLine> toasts = new List<ToastLine>();
        readonly StringBuilder builder = new StringBuilder();
        readonly List<Image> ghostIcons = new List<Image>();

        GameSession session;
        RectTransform play, hiddenOverlay, deathBanner, carryPanel;
        Text scoreText, timerText, healthText, focusText, carryText, toastText, hintText, deathText, spectateText;
        Image scoreFill, healthFill, heart, crosshair, damageFlash, dangerEdge, blackout;
        ResultsScreen results;
        PauseMenu pause;

        public TouchControls Touch { get; private set; }
        public Canvas Canvas { get; private set; }
        public MainMenu Menu { get; private set; }
        public ColorPicker ColorPicker { get; private set; }
        public bool ResultsVisible => results.gameObject.activeSelf;
        public Text ResultsTitle => results.Title;
        public Text ResultsScore => results.Score;
        public Button PlayAgainButton => results.PlayAgainButton;
        public Button MainMenuButton => results.MainMenuButton;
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
            hud.Canvas = canvas;
            hud.Build();
            return hud;
        }

        static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindFirstObjectByType<EventSystem>() != null)
            {
                return;
            }
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            DontDestroyOnLoad(es);
        }

        void Build()
        {
            var root = (RectTransform)transform;
            play = UiFactory.Stretch(root, "Play");
            dangerEdge = UiFactory.Image(UiFactory.Stretch(play, "DangerEdge"), Color.clear, UiTheme.Vignette);
            damageFlash = UiFactory.Image(UiFactory.Stretch(play, "DamageFlash"), Color.clear);
            BuildHidden();
            var safe = UiFactory.SafeArea(play, "SafeArea");
            Touch = TouchControls.Build(safe);
            Touch.gameObject.SetActive(TouchControls.ShouldShowByDefault);
            BuildTopBar(safe);
            BuildPrompts(safe);
            BuildDeath(safe);
            play.gameObject.SetActive(false);

            // The picker waits here, switched off, until a screen borrows it.
            var shelf = UiFactory.Stretch(root, "Shelf");
            shelf.gameObject.SetActive(false);
            ColorPicker = ColorPicker.Build(shelf, session, session.FigurePrefab);
            pause = PauseMenu.Build(root, session, Touch, ColorPicker);
            results = ResultsScreen.Build(root, session);
            Menu = MainMenu.Build(root, session, Touch, ColorPicker);
            blackout = UiFactory.Image(UiFactory.Stretch(root, "Blackout"), Color.clear);
        }

        void BuildTopBar(RectTransform parent)
        {
            var topLeft = new Vector2(0f, 1f);
            var topRight = Vector2.one;
            var left = new Vector2(0f, 0.5f);

            var loot = UiFactory.Pinned(parent, "Loot", topLeft, new Vector2(30f, -26f), new Vector2(440f, 108f));
            UiFactory.Glass(loot, UiTheme.Glass);
            UiFactory.Icon(loot, Icon.Sack, UiTheme.Gold, left, new Vector2(56f, 0f), 72f);
            scoreText = UiFactory.Heading(loot, "ScoreText", "", 48, TextAnchor.MiddleLeft, UiTheme.Gold, Vector2.zero, Vector2.one, Middle, new Vector2(43f, 13f), new Vector2(-126f, 0f));
            scoreFill = Bar(loot, 106f, UiTheme.Gold);

            timerText = UiFactory.Heading(parent, "TimerText", "", 92, TextAnchor.UpperCenter, UiTheme.Bone, Top, Top, Top, new Vector2(0f, -14f), new Vector2(320f, 100f));
            int most = session.Round.Config.MaxGhosts;
            for (int i = 0; i < most; i++)
            {
                ghostIcons.Add(UiFactory.Icon(parent, Icon.Ghost, UiTheme.Edge, Top, new Vector2((i - (most - 1) * 0.5f) * 62f, -142f), 54f));
            }

            UiFactory.IconButton(parent, "Pause", Icon.Pause, topRight, new Vector2(-84f, -80f), 108f, () => session.SetPaused(true));
            var health = UiFactory.Pinned(parent, "Health", topRight, new Vector2(-154f, -26f), new Vector2(286f, 108f));
            UiFactory.Glass(health, UiTheme.Glass);
            heart = UiFactory.Icon(health, Icon.Heart, UiTheme.Danger, left, new Vector2(54f, 0f), 66f);
            healthText = UiFactory.Heading(health, "HealthText", "", 48, TextAnchor.MiddleLeft, UiTheme.Bone, Vector2.zero, Vector2.one, Middle, new Vector2(43f, 13f), new Vector2(-126f, 0f));
            healthFill = Bar(health, 106f, UiTheme.Danger);
        }

        static Image Bar(RectTransform panel, float from, Color color)
        {
            var back = UiFactory.Rect(panel, "Bar", Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(from, 21f), new Vector2(-from - 28f, 9f));
            UiFactory.Image(back, new Color(1f, 1f, 1f, 0.14f));
            return UiFactory.Image(UiFactory.Rect(back, "Fill", Vector2.zero, Vector2.up, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero), color);
        }

        void BuildPrompts(RectTransform safe)
        {
            // The crosshair marks where the camera aims, so it centres on the whole screen, not the safe area.
            crosshair = UiFactory.Image(UiFactory.Rect(play, "Crosshair", Middle, Middle, Middle, Vector2.zero, new Vector2(12f, 12f)), UiTheme.Faded, UiTheme.Circle);
            focusText = UiFactory.Label(play, "Focus", "", 36, TextAnchor.UpperCenter, UiTheme.Bone, Middle, Middle, Top, new Vector2(0f, -40f), new Vector2(1100f, 100f));
            toastText = UiFactory.Label(safe, "Toasts", "", 34, TextAnchor.UpperCenter, UiTheme.Bone, Top, Top, Top, new Vector2(0f, -190f), new Vector2(1000f, 200f));

            var bottom = new Vector2(0.5f, 0f);
            carryPanel = UiFactory.Pinned(safe, "Carry", bottom, new Vector2(-60f, 34f), new Vector2(760f, 104f));
            UiFactory.Glass(carryPanel, UiTheme.Glass);
            carryText = UiFactory.Label(carryPanel, "Label", "", 31, TextAnchor.MiddleCenter, UiTheme.Gold, Vector2.zero, Vector2.one, Middle, Vector2.zero, new Vector2(-40f, 0f));

            hintText = UiFactory.Label(safe, "KeyboardHint",
                "WASD move · Shift run · C crouch · E / right-click grab, drop, hide, deliver · Left-click / Q shove, throw · F light · L leave · Tab next view · Esc free cursor",
                22, TextAnchor.LowerLeft, UiTheme.Faded, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(30f, 20f), new Vector2(620f, 120f));
        }

        void BuildDeath(RectTransform parent)
        {
            deathBanner = UiFactory.Pinned(parent, "Death", Top, new Vector2(0f, -196f), new Vector2(1000f, 190f));
            UiFactory.Glass(deathBanner, new Color(0.22f, 0.015f, 0.02f, 0.88f));
            deathText = UiFactory.Heading(deathBanner, "DeathText", "", 58, TextAnchor.UpperCenter, UiTheme.Danger, Vector2.zero, Vector2.one, Middle, new Vector2(0f, -14f), new Vector2(-40f, 0f));
            spectateText = UiFactory.Label(deathBanner, "Spectating", "", 30, TextAnchor.LowerCenter, UiTheme.Bone, Vector2.zero, Vector2.one, Middle, new Vector2(0f, 20f), new Vector2(-40f, 0f));
            deathBanner.gameObject.SetActive(false);
        }

        void BuildHidden()
        {
            hiddenOverlay = UiFactory.Stretch(play, "HiddenOverlay");
            var dark = new Color(0f, 0f, 0f, 0.8f);
            UiFactory.Image(UiFactory.Rect(hiddenOverlay, "Top", new Vector2(0f, 0.88f), Vector2.one, Middle, Vector2.zero, Vector2.zero), dark);
            UiFactory.Image(UiFactory.Rect(hiddenOverlay, "Bottom", Vector2.zero, new Vector2(1f, 0.12f), Middle, Vector2.zero, Vector2.zero), dark);
            var bottom = new Vector2(0.5f, 0f);
            UiFactory.Icon(hiddenOverlay, Icon.Hide, UiTheme.Safe, bottom, new Vector2(-330f, 66f), 60f);
            UiFactory.Label(hiddenOverlay, "HiddenText", "Hidden. She can't see or touch you.", 34, TextAnchor.MiddleCenter, UiTheme.Safe, bottom, bottom, Middle, new Vector2(20f, 66f), new Vector2(700f, 60f));
            hiddenOverlay.gameObject.SetActive(false);
        }

        void Update()
        {
            blackout.color = Color.Lerp(Color.clear, blackout.color, Mathf.Exp(-3.2f * Time.unscaledDeltaTime));
            if (session.InMenu)
            {
                return;
            }
            var local = session.LocalPlayer;
            bool alive = !local.IsDead && session.Round.IsPlaying;
            bool touchVisible = Touch.gameObject.activeSelf;
            UpdateTopBar(session.Round, session.Round.GetPlayer(local.PlayerId));
            UpdateDanger();
            UpdateToasts();
            hintText.enabled = !touchVisible && alive && !Application.isMobilePlatform;
            UpdatePrompts(alive, touchVisible);
            hiddenOverlay.gameObject.SetActive(alive && session.LocalController.HidingIn != null);
            if (deathBanner.gameObject.activeSelf && session.Spectator.IsActive)
            {
                spectateText.text = $"Spectating {session.Spectator.TargetName}. {(touchVisible ? "Tap NEXT VIEW" : "Press Tab")} to switch.";
            }
            pause.Show(session.IsPaused);
            play.gameObject.SetActive(!session.IsPaused && session.Round.IsPlaying);
        }

        void UpdateTopBar(RoundState round, PlayerRecord me)
        {
            scoreText.text = $"${round.Score:N0} / ${round.Target:N0}";
            SetBar(scoreFill, round.Score / (float)Mathf.Max(1, round.Target));
            scoreText.color = scoreFill.color = round.TargetReached ? UiTheme.Safe : UiTheme.Gold;
            timerText.text = RoundSummary.FormatTime(round.TimeRemaining);
            timerText.color = round.TimeRemaining <= 60f ? UiTheme.Danger : UiTheme.Bone;

            for (int i = 0; i < ghostIcons.Count; i++)
            {
                bool here = i < session.Ghosts.Count;
                bool hunting = here && session.Ghosts[i].ChaseTargetId >= 0;
                ghostIcons[i].color = here ? KindColors[(int)session.Ghosts[i].Kind] : UiTheme.Edge;
                ghostIcons[i].transform.localScale = Vector3.one * (hunting ? 1.18f + 0.12f * Mathf.Sin(Time.time * 14f) : 1f);
            }

            healthText.text = me.Health.ToString();
            SetBar(healthFill, me.Health / (float)round.Config.MaxHealth);
            healthText.color = me.Health < 50 ? UiTheme.Danger : UiTheme.Bone;
        }

        static void SetBar(Image fill, float amount) => fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(amount), 1f);

        void UpdateDanger()
        {
            float level = session.Danger.Level;
            float beat = 0.8f + 0.2f * Mathf.Sin(Time.time * Mathf.Lerp(6f, 14f, level));
            dangerEdge.color = new Color(0.28f, 0f, 0.005f, level * 0.6f * beat);
            heart.transform.localScale = Vector3.one * (1f + level * 0.16f * beat);
            var flash = damageFlash.color;
            flash.a = Mathf.MoveTowards(flash.a, 0f, Time.unscaledDeltaTime * 1.5f);
            damageFlash.color = flash;
        }

        void UpdatePrompts(bool alive, bool touchVisible)
        {
            var interactor = session.LocalController.GetComponent<Interactor>();
            var carrier = session.LocalPlayer.Carrier;
            crosshair.enabled = alive && session.LocalController.HidingIn == null;
            bool onTarget = interactor.Action == ContextAction.Grab || interactor.Action == ContextAction.Hide;
            crosshair.rectTransform.sizeDelta = Vector2.one * (onTarget ? 22f : 12f);
            crosshair.color = onTarget ? UiTheme.Gold : UiTheme.Faded;

            string focus = alive ? Focus(interactor, touchVisible) : "";
            bool canLeave = alive && interactor.AtVan;
            if (canLeave && !touchVisible)
            {
                focus = (focus.Length > 0 ? focus + "\n" : "") + "[L] Leave in the van";
            }
            focusText.text = focus;

            carryPanel.gameObject.SetActive(alive && carrier.HasItem);
            if (carrier.HasItem)
            {
                var d = carrier.Held.Definition;
                string note = !carrier.CanRun ? "Too heavy to run" : d.IsHeavy ? "Heavy, slows you down" : "Light";
                carryText.text = $"{d.DisplayName}  ${d.Value:N0}\n<size=26>{(interactor.AtVan ? "At the van. Deliver it!" : note)}</size>";
            }
            if (touchVisible)
            {
                UpdateTouch(interactor, carrier, canLeave);
            }
        }

        static string Focus(Interactor interactor, bool touchVisible)
        {
            if (interactor.FocusedItem != null)
            {
                var d = interactor.FocusedItem.Definition;
                return $"{d.DisplayName}   ${d.Value:N0} · {d.WeightKg:0.#} kg{(d.IsHeavy ? " · heavy" : "")}{(touchVisible ? "" : "\n[E] Grab")}";
            }
            if (interactor.FocusedSpot != null)
            {
                return interactor.FocusedSpot.Label + (touchVisible ? "" : "\n[E] Hide");
            }
            return "";
        }

        void UpdateTouch(Interactor interactor, ItemCarrier carrier, bool canLeave)
        {
            var (label, icon) = ContextLook(interactor.Action);
            Touch.Context.SetLabel(label);
            Touch.Context.SetIcon(icon);
            Touch.Context.SetInteractable(interactor.Action != ContextAction.None);
            bool free = session.LocalController.HidingIn == null;
            Touch.Action.SetLabel(carrier.HasItem ? "THROW" : "SHOVE");
            Touch.Action.SetIcon(carrier.HasItem ? Icon.Throw : Icon.Shove);
            Touch.Action.SetInteractable(free);
            Touch.Crouch.SetInteractable(free);
            Touch.Flashlight.SetInteractable(free);
            Touch.Crouch.SetToggled(session.LocalPlayer.Crouched);
            Touch.Flashlight.SetToggled(session.LocalPlayer.FlashlightOn);
            Touch.Leave.gameObject.SetActive(canLeave);
        }

        static (string, Icon) ContextLook(ContextAction action)
        {
            switch (action)
            {
                case ContextAction.Grab: return ("GRAB", Icon.Hand);
                case ContextAction.Drop: return ("DROP", Icon.Drop);
                case ContextAction.Deliver: return ("DELIVER", Icon.Van);
                case ContextAction.Hide: return ("HIDE", Icon.Hide);
                case ContextAction.LeaveHiding: return ("COME OUT", Icon.Exit);
                default: return ("USE", Icon.Hand);
            }
        }

        void UpdateToasts()
        {
            float now = Time.unscaledTime;
            toasts.RemoveAll(t => t.Until < now);
            builder.Clear();
            if (session.FrontDoor.IsShut)
            {
                builder.Append($"<color=#ff6a5c>The front door is shut: {Mathf.CeilToInt(session.FrontDoor.SecondsLeft)}</color>");
            }
            for (int i = Mathf.Max(0, toasts.Count - 3); i < toasts.Count; i++)
            {
                if (builder.Length > 0)
                {
                    builder.Append('\n');
                }
                builder.Append(toasts[i].Text);
            }
            // The death banner takes the same place.
            toastText.text = deathBanner.gameObject.activeSelf ? "" : builder.ToString();
        }

        /// <summary>Swaps the menu for the game, coming up out of black.</summary>
        public void EnterRound()
        {
            Menu.Close();
            play.gameObject.SetActive(true);
            blackout.color = Color.black;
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
            deathText.text = cause;
            spectateText.text = "";
            damageFlash.color = new Color(0.6f, 0f, 0f, 0.6f);
            Touch.SetSpectating(true);
        }

        public void ShowResults(RoundState round)
        {
            play.gameObject.SetActive(false);
            pause.Show(false);
            results.Show(round);
        }
    }
}
