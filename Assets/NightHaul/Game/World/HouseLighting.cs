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
            moon.color = new Color(0.64f, 0.74f, 0.96f);
            moon.intensity = 2.4f;
            moon.bounceIntensity = 2.5f;
            moon.shadows = LightShadows.Soft;
            Bake(moon);

            // Nobody pays the electricity bill: candles, one dying bulb in the hall and a kitchen tube that won't settle.
            foreach (var candle in HouseDecay.Candles)
            {
                Lamp(lights, "Candlelight", candle + new Vector3(0f, 0.34f, 0f), new Color(1f, 0.6f, 0.28f), 6.5f, 1.9f);
            }
            Lamp(lights, "Hall Glow", new Vector3(0f, 2f, 7f), new Color(1f, 0.82f, 0.58f), 8f, 0.55f);
            Lamp(lights, "Kitchen Glow", new Vector3(-6f, 2.2f, 10.4f), new Color(0.75f, 0.92f, 0.95f), 8f, 0.7f);
            Lamp(lights, "Van Light", new Vector3(0f, 2.2f, -7.4f), new Color(0.75f, 1f, 0.8f), 7f, 1.6f);

            Flickering(lights, "Hall Light", new Vector3(0f, 2.3f, 7f), new Color(1f, 0.8f, 0.55f), 2f, 0.38f);
            Flickering(lights, "Kitchen Light", new Vector3(-6f, 2.2f, 10.4f), new Color(0.72f, 0.95f, 0.95f), 3f, 0.3f);

            var fittings = Group(parent, "Light Fittings");
            Model(fittings, p, "lantern_chandelier_01", new Vector3(0f, HouseShell.WallHeight, 7f), 0f, 0.8f).transform.localRotation *= Quaternion.Euler(9f, 0f, 7f);
            Model(fittings, p, "modern_ceiling_lamp_01", new Vector3(-6f, HouseShell.WallHeight - 0.82f, 10.4f), 0f, 0.7f);
            Trim(fittings, "Porch Bracket", new Vector3(0f, 2.46f, -0.2f), new Vector3(0.16f, 0.1f, 0.2f), p.Steel);
            Round(fittings, "Porch Globe", new Vector3(0f, 2.28f, -0.3f), p.Enamel,
                new Vector2(0f, 0f), new Vector2(0.05f, 0.015f), new Vector2(0.075f, 0.07f), new Vector2(0.06f, 0.12f), new Vector2(0.03f, 0.14f));
            // The lamps sit inside these fittings, which would otherwise swallow the light.
            foreach (var fitting in fittings.GetComponentsInChildren<Renderer>())
            {
                fitting.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.15f, 0.185f, 0.235f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.022f, 0.03f, 0.04f);
            RenderSettings.fogDensity = 0.045f;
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
