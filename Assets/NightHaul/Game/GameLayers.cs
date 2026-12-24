using UnityEngine;
using Num = System.Numerics;

namespace NightHaul.Game
{
    /// <summary>Layer indexes set up by Night Haul/Apply Project Settings.</summary>
    public static class GameLayers
    {
        public const int Default = 0;
        public const int IgnoreRaycast = 2;
        public const int Item = 8;
        public const int Interactable = 9;
        public const int Hitbox = 10;
        public const int Player = 11;
        public const int FirstPerson = 12;

        /// <summary>Walls and furniture: what blocks sight.</summary>
        public const int SightBlockers = (1 << Default) | (1 << Interactable);

        public const int Interactables = (1 << Item) | (1 << Interactable);

        /// <summary>What the nav mesh is baked from.</summary>
        public const int NavGeometry = (1 << Default) | (1 << Interactable);
    }

    public static class VectorConversions
    {
        public static Num.Vector3 ToNumerics(this Vector3 v) => new Num.Vector3(v.x, v.y, v.z);

        public static Vector3 ToUnity(this Num.Vector3 v) => new Vector3(v.X, v.Y, v.Z);

        public static Vector3 Flat(this Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
