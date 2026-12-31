namespace NightHaul.Core
{
    public sealed class GhostTuning
    {
        public float PatrolSpeed = 1.5f;
        public float StrollSpeed = 0.8f;
        public float SearchSpeed = 2.1f;
        public float ChaseSpeed = 3.5f;
        public float NoticeSeconds = 1.3f;
        public float LoseSightSeconds = 1.2f;
        public float SearchSeconds = 10f;
        public float SearchRadius = 3.5f;
        public float TouchRadius = 0.8f;

        public float SightRangeDark = 5.5f;
        public float SightRangeFlashlight = 10f;
        public float CrouchSightFactor = 0.6f;
        public float FieldOfViewDegrees = 105f;
        public float CloseSenseRange = 2.2f;

        /// <summary>
        /// The height of the storey she haunts, so that ghosts spread through the house instead of crowding one floor.
        /// Without one she is at home wherever she happens to be.
        /// </summary>
        public float? HomeHeight;

        /// <summary>How often a patrol keeps to her own storey instead of going to any room in the house.</summary>
        public float StayOnFloorChance = 0.75f;

        /// <summary>How long a patrol stays in one room before moving on, give or take.</summary>
        public float StaySeconds = 14f;

        /// <summary>How long she stands and looks about each time she stops, give or take.</summary>
        public float LookAroundSeconds = 2.4f;

        /// <summary>1 is normal. Above that she hears the same noise from further away.</summary>
        public float Hearing = 1f;

        /// <summary>While she chases she follows only steps this close, so someone who runs far enough gets away.</summary>
        public float ChaseHearingRange = 4.5f;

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
        public float ReturnToClueChance = 0.35f;
    }
}
