using System.Linq;
using NightHaul.Core;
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
            var flowers = WallpaperPainter.Flowers();
            var stripes = WallpaperPainter.Stripes();
            var p = new HousePalette
            {
                WoodFloor = Surface("WoodFloor", "old_planks_02", 0x9C968C),
                Parquet = Surface("Parquet", "wood_planks_dirt", 0x7C8286),
                KitchenFloor = Surface("KitchenFloor", "worn_tile_floor", 0xBCBCB0),
                Ceiling = Surface("Ceiling", "worn_mossy_plasterwall", 0x9A9A8C),
                Siding = Painted("Siding", PaintedWoodPainter.Clapboard(), PaintedWoodPainter.BoardMetres, 0.45f),
                Roof = Surface("Roof", "grey_roof_tiles", 0xB0B0B8),
                LivingWall = Wallpaper("LivingWall", flowers, 0xB8B08C),
                DiningWall = Wallpaper("DiningWall", flowers, 0xA88478),
                MasterWall = Wallpaper("MasterWall", flowers, 0x90A098),
                ChildWall = Wallpaper("ChildWall", stripes, 0xB4A8A0),
                LandingWall = Wallpaper("LandingWall", stripes, 0x94A088),
                ClosetWall = Surface("ClosetWall", "peeling_painted_wall", 0xB0A09C),
                LaundryWall = Surface("LaundryWall", "peeling_painted_wall", 0xA8B4A8),
                BathWall = Surface("BathWall", "long_white_tiles", 0x848E80),
                StairWall = Wallpaper("StairWall", stripes, 0xB8A088),
                CellarWall = Surface("CellarWall", "red_brick_03", 0x94908E),
                BathFloor = Surface("BathFloor", "worn_tile_floor", 0x8E968C),
                Linoleum = Surface("Linoleum", "old_linoleum_flooring_01", 0x8C8A7E),
                Rust = Surface("Rust", "worn_plaster_wall", 0x6E4A34),
                BlackWater = Plain("BlackWater", 0x120808, 0.95f),
                Embers = Plain("Embers", 0xFF7A30, 0.1f, 0f, new Color(1f, 0.32f, 0.06f) * 4f),
                LitBulb = Plain("LitBulb", 0xFFF0D0, 0.6f, 0f, new Color(1f, 0.85f, 0.6f) * 3f),
                TvStatic = Plain("TvStatic", 0x000000, 0.8f, 0f, new Color(0.7f, 0.82f, 1f) * 1.5f),
                Concrete = Surface("Concrete", "damaged_concrete_floor", 0xA8A8A8),
                Paint = Painted("Paint", PaintedWoodPainter.Trim(), PaintedWoodPainter.TrimMetres, 0.4f),
                KitchenWall = Surface("KitchenWall", "damaged_plaster", 0xC4C0B4),
                StudyWall = Wallpaper("StudyWall", stripes, 0x8496A0),
                HallWall = Wallpaper("HallWall", stripes, 0xB8A088),
                WallTile = Surface("WallTile", "long_white_tiles", 0xA8A48C),
                DarkWood = Surface("DarkWood", "dark_wood", 0x9A9C96),
                Panel = Surface("Panel", "wood_cabinet_worn_long", 0x868480),
                KitchenWood = Surface("KitchenWood", "kitchen_wood", 0x8C9486),
                Marble = Surface("Marble", "marble_01", 0x8A8680),
                Brick = Surface("Brick", "red_brick_03", 0xD0B8AC),
                Rug = Surface("Rug", "quatrefoil_jacquard_fabric", 0x4E4642),
                RugBorder = Surface("RugBorder", "rough_linen", 0x40382C),
                Curtain = Surface("Curtain", "velour_velvet", 0x463F3A),
                Grass = Surface("Grass", "withered_grass", 0x747A64),
                Path = Surface("Path", "patterned_brick_floor", 0xC8C0B8),
                Asphalt = Surface("Asphalt", "asphalt_02", 0xB8B8BC),
                Fence = Surface("Fence", "weathered_planks", 0xB8AEA4),
                Steel = Plain("Steel", 0xA9AEB2, 0.62f, 0.85f),
                Brass = Plain("Brass", 0xC79A4E, 0.68f, 0.95f),
                Silver = Plain("Silver", 0xD9DCDF, 0.78f, 0.95f),
                Enamel = Plain("Enamel", 0x7E7C68, 0.42f),
                SafePaint = Plain("SafePaint", 0x2E4238, 0.55f, 0.3f),
                Black = Plain("Black", 0x0E0E10, 0.35f),
                Rubber = Plain("Rubber", 0x1C1C1E, 0.2f),
                VanPaint = Plain("VanPaint", 0xA9B2B0, 0.72f, 0.15f),
                Glass = Plain("Glass", 0x9FB4C8, 0.92f),
                Globe = Plain("Globe", 0xFFFFFF, 0.62f),
                Shade = Plain("Shade", 0x8A7458, 0.05f),
                VanGlow = Plain("VanGlow", 0x1E5A30, 0.2f, 0f, new Color(0.2f, 0.9f, 0.4f) * 1.6f),
                HeadLamp = Plain("HeadLamp", 0xE8ECF0, 0.9f, 0f, new Color(0.9f, 0.95f, 1f) * 0.4f),
                TailLamp = Plain("TailLamp", 0x8A1410, 0.8f, 0f, new Color(1f, 0.1f, 0.06f) * 0.5f),
                Candle = Plain("Candle", 0xB4A88A, 0.35f),
                Rubble = Surface("Rubble", "concrete_debris", 0xB4ACA0),
                Leaf = Plain("Leaf", 0x5A3E24, 0.15f),
                Sheet = Surface("Sheet", "rough_linen", 0x8E8A7C),
                Flame = Plain("Flame", 0xFFD9A0, 0.1f, 0f, new Color(1f, 0.62f, 0.24f) * 5f),
                Bark = Plain("Bark", 0x2C2620, 0.15f),
                Cobweb = Decal("Cobweb", DecayPainter.Cobweb(), 0.1f),
                Damp = Decal("Damp", DecayPainter.Damp(), 0.35f),
                Stain = Decal("Stain", MouldPainter.Stain(), 0.3f),
                Puddle = Decal("Puddle", MouldPainter.Puddle(), 0.5f),
                Scratches = Decal("Scratches", MouldPainter.Scratches(), 0.1f),
                PaperBack = Plain("PaperBack", 0x857A60, 0.08f),
                Hair = Plain("LooseHair", 0xFFFFFF, 0.2f),
                Fungus = Plain("Fungus", 0x5E5038, 0.4f),
                Fur = Plain("Fur", 0x352C26, 0.25f),
                BloodTrail = Decal("BloodTrail", DecayPainter.BloodTrail(), 0.72f),
                BloodHands = Decal("BloodHands", DecayPainter.BloodHands(), 0.6f),
                Books = new[]
                {
                    Plain("BookRed", 0x6E2A24, 0.3f), Plain("BookGreen", 0x2E4434, 0.3f), Plain("BookBlue", 0x2A3850, 0.3f),
                    Plain("BookTan", 0x9A7A50, 0.25f), Plain("BookCream", 0xB8AA8C, 0.2f),
                },
                Models = ArtLibrary.LoadModels(),
                Skin = Plain("Skin", 0xF0509A, 0.72f),
                SkinShade = Plain("SkinShade", 0x7A2A50, 0.6f),
                Canvas = Surface("Canvas", "rough_linen", 0x8A7A58),
                HeadTorch = Plain("HeadTorch", 0xF4F8FF, 0.9f, 0f, new Color(0.9f, 0.95f, 1f) * 1.4f),
            };
            p.GhostLooks = GhostLooks();
            p.Mover = MoverFigureBuilder.Build(p);
            MoverFigureBuilder.BuildHands(p);
            p.Globe.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ArtImporter.ThirdParty + "NASA/earth_diff.jpg"));
            p.TvStatic.SetTexture("_EmissionMap", DecayPainter.TvStatic());
            p.TvStatic.SetTexture("_BaseMap", p.TvStatic.GetTexture("_EmissionMap"));
            ArtLibrary.SetMaps(p.Hair, MouldPainter.LooseHair(), null, null);
            p.Hair.SetFloat("_Smoothness", 0.2f);
            MaterialModes.Cutout(p.Hair);
            p.Dust = Dust();
            GrowMould(p);
            p.Shade.SetFloat("_Cull", 0f);
            p.Shade.doubleSidedGI = true;
            // Hanging cloth is modelled with a back of its own.
            p.Curtain.SetFloat("_Cull", 2f);
            p.Sheet.SetFloat("_Cull", 2f);
            p.Cobweb.SetFloat("_Cull", 0f);
            p.Roof.SetFloat("_Smoothness", 0.5f);
            MaterialModes.Transparent(p.Glass);
            SetAlpha(p.Glass, 0.22f);
            AudioBaker.Bake(p);
            p.Logo = LogoPainter.Create();
            p.Ghost = GhostFigureBuilder.Build(p);
            Tint(p, "old_tyre", new Color(0.16f, 0.16f, 0.17f));
            Tint(p, "fern_02", new Color(1.5f, 1.25f, 0.85f));
            Tint(p, "CoffeeTable_01", new Color(0.6f, 0.4f, 0.42f));
            Tint(p, "metal_office_desk", new Color(0.55f, 0.52f, 0.47f));
            Tint(p, "antique_ceramic_vase_01", new Color(0.72f, 0.7f, 0.66f));
            Tint(p, "fancy_picture_frame_01", new Color(0.76f, 0.73f, 0.68f));
            foreach (var faded in new[]
            {
                "ArmChair_01", "GreenChair_01", "wooden_bookshelf_worn", "painted_wooden_cabinet", "electric_stove", "GothicBed_01",
                "painted_wooden_chair_01", "painted_wooden_chair_02", "dining_table", "SchoolDesk_01", "vintage_day_bed", "television_02",
                "GothicCommode_01", "ClassicConsole_01", "ClassicNightstand_01", "Rockingchair_01", "ornate_mirror_01", "potted_plant_04", "wooden_table_02", "Shelf_01",
            })
            {
                Tint(p, faded, new Color(0.46f, 0.45f, 0.39f));
            }
            foreach (var part in p.Models["GothicBed_01"].GetComponentsInChildren<Renderer>())
            {
                part.sharedMaterial.SetFloat("_Cull", 2f);
            }
            AssetDatabase.SaveAssets();
            return p;
        }

        /// <summary>Works mould into the surfaces themselves. The wettest rooms have it worst.</summary>
        static void GrowMould(HousePalette p)
        {
            var wall = MouldPainter.Wall();
            var patches = MouldPainter.Patches();
            foreach (var (material, strength) in new[]
            {
                (p.LivingWall, 0.95f), (p.DiningWall, 0.95f), (p.KitchenWall, 1f), (p.HallWall, 0.9f), (p.StairWall, 0.95f), (p.StudyWall, 0.9f),
                (p.MasterWall, 1f), (p.ChildWall, 0.9f), (p.LandingWall, 0.95f), (p.ClosetWall, 1f), (p.LaundryWall, 1.05f), (p.BathWall, 1.05f),
                (p.CellarWall, 1.05f), (p.Siding, 0.95f),
            })
            {
                Mouldy(material, wall, MouldPainter.WallMetres, strength);
            }
            foreach (var (material, strength) in new[]
            {
                (p.Ceiling, 1.05f), (p.WoodFloor, 0.6f), (p.Parquet, 0.6f), (p.KitchenFloor, 0.7f), (p.BathFloor, 0.85f), (p.Linoleum, 0.8f), (p.Concrete, 0.8f),
                (p.Panel, 0.7f), (p.DarkWood, 0.5f), (p.KitchenWood, 0.75f), (p.WallTile, 0.95f), (p.Paint, 0.8f), (p.Enamel, 0.85f), (p.Sheet, 0.9f), (p.Canvas, 0.8f),
                (p.Curtain, 0.8f), (p.Rug, 0.8f), (p.RugBorder, 0.7f), (p.PaperBack, 0.9f), (p.Roof, 0.7f), (p.Fence, 0.6f), (p.Brick, 0.8f),
            })
            {
                Mouldy(material, patches, MouldPainter.PatchMetres, strength);
            }
            foreach (var model in new[]
            {
                "painted_wooden_chair_01", "painted_wooden_chair_02", "ArmChair_01", "GreenChair_01", "vintage_day_bed", "GothicBed_01", "painted_wooden_cabinet",
                "electric_stove", "wooden_table_02", "SchoolDesk_01", "painted_wooden_nightstand", "cardboard_box_01", "Shelf_01",
            })
            {
                foreach (var material in p.Models[model].GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).Distinct())
                {
                    // Models carry one picture for the whole piece, so this is a share of the picture, not metres.
                    Mouldy(material, patches, Vector2.one * 0.7f, 0.85f);
                }
            }
        }

        static void Mouldy(Material material, Texture2D mould, Vector2 metres, float strength)
        {
            // The shader applies this tiling on top of the surface's own.
            var own = material.GetTextureScale("_BaseMap");
            material.SetTexture("_DetailAlbedoMap", mould);
            material.SetTextureScale("_DetailAlbedoMap", new Vector2(1f / (metres.x * own.x), 1f / (metres.y * own.y)));
            material.SetFloat("_DetailAlbedoMapScale", strength);
            material.DisableKeyword("_DETAIL_MULX2");
            material.EnableKeyword("_DETAIL_SCALED");
            EditorUtility.SetDirty(material);
        }

        /// <summary>One set of textures, dyed three ways.</summary>
        static GhostLook[] GhostLooks()
        {
            Texture2D Source(string file) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtImporter.ThirdParty}Rocketbox/{file}.jpg");
            var head = GhostPainter.Head(Source("head_diff"));
            var hands = GhostPainter.Hands(Source("hands_diff"));
            var gown = GhostPainter.Gown();
            var hair = GhostPainter.Hair();
            var eyes = GhostPainter.EyeGlow();

            var strands = Plain("GhostHair", 0xFFFFFF, 0.5f, 1f);
            ArtLibrary.SetMaps(strands, hair, null, null);
            strands.SetFloat("_Smoothness", 0.5f);
            // Metallic, so the shine takes the strands' own dark colours instead of greying them out.
            strands.SetFloat("_EnvironmentReflections", 0f);
            strands.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            MaterialModes.Cutout(strands);

            GhostLook Look(GhostKind kind, uint skin, uint cloth, Color stare, Color glow)
            {
                var face = Plain($"Ghost{kind}Head", skin, 0.3f, 0f, stare);
                ArtLibrary.SetMaps(face, head, null, Source("head_nor"));
                face.SetTexture("_EmissionMap", eyes);
                var fingers = Plain($"Ghost{kind}Hands", skin, 0.3f);
                ArtLibrary.SetMaps(fingers, hands, null, Source("hands_nor"));
                var dress = Plain($"Ghost{kind}Gown", cloth, 0.1f);
                ArtLibrary.SetMaps(dress, gown, null, null);
                dress.SetFloat("_Smoothness", 0.1f);
                MaterialModes.Cutout(dress);
                return new GhostLook
                {
                    Materials = new[] { face, fingers, dress, strands },
                    Glow = glow,
                    Laugh = AudioBaker.LoadRecording($"Laugh{kind}"),
                    Murmur = AudioBaker.LoadRecording($"Murmur{kind}"),
                    Shriek = AudioBaker.LoadRecording($"Shriek{kind}"),
                };
            }
            return new[]
            {
                Look(GhostKind.Putih, 0xFFFFFF, 0xC2BCB0, new Color(0.75f, 0.8f, 0.85f) * 0.5f, new Color(0.55f, 0.75f, 1f)),
                Look(GhostKind.Merah, 0xC9C4C4, 0xA8161A, new Color(1f, 0.78f, 0.4f) * 0.7f, new Color(0.95f, 0.68f, 0.66f)),
                Look(GhostKind.Hitam, 0x8C8C98, 0x0F0E12, new Color(1f, 0.05f, 0.02f) * 3f, new Color(0.56f, 0.46f, 0.95f)),
            };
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

        /// <summary>A printed pattern over the bumps of real torn wallpaper.</summary>
        static Material Wallpaper(string name, Texture2D pattern, uint tint)
        {
            var material = Surface(name, "decrepit_wallpaper", tint);
            material.SetTexture("_BaseMap", pattern);
            material.SetTextureScale("_BaseMap", Vector2.one / WallpaperPainter.MetresPerTile);
            return material;
        }

        /// <summary>A texture painted in code that covers the given number of metres.</summary>
        static Material Painted(string name, Texture2D picture, float metres, float smoothness)
        {
            var material = Plain(name, 0xFFFFFF, smoothness);
            material.SetTexture("_BaseMap", picture);
            material.SetTextureScale("_BaseMap", Vector2.one / metres);
            return material;
        }

        static Material Decal(string name, Texture2D picture, float smoothness)
        {
            var material = Plain(name, 0xFFFFFF, smoothness);
            ArtLibrary.SetMaps(material, picture, null, null);
            material.SetFloat("_Smoothness", smoothness);
            MaterialModes.Decal(material);
            return material;
        }

        /// <summary>Specks that only ever add light, soft at the edges.</summary>
        static Material Dust()
        {
            string path = $"{Folder}/Dust.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_BaseMap", DecayPainter.Speck());
            material.SetColor("_BaseColor", new Color(0.62f, 0.58f, 0.5f, 0.2f));
            MaterialModes.Transparent(material);
            material.SetFloat("_Blend", 2f);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            EditorUtility.SetDirty(material);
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
            else
            {
                material.DisableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", Color.black);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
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
