namespace NightHaul.Core
{
    /// <summary>Tunable numbers for one round. One instance is shared by everyone in the round.</summary>
    public sealed class RoundConfig
    {
        public float DurationSeconds = 360f;
        public int TargetScore = 1200;
        public int MaxPlayers = 4;
        public int MaxHealth = 100;

        public int MaxGhosts = 6;
        public float FirstGhostDelaySeconds = 15f;
        public float GhostIntervalSeconds = 75f;
    }
}
