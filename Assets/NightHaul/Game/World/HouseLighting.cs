using UnityEngine;
using static NightHaul.Game.HouseParts;

namespace NightHaul.Game
{
    /// <summary>Lamps, moonlight and night air. Steady lights are baked; only the two flickering ceiling lights cost anything at run time.</summary>
    static class HouseLighting
    {
        public static void Build(Transform parent, HousePalette p)
        {
            var lights = Group(parent, "Lights");
            var moon = new GameObject("Moonlight").AddComponent<Light>();
            moon.transform.SetParent(lights, false);
            moon.transform.localRotation = Quaternion.LookRotation(new Vector3(0.5f, -0.62f, 0.6f));
            moon.type = LightType.Directional;
            moon.color = new Color(0.55f, 0.68f, 1f);
            moon.intensity = 1.3f;
            moon.shadows = LightShadows.Soft;
            Bake(moon);

            Lamp(lights, "Porch Light", new Vector3(0f, 2.32f, -0.42f), new Color(1f, 0.83f, 0.62f), 9f, 3.4f);
            Lamp(lights, "Living Lamp", new Vector3(-2.6f, 1.6f, 0.6f), new Color(1f, 0.8f, 0.57f), 10f, 4.6f);
            Lamp(lights, "Fire Embers", new Vector3(-9.45f, 0.35f, 4.5f), new Color(1f, 0.48f, 0.2f), 4.5f, 1.8f);
            Lamp(lights, "Cooker Light", new Vector3(-7f, 1.6f, 13.4f), new Color(1f, 0.9f, 0.74f), 6f, 2f);
            Lamp(lights, "Hall Glow", new Vector3(0f, 2f, 7f), new Color(1f, 0.84f, 0.64f), 9f, 2.2f);
            Lamp(lights, "Kitchen Glow", new Vector3(-6f, 2.2f, 10.4f), new Color(0.93f, 0.96f, 1f), 8f, 1.6f);
            Lamp(lights, "Desk Lamp", new Vector3(6.7f, 1.2f, 6.4f), new Color(1f, 0.82f, 0.6f), 9f, 2.8f);
            Lamp(lights, "Bedside Lamp", new Vector3(8f, 1.03f, 13.5f), new Color(1f, 0.76f, 0.54f), 9f, 3.8f);
            Lamp(lights, "Van Light", new Vector3(0f, 2.2f, -7.4f), new Color(0.75f, 1f, 0.8f), 7f, 1.6f);

            Flickering(lights, "Hall Light", new Vector3(0f, 2.3f, 7f), new Color(1f, 0.8f, 0.55f), 2.6f, 0.1f);
            Flickering(lights, "Kitchen Light", new Vector3(-6f, 2.2f, 10.4f), new Color(0.86f, 0.95f, 1f), 4.5f, 0.15f);

            var fittings = Group(parent, "Light Fittings");
            Model(fittings, p, "lantern_chandelier_01", new Vector3(0f, HouseShell.WallHeight, 7f), 0f, 0.8f);
            Model(fittings, p, "modern_ceiling_lamp_01", new Vector3(-6f, HouseShell.WallHeight - 0.82f, 10.4f), 0f, 0.7f);
            Trim(fittings, "Porch Bracket", new Vector3(0f, 2.46f, -0.2f), new Vector3(0.16f, 0.1f, 0.2f), p.Steel);
            Round(fittings, "Porch Globe", new Vector3(0f, 2.28f, -0.3f), p.Bulb,
                new Vector2(0f, 0f), new Vector2(0.05f, 0.015f), new Vector2(0.075f, 0.07f), new Vector2(0.06f, 0.12f), new Vector2(0.03f, 0.14f));
            // The lamps sit inside these fittings, which would otherwise swallow the light.
            foreach (var fitting in fittings.GetComponentsInChildren<Renderer>())
            {
                fitting.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.12f, 0.15f, 0.22f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.02f, 0.026f, 0.042f);
            RenderSettings.fogDensity = 0.03f;
        }

        static void Lamp(Transform parent, string name, Vector3 position, Color color, float range, float intensity)
        {
            var light = Create(parent, name, position, color, range, intensity);
            light.type = LightType.Point;
            light.bounceIntensity = 1.7f;
            light.shadows = LightShadows.Soft;
            Bake(light);
        }

        static void Flickering(Transform parent, string name, Vector3 position, Color color, float intensity, float flicker)
        {
            // Pointing down keeps the light inside its own room without paying for shadows.
            var light = Create(parent, name, position, color, 5f, intensity);
            light.type = LightType.Spot;
            light.spotAngle = 118f;
            light.innerSpotAngle = 40f;
            light.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            light.shadows = LightShadows.None;
            light.gameObject.AddComponent<LightFlicker>().Configure(intensity, flicker);
        }

        static Light Create(Transform parent, string name, Vector3 position, Color color, float range, float intensity)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.localPosition = position;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            return light;
        }

        static void Bake(Light light)
        {
#if UNITY_EDITOR
            light.lightmapBakeType = LightmapBakeType.Baked;
#endif
        }
    }
}
