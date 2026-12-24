using UnityEngine;

namespace NightHaul.EditorTools
{
    /// <summary>Holds the generated meshes in one binary file, which keeps the scene file small.</summary>
    [PreferBinarySerialization]
    public sealed class MeshBundle : ScriptableObject
    {
    }
}
