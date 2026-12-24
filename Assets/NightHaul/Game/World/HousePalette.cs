using System.Collections.Generic;
using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>Materials and models the builder needs. Filled in by the editor scene baker.</summary>
    public sealed class HousePalette
    {
        public Material WoodFloor, Parquet, KitchenFloor, Ceiling, Siding, Roof;
        public Material LivingWall, KitchenWall, StudyWall, BedroomWall, HallWall, WallTile;
        public Material DarkWood, Panel, KitchenWood, Marble, Brick, Rug, RugBorder, Curtain;
        public Material Grass, Path, Asphalt, Fence;
        public Material Steel, Brass, Silver, Enamel, SafePaint, Black, Rubber, Glass, Globe;
        public Material Shade, Bulb, VanPaint, VanGlow, HeadLamp, TailLamp, Candle;
        public Material[] Books;
        public Material GhostBody, GhostEye;
        public Dictionary<string, GameObject> Models;
        public GameObject Mover;
        public RuntimeAnimatorController MoverAnimator;
    }
}
