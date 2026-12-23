using System.Collections.Generic;
using System.Text;

namespace NightHaul.Core
{
    /// <summary>The words on the results screen, built from the round state.</summary>
    public sealed class RoundSummary
    {
        public string Title;
        public string Reason;
        public string ScoreLine;
        public string DeliveredLine;
        public readonly List<string> PlayerLines = new List<string>();
        public bool Success;

        public static RoundSummary Build(RoundState round)
        {
            var s = new RoundSummary
            {
                Success = round.Outcome == RoundOutcome.Success,
                Title = round.Outcome == RoundOutcome.Success ? "SUCCESS" : "FAILED",
                Reason = DescribeEnd(round),
                ScoreLine = $"Team score ${round.Score:N0}   ·   Target ${round.Target:N0}",
                DeliveredLine = Delivered(round),
            };
            foreach (var p in round.Players)
            {
                s.PlayerLines.Add($"{p.Name}: {Fate(p)}");
            }
            return s;
        }

        public static string FormatTime(float seconds)
        {
            int total = (int)System.Math.Ceiling(System.Math.Max(0f, seconds));
            return $"{total / 60}:{total % 60:00}";
        }

        static string DescribeEnd(RoundState round)
        {
            switch (round.EndReason)
            {
                case RoundEndReason.Extracted:
                    return round.Outcome == RoundOutcome.Success
                        ? "The team got away in the van with the loot."
                        : "The van left before the team reached the target.";
                case RoundEndReason.AllDead:
                    return "Everyone died. Delivered loot still counts.";
                case RoundEndReason.TimeUp:
                    return "Time ran out before the team left.";
                default:
                    return string.Empty;
            }
        }

        static string Delivered(RoundState round)
        {
            if (round.Deliveries.Count == 0)
            {
                return "Nothing was delivered.";
            }
            var sb = new StringBuilder("Delivered: ");
            for (int i = 0; i < round.Deliveries.Count; i++)
            {
                var d = round.Deliveries[i];
                if (i > 0)
                {
                    sb.Append(", ");
                }
                sb.Append(d.ItemName).Append(" $").Append(d.Value.ToString("N0"));
            }
            return sb.ToString();
        }

        static string Fate(PlayerRecord p)
        {
            switch (p.Fate)
            {
                case PlayerFate.Dead:
                    return $"{p.DeathCause} at {FormatTime(p.DeathTime)}";
                case PlayerFate.Escaped:
                    return "Escaped in the van";
                case PlayerFate.LeftBehind:
                    return "Left behind";
                default:
                    return "Survived";
            }
        }
    }
}
