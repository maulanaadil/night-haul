using System.Collections.Generic;

namespace NightHaul.Core
{
    public enum ItemShape
    {
        Box,
        Cylinder,
        Sphere,
        Capsule,
    }

    public sealed class ItemDefinition
    {
        public readonly string Id;
        public readonly string DisplayName;
        public readonly int Value;
        public readonly float WeightKg;
        public readonly ItemShape Shape;
        public readonly float SizeX;
        public readonly float SizeY;
        public readonly float SizeZ;
        public readonly uint ColorRgb;

        public ItemDefinition(string id, string displayName, int value, float weightKg, ItemShape shape,
            float sizeX, float sizeY, float sizeZ, uint colorRgb)
        {
            Id = id;
            DisplayName = displayName;
            Value = value;
            WeightKg = weightKg;
            Shape = shape;
            SizeX = sizeX;
            SizeY = sizeY;
            SizeZ = sizeZ;
            ColorRgb = colorRgb;
        }

        public bool IsHeavy => CarryRules.IsHeavy(WeightKg);
    }

    /// <summary>The loot that can be found in the house.</summary>
    public static class ItemCatalog
    {
        public static readonly IReadOnlyList<ItemDefinition> All = new[]
        {
            new ItemDefinition("candlestick", "Candlestick", 60, 2f, ItemShape.Cylinder, 0.12f, 0.45f, 0.12f, 0xD9B44A),
            new ItemDefinition("teapot", "Silver Teapot", 120, 3f, ItemShape.Sphere, 0.3f, 0.26f, 0.3f, 0xC9CDD4),
            new ItemDefinition("jewellery-box", "Jewellery Box", 250, 1.5f, ItemShape.Box, 0.3f, 0.16f, 0.22f, 0x8E2A4F),
            new ItemDefinition("clock", "Mantel Clock", 180, 6f, ItemShape.Box, 0.4f, 0.32f, 0.18f, 0x7A4A2A),
            new ItemDefinition("painting", "Oil Painting", 300, 8f, ItemShape.Box, 0.9f, 0.65f, 0.06f, 0x3E6B4E),
            new ItemDefinition("vase", "Antique Vase", 200, 5f, ItemShape.Capsule, 0.3f, 0.55f, 0.3f, 0x2F6DB5),
            new ItemDefinition("radio", "Old Radio", 150, 10f, ItemShape.Box, 0.55f, 0.35f, 0.28f, 0x9A6B3C),
            new ItemDefinition("gramophone", "Gramophone", 350, 18f, ItemShape.Cylinder, 0.5f, 0.45f, 0.5f, 0xB8862B),
            new ItemDefinition("globe", "Brass Globe", 220, 12f, ItemShape.Sphere, 0.5f, 0.5f, 0.5f, 0xA67C3D),
            new ItemDefinition("safe", "Small Safe", 500, 30f, ItemShape.Box, 0.55f, 0.55f, 0.55f, 0x4A4F57),
        };

        public static ItemDefinition Find(string id)
        {
            foreach (var item in All)
            {
                if (item.Id == id)
                {
                    return item;
                }
            }
            return null;
        }

        public static int TotalValue()
        {
            int total = 0;
            foreach (var item in All)
            {
                total += item.Value;
            }
            return total;
        }
    }
}
