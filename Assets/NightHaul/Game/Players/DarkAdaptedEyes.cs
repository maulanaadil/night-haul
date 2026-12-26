using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NightHaul.Game
{
    /// <summary>Under the bed there is no flashlight, so the view brightens over a moment, the way eyes get used to the dark.</summary>
    public sealed class DarkAdaptedEyes : MonoBehaviour
    {
        const float Exposure = 3.1f;
        const float AdaptSpeed = 3f;

        PlayerController player;
        VolumeProfile look;
        Volume volume;

        void Awake()
        {
            player = GetComponentInParent<PlayerController>();
            look = ScriptableObject.CreateInstance<VolumeProfile>();
            look.Add<ColorAdjustments>().postExposure.Override(Exposure);
            volume = gameObject.AddComponent<Volume>();
            volume.priority = 1f;
            volume.weight = 0f;
            volume.sharedProfile = look;
        }

        void Update()
        {
            bool underBed = player.HidingIn != null && player.HidingIn.Kind == HidingKind.UnderBed;
            // This close to the floor the occlusion data can hide things that are in plain sight.
            player.View.useOcclusionCulling = player.HidingIn == null;
            volume.weight = Mathf.MoveTowards(volume.weight, underBed ? 1f : 0f, AdaptSpeed * Time.deltaTime);
        }

        void OnDestroy() => Destroy(look);
    }
}
