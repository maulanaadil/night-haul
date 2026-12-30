using System;

namespace NightHaul.Core
{
    /// <summary>More ghosts over time, up to the configured cap.</summary>
    public static class GhostSpawnSchedule
    {
        public static int DesiredCount(RoundConfig config, float elapsedSeconds)
        {
            if (elapsedSeconds < config.FirstGhostDelaySeconds || config.MaxGhosts <= 0)
            {
                return 0;
            }
            if (config.GhostIntervalSeconds <= 0f)
            {
                return config.MaxGhosts;
            }
            int count = 1 + (int)((elapsedSeconds - config.FirstGhostDelaySeconds) / config.GhostIntervalSeconds);
            return Math.Min(count, config.MaxGhosts);
        }
    }
}
