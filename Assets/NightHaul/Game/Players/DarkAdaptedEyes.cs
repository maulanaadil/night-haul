using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NightHaul.Game
{
    /// <summary>
    /// Under the bed there is no flashlight, so the view brightens over a moment, the way eyes get used to the dark.
    /// Brightening alone would turn the darkest corners into blotches, so a very weak light in front of the bed helps out.
    /// </summary>
    public sealed class DarkAdaptedEyes : MonoBehaviour
    {
        const float Exposure = 3.3f;
        const float Glimmer = 0.04f;
        const float AdaptSpeed = 3f;

        PlayerController player;
        VolumeProfile look;
        Volume volume;
        Light glimmer;

        void Awake()
        {
            player = GetComponentInParent<PlayerController>();
            look = ScriptableObject.CreateInstance<VolumeProfile>();
            look.Add<ColorAdjustments>().postExposure.Override(Exposure);
            volume = gameObject.AddComponent<Volume>();
            volume.priority = 1f;
            volume.weight = 0f;
            volume.sharedProfile = look;
            glimmer = new GameObject("Glimmer").AddComponent<Light>();
            glimmer.transform.SetParent(transform, false);
            glimmer.transform.localPosition = new Vector3(0f, 1.1f, 1.7f);
            glimmer.type = LightType.Point;
            glimmer.range = 6f;
            glimmer.color = new Color(0.75f, 0.88f, 1f);
            glimmer.shadows = LightShadows.None;
            glimmer.enabled = false;
        }

        void Update()
        {
            bool underBed = player.HidingIn != null && player.HidingIn.Kind == HidingKind.UnderBed;
            // This close to the floor the occlusion data can hide things that are in plain sight.
            player.View.useOcclusionCulling = player.HidingIn == null;
            volume.weight = Mathf.MoveTowards(volume.weight, underBed ? 1f : 0f, AdaptSpeed * Time.deltaTime);
            glimmer.enabled = volume.weight > 0f;
            glimmer.intensity = Glimmer * volume.weight;
        }

        void OnDestroy() => Destroy(look);
    }
}
