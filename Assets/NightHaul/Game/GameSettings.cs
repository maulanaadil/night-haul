using System;
using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>Choices the player makes once and expects to keep.</summary>
    public static class GameSettings
    {
        public const string BrightnessKey = "night-haul.brightness";
        public const int DarkestLevel = -2;
        public const int BrightestLevel = 4;
        const string VolumeKey = "night-haul.volume";

        public static event Action BrightnessChanged;

        public static float Volume
        {
            get => PlayerPrefs.GetFloat(VolumeKey, 1f);
            set
            {
                float volume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(VolumeKey, volume);
                AudioListener.volume = volume;
            }
        }

        /// <summary>Steps away from the look the house was made for, which is 0.</summary>
        public static int Brightness
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(BrightnessKey, 0), DarkestLevel, BrightestLevel);
            set
            {
                PlayerPrefs.SetInt(BrightnessKey, Mathf.Clamp(value, DarkestLevel, BrightestLevel));
                // Phones often close a game without telling it.
                PlayerPrefs.Save();
                BrightnessChanged?.Invoke();
            }
        }
    }
}
