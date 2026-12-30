using System;
using System.Numerics;

namespace NightHaul.Core
{
    /// <summary>What a ghost sensed this tick. Built by the engine side (raycasts, distances).</summary>
    public struct GhostPercept
    {
        public float DeltaTime;
        public Vector3 Position;
        public bool ReachedDestination;

        public int VisibleTargetId;
        public Vector3 VisibleTargetPosition;

        public bool HeardNoise;
        public Vector3 NoisePosition;

        public int NearestTargetId;
        public float NearestTargetDistance;

        public static GhostPercept Empty(Vector3 position, float deltaTime) => new GhostPercept
        {
            DeltaTime = deltaTime,
            Position = position,
            VisibleTargetId = -1,
            NearestTargetId = -1,
            NearestTargetDistance = float.MaxValue,
        };
    }

    /// <summary>What the ghost wants to do this tick. The engine side moves it there.</summary>
    public struct GhostIntent
    {
        public GhostState State;
        public bool HasDestination;
        public Vector3 Destination;
        public float Speed;
        public bool HasLookTarget;
        public Vector3 LookTarget;
        public int ChaseTargetId;
        public int KillTargetId;
    }

    /// <summary>Whether a ghost can see a player. Line of sight is checked by the engine.</summary>
    public static class GhostSenses
    {
        public static float SightRange(GhostTuning tuning, bool targetFlashlightOn, bool targetCrouched)
        {
            float range = targetFlashlightOn ? tuning.SightRangeFlashlight : tuning.SightRangeDark;
            return targetCrouched ? range * tuning.CrouchSightFactor : range;
        }

        public static bool CanSee(GhostTuning tuning, Vector3 ghostPosition, Vector3 ghostForward, Vector3 targetPosition,
            bool targetFlashlightOn, bool targetCrouched, bool targetHidden, bool hasLineOfSight)
        {
            if (targetHidden || !hasLineOfSight)
            {
                return false;
            }
            var toTarget = targetPosition - ghostPosition;
            toTarget.Y = 0f;
            float distance = toTarget.Length();
            if (distance <= tuning.CloseSenseRange)
            {
                return true;
            }
            if (distance > SightRange(tuning, targetFlashlightOn, targetCrouched))
            {
                return false;
            }
            var forward = new Vector3(ghostForward.X, 0f, ghostForward.Z);
            if (forward.LengthSquared() < 1e-6f)
            {
                return true;
            }
            float cos = Vector3.Dot(Vector3.Normalize(forward), toTarget / distance);
            float halfFov = tuning.FieldOfViewDegrees * 0.5f * (float)Math.PI / 180f;
            return cos >= (float)Math.Cos(halfFov);
        }
    }

    /// <summary>Somewhere a player could be hiding: where to stand to look at it, and what to look at.</summary>
    public readonly struct HidingPlace
    {
        public readonly Vector3 Stand;
        public readonly Vector3 Inside;

        public HidingPlace(Vector3 stand, Vector3 inside)
        {
            Stand = stand;
            Inside = inside;
        }
    }
}
