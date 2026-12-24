using System.Collections.Generic;

namespace NightHaul.Core
{
    /// <summary>A body colour a player can pick.</summary>
    public readonly struct PlayerColor
    {
        public readonly string Name;
        public readonly byte R, G, B;

        public PlayerColor(string name, uint rgb)
        {
            Name = name;
            R = (byte)(rgb >> 16);
            G = (byte)(rgb >> 8);
            B = (byte)rgb;
        }
    }

    /// <summary>Who wears which colour. No two players ever share one.</summary>
    public sealed class PlayerColors
    {
        public static readonly IReadOnlyList<PlayerColor> Palette = new[]
        {
            new PlayerColor("Bubblegum", 0xF0509A), new PlayerColor("Cherry", 0xD8232F), new PlayerColor("Tangerine", 0xF47A1C),
            new PlayerColor("Banana", 0xF2C71F), new PlayerColor("Lime", 0x86C92B), new PlayerColor("Forest", 0x1F8A4C),
            new PlayerColor("Lagoon", 0x17B3A6), new PlayerColor("Sky", 0x3AA0F0), new PlayerColor("Cobalt", 0x2B4FD6),
            new PlayerColor("Grape", 0x8A3FD1), new PlayerColor("Marshmallow", 0xE9E4DA), new PlayerColor("Charcoal", 0x3A3D45),
        };

        readonly Dictionary<int, int> colorByPlayer = new Dictionary<int, int>();

        /// <summary>The palette index a player wears, or -1 if they haven't joined.</summary>
        public int Of(int playerId) => colorByPlayer.TryGetValue(playerId, out int color) ? color : -1;

        /// <summary>Gives a new player the colour they want, or the next free one.</summary>
        public int Join(int playerId, int wanted)
        {
            int start = IsInPalette(wanted) ? wanted : 0;
            for (int i = 0; i < Palette.Count; i++)
            {
                int color = (start + i) % Palette.Count;
                if (WearerOf(color) < 0)
                {
                    colorByPlayer[playerId] = color;
                    return color;
                }
            }
            throw new System.InvalidOperationException("More players than colours.");
        }

        /// <summary>
        /// Changes a player's colour. Whoever wore it gets the old one in return, so colours stay unique.
        /// </summary>
        public bool Change(int playerId, int color)
        {
            int current = Of(playerId);
            if (current < 0 || !IsInPalette(color) || color == current)
            {
                return false;
            }
            int wearer = WearerOf(color);
            if (wearer >= 0)
            {
                colorByPlayer[wearer] = current;
            }
            colorByPlayer[playerId] = color;
            return true;
        }

        static bool IsInPalette(int color) => color >= 0 && color < Palette.Count;

        int WearerOf(int color)
        {
            foreach (var pair in colorByPlayer)
            {
                if (pair.Value == color)
                {
                    return pair.Key;
                }
            }
            return -1;
        }
    }
}
