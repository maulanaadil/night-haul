using System.Linq;
using UnityEngine;
using static NightHaul.Game.HouseParts;

namespace NightHaul.Game
{
    /// <summary>Lamps, moonlight and night air. Steady lights are baked; only the three flickering ceiling lights cost anything at run time.</summary>
    static class HouseLighting
    {
        public static void Build(Transform parent, HousePalette p)
        {
            var lights = Group(parent, "Lights");
            var moon = new GameObject("Moonlight").AddComponent<Light>();
            moon.transform.SetParent(lights, false);
            moon.transform.localRotation = Quaternion.LookRotation(new Vector3(0.5f, -0.62f, 0.6f));
            moon.type = LightType.Directional;
            moon.color = new Color(0.62f, 0.76f, 0.88f);
            moon.intensity = 1.05f;
            moon.bounceIntensity = 2.5f;
            moon.shadows = LightShadows.Soft;
            Bake(moon);

            // Nobody pays the electricity bill: candles, a dying bulb in each hall and a kitchen lamp that won't settle.
            foreach (var candle in HouseDecay.Candles)
            {
                Lamp(lights, "Candlelight", ClearOfWalls(candle) + new Vector3(0f, 0.5f, 0f), new Color(1f, 0.63f, 0.33f), 5f, 0.9f);
            }
            Lamp(lights, "Hall Glow", new Vector3(-0.85f, 2f, 5.3f), new Color(1f, 0.82f, 0.58f), 8f, 0.2f);
            Lamp(lights, "Kitchen Glow", new Vector3(-5f, 2.2f, 9.3f), new Color(0.75f, 0.92f, 0.95f), 7f, 0.24f);
            Lamp(lights, "Landing Glow", new Vector3(-0.85f, 5f, 6.6f), new Color(1f, 0.86f, 0.62f), 8f, 0.22f);
            Lamp(lights, "Television Glow", new Vector3(-5.45f, 0.75f, 5.9f), new Color(0.62f, 0.76f, 1f), 5.5f, 0.6f);
            Lamp(lights, "Boiler Glow", new Vector3(-4.7f, -2.4f, 10.05f), new Color(1f, 0.42f, 0.14f), 6f, 1.15f);
            Lamp(lights, "Porch Glow", new Vector3(0f, 2.1f, -0.8f), new Color(1f, 0.8f, 0.52f), 6f, 0.24f);
            Lamp(lights, "Street Light", HouseYard.StreetLamp + new Vector3(0f, 3.9f, 0.9f), new Color(1f, 0.8f, 0.5f), 15f, 1.2f);
            Lamp(lights, "Van Light", new Vector3(0f, 2.2f, -7.4f), new Color(0.75f, 1f, 0.8f), 7f, 1.25f);

            Flickering(lights, "Hall Light", new Vector3(-0.85f, 2.35f, 5.3f), new Color(1f, 0.8f, 0.55f), 1.45f, 0.45f);
            Flickering(lights, "Kitchen Light", new Vector3(-5f, 2.2f, 9.3f), new Color(0.72f, 0.95f, 0.95f), 1.8f, 0.38f);
            Flickering(lights, "Landing Light", new Vector3(-0.85f, 5.35f, 6.6f), new Color(1f, 0.86f, 0.62f), 1.6f, 0.48f);

            var fittings = Group(parent, "Light Fittings");
            Model(fittings, p, "lantern_chandelier_01", new Vector3(5.2f, HousePlan.WallHeight, 3.8f), 0f, 0.8f).transform.localRotation *= Quaternion.Euler(9f, 0f, 7f);
            Model(fittings, p, "modern_ceiling_lamp_01", new Vector3(-5f, HousePlan.WallHeight - 0.82f, 9.3f), 0f, 0.7f);
            Model(fittings, p, "ceiling_fan", new Vector3(-5f, HousePlan.WallHeight, 3.3f), 21f, 0.95f);
            Bulb(fittings, p, new Vector3(-0.85f, HousePlan.WallHeight, 5.3f));
            Bulb(fittings, p, new Vector3(-0.85f, HousePlan.StoreyHeight + HousePlan.WallHeight, 6.6f));
            Trim(fittings, "Porch Bracket", new Vector3(0f, 2.46f, -0.2f), new Vector3(0.16f, 0.1f, 0.2f), p.Steel);
            Round(fittings, "Porch Globe", new Vector3(0f, 2.28f, -0.3f), p.HeadLamp,
                new Vector2(0f, 0f), new Vector2(0.05f, 0.015f), new Vector2(0.075f, 0.07f), new Vector2(0.06f, 0.12f), new Vector2(0.03f, 0.14f));
            // The lamps sit inside these fittings, which would otherwise swallow the light.
            foreach (var fitting in fittings.GetComponentsInChildren<Renderer>())
            {
                fitting.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.066f, 0.088f, 0.092f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.009f, 0.0135f, 0.0135f);
            RenderSettings.fogDensity = 0.055f;
        }

        /// <summary>
        /// A light touching a wall burns a spot so bright that it turns green and the bake throws stray patches of it around the room.
        /// </summary>
        static Vector3 ClearOfWalls(Vector3 candle)
        {
            if (candle == HouseDecay.MantelCandle)
            {
                return candle + new Vector3(0.3f, 0f, 0f);
            }
            const float Gap = 0.55f;
            var at = new Vector2(candle.x, candle.z);
            var room = HousePlan.Rooms.First(r => r.Floor.Contains(at) && candle.y >= r.Y && candle.y < r.Y + HousePlan.StoreyHeight).Floor;
            return new Vector3(Mathf.Clamp(candle.x, room.xMin + Gap, room.xMax - Gap), candle.y, Mathf.Clamp(candle.z, room.yMin + Gap, room.yMax - Gap));
        }

        /// <summary>A bare bulb on its flex.</summary>
        static void Bulb(Transform parent, HousePalette p, Vector3 ceiling)
        {
            Round(parent, "Ceiling Rose", ceiling, p.Enamel, new Vector2(0f, -0.03f), new Vector2(0.05f, -0.025f), new Vector2(0.06f, 0f));
            Rod(parent, "Flex", ceiling, ceiling + new Vector3(0.01f, -0.34f, 0f), 0.004f, p.Rubber);
            Round(parent, "Bulb", ceiling + new Vector3(0.01f, -0.47f, 0f), p.LitBulb,
                new Vector2(0f, 0f), new Vector2(0.022f, 0.006f), new Vector2(0.033f, 0.034f), new Vector2(0.026f, 0.065f), new Vector2(0.014f, 0.09f), new Vector2(0.014f, 0.13f));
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
            // Pointing down, and reaching no further than the floor, keeps the light out of other rooms without paying for shadows.
            var light = Create(parent, name, position, color, 2.9f, intensity);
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
