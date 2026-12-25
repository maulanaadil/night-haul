using System;
using System.Collections.Generic;
using System.Linq;
using NightHaul.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace NightHaul.EditorTools
{
    /// <summary>
    /// Builds the kuntilanak. The head and hands come from a Microsoft Rocketbox woman, repainted;
    /// the torn white gown and the waist-length hair are modelled here and share her skeleton.
    /// </summary>
    static class GhostFigureBuilder
    {
        public const string SourceModel = ArtImporter.ThirdParty + "Rocketbox/Woman.fbx";
        const string MeshPath = "Assets/NightHaul/Art/Generated/Ghost.asset";
        const string PrefabPath = "Assets/NightHaul/Art/Generated/Ghost.prefab";
        const float Scale = 1.07f;

        const int HeadPart = 0, HandPart = 1, GownPart = 2, HairPart = 3;
        const int GownColumns = 60;

        /// <summary>Half width, half depth and depth offset of the body at one height.</summary>
        struct Slice
        {
            public float Width, Depth, Z;
        }

        sealed class Body
        {
            public Transform Root;
            public List<Transform> Bones;
            public Vector3[] Vertices;
            public BoneWeight[] Weights;
            public int[] HeadTriangles;

            public int Bone(string name) => Bones.FindIndex(b => b.name == name);
            public Vector3 At(string name) => Bones[Bone(name)].position;
        }

        public static GameObject Build(HousePalette p)
        {
            var figure = (GameObject)UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(SourceModel));
            figure.name = "Figure";
            figure.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var parts = new SkinnedMeshParts(4);
            var body = ReadBody(figure, parts);
            AddBone(body, "Skirt Top", "Bip01 Pelvis", new Vector3(0f, body.At("Bip01 Pelvis").y - 0.12f, 0f));
            AddBone(body, "Skirt Hem", "Skirt Top", new Vector3(0f, 0.5f, 0f));
            AddBone(body, "Hair Tips", "Bip01 Spine2", body.At("Bip01 Spine2") + Vector3.up * 0.05f);

            var slices = Measure(body);
            AddGown(parts, body, slices);
            AddSleeve(parts, body, "L");
            AddSleeve(parts, body, "R");
            AddHair(parts, body, slices);

            var mesh = parts.Build("Ghost", body.Bones.Select(b => b.worldToLocalMatrix).ToArray());
            AssetDatabase.DeleteAsset(MeshPath);
            AssetDatabase.CreateAsset(mesh, MeshPath);
            var renderer = new GameObject("Body").AddComponent<SkinnedMeshRenderer>();
            renderer.transform.SetParent(figure.transform, false);
            renderer.sharedMesh = mesh;
            renderer.bones = body.Bones.ToArray();
            renderer.rootBone = body.Bones[body.Bone("Bip01 Pelvis")];
            renderer.localBounds = new Bounds(Vector3.zero, Vector3.one * 3.2f);
            renderer.sharedMaterials = p.GhostLooks[0].Materials;

            var prefab = SavePrefab(figure, body, renderer, p);
            Debug.Log($"[NightHaul] Ghost figure: {mesh.triangles.Length / 3} triangles");
            return prefab;
        }

        static GameObject SavePrefab(GameObject figure, Body body, SkinnedMeshRenderer skin, HousePalette p)
        {
            Transform B(string name) => body.Bones[body.Bone(name)];
            UnityEngine.Object.DestroyImmediate(figure.GetComponent<Animator>());
            var pose = figure.AddComponent<GhostFigure>();
            pose.Configure(B("Bip01 Spine1"), B("Bip01 Neck"), B("Bip01 Head"), B("Bip01 MJaw"), B("Hair Tips"), B("Skirt Top"), B("Skirt Hem"), new[]
            {
                B("Bip01 L UpperArm"), B("Bip01 L Forearm"), B("Bip01 L Hand"), B("Bip01 R UpperArm"), B("Bip01 R Forearm"), B("Bip01 R Hand"),
            });

            // Unnaturally long hands.
            B("Bip01 L Hand").localScale = B("Bip01 R Hand").localScale = Vector3.one * 1.16f;

            var root = new GameObject("Ghost");
            root.AddComponent<NavMeshAgent>();
            figure.transform.SetParent(root.transform, false);
            figure.transform.localScale = Vector3.one * Scale;
            var glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(root.transform, false);
            glow.transform.localPosition = new Vector3(0f, 1.35f, 0.75f);
            glow.type = LightType.Point;
            glow.range = 4.5f;
            glow.shadows = LightShadows.None;
            var voice = root.AddComponent<GhostVoice>();
            voice.Configure(p.GhostGasp);
            root.AddComponent<GhostAgent>().Configure(pose, glow, skin, voice, p.GhostLooks);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        // ---------- the parts of the source model that stay ----------

        static Body ReadBody(GameObject figure, SkinnedMeshParts parts)
        {
            var body = new Body { Root = figure.transform, Bones = new List<Transform>() };
            var vertices = new List<Vector3>();
            var weights = new List<BoneWeight>();
            foreach (var source in figure.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh = source.sharedMesh;
                var map = source.bones.Select(b => IndexOf(body.Bones, b)).ToArray();
                var toRoot = source.bones[0].localToWorldMatrix * mesh.bindposes[0];
                var points = mesh.vertices.Select(v => toRoot.MultiplyPoint3x4(v)).ToArray();
                var normals = mesh.normals.Select(n => toRoot.MultiplyVector(n).normalized).ToArray();
                var uvs = mesh.uv;
                var bound = mesh.boneWeights.Select(w => Remap(w, map)).ToArray();
                vertices.AddRange(points);
                weights.AddRange(bound);
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    string material = source.sharedMaterials[s].name;
                    var triangles = mesh.GetTriangles(s);
                    if (material.EndsWith("head"))
                    {
                        Copy(parts, HeadPart, triangles, points, normals, uvs, bound);
                    }
                    else if (material.EndsWith("body"))
                    {
                        bool IsHand(int v) => IsHandBone(body.Bones[bound[v].boneIndex0].name);
                        Copy(parts, HandPart, Triangles(triangles).Where(t => t.All(IsHand)).SelectMany(t => t).ToArray(), points, normals, uvs, bound);
                    }
                }
                UnityEngine.Object.DestroyImmediate(source.gameObject);
            }
            body.Vertices = vertices.ToArray();
            body.Weights = weights.ToArray();
            return body;
        }

        static bool IsHandBone(string bone) => bone.Contains("Hand") || bone.Contains("Finger") || bone.Contains("Forearm");

        static IEnumerable<int[]> Triangles(int[] indices)
        {
            for (int i = 0; i < indices.Length; i += 3)
            {
                yield return new[] { indices[i], indices[i + 1], indices[i + 2] };
            }
        }

        static int IndexOf(List<Transform> bones, Transform bone)
        {
            int index = bones.IndexOf(bone);
            if (index < 0)
            {
                bones.Add(bone);
                index = bones.Count - 1;
            }
            return index;
        }

        static BoneWeight Remap(BoneWeight w, int[] map)
        {
            w.boneIndex0 = map[w.boneIndex0];
            w.boneIndex1 = map[w.boneIndex1];
            w.boneIndex2 = map[w.boneIndex2];
            w.boneIndex3 = map[w.boneIndex3];
            return w;
        }

        static void Copy(SkinnedMeshParts parts, int material, int[] triangles, Vector3[] points, Vector3[] normals, Vector2[] uvs, BoneWeight[] weights)
        {
            var ids = new Dictionary<int, int>();
            int Id(int v)
            {
                if (!ids.TryGetValue(v, out int id))
                {
                    id = ids[v] = parts.AddVertex(points[v], normals[v], uvs[v], weights[v]);
                }
                return id;
            }
            foreach (var t in Triangles(triangles))
            {
                parts.AddTriangle(material, Id(t[0]), Id(t[1]), Id(t[2]));
            }
        }

        static void AddBone(Body body, string name, string parent, Vector3 position)
        {
            var bone = new GameObject(name).transform;
            bone.SetParent(body.Bones[body.Bone(parent)], false);
            bone.SetPositionAndRotation(position, Quaternion.identity);
            body.Bones.Add(bone);
        }

        // ---------- gown ----------

        const int SliceCount = 90;
        const float SliceHeight = 0.02f;

        /// <summary>Reads the body's outline, without the arms, so cloth and hair can follow it.</summary>
        static Slice[] Measure(Body body)
        {
            var min = new Vector3[SliceCount];
            var max = new Vector3[SliceCount];
            for (int i = 0; i < SliceCount; i++)
            {
                min[i] = Vector3.one * float.MaxValue;
                max[i] = Vector3.one * float.MinValue;
            }
            for (int v = 0; v < body.Vertices.Length; v++)
            {
                string bone = body.Bones[body.Weights[v].boneIndex0].name;
                if (bone.Contains("Arm") || IsHandBone(bone) || bone.Contains("arm"))
                {
                    continue;
                }
                int slice = Mathf.Clamp((int)(body.Vertices[v].y / SliceHeight), 0, SliceCount - 1);
                for (int near = Mathf.Max(slice - 1, 0); near <= Mathf.Min(slice + 1, SliceCount - 1); near++)
                {
                    min[near] = Vector3.Min(min[near], body.Vertices[v]);
                    max[near] = Vector3.Max(max[near], body.Vertices[v]);
                }
            }
            return min.Zip(max, (lo, hi) => lo.x > hi.x ? default : new Slice { Width = Mathf.Max(-lo.x, hi.x), Depth = (hi.z - lo.z) * 0.5f, Z = (hi.z + lo.z) * 0.5f }).ToArray();
        }

        static Slice SliceAt(Slice[] slices, float height)
        {
            float at = Mathf.Clamp(height / SliceHeight - 0.5f, 0f, SliceCount - 1.001f);
            var a = slices[(int)at];
            var b = slices[(int)at + 1];
            float t = at - (int)at;
            return new Slice { Width = Mathf.Lerp(a.Width, b.Width, t), Depth = Mathf.Lerp(a.Depth, b.Depth, t), Z = Mathf.Lerp(a.Z, b.Z, t) };
        }

        static void AddGown(SkinnedMeshParts parts, Body body, Slice[] slices)
        {
            const int rows = 34;
            float neck = body.At("Bip01 Neck").y - 0.015f;
            float waist = body.At("Bip01 Spine1").y - 0.02f;
            float shoulder = Mathf.Abs(body.At("Bip01 L UpperArm").x);
            var hips = SliceAt(slices, body.At("Bip01 Pelvis").y);
            var chest = SliceAt(slices, body.At("Bip01 Spine2").y + 0.06f);
            AddSheet(parts, rows, GownColumns, (row, u) =>
            {
                float v = 1f - row / (rows - 1f);
                float y = Mathf.Lerp(-0.1f, neck, v);
                float angle = (u - 0.5f) * Mathf.PI * 2f;
                float width, depth, z, fold;
                if (y > waist)
                {
                    float up = Mathf.InverseLerp(waist, neck, y);
                    var slice = SliceAt(slices, Mathf.Min(y, neck - 0.1f));
                    float collar = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.78f, 1f, up));
                    width = Mathf.Lerp(Mathf.Min(slice.Width, shoulder) + 0.022f, 0.085f, collar);
                    depth = Mathf.Lerp(Mathf.Max(slice.Depth, chest.Depth * 0.86f) + 0.02f, 0.085f, collar);
                    z = Mathf.Lerp(slice.Z, body.At("Bip01 Neck").z + 0.012f, collar);
                    fold = Mathf.Lerp(0.007f, 0.003f, collar);
                }
                else
                {
                    float down = Mathf.InverseLerp(waist, -0.1f, y);
                    var slice = SliceAt(slices, waist);
                    float flare = Mathf.Pow(down, 0.8f);
                    float cover = Mathf.Sin(Mathf.Clamp01(down * 3.4f) * Mathf.PI * 0.5f);
                    width = Mathf.Lerp(slice.Width + 0.022f, hips.Width + 0.035f, cover) + flare * 0.13f;
                    depth = Mathf.Lerp(slice.Depth + 0.02f, hips.Depth + 0.045f, cover) + flare * 0.16f;
                    z = Mathf.Lerp(slice.Z, hips.Z - 0.03f, cover) - flare * 0.05f;
                    fold = Mathf.Lerp(0.01f, 0.05f, flare);
                }
                float ripple = Mathf.Sin(angle * 13f + Mathf.Sin(angle * 3f) * 1.4f + y * 1.3f) * 0.6f + Mathf.Sin(angle * 7f - y * 2.1f + 1f) * 0.4f;
                var point = new Vector3(Mathf.Sin(angle) * (width + ripple * fold), y, z + Mathf.Cos(angle) * (depth + ripple * fold));
                return (point, new Vector2(u, Mathf.InverseLerp(-0.1f, neck, y)), GownWeight(body, y));
            });
        }

        static BoneWeight GownWeight(Body body, float y)
        {
            var chain = new[] { "Skirt Hem", "Skirt Top", "Bip01 Pelvis", "Bip01 Spine1", "Bip01 Spine2" };
            var heights = new[] { 0.3f, 0.72f, body.At("Bip01 Pelvis").y, body.At("Bip01 Spine1").y, body.At("Bip01 Spine2").y };
            for (int i = 0; i < chain.Length - 1; i++)
            {
                if (y < heights[i + 1])
                {
                    return SkinnedMeshParts.Between(body.Bone(chain[i]), body.Bone(chain[i + 1]), Mathf.InverseLerp(heights[i], heights[i + 1], y));
                }
            }
            return SkinnedMeshParts.Rigid(body.Bone(chain[chain.Length - 1]));
        }

        static void AddSleeve(SkinnedMeshParts parts, Body body, string side)
        {
            const int rows = 20;
            var shoulder = body.At($"Bip01 {side} UpperArm");
            var elbow = body.At($"Bip01 {side} Forearm");
            var wrist = body.At($"Bip01 {side} Hand");
            var inside = Vector3.Lerp(shoulder, body.At($"Bip01 {side} Clavicle"), 0.55f);
            var cuff = wrist + (wrist - elbow).normalized * 0.012f;
            int upper = body.Bone($"Bip01 {side} UpperArm");
            int lower = body.Bone($"Bip01 {side} Forearm");
            int chest = body.Bone("Bip01 Spine2");
            float seed = side == "L" ? 0.4f : 2.9f;
            // Distance along the arm from 0 at the shoulder seam to 1 at the cuff, then the sleeve's radius there.
            var shape = new AnimationCurve(new Keyframe(0f, 0.03f), new Keyframe(0.12f, 0.084f), new Keyframe(0.24f, 0.096f), new Keyframe(0.42f, 0.064f),
                new Keyframe(0.6f, 0.066f), new Keyframe(0.84f, 0.058f), new Keyframe(0.9f, 0.066f), new Keyframe(1f, 0.115f));
            float total = Vector3.Distance(inside, shoulder) + Vector3.Distance(shoulder, elbow) + Vector3.Distance(elbow, cuff);
            float bend = 1f - Vector3.Distance(elbow, cuff) / total;
            AddSheet(parts, rows, 24, (row, u) =>
            {
                float t = row / (rows - 1f);
                float angle = u * Mathf.PI * 2f;
                var centre = t < bend ? Vector3.Lerp(inside, elbow, t / bend) : Vector3.Lerp(elbow, cuff, (t - bend) / (1f - bend));
                var axis = Vector3.Slerp((elbow - shoulder).normalized, (wrist - elbow).normalized, Mathf.InverseLerp(bend - 0.1f, bend + 0.1f, t));
                var right = Vector3.Cross(axis, Vector3.forward).normalized;
                var up = Vector3.Cross(right, axis);
                float radius = shape.Evaluate(t);
                float puckers = Mathf.InverseLerp(0.5f, 0.15f, t) + Mathf.InverseLerp(0.84f, 1f, t) * 1.6f;
                radius *= 1f + (0.02f + 0.07f * puckers) * Mathf.Sin(angle * 9f + seed + t * 2f) + 0.03f * Mathf.Sin(angle * 4f + t * 17f + seed);
                var weight = t < bend * 0.24f
                    ? SkinnedMeshParts.Between(chest, upper, Mathf.InverseLerp(0f, bend * 0.24f, t) * 0.5f + 0.5f)
                    : SkinnedMeshParts.Between(upper, lower, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(bend - 0.09f, bend + 0.09f, t)));
                var point = centre + (right * Mathf.Sin(angle) + up * Mathf.Cos(angle)) * radius;
                return (point, new Vector2(u * 0.4f + (side == "L" ? 0.05f : 0.6f), (1f - t) * 0.5f), weight);
            });
        }

        /// <summary>A closed tube of cloth. Row 0 is the top; u runs around it from 0 to 1.</summary>
        static void AddSheet(SkinnedMeshParts parts, int rows, int columns, Func<int, float, (Vector3 Point, Vector2 Uv, BoneWeight Weight)> shape)
        {
            var points = new Vector3[rows, columns + 1];
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c <= columns; c++)
                {
                    points[r, c] = shape(r, c / (float)columns).Point;
                }
            }
            int first = -1;
            for (int r = 0; r < rows; r++)
            {
                var centre = Vector3.zero;
                for (int c = 0; c < columns; c++)
                {
                    centre += points[r, c] / columns;
                }
                for (int c = 0; c <= columns; c++)
                {
                    var along = points[Mathf.Min(r + 1, rows - 1), c] - points[Mathf.Max(r - 1, 0), c];
                    var around = points[r, (c + 1) % columns] - points[r, (c - 1 + columns) % columns];
                    var normal = Vector3.Cross(around, along).normalized;
                    if (Vector3.Dot(normal, points[r, c] - centre) < 0f)
                    {
                        normal = -normal;
                    }
                    var (point, uv, weight) = shape(r, c / (float)columns);
                    int id = parts.AddVertex(point, normal, uv, weight);
                    first = first < 0 ? id : first;
                }
            }
            for (int r = 0; r < rows - 1; r++)
            {
                for (int c = 0; c < columns; c++)
                {
                    int a = first + r * (columns + 1) + c;
                    int below = a + columns + 1;
                    parts.AddQuad(GownPart, a, a + 1, below + 1, below);
                }
            }
        }

        // ---------- hair ----------

        static void AddHair(SkinnedMeshParts parts, Body body, Slice[] slices)
        {
            var skull = Skull(body);
            var random = new System.Random(13);
            float Next(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
            for (int layer = 0; layer < 3; layer++)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    const int strands = 19;
                    for (int i = 0; i < strands; i++)
                    {
                        // From the hairline (0) over the crown to the nape (1).
                        float back = Mathf.Clamp01((i + Next(-0.4f, 0.4f)) / (strands - 1f));
                        AddStrand(parts, body, slices, skull, side, back, layer, Next(0.86f, 1.06f), Next(0.055f, 0.08f), random.Next(GhostPainter.HairVariants), Next(0f, 6f));
                    }
                }
            }
            // A few thin locks fall across the face.
            foreach (var (side, azimuth) in new[] { (-1, 13f), (1, 21f), (-1, 27f), (1, 31f) })
            {
                AddStrand(parts, body, slices, skull, side, 0f, 3, Next(0.95f, 1.1f), 0.026f, random.Next(GhostPainter.HairVariants), Next(0f, 6f), azimuth);
            }
        }

        static Bounds Skull(Body body)
        {
            int head = body.Bone("Bip01 Head");
            var joint = body.Bones[head].position;
            var bounds = new Bounds(joint + Vector3.up * 0.1f, Vector3.zero);
            for (int v = 0; v < body.Vertices.Length; v++)
            {
                if (body.Weights[v].boneIndex0 == head && body.Vertices[v].y > joint.y + 0.06f)
                {
                    bounds.Encapsulate(body.Vertices[v]);
                }
            }
            Debug.Log($"[NightHaul] Skull {bounds.center:F3} {bounds.size:F3}, neck {body.At("Bip01 Neck"):F3}, pelvis {body.At("Bip01 Pelvis"):F3}, jaw parent {body.Bones[body.Bone("Bip01 MJaw")].parent.name}, lip parent {body.Bones[body.Bone("Bip01 MBottomLip")].parent.name}");
            return bounds;
        }

        static void AddStrand(SkinnedMeshParts parts, Body body, Slice[] slices, Bounds skull, int side, float back, int layer, float length,
            float width, int variant, float phase, float azimuth = -1f)
        {
            const int rows = 17;
            const int skullRows = 6;
            float lift = 0.006f + layer * 0.006f;
            var radii = skull.extents + Vector3.one * (lift + 0.002f);
            float crown = Mathf.Lerp(52f, -62f, back) * Mathf.Deg2Rad;
            var part = new Vector3(side * -0.03f, Mathf.Cos(crown), Mathf.Sin(crown)).normalized;
            float fall = azimuth >= 0f ? azimuth : Mathf.Lerp(43f, 176f, Mathf.Pow(back, 0.9f));
            // Below the neck, hair lies in front of or behind the shoulder, never on top of it.
            float settled = azimuth >= 0f ? Mathf.Max(azimuth, 24f) : fall < 92f ? Mathf.Lerp(24f, 50f, Mathf.InverseLerp(43f, 92f, fall)) : Mathf.Lerp(132f, 178f, Mathf.InverseLerp(92f, 176f, fall));
            float equator = skull.center.y - skull.extents.y * 0.1f;
            float neck = body.At("Bip01 Neck").y;
            float tip = Mathf.Lerp(equator, body.At("Bip01 Pelvis").y - 0.02f, length);
            int previous = -1;
            for (int r = 0; r < rows; r++)
            {
                Vector3 point;
                float angle;
                float v = 1f - r / (rows - 1f);
                if (r < skullRows)
                {
                    float t = r / (float)skullRows;
                    angle = fall * Mathf.Deg2Rad;
                    var direction = Vector3.Slerp(part, new Vector3(Mathf.Sin(angle) * side, -0.1f, Mathf.Cos(angle)).normalized, Mathf.Pow(t, 0.85f));
                    point = skull.center + Vector3.Scale(direction, radii);
                }
                else
                {
                    float t = (r - skullRows) / (rows - 1f - skullRows);
                    float y = Mathf.Lerp(equator, tip, t);
                    float turn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(equator - 0.13f, neck - 0.08f, y));
                    angle = Mathf.Lerp(fall, settled, turn) * Mathf.Deg2Rad;
                    var slice = SliceAt(slices, y);
                    float chest = Mathf.InverseLerp(neck + 0.05f, neck - 0.1f, y);
                    float w = Mathf.Lerp(radii.x, Mathf.Max(slice.Width * 0.8f, 0.13f) + 0.045f + lift, chest);
                    float d = Mathf.Lerp(radii.z, Mathf.Max(slice.Depth, 0.11f) + 0.045f + lift, chest);
                    float z = Mathf.Lerp(skull.center.z, slice.Z, chest);
                    float wave = Mathf.Sin(t * 7f + phase) * 0.012f * t;
                    point = new Vector3(Mathf.Sin(angle) * side * w + wave, y, z + Mathf.Cos(angle) * d + wave * 0.5f);
                }
                var outward = new Vector3(Mathf.Sin(angle) * side, r < 3 ? 0.8f : 0.1f, Mathf.Cos(angle)).normalized;
                var across = new Vector3(Mathf.Cos(angle), 0f, -Mathf.Sin(angle) * side).normalized;
                if (r < skullRows)
                {
                    // On the crown, cards lie side by side from front to back.
                    across = Vector3.Slerp(Vector3.Cross(Vector3.up, new Vector3(side, 0f, 0f)) * -side, across, r / (float)skullRows).normalized;
                    outward = (point - skull.center).normalized;
                }
                var weight = HairWeight(body, point.y, neck);
                float half = width * 0.5f * Mathf.Lerp(0.85f, 1.05f, Mathf.Sin(v * Mathf.PI));
                float u = variant / (float)GhostPainter.HairVariants;
                var from = point - across * half;
                var to = point + across * half;
                if (r < skullRows)
                {
                    // Wrap the card's edges round the skull, tucking the roots in.
                    var tucked = radii - Vector3.one * (r == 0 ? 0.008f : 0f);
                    from = OnEllipsoid(from, skull.center, tucked);
                    to = OnEllipsoid(to, skull.center, tucked);
                }
                int left = parts.AddVertex(from, (outward - across * 0.35f).normalized, new Vector2(u + 0.004f, v * 0.99f), weight);
                parts.AddVertex(to, (outward + across * 0.35f).normalized, new Vector2(u + 0.246f, v * 0.99f), weight);
                if (previous >= 0)
                {
                    parts.AddQuad(HairPart, previous, previous + 1, left + 1, left);
                }
                previous = left;
            }
        }

        static Vector3 OnEllipsoid(Vector3 p, Vector3 centre, Vector3 radii)
        {
            var q = p - centre;
            return centre + q / new Vector3(q.x / radii.x, q.y / radii.y, q.z / radii.z).magnitude;
        }

        static BoneWeight HairWeight(Body body, float y, float neck)
        {
            int head = body.Bone("Bip01 Head");
            int chest = body.Bone("Bip01 Spine2");
            return y > neck - 0.02f
                ? SkinnedMeshParts.Between(chest, head, Mathf.InverseLerp(neck - 0.02f, neck + 0.09f, y))
                : SkinnedMeshParts.Between(chest, body.Bone("Hair Tips"), Mathf.InverseLerp(neck - 0.1f, neck - 0.4f, y));
        }
    }
}
