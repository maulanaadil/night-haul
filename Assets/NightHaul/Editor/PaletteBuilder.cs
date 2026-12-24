using System.Linq;
using NightHaul.Game;
using UnityEditor;
using UnityEngine;

namespace NightHaul.EditorTools
{
    /// <summary>Creates the level's materials from the downloaded surfaces and a few plain colours.</summary>
    static class PaletteBuilder
    {
        const string Folder = "Assets/NightHaul/Art/Materials";

        public static HousePalette Create()
        {
            var p = new HousePalette
            {
                WoodFloor = Surface("WoodFloor", "wood_floor_worn", 0xB4B8B4),
                Parquet = Surface("Parquet", "herringbone_parquet", 0xE0D0C0),
                KitchenFloor = Surface("KitchenFloor", "floor_tiles_06", 0xD8D4CC),
                Ceiling = Surface("Ceiling", "white_plaster_02", 0xE4DED2),
                Siding = Surface("Siding", "white_planks_clean", 0xA9B4BC),
                Roof = Surface("Roof", "grey_roof_tiles", 0xB0B0B8),
                LivingWall = Surface("LivingWall", "beige_wall_001", 0xA8B59A),
                KitchenWall = Surface("KitchenWall", "beige_wall_001", 0xF2E6CC),
                StudyWall = Surface("StudyWall", "beige_wall_001", 0x7F9A94),
                BedroomWall = Surface("BedroomWall", "beige_wall_001", 0xCDBDB4),
                HallWall = Surface("HallWall", "beige_wall_001", 0xE0C99A),
                WallTile = Surface("WallTile", "long_white_tiles", 0xF0F0EA),
                DarkWood = Surface("DarkWood", "dark_wood", 0x9A9C96),
                Panel = Surface("Panel", "wood_cabinet_worn_long", 0xA8A49A),
                KitchenWood = Surface("KitchenWood", "kitchen_wood", 0xC2CCB8),
                Marble = Surface("Marble", "marble_01", 0xBEBAB4),
                Brick = Surface("Brick", "red_brick_03", 0xD0B8AC),
                Rug = Surface("Rug", "quatrefoil_jacquard_fabric", 0xB09088),
                RugBorder = Surface("RugBorder", "rough_linen", 0x8A6F55),
                Curtain = Surface("Curtain", "velour_velvet", 0xA08078),
                Grass = Surface("Grass", "leafy_grass", 0xB4C0A8),
                Path = Surface("Path", "patterned_brick_floor", 0xC8C0B8),
                Asphalt = Surface("Asphalt", "asphalt_02", 0xB8B8BC),
                Fence = Surface("Fence", "weathered_planks", 0xB8AEA4),
                Steel = Plain("Steel", 0xA9AEB2, 0.62f, 0.85f),
                Brass = Plain("Brass", 0xC79A4E, 0.68f, 0.95f),
                Silver = Plain("Silver", 0xD9DCDF, 0.78f, 0.95f),
                Enamel = Plain("Enamel", 0xD6D8C8, 0.72f),
                SafePaint = Plain("SafePaint", 0x2E4238, 0.55f, 0.3f),
                Black = Plain("Black", 0x0E0E10, 0.35f),
                Rubber = Plain("Rubber", 0x1C1C1E, 0.2f),
                VanPaint = Plain("VanPaint", 0xA9B2B0, 0.72f, 0.15f),
                Glass = Plain("Glass", 0x9FB4C8, 0.92f),
                Globe = Plain("Globe", 0xFFFFFF, 0.62f),
                Shade = Plain("Shade", 0xE8C795, 0.05f, 0f, new Color(1f, 0.6f, 0.28f) * 1.5f),
                Bulb = Plain("Bulb", 0xFFF0D0, 0.2f, 0f, new Color(1f, 0.78f, 0.5f) * 3f),
                VanGlow = Plain("VanGlow", 0x1E5A30, 0.2f, 0f, new Color(0.2f, 0.9f, 0.4f) * 1.6f),
                HeadLamp = Plain("HeadLamp", 0xE8ECF0, 0.9f, 0f, new Color(0.9f, 0.95f, 1f) * 0.4f),
                TailLamp = Plain("TailLamp", 0x8A1410, 0.8f, 0f, new Color(1f, 0.1f, 0.06f) * 0.5f),
                Candle = Plain("Candle", 0xEDE3CB, 0.4f),
                Books = new[]
                {
                    Plain("BookRed", 0x6E2A24, 0.3f), Plain("BookGreen", 0x2E4434, 0.3f), Plain("BookBlue", 0x2A3850, 0.3f),
                    Plain("BookTan", 0x9A7A50, 0.25f), Plain("BookCream", 0xB8AA8C, 0.2f),
                },
                GhostBody = Surface("GhostBody", "rough_linen", 0x8C98A4),
                GhostEye = Plain("GhostEye", 0x030304, 0.1f),
                Models = ArtLibrary.LoadModels(),
                Mover = MoverRig.LoadFigure(),
                MoverAnimator = MoverRig.CreateController(),
            };
            p.Globe.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ArtImporter.ThirdParty + "NASA/earth_diff.jpg"));
            p.Shade.SetFloat("_Cull", 0f);
            p.Shade.doubleSidedGI = true;
            p.Curtain.SetFloat("_Cull", 0f);
            p.Curtain.doubleSidedGI = true;
            MaterialModes.Transparent(p.Glass);
            SetAlpha(p.Glass, 0.22f);
            MaterialModes.Transparent(p.GhostBody);
            // Writing depth keeps the folds behind from showing through the front of the cloth.
            p.GhostBody.SetFloat("_ZWrite", 1f);
            p.GhostBody.SetFloat("_Cull", 2f);
            SetAlpha(p.GhostBody, 0.86f);
            Emit(p.GhostBody, new Color(0.1f, 0.14f, 0.2f));
            Tint(p, "old_tyre", new Color(0.16f, 0.16f, 0.17f));
            Tint(p, "fern_02", new Color(1.9f, 1.9f, 1.7f));
            Tint(p, "metal_office_desk", new Color(0.7f, 0.68f, 0.64f));
            foreach (var part in p.Models["GothicBed_01"].GetComponentsInChildren<Renderer>())
            {
                part.sharedMaterial.SetFloat("_Cull", 2f);
            }
            AssetDatabase.SaveAssets();
            return p;
        }

        static void Tint(HousePalette p, string model, Color color)
        {
            foreach (var material in p.Models[model].GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials))
            {
                material.SetColor("_BaseColor", color);
                EditorUtility.SetDirty(material);
            }
        }

        static Material Surface(string name, string surface, uint tint)
        {
            var material = Plain(name, tint, 1f);
            ArtLibrary.ApplySurface(material, surface);
            return material;
        }

        static Material Plain(string name, uint rgb, float smoothness, float metallic = 0f, Color? emission = null)
        {
            var material = ArtLibrary.LoadOrCreate($"{Folder}/{name}.mat");
            ArtLibrary.SetMaps(material, null, null, null);
            material.SetColor("_BaseColor", new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255));
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            if (emission.HasValue)
            {
                Emit(material, emission.Value);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        static void Emit(Material material, Color color)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }

        static void SetAlpha(Material material, float alpha)
        {
            var color = material.GetColor("_BaseColor");
            color.a = alpha;
            material.SetColor("_BaseColor", color);
        }
    }
}
