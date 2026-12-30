using System.Linq;
using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>What a foot lands on.</summary>
    public enum Surface
    {
        Wood,
        Stairs,
        Hard,
        Garden,
    }

    /// <summary>The floor plan: three storeys, their rooms, and the strip the stairs run in. X and Z are the same on every storey.</summary>
    public static class HousePlan
    {
        public const int Basement = -1, Ground = 0, Upstairs = 1;

        /// <summary>From one floor to the next.</summary>
        public const float StoreyHeight = 3f;
        public const float WallHeight = 2.8f;

        public const float Left = -8f, Right = 8f, Back = 12f;

        /// <summary>Hall side of the stairs. Both flights rise towards the back between here and the wall at x = 2.</summary>
        public static readonly Rect Stairs = Rect.MinMaxRect(0.3f, 3.4f, 2f, 7.6f);

        /// <summary>The front doorway, in the middle of the wall at z = 0.</summary>
        public const float DoorwayHalfWidth = 0.8f;

        public static readonly Rect Porch = Rect.MinMaxRect(-2.7f, -2.2f, 2.7f, 0f);
        public const float PathHalfWidth = 0.9f;
        public const float DriveEdge = -6f;

        public readonly struct Room
        {
            public readonly string Name;
            public readonly int Level;
            public readonly Rect Floor;

            public Room(string name, int level, float x0, float z0, float x1, float z1)
            {
                Name = name;
                Level = level;
                Floor = Rect.MinMaxRect(x0, z0, x1, z1);
            }

            public float Y => HeightOf(Level);
        }

        public static readonly Room[] Rooms =
        {
            new Room("Living Room", Ground, -8f, 0f, -2f, 7f),
            new Room("Kitchen", Ground, -8f, 7f, -2f, 12f),
            new Room("Hallway", Ground, -2f, 0f, 2f, 12f),
            new Room("Dining Room", Ground, 2f, 0f, 8f, 7f),
            new Room("Laundry", Ground, 2f, 7f, 5.6f, 12f),
            new Room("Washroom", Ground, 5.6f, 7f, 8f, 12f),

            new Room("Master Bedroom", Upstairs, -8f, 0f, -2f, 6f),
            new Room("Dressing Room", Upstairs, -8f, 6f, -2f, 8f),
            new Room("Child's Room", Upstairs, -8f, 8f, -2f, 12f),
            new Room("Landing", Upstairs, -2f, 0f, 2f, 12f),
            new Room("Office", Upstairs, 2f, 0f, 8f, 7f),
            new Room("Bathroom", Upstairs, 2f, 7f, 5.6f, 12f),
            new Room("Linen Store", Upstairs, 5.6f, 7f, 8f, 12f),

            new Room("Cellar", Basement, -6f, 0f, 2f, 7.6f),
            new Room("Boiler Room", Basement, -6f, 7.6f, 2f, 12f),
            new Room("Long Room", Basement, 2f, 0f, 6.5f, 12f),
        };

        public static float HeightOf(int level) => level * StoreyHeight;

        public static string NameOf(int level) => level == Basement ? "Basement" : level == Ground ? "Ground" : "Upstairs";

        public static bool IsInside(Vector3 place) =>
            place.x > Left && place.x < Right && place.z > 0f && place.z < Back;

        /// <summary>The surface under someone's feet.</summary>
        public static Surface SurfaceAt(Vector3 feet)
        {
            const float StepsBegin = 0.2f;
            var at = new Vector2(feet.x, feet.z);
            if (!IsInside(feet))
            {
                bool porch = Porch.Contains(at);
                return porch ? Surface.Wood : Mathf.Abs(at.x) < PathHalfWidth || at.y < DriveEdge ? Surface.Hard : Surface.Garden;
            }
            int level = Mathf.RoundToInt(feet.y / StoreyHeight);
            if (Stairs.Contains(at) && Mathf.Abs(feet.y - HeightOf(level)) > StepsBegin)
            {
                return Surface.Stairs;
            }
            if (level == Basement)
            {
                return Surface.Hard;
            }
            string room = Rooms.FirstOrDefault(r => r.Level == level && r.Floor.Contains(at)).Name;
            return room is "Kitchen" or "Washroom" or "Bathroom" or "Laundry" ? Surface.Hard : Surface.Wood;
        }

        public static Room Find(string name) => Rooms.First(r => r.Name == name);
    }
}
