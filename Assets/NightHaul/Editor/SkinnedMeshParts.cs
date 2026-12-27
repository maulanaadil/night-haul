using System.Collections.Generic;
using UnityEngine;

namespace NightHaul.EditorTools
{
    /// <summary>Collects vertices, bone weights and one triangle list per material, then builds a mesh.</summary>
    sealed class SkinnedMeshParts
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<BoneWeight> weights = new List<BoneWeight>();
        readonly List<List<int>> triangles = new List<List<int>>();

        public SkinnedMeshParts(int materials)
        {
            for (int i = 0; i < materials; i++)
            {
                triangles.Add(new List<int>());
            }
        }

        public static BoneWeight Rigid(int bone) => new BoneWeight { boneIndex0 = bone, weight0 = 1f };

        public static BoneWeight Between(int from, int to, float t) =>
            new BoneWeight { boneIndex0 = from, weight0 = 1f - t, boneIndex1 = to, weight1 = t };

        public int AddVertex(Vector3 position, Vector3 normal, Vector2 uv, BoneWeight weight)
        {
            vertices.Add(position);
            normals.Add(normal);
            uvs.Add(uv);
            weights.Add(weight);
            return vertices.Count - 1;
        }

        /// <summary>Corners run clockwise seen from the front.</summary>
        public void AddQuad(int material, int a, int b, int c, int d)
        {
            triangles[material].AddRange(new[] { a, b, c, a, c, d });
        }

        public void AddTriangle(int material, int a, int b, int c)
        {
            triangles[material].AddRange(new[] { a, b, c });
        }

        /// <summary>Copies one of Unity's or our own meshes in, fixed to a bone.</summary>
        public void AddMesh(int material, Mesh mesh, Matrix4x4 place, int bone)
        {
            int start = vertices.Count;
            var sourceNormals = mesh.normals;
            var sourceUvs = mesh.uv;
            var normalMatrix = place.inverse.transpose;
            for (int i = 0; i < mesh.vertexCount; i++)
            {
                AddVertex(place.MultiplyPoint3x4(mesh.vertices[i]), normalMatrix.MultiplyVector(sourceNormals[i]).normalized, sourceUvs[i], Rigid(bone));
            }
            foreach (int index in mesh.triangles)
            {
                triangles[material].Add(start + index);
            }
        }

        public Mesh Build(string name, Matrix4x4[] bindPoses)
        {
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            if (bindPoses != null)
            {
                mesh.boneWeights = weights.ToArray();
                mesh.bindposes = bindPoses;
            }
            mesh.subMeshCount = triangles.Count;
            for (int i = 0; i < triangles.Count; i++)
            {
                mesh.SetTriangles(triangles[i], i);
            }
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }
    }
}
