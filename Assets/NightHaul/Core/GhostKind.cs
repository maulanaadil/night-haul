namespace NightHaul.Core
{
    /// <summary>The three kuntilanak that haunt the house, in the order they arrive.</summary>
    public enum GhostKind
    {
        Putih,
        Merah,
        Hitam,
    }

    /// <summary>What sets each kuntilanak apart. All of them are faster than walking and slower than running.</summary>
    public static class GhostKinds
    {
        public const int Count = 3;

        public static GhostKind ForArrival(int index) => (GhostKind)(index % Count);

        public static string NameOf(GhostKind kind)
        {
            switch (kind)
            {
                case GhostKind.Merah: return "Kuntilanak Merah";
                case GhostKind.Hitam: return "Kuntilanak Hitam";
                default: return "Kuntilanak Putih";
            }
        }

        /// <summary>The storey each one haunts: 0 is the ground floor, 1 upstairs, -1 the cellar.</summary>
        public static int HomeStorey(GhostKind kind)
        {
            switch (kind)
            {
                case GhostKind.Merah: return 1;
                case GhostKind.Hitam: return -1;
                default: return 0;
            }
        }

        public static GhostTuning Tuning(GhostKind kind)
        {
            switch (kind)
            {
                case GhostKind.Merah:
                    // Furious: quick to strike and slow to give up.
                    return new GhostTuning { PatrolSpeed = 1.7f, StrollSpeed = 1f, StaySeconds = 9f, SearchSpeed = 2.4f, ChaseSpeed = 4f, NoticeSeconds = 1f, SearchSeconds = 12f, PlacesToCheck = 3 };
                case GhostKind.Hitam:
                    // Patient: slower, but at home in the dark, and she hears every board.
                    return new GhostTuning { PatrolSpeed = 1.25f, StrollSpeed = 0.6f, StaySeconds = 20f, ChaseSpeed = 3.3f, SightRangeDark = 7f, CloseSenseRange = 2.8f, Hearing = 1.35f };
                default:
                    // The first to come, so she leaves the most time to learn how to get away.
                    return new GhostTuning { ChaseSpeed = 3.3f, NoticeSeconds = 1.6f, SightRangeFlashlight = 8.5f, SearchSeconds = 8f };
            }
        }
    }
}
