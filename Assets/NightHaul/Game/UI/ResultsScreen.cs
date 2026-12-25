using NightHaul.Core;
using UnityEngine;
using UnityEngine.UI;

namespace NightHaul.Game
{
    /// <summary>How the round ended, what was delivered and what became of everyone.</summary>
    public sealed class ResultsScreen : MonoBehaviour
    {
        Image tint;
        Text reason, delivered, team;

        public Text Title { get; private set; }
        public Text Score { get; private set; }
        public Button PlayAgainButton { get; private set; }
        public Button MainMenuButton { get; private set; }

        public static ResultsScreen Build(RectTransform parent, GameSession session)
        {
            var root = UiFactory.Stretch(parent, "Results");
            UiFactory.Image(root, new Color(UiTheme.Night.r, UiTheme.Night.g, UiTheme.Night.b, 0.9f), null, true);
            var screen = root.gameObject.AddComponent<ResultsScreen>();
            screen.tint = UiFactory.Image(UiFactory.Stretch(root, "Tint"), Color.black, UiTheme.Vignette);
            var safe = UiFactory.SafeArea(root, "SafeArea");
            var c = new Vector2(0.5f, 0.5f);
            screen.Title = UiFactory.Heading(safe, "Title", "", 190, TextAnchor.MiddleCenter, UiTheme.Safe, c, c, c, new Vector2(0f, 372f), new Vector2(1400f, 210f));
            screen.reason = UiFactory.Label(safe, "Reason", "", 38, TextAnchor.MiddleCenter, UiTheme.Bone, c, c, c, new Vector2(0f, 246f), new Vector2(1360f, 70f));
            screen.Score = UiFactory.Heading(safe, "Score", "", 68, TextAnchor.MiddleCenter, UiTheme.Gold, c, c, c, new Vector2(0f, 150f), new Vector2(1360f, 90f));

            var card = UiFactory.Rect(safe, "Card", c, c, c, new Vector2(0f, -74f), new Vector2(1240f, 300f));
            UiFactory.Glass(card, UiTheme.Glass);
            screen.delivered = UiFactory.Label(card, "Delivered", "", 31, TextAnchor.UpperCenter, UiTheme.Faded, Vector2.zero, Vector2.one, c, Vector2.zero, new Vector2(-70f, -48f));
            screen.team = UiFactory.Label(card, "Team", "", 33, TextAnchor.LowerCenter, UiTheme.Bone, Vector2.zero, Vector2.one, c, Vector2.zero, new Vector2(-70f, -48f));

            screen.PlayAgainButton = UiFactory.Button(safe, "PlayAgain", "Play again", 58, UiTheme.Blood, c, new Vector2(-250f, -340f), new Vector2(470f, 130f), session.PlayAgain);
            screen.MainMenuButton = UiFactory.Button(safe, "MainMenu", "Main menu", 58, UiTheme.Glass, c, new Vector2(250f, -340f), new Vector2(470f, 130f), session.ReturnToMenu);
            root.gameObject.SetActive(false);
            return screen;
        }

        public void Show(RoundState round)
        {
            var summary = RoundSummary.Build(round);
            Title.text = summary.Title;
            Title.color = summary.Success ? UiTheme.Safe : UiTheme.Danger;
            tint.color = summary.Success ? new Color(0.04f, 0.16f, 0.09f, 0.8f) : new Color(0.3f, 0.01f, 0.02f, 0.8f);
            reason.text = summary.Reason;
            Score.text = summary.ScoreLine;
            delivered.text = summary.DeliveredLine;
            team.text = string.Join("\n", summary.PlayerLines);
            gameObject.SetActive(true);
        }
    }
}
