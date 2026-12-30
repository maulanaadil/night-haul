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

        public static GhostTuning Tuning(GhostKind kind)
        {
            switch (kind)
            {
                case GhostKind.Merah:
                    // Furious: quick to strike and slow to give up.
                    return new GhostTuning { PatrolSpeed = 1.7f, SearchSpeed = 2.6f, ChaseSpeed = 4.4f, NoticeSeconds = 0.6f, SearchSeconds = 13f, PlacesToCheck = 3 };
                case GhostKind.Hitam:
                    // Patient: slower, but at home in the dark, and she hears every board.
                    return new GhostTuning { PatrolSpeed = 1.25f, ChaseSpeed = 3.4f, SightRangeDark = 9f, CloseSenseRange = 2.8f, Hearing = 1.35f };
                default:
                    return new GhostTuning();
            }
        }
    }
}
