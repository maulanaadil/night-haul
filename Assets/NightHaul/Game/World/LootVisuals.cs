using NightHaul.Core;
using UnityEngine;
using static NightHaul.Game.HouseParts;

namespace NightHaul.Game
{
    /// <summary>Dresses each loot item. The origin is the middle of the item's collider, so visuals stand on its bottom face.</summary>
    static class LootVisuals
    {
        public static void Build(Transform item, ItemDefinition def, HousePalette p)
        {
            var root = Group(item, "Model", new Vector3(0f, -def.SizeY * 0.5f, 0f));
            switch (def.Id)
            {
                case "candlestick": Candlestick(root, p); break;
                case "teapot": Teapot(root, p); break;
                case "jewellery-box": JewelleryBox(root, p); break;
                case "clock": Model(root, p, "mantel_clock_01", Vector3.zero, 0f, 1.35f); break;
                case "painting": Model(root, p, "fancy_picture_frame_01", new Vector3(0f, def.SizeY * 0.5f, -0.015f), 0f, 1.42f); break;
                case "vase": Model(root, p, "antique_ceramic_vase_01", Vector3.zero, 0f, 1.24f); break;
                case "radio": Model(root, p, "boombox", new Vector3(0f, 0f, -0.01f), 0f, 0.75f); break;
                case "gramophone": Gramophone(root, p); break;
                case "globe": Globe(root, p); break;
                case "safe": Safe(root, p); break;
            }
            foreach (var renderer in root.GetComponentsInChildren<Renderer>())
            {
                renderer.gameObject.layer = GameLayers.Item;
            }
        }

        static void Candlestick(Transform r, HousePalette p)
        {
            Round(r, "Stick", Vector3.zero, p.Brass,
                new Vector2(0f, 0f), new Vector2(0.06f, 0f), new Vector2(0.058f, 0.012f), new Vector2(0.03f, 0.028f), new Vector2(0.014f, 0.05f), new Vector2(0.022f, 0.07f),
                new Vector2(0.012f, 0.09f), new Vector2(0.01f, 0.17f), new Vector2(0.02f, 0.19f), new Vector2(0.012f, 0.21f), new Vector2(0.036f, 0.235f), new Vector2(0.036f, 0.243f), new Vector2(0f, 0.24f));
            Round(r, "Candle", new Vector3(0f, 0.24f, 0f), p.Candle,
                new Vector2(0.012f, 0f), new Vector2(0.012f, 0.17f), new Vector2(0.009f, 0.182f), new Vector2(0f, 0.176f));
            Rod(r, "Wick", new Vector3(0f, 0.415f, 0f), new Vector3(0.002f, 0.435f, 0f), 0.0015f, p.Black);
        }

        static void Teapot(Transform r, HousePalette p)
        {
            const float Scale = 1.3f;
            var pot = Model(r, p, "tea_set_01", new Vector3(-0.35f, 0f, -0.07f) * Scale, 0f, Scale);
            KeepOnly(pot, "tea_set_01_teapot");
            foreach (var renderer in pot.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterial = p.Silver;
            }
        }

        static void JewelleryBox(Transform r, HousePalette p)
        {
            Trim(r, "Box", new Vector3(0f, 0.05f, 0f), new Vector3(0.28f, 0.085f, 0.2f), p.DarkWood);
            Trim(r, "Base", new Vector3(0f, 0.008f, 0f), new Vector3(0.3f, 0.016f, 0.22f), p.Brass);
            Trim(r, "Rim", new Vector3(0f, 0.096f, 0f), new Vector3(0.288f, 0.008f, 0.208f), p.Brass);
            var lid = new[] { new Vector2(-0.1f, 0f), new Vector2(-0.095f, 0.03f), new Vector2(-0.05f, 0.052f), new Vector2(0.05f, 0.052f), new Vector2(0.095f, 0.03f), new Vector2(0.1f, 0f) };
            Part(r, "Lid", ProceduralMesh.Extrude(lid, new Vector2(0f, 0.015f), 0.28f, 0.01f), new Vector3(0f, 0.1f, 0f), p.DarkWood)
                .transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            Trim(r, "Clasp", new Vector3(0f, 0.09f, 0.104f), new Vector3(0.035f, 0.045f, 0.008f), p.Brass);
        }

        static void Gramophone(Transform r, HousePalette p)
        {
            Trim(r, "Cabinet", new Vector3(0f, 0.08f, 0f), new Vector3(0.38f, 0.13f, 0.38f), p.DarkWood);
            Trim(r, "Plinth", new Vector3(0f, 0.015f, 0f), new Vector3(0.42f, 0.03f, 0.42f), p.DarkWood);
            Trim(r, "Top", new Vector3(0f, 0.15f, 0f), new Vector3(0.41f, 0.015f, 0.41f), p.DarkWood);
            Round(r, "Record", new Vector3(0f, 0.158f, 0.02f), p.Black, new Vector2(0f, 0f), new Vector2(0.15f, 0f), new Vector2(0.15f, 0.006f), new Vector2(0.03f, 0.008f), new Vector2(0f, 0.008f));
            Rod(r, "Arm", new Vector3(0f, 0.16f, -0.17f), new Vector3(0f, 0.27f, -0.17f), 0.013f, p.Brass);
            Rod(r, "Crank", new Vector3(0.19f, 0.09f, 0f), new Vector3(0.25f, 0.09f, 0f), 0.008f, p.Brass);
            var horn = Round(r, "Horn", new Vector3(0f, 0.26f, -0.18f), p.Brass,
                new Vector2(0.014f, 0f), new Vector2(0.02f, 0.08f), new Vector2(0.034f, 0.16f), new Vector2(0.062f, 0.24f), new Vector2(0.115f, 0.31f),
                new Vector2(0.19f, 0.35f), new Vector2(0.2f, 0.352f), new Vector2(0.188f, 0.342f), new Vector2(0.11f, 0.3f), new Vector2(0.055f, 0.23f), new Vector2(0.026f, 0.15f), new Vector2(0f, 0.07f));
            horn.transform.localRotation = Quaternion.Euler(52f, 0f, 0f);
        }

        static void Globe(Transform r, HousePalette p)
        {
            Round(r, "Stand", Vector3.zero, p.DarkWood,
                new Vector2(0f, 0f), new Vector2(0.14f, 0f), new Vector2(0.14f, 0.02f), new Vector2(0.05f, 0.04f), new Vector2(0.022f, 0.065f), new Vector2(0.022f, 0.09f), new Vector2(0f, 0.09f));
            var tilt = Group(r, "Tilted Axis", new Vector3(0f, 0.285f, 0f));
            tilt.localRotation = Quaternion.Euler(0f, 0f, -23f);
            const float Radius = 0.18f;
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Map";
            Object.DestroyImmediate(ball.GetComponent<Collider>());
            ball.transform.SetParent(tilt, false);
            ball.transform.localScale = Vector3.one * Radius * 2f;
            ball.GetComponent<Renderer>().sharedMaterial = p.Globe;
            const int Steps = 14;
            Vector3 Arc(int i)
            {
                float a = Mathf.PI * i / Steps;
                return new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f) * (Radius + 0.018f);
            }
            for (int i = 0; i < Steps; i++)
            {
                Rod(tilt, "Meridian", Arc(i), Arc(i + 1), 0.007f, p.Brass);
            }
            Rod(tilt, "Axis", new Vector3(0f, -Radius - 0.03f, 0f), new Vector3(0f, Radius + 0.03f, 0f), 0.006f, p.Brass);
        }

        static void Safe(Transform r, HousePalette p)
        {
            var body = new[] { new Vector2(-0.265f, 0.03f), new Vector2(-0.265f, 0.55f), new Vector2(0.265f, 0.55f), new Vector2(0.265f, 0.03f) };
            Part(r, "Body", ProceduralMesh.Extrude(body, new Vector2(0f, 0.29f), 0.5f, 0.015f), Vector3.zero, p.SafePaint);
            var door = new[] { new Vector2(-0.215f, 0.08f), new Vector2(-0.215f, 0.5f), new Vector2(0.215f, 0.5f), new Vector2(0.215f, 0.08f) };
            Part(r, "Door", ProceduralMesh.Extrude(door, new Vector2(0f, 0.29f), 0.04f, 0.012f), new Vector3(0f, 0f, 0.25f), p.SafePaint);
            Round(r, "Dial", new Vector3(0.04f, 0.33f, 0.268f), p.Steel,
                new Vector2(0f, 0f), new Vector2(0.05f, 0f), new Vector2(0.048f, 0.01f), new Vector2(0.028f, 0.012f), new Vector2(0.025f, 0.034f), new Vector2(0f, 0.036f))
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Rod(r, "Handle Hub", new Vector3(-0.1f, 0.27f, 0.265f), new Vector3(-0.1f, 0.27f, 0.3f), 0.014f, p.Brass);
            Rod(r, "Handle", new Vector3(-0.1f, 0.33f, 0.298f), new Vector3(-0.1f, 0.21f, 0.298f), 0.009f, p.Brass);
            foreach (var y in new[] { 0.16f, 0.42f })
            {
                Rod(r, "Hinge", new Vector3(0.235f, y - 0.03f, 0.262f), new Vector3(0.235f, y + 0.03f, 0.262f), 0.011f, p.Steel);
            }
            foreach (var x in new[] { -0.21f, 0.21f })
            {
                foreach (var z in new[] { -0.19f, 0.19f })
                {
                    Rod(r, "Foot", new Vector3(x, 0f, z), new Vector3(x, 0.035f, z), 0.028f, p.Black);
                }
            }
        }
    }
}
