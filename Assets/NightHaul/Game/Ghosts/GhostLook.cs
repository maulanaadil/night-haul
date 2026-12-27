using System;
using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>What one kind of kuntilanak wears and how it sounds. Filled in by the scene baker.</summary>
    [Serializable]
    public sealed class GhostLook
    {
        /// <summary>Head, hands, gown, hair.</summary>
        public Material[] Materials;

        /// <summary>The light around it while it wanders. Hunting colours are the same for every kind.</summary>
        public Color Glow;

        public AudioClip Laugh;
        public AudioClip Murmur;
        public AudioClip Shriek;
    }
}
