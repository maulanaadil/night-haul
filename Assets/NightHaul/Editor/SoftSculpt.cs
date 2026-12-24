using System;
using System.Collections.Generic;
using UnityEngine;

namespace NightHaul.EditorTools
{
    /// <summary>
    /// Models soft, rounded bodies from blended ellipsoids and capsules, each tied to a bone, and turns
    /// the result into a skinned mesh (surface nets over a signed distance field).
    /// </summary>
    sealed class SoftSculpt
    {
        const float WeightFalloff = 0.035f;

        struct Blob
        {
            public int Bone;
            public Vector3 A, B;
            public Vector3 Radii;
            public float EndRadius;
            public bool IsCapsule;
            public float Blend;
        }

        readonly List<Blob> blobs = new List<Blob>();
        readonly int boneCount;

        /// <summary>Nothing goes below this height, which gives flat soles.</summary>
        public float Floor = float.MinValue;

        public SoftSculpt(int boneCount)
        {
            this.boneCount = boneCount;
        }

        public void Ellipsoid(int bone, Vector3 centre, Vector3 radii, float blend) =>
            blobs.Add(new Blob { Bone = bone, A = centre, Radii = radii, Blend = blend });

        public void Capsule(int bone, Vector3 a, Vector3 b, float startRadius, float endRadius, float blend) =>
            blobs.Add(new Blob { Bone = bone, A = a, B = b, Radii = Vector3.one * startRadius, EndRadius = endRadius, IsCapsule = true, Blend = blend });

        static float DistanceTo(in Blob blob, Vector3 p)
        {
            if (blob.IsCapsule)
            {
                var axis = blob.B - blob.A;
                float t = Mathf.Clamp01(Vector3.Dot(p - blob.A, axis) / axis.sqrMagnitude);
                return Vector3.Distance(p, blob.A + axis * t) - Mathf.Lerp(blob.Radii.x, blob.EndRadius, t);
            }
            var q = p - blob.A;
            var r = blob.Radii;
            float k0 = new Vector3(q.x / r.x, q.y / r.y, q.z / r.z).magnitude;
            float k1 = new Vector3(q.x / (r.x * r.x), q.y / (r.y * r.y), q.z / (r.z * r.z)).magnitude;
            return k1 < 1e-5f ? -Mathf.Min(r.x, r.y, r.z) : k0 * (k0 - 1f) / k1;
        }

        public float Distance(Vector3 p)
        {
            float d = float.MaxValue;
            foreach (var blob in blobs)
            {
                float e = DistanceTo(blob, p);
                if (d == float.MaxValue)
                {
                    d = e;
                    continue;
                }
                float h = Mathf.Max(blob.Blend - Mathf.Abs(d - e), 0f) / blob.Blend;
                d = Mathf.Min(d, e) - h * h * blob.Blend * 0.25f;
            }
            return Floor > float.MinValue ? Mathf.Max(d, Floor - p.y) : d;
        }

        public Vector3 Normal(Vector3 p)
        {
            const float e = 0.004f;
            return new Vector3(
                Distance(p + Vector3.right * e) - Distance(p - Vector3.right * e),
                Distance(p + Vector3.up * e) - Distance(p - Vector3.up * e),
                Distance(p + Vector3.forward * e) - Distance(p - Vector3.forward * e)).normalized;
        }

        /// <summary>Moves a nearby point onto the surface, then out by <paramref name="lift"/>.</summary>
        public Vector3 OnSurface(Vector3 p, float lift = 0f)
        {
            for (int i = 0; i < 12; i++)
            {
                p -= Normal(p) * (Distance(p) - lift);
            }
            return p;
        }

        public BoneWeight Weights(Vector3 p)
        {
            var nearest = new float[boneCount];
            Array.Fill(nearest, float.MaxValue);
            float min = float.MaxValue;
            foreach (var blob in blobs)
            {
                float d = DistanceTo(blob, p);
                nearest[blob.Bone] = Mathf.Min(nearest[blob.Bone], d);
                min = Mathf.Min(min, d);
            }
            var order = new int[boneCount];
            var weights = new float[boneCount];
            for (int i = 0; i < boneCount; i++)
            {
                order[i] = i;
                weights[i] = nearest[i] == float.MaxValue ? 0f : Mathf.Exp((min - nearest[i]) / WeightFalloff);
            }
            Array.Sort(order, (a, b) => weights[b].CompareTo(weights[a]));
            float W(int i) => i < boneCount ? weights[order[i]] : 0f;
            int B(int i) => i < boneCount ? order[i] : 0;
            float total = W(0) + W(1) + W(2) + W(3);
            return new BoneWeight
            {
                boneIndex0 = B(0), weight0 = W(0) / total, boneIndex1 = B(1), weight1 = W(1) / total,
                boneIndex2 = B(2), weight2 = W(2) / total, boneIndex3 = B(3), weight3 = W(3) / total,
            };
        }

        /// <summary>Adds the surface inside <paramref name="bounds"/> to a mesh as one material.</summary>
        public void AddTo(SkinnedMeshParts mesh, int material, Bounds bounds, float cell)
        {
            var size = Vector3Int.CeilToInt(bounds.size / cell) + Vector3Int.one * 2;
            var origin = bounds.min - Vector3.one * cell * 0.5f;
            var field = new float[size.x, size.y, size.z];
            var ids = new int[size.x, size.y, size.z];
            Vector3 Point(int x, int y, int z) => origin + new Vector3(x, y, z) * cell;
            for (int x = 0; x < size.x; x++)
            {
                for (int y = 0; y < size.y; y++)
                {
                    for (int z = 0; z < size.z; z++)
                    {
                        field[x, y, z] = Distance(Point(x, y, z));
                        ids[x, y, z] = -1;
                    }
                }
            }

            for (int x = 0; x < size.x - 1; x++)
            {
                for (int y = 0; y < size.y - 1; y++)
                {
                    for (int z = 0; z < size.z - 1; z++)
                    {
                        if (TryCrossing(field, x, y, z, out var offset))
                        {
                            var p = origin + (new Vector3(x, y, z) + offset) * cell;
                            for (int i = 0; i < 3; i++)
                            {
                                p -= Normal(p) * Distance(p);
                            }
                            ids[x, y, z] = mesh.AddVertex(p, Normal(p), new Vector2(p.x + p.z, p.y), Weights(p));
                        }
                    }
                }
            }

            void Quad(int a, int b, int c, int d, bool flip)
            {
                if (a >= 0 && b >= 0 && c >= 0 && d >= 0)
                {
                    mesh.AddQuad(material, a, flip ? d : b, c, flip ? b : d);
                }
            }

            for (int x = 1; x < size.x - 1; x++)
            {
                for (int y = 1; y < size.y - 1; y++)
                {
                    for (int z = 1; z < size.z - 1; z++)
                    {
                        bool inside = field[x, y, z] < 0f;
                        if (inside != field[x + 1, y, z] < 0f)
                        {
                            Quad(ids[x, y - 1, z - 1], ids[x, y, z - 1], ids[x, y, z], ids[x, y - 1, z], !inside);
                        }
                        if (inside != field[x, y + 1, z] < 0f)
                        {
                            Quad(ids[x - 1, y, z - 1], ids[x - 1, y, z], ids[x, y, z], ids[x, y, z - 1], !inside);
                        }
                        if (inside != field[x, y, z + 1] < 0f)
                        {
                            Quad(ids[x - 1, y - 1, z], ids[x, y - 1, z], ids[x, y, z], ids[x - 1, y, z], !inside);
                        }
                    }
                }
            }
        }

        static bool TryCrossing(float[,,] field, int x, int y, int z, out Vector3 offset)
        {
            var sum = Vector3.zero;
            int count = 0;
            for (int axis = 0; axis < 3; axis++)
            {
                for (int corner = 0; corner < 4; corner++)
                {
                    var a = Vector3Int.zero;
                    a[(axis + 1) % 3] = corner & 1;
                    a[(axis + 2) % 3] = corner >> 1;
                    var b = a;
                    b[axis] = 1;
                    float da = field[x + a.x, y + a.y, z + a.z];
                    float db = field[x + b.x, y + b.y, z + b.z];
                    if (da < 0f != db < 0f)
                    {
                        sum += Vector3.Lerp(a, b, da / (da - db));
                        count++;
                    }
                }
            }
            offset = count > 0 ? sum / count : Vector3.zero;
            return count > 0;
        }
    }
}
