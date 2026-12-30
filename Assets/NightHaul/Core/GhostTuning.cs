namespace NightHaul.Core
{
    public sealed class GhostTuning
    {
        public float PatrolSpeed = 1.5f;
        public float SearchSpeed = 2.3f;
        public float ChaseSpeed = 3.7f;
        public float NoticeSeconds = 0.8f;
        public float LoseSightSeconds = 1.2f;
        public float SearchSeconds = 10f;
        public float SearchRadius = 3.5f;
        public float TouchRadius = 0.9f;

        public float SightRangeDark = 7f;
        public float SightRangeFlashlight = 14f;
        public float CrouchSightFactor = 0.6f;
        public float FieldOfViewDegrees = 120f;
        public float CloseSenseRange = 2.2f;

        /// <summary>How often a patrol moves on within the same storey instead of taking the stairs.</summary>
        public float StayOnFloorChance = 0.75f;

        /// <summary>How long she stands and looks about at each stop of a patrol, give or take.</summary>
        public float LookAroundSeconds = 1.8f;

        /// <summary>1 is normal. Above that she hears the same noise from further away.</summary>
        public float Hearing = 1f;

        /// <summary>How far ahead she guesses where someone she lost was heading.</summary>
        public float GuessSeconds = 0.9f;

        /// <summary>A search looks at this many hiding places near the clue, and stares at each.</summary>
        public int PlacesToCheck = 2;
        public float CheckRadius = 6f;
        public float StareSeconds = 1.6f;

        /// <summary>Longest walk to a clue that is added to the time she searches.</summary>
        public float LongestWalkSeconds = 14f;

        /// <summary>For this long a patrol may turn back to where the last clue was.</summary>
        public float RemembersSeconds = 50f;
        public float ReturnToClueChance = 0.45f;
    }
}
