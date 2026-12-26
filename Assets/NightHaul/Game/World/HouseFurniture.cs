using UnityEngine;
using static NightHaul.Game.FurniturePieces;
using static NightHaul.Game.HouseParts;

namespace NightHaul.Game
{
    /// <summary>Furnishes the ground floor. Positions are on the floor plan, with heights above the room's own floor.</summary>
    static class HouseFurniture
    {
        public static void Build(Transform f, HousePalette p)
        {
            Living(Room(f, "Living Room"), p);
            Kitchen(Room(f, "Kitchen"), p);
            Hall(Room(f, "Hallway"), p);
            Dining(Room(f, "Dining Room"), p);
            Laundry(Room(f, "Laundry"), p);
            Washroom(Room(f, "Washroom"), p);
        }

        static void Living(Transform r, HousePalette p)
        {
            Rug(r, p, new Vector3(-5f, 0f, 2.7f), new Vector2(3.2f, 2.6f));
            Solid(r, "Sofa", new Vector3(-5f, 0.42f, 0.92f), new Vector3(2.17f, 0.84f, 0.95f));
            Model(r, p, "CoffeeTable_01", new Vector3(-5f, 0.02f, 3f), 0f, 0.84f);
            Solid(r, "Coffee Table", new Vector3(-5f, 0.23f, 3f), new Vector3(1.3f, 0.46f, 0.8f));
            Furnish(r, p, "ArmChair_01", new Vector3(-7.1f, 0f, 1.7f), 62f, new Vector3(0.8f, 0.9f, 0.8f));
            Fireplace(r, p, new Vector3(-7.9f, 0f, 4.2f), 90f);
            Bookshelf(r, p, new Vector3(-2.4f, 0.02f, 5.6f), -90f, 11);
            FloorLamp(r, p, new Vector3(-2.5f, 0.02f, 0.6f));
            Model(r, p, "side_table_tall_01", new Vector3(-7.5f, 0.02f, 0.5f));
            Model(r, p, "potted_plant_04", new Vector3(-7.5f, 0.78f, 0.5f), 40f, 1.3f);
            Solid(r, "Plant Stand", new Vector3(-7.5f, 0.4f, 0.5f), new Vector3(0.38f, 0.8f, 0.38f));
            Television(r, p, new Vector3(-5.45f, 0f, 6.58f), 180f);
            Picture(r, p, new Vector3(-2.11f, 1.6f, 1.2f), -90f, 11f);
            Closet(r, p, "Coat closet", new Vector3(-7.44f, 0f, 6.2f), 90f);
        }

        /// <summary>Still on, although the power has been off for years.</summary>
        static void Television(Transform r, HousePalette p, Vector3 position, float yaw)
        {
            var set = Group(r, "Television", position, yaw);
            Model(set, p, "wooden_crate_01", new Vector3(0f, 0.02f, 0f));
            Model(set, p, "television_02", new Vector3(0f, 0.36f, 0.04f), 0f, 1.45f);
            var screen = Part(set, "Screen", ProceduralMesh.Card(0.36f, 0.3f), new Vector3(-0.06f, 0.7f, 0.222f), p.TvStatic);
            screen.AddComponent<TvStatic>();
            Solid(set, "Television", new Vector3(0f, 0.42f, 0f), new Vector3(0.84f, 0.84f, 0.42f));
        }

        static void Kitchen(Transform r, HousePalette p)
        {
            var units = Group(r, "Units", new Vector3(0f, 0f, HousePlan.Back));
            Solid(units, "Counter", new Vector3(-4.55f, 0.45f, -0.45f), new Vector3(4.9f, 0.9f, 0.7f));
            Cupboards(units, p, -7f, -6.64f);
            Cupboards(units, p, -6.08f, -2.12f);
            Model(units, p, "electric_stove", new Vector3(-6.36f, 0.02f, -0.47f), 180f, 1.03f);
            Trim(units, "Backsplash", new Vector3(-4.55f, 1.0f, -0.115f), new Vector3(4.9f, 0.2f, 0.02f), p.WallTile);
            WallCupboard(units, p, -3.9f, -2.12f);
            Trim(units, "Extractor Hood", new Vector3(-6.36f, 1.72f, -0.32f), new Vector3(0.6f, 0.16f, 0.42f), p.Steel);
            Trim(units, "Extractor Pipe", new Vector3(-6.36f, 2.3f, -0.22f), new Vector3(0.26f, 1f, 0.22f), p.Steel);
            Trim(units, "Sink", new Vector3(-5f, 0.915f, -0.5f), new Vector3(0.62f, 0.012f, 0.42f), p.Steel);
            Trim(units, "Sink Bowl", new Vector3(-5f, 0.92f, -0.5f), new Vector3(0.5f, 0.008f, 0.32f), p.Black);
            Rod(units, "Tap", new Vector3(-5f, 0.92f, -0.23f), new Vector3(-5f, 1.2f, -0.23f), 0.014f, p.Steel);
            Rod(units, "Spout", new Vector3(-5f, 1.19f, -0.23f), new Vector3(-5f, 1.16f, -0.42f), 0.012f, p.Steel);
            Model(units, p, "brass_pot_01", new Vector3(-6.46f, 0.91f, -0.35f), 25f, 0.72f);
            Model(units, p, "wooden_cutting_board", new Vector3(-4.2f, 0.91f, -0.5f), 12f);
            Fridge(units, p, new Vector3(-7.45f, 0f, -0.55f));

            Model(r, p, "wooden_table_02", new Vector3(-5.2f, 0.02f, 9.3f), 0f, 1.15f);
            Solid(r, "Table", new Vector3(-5.2f, 0.46f, 9.3f), new Vector3(1.3f, 0.92f, 0.82f));
            Model(r, p, "wooden_bowl_02", new Vector3(-5.45f, 0.94f, 9.45f), 0f, 1.5f);
            Model(r, p, "brass_pan_01", new Vector3(-4.8f, 0.94f, 9.15f), 65f);
            Chair(r, p, new Vector3(-5.1f, 0.02f, 8.55f), 8f);
            Furnish(r, p, "painted_wooden_cabinet", new Vector3(-2.4f, 0f, 7.85f), -90f, new Vector3(1.2f, 1.2f, 0.6f));
            Closet(r, p, "Pantry", new Vector3(-7.44f, 0f, 8.2f), 90f);
        }

        static void Hall(Transform r, HousePalette p)
        {
            Rug(r, p, new Vector3(-0.75f, 0f, 5.3f), new Vector2(1.1f, 6.4f));
            Model(r, p, "ClassicConsole_01", new Vector3(-1.63f, 0.02f, 6.4f), 90f, 0.8f);
            Solid(r, "Hall Table", new Vector3(-1.63f, 0.39f, 6.4f), new Vector3(0.47f, 0.78f, 1.23f));
            Model(r, p, "standing_picture_frame_01", new Vector3(-1.65f, 0.78f, 6.8f), 75f);
            Furnish(r, p, "vintage_grandfather_clock_01", new Vector3(-1.35f, 0f, 11.62f), 180f, new Vector3(0.63f, 2.2f, 0.43f));
            Picture(r, p, new Vector3(-1.89f, 1.66f, 4.9f), 90f, 14f);
            Picture(r, p, new Vector3(-1.89f, 1.7f, 6.4f), 90f, -5f, 0.8f);
            Picture(r, p, new Vector3(-1.89f, 1.62f, 7.9f), 90f, 3f, 0.8f);
        }

        static void Dining(Transform r, HousePalette p)
        {
            Rug(r, p, new Vector3(5.2f, 0f, 3.8f), new Vector2(3.6f, 2.8f));
            Model(r, p, "dining_table", new Vector3(5.2f, 0.02f, 3.8f));
            Solid(r, "Dining Table", new Vector3(5.2f, 0.44f, 3.8f), new Vector3(2.1f, 0.88f, 1.2f));
            Chair(r, p, new Vector3(4.6f, 0.02f, 4.75f), 174f);
            Chair(r, p, new Vector3(5.8f, 0.02f, 4.7f), 196f);
            Chair(r, p, new Vector3(4.7f, 0.02f, 2.75f), -14f);
            Furnish(r, p, "GothicCommode_01", new Vector3(6.4f, 0f, 6.68f), 180f, new Vector3(0.9f, 0.91f, 0.44f), 0.74f);
            Picture(r, p, new Vector3(6.4f, 1.75f, 6.89f), 180f, -9f);
            Picture(r, p, new Vector3(2.11f, 1.62f, 4.6f), 90f, 6f);
        }

        static void Laundry(Transform r, HousePalette p)
        {
            WashingMachine(r, p, new Vector3(2.55f, 0f, 11.56f), 180f, open: true);
            WashingMachine(r, p, new Vector3(5.15f, 0f, 11.56f), 180f, open: false);
            Trim(r, "Laundry Tub", new Vector3(3.8f, 0.62f, 11.58f), new Vector3(1.3f, 0.36f, 0.56f), p.Concrete);
            Trim(r, "Tub Inside", new Vector3(3.8f, 0.805f, 11.58f), new Vector3(1.16f, 0.006f, 0.42f), p.Black);
            foreach (var x in new[] { 3.3f, 4.3f })
            {
                Trim(r, "Tub Leg", new Vector3(x, 0.24f, 11.6f), new Vector3(0.12f, 0.46f, 0.4f), p.Concrete);
            }
            Solid(r, "Laundry Tub", new Vector3(3.8f, 0.42f, 11.58f), new Vector3(1.3f, 0.84f, 0.6f));
            Rod(r, "Washing Line", new Vector3(2.1f, 2.3f, 10.9f), new Vector3(5.5f, 2.22f, 10.9f), 0.005f, p.Rubber);
            HangingSheet(r, p, new Vector3(3.1f, 2.27f, 10.9f), 0.8f, 1.3f, 2f);
            HangingSheet(r, p, new Vector3(4.9f, 2.23f, 10.9f), 0.65f, 1.05f, -4f);
            Furnish(r, p, "trashbag", new Vector3(5.2f, 0f, 7.45f), 30f, new Vector3(0.5f, 0.5f, 0.44f));
            Closet(r, p, "Broom cupboard", new Vector3(2.56f, 0f, 7.9f), 90f);
        }

        static void Washroom(Transform r, HousePalette p)
        {
            Toilet(r, p, new Vector3(6.8f, 0f, 11.5f), 180f);
            Basin(r, p, new Vector3(7.88f, 0f, 9.2f), -90f);
            Model(r, p, "ornate_mirror_01", new Vector3(7.88f, 1.7f, 9.2f), -90f);
            Rod(r, "Towel Rail", new Vector3(7.82f, 1.3f, 7.6f), new Vector3(7.82f, 1.3f, 8.4f), 0.012f, p.Steel);
            HangingSheet(r, p, new Vector3(7.8f, 1.3f, 8f), 0.5f, 0.7f, 90f);
        }
    }
}
