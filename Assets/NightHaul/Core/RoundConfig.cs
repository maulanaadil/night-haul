namespace NightHaul.Core
{
    /// <summary>Tunable numbers for one round. One instance is shared by everyone in the round.</summary>
    public sealed class RoundConfig
    {
        public float DurationSeconds = 360f;
        public int TargetScore = 1200;
        public int MaxPlayers = 4;
        public int MaxHealth = 100;

        public int MaxGhosts = GhostKinds.Count;

        /// <summary>Quiet time at the start, so players can get inside first. Change it here and nowhere else.</summary>
        public float FirstGhostDelaySeconds = 40f;

        /// <summary>Time between each ghost after the first.</summary>
        public float GhostIntervalSeconds = 120f;

        /// <summary>The moment to hide in: a ghost that has just come in stands still this long.</summary>
        public float ArrivalPauseSeconds = 3f;

        /// <summary>How long the front door stays shut after a ghost arrives. 0 leaves it open.</summary>
        public float FrontDoorShutSeconds = 20f;

        /// <summary>The door never shuts if it would open again with less than this left.</summary>
        public float FrontDoorOpenAtEndSeconds = 40f;
    }
}
