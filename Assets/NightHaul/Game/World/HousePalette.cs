using System.Collections.Generic;
using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>Materials and models the builder needs. Filled in by the editor scene baker.</summary>
    public sealed class HousePalette
    {
        public Material WoodFloor, Parquet, KitchenFloor, Ceiling, Siding, Roof;
        public Material LivingWall, KitchenWall, DiningWall, LaundryWall, HallWall, StairWall, WallTile;
        public Material MasterWall, ClosetWall, ChildWall, LandingWall, StudyWall, BathWall, CellarWall;
        public Material BathFloor, Linoleum, Concrete, Paint, Rust, BlackWater, TvStatic, Embers, LitBulb;
        public Material DarkWood, Panel, KitchenWood, Marble, Brick, Rug, RugBorder, Curtain;
        public Material Grass, Path, Asphalt, Fence;
        public Material Steel, Brass, Silver, Enamel, SafePaint, Black, Rubber, Glass, Globe;
        public Material Shade, VanPaint, VanGlow, HeadLamp, TailLamp, Candle;
        public Material Rubble, Leaf, Sheet, Flame, Bark, Cobweb, Damp, BloodTrail, BloodHands;
        public Material Stain, Puddle, Scratches, PaperBack, Fungus, Hair, Dust, Fur;
        public Material[] Books;
        public GhostLook[] GhostLooks;
        public AudioClip GhostGasp;
        public HauntAudio Audio;
        public Texture2D Logo;
        public GameObject Ghost;
        public Dictionary<string, GameObject> Models;
        public Material Skin, SkinShade, Canvas, HeadTorch;
        public GameObject Mover;
        public Mesh HandMesh, FistMesh, ArmMesh;
    }
}
