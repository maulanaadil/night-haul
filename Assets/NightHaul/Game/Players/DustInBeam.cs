using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>Dust that hangs in the air and shows only where the flashlight points.</summary>
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class DustInBeam : MonoBehaviour
    {
        ParticleSystemRenderer motes;
        PlayerAgent owner;

        public static void Create(Transform flashlight, float beamAngle, Material material)
        {
            var dust = new GameObject("Dust");
            dust.transform.SetParent(flashlight, false);
            var system = dust.AddComponent<ParticleSystem>();
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 5f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.003f, 0.009f);
            main.maxParticles = 90;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.prewarm = true;
            var emission = system.emission;
            emission.rateOverTime = 24f;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.ConeVolume;
            shape.angle = beamAngle * 0.36f;
            shape.radius = 0.03f;
            shape.length = 3.2f;
            shape.position = Vector3.forward * 0.5f;
            var drift = system.noise;
            drift.enabled = true;
            drift.strength = 0.045f;
            drift.frequency = 0.4f;
            drift.quality = ParticleSystemNoiseQuality.Low;
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var renderer = dust.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            dust.AddComponent<DustInBeam>();
        }

        void Awake()
        {
            motes = GetComponent<ParticleSystemRenderer>();
            owner = GetComponentInParent<PlayerAgent>();
        }

        void LateUpdate() => motes.enabled = owner.FlashlightOn;
    }
}
