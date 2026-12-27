using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NightHaul.Game
{
    /// <summary>
    /// Applies the brightness setting to whatever the camera shows. It bends the dark tones and leaves the bright ones,
    /// so the flashlight neither burns out nor stops mattering. At 0 it is switched off and the picture is untouched.
    /// </summary>
    public sealed class ScreenBrightness : MonoBehaviour
    {
        const float BrighterStep = 0.09f;
        const float DarkerStep = 0.045f;

        VolumeProfile look;
        LiftGammaGain grade;
        Volume volume;

        public bool IsChangingPicture => volume.enabled;

        void Awake()
        {
            look = ScriptableObject.CreateInstance<VolumeProfile>();
            grade = look.Add<LiftGammaGain>();
            volume = gameObject.AddComponent<Volume>();
            volume.priority = 3f;
            volume.sharedProfile = look;
        }

        void OnEnable()
        {
            GameSettings.BrightnessChanged += Apply;
            Apply();
        }

        void OnDisable() => GameSettings.BrightnessChanged -= Apply;

        void OnDestroy() => Destroy(look);

        void Apply()
        {
            int level = GameSettings.Brightness;
            volume.enabled = level != 0;
            grade.gamma.Override(new Vector4(1f, 1f, 1f, level * (level > 0 ? BrighterStep : DarkerStep)));
        }
    }
}
