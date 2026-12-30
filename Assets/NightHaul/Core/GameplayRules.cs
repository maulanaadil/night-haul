using System;
using System.Numerics;

namespace NightHaul.Core
{
    /// <summary>How carried weight changes movement and throwing.</summary>
    public static class CarryRules
    {
        public const float HeavyKg = 10f;
        public const float NoRunKg = 20f;

        public static bool IsHeavy(float weightKg) => weightKg >= HeavyKg;

        public static bool CanRun(float weightKg) => weightKg < NoRunKg;

        public static float SpeedMultiplier(float weightKg) => Clamp(1f - weightKg * 0.018f, 0.45f, 1f);

        public static float ThrowSpeed(float weightKg) => Clamp(11f - weightKg * 0.3f, 3f, 10f);

        internal static float Clamp(float v, float min, float max) => v < min ? min : (v > max ? max : v);
    }

    /// <summary>Player-on-player damage. Friendly fire never changes the team score.</summary>
    public static class FriendlyFire
    {
        public const int ShoveDamage = 10;
        public const float ShoveRange = 1.8f;
        public const float ShoveHalfAngleDegrees = 50f;
        public const float ShovePushSpeed = 6f;
        public const float ShoveCooldownSeconds = 0.8f;
        public const float MinThrowDamageSpeed = 3f;

        public static int ThrownItemDamage(float weightKg, float impactSpeed)
        {
            if (impactSpeed < MinThrowDamageSpeed || weightKg <= 0f)
            {
                return 0;
            }
            float raw = (float)Math.Sqrt(weightKg) * impactSpeed * 2.2f;
            return (int)Math.Round(CarryRules.Clamp(raw, 5f, 60f));
        }
    }

    /// <summary>How far each kind of noise carries for ghosts, in metres.</summary>
    public static class NoiseRules
    {
        public const float Running = 8.5f;
        public const float Walking = 3.5f;
        public const float ItemDropped = 6f;
        public const float Shove = 4f;

        /// <summary>A ghost that has found someone calls the others.</summary>
        public const float Shriek = 11f;

        /// <summary>Extra reach when you walk or run with something heavy.</summary>
        const float HeavyLoad = 1.5f;

        /// <summary>A floor in between swallows more sound than the few metres it measures.</summary>
        const float ThroughFloors = 2.5f;

        public static float Step(bool running, bool crouched, float carriedKg)
        {
            if (crouched)
            {
                // The one way to move that no ghost can hear.
                return 0f;
            }
            return (running ? Running : Walking) + (CarryRules.IsHeavy(carriedKg) ? HeavyLoad : 0f);
        }

        public static float ItemImpact(float impactSpeed) => CarryRules.Clamp(impactSpeed * 1.5f, 3f, 14f);

        public static float Distance(Vector3 a, Vector3 b)
        {
            var apart = a - b;
            apart.Y *= ThroughFloors;
            return apart.Length();
        }

        public static bool Hears(float distance, float noiseRadius) => distance <= noiseRadius;
    }

    /// <summary>When a ghost arrives, the front door slams behind it and holds whoever is inside.</summary>
    public static class FrontDoorRules
    {
        /// <summary>Never close to the end of the round: being locked in would cost it without a chance to do anything.</summary>
        public static bool ShouldShut(RoundConfig config, float timeRemaining, bool someoneInside) =>
            someoneInside && config.FrontDoorShutSeconds > 0f && timeRemaining > config.FrontDoorShutSeconds + config.FrontDoorOpenAtEndSeconds;
    }
}
