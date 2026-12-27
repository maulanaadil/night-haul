using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>Choices the player makes once and expects to keep.</summary>
    public static class GameSettings
    {
        const string VolumeKey = "night-haul.volume";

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
    }
}
