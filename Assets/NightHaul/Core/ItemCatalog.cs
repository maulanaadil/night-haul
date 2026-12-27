using System.Collections.Generic;

namespace NightHaul.Core
{
    public enum ItemShape
    {
        Box,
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

        public ItemDefinition(string id, string displayName, int value, float weightKg, ItemShape shape,
            float sizeX, float sizeY, float sizeZ)
        {
            Id = id;
            DisplayName = displayName;
            Value = value;
            WeightKg = weightKg;
            Shape = shape;
            SizeX = sizeX;
            SizeY = sizeY;
            SizeZ = sizeZ;
        }

        public bool IsHeavy => CarryRules.IsHeavy(WeightKg);
    }

    /// <summary>The loot that can be found in the house.</summary>
    public static class ItemCatalog
    {
        public static readonly IReadOnlyList<ItemDefinition> All = new[]
        {
            new ItemDefinition("candlestick", "Candlestick", 60, 2f, ItemShape.Box, 0.12f, 0.44f, 0.12f),
            new ItemDefinition("teapot", "Silver Teapot", 120, 3f, ItemShape.Box, 0.21f, 0.22f, 0.35f),
            new ItemDefinition("jewellery-box", "Jewellery Box", 250, 1.5f, ItemShape.Box, 0.3f, 0.16f, 0.22f),
            new ItemDefinition("clock", "Mantel Clock", 180, 6f, ItemShape.Box, 0.46f, 0.22f, 0.18f),
            new ItemDefinition("painting", "Oil Painting", 300, 8f, ItemShape.Box, 0.9f, 0.65f, 0.06f),
            new ItemDefinition("vase", "Antique Vase", 200, 5f, ItemShape.Capsule, 0.3f, 0.55f, 0.3f),
            new ItemDefinition("radio", "Old Radio", 150, 10f, ItemShape.Box, 0.55f, 0.36f, 0.16f),
            new ItemDefinition("gramophone", "Gramophone", 350, 18f, ItemShape.Box, 0.44f, 0.5f, 0.44f),
            new ItemDefinition("globe", "Brass Globe", 220, 12f, ItemShape.Sphere, 0.5f, 0.5f, 0.5f),
            new ItemDefinition("safe", "Small Safe", 500, 30f, ItemShape.Box, 0.55f, 0.55f, 0.55f),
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
