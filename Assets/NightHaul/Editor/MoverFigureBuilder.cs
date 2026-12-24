using System.Linq;
using NightHaul.Game;
using UnityEditor;
using UnityEngine;

namespace NightHaul.EditorTools
{
    /// <summary>Sculpts the players' body: a chubby mascot with a head torch and a haul sack on its back.</summary>
    static class MoverFigureBuilder
    {
        const string MeshPath = "Assets/NightHaul/Art/Generated/Mover.asset";
        const string PrefabPath = "Assets/NightHaul/Art/Generated/Mover.prefab";
        const float Cell = 0.028f;

        const int Belly = 0, Head = 1, Eyes = 2, LeftArm = 3, LeftForearm = 4, RightArm = 5, RightForearm = 6, LeftLeg = 7, RightLeg = 8;
        const int Skin = 0, Brow = 1, Black = 2, Canvas = 3, Strap = 4, Lamp = 5;

        static readonly (string Name, int Parent, Vector3 Position)[] Bones =
        {
            ("Belly", -1, new Vector3(0f, 0.42f, 0f)),
            ("Head", Belly, new Vector3(0f, 0.98f, 0f)),
            ("Eyes", Head, new Vector3(0f, 1.235f, 0.3f)),
            ("Left Arm", Belly, new Vector3(-0.27f, 0.88f, 0f)),
            ("Left Forearm", LeftArm, new Vector3(-0.45f, 0.7f, 0.01f)),
            ("Right Arm", Belly, new Vector3(0.27f, 0.88f, 0f)),
            ("Right Forearm", RightArm, new Vector3(0.45f, 0.7f, 0.01f)),
            ("Left Leg", -1, new Vector3(-0.17f, 0.4f, 0f)),
            ("Right Leg", -1, new Vector3(0.17f, 0.4f, 0f)),
        };

        public static GameObject Build(HousePalette p)
        {
            var root = new GameObject("Mover");
            var bones = new Transform[Bones.Length];
            for (int i = 0; i < Bones.Length; i++)
            {
                bones[i] = new GameObject(Bones[i].Name).transform;
                bones[i].SetParent(Bones[i].Parent < 0 ? root.transform : bones[Bones[i].Parent], false);
                bones[i].position = Bones[i].Position;
            }

            var mesh = Sculpt().Build("Mover", bones.Select(b => b.worldToLocalMatrix).ToArray());
            AssetDatabase.DeleteAsset(MeshPath);
            AssetDatabase.CreateAsset(mesh, MeshPath);

            var body = new GameObject("Body").AddComponent<SkinnedMeshRenderer>();
            body.transform.SetParent(root.transform, false);
            body.sharedMesh = mesh;
            body.bones = bones;
            body.rootBone = bones[Belly];
            body.localBounds = new Bounds(new Vector3(0f, 0.45f, 0f), new Vector3(1.9f, 2f, 1.6f));
            body.sharedMaterials = new[] { p.Skin, p.SkinShade, p.Black, p.Canvas, p.Rubber, p.HeadTorch };
            root.AddComponent<MoverFigure>().Configure(body, bones);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log($"[NightHaul] Mover figure: {mesh.triangles.Length / 3} triangles");
            return prefab;
        }

        /// <summary>What the local player sees of itself: an open hand, a fist and an arm one metre long.</summary>
        public static void BuildHands(HousePalette p)
        {
            var hand = new SoftSculpt(1);
            hand.Ellipsoid(0, new Vector3(0f, 0f, 0.05f), new Vector3(0.045f, 0.08f, 0.085f), 0.04f);
            hand.Ellipsoid(0, Vector3.zero, new Vector3(0.052f, 0.056f, 0.06f), 0.05f);
            foreach (float y in new[] { -0.052f, 0f, 0.052f })
            {
                hand.Capsule(0, new Vector3(0f, y, 0.1f), new Vector3(-0.026f, y * 1.1f, 0.185f), 0.029f, 0.026f, 0.018f);
            }
            hand.Capsule(0, new Vector3(-0.015f, 0.06f, 0.03f), new Vector3(-0.045f, 0.115f, 0.085f), 0.029f, 0.026f, 0.025f);
            p.HandMesh = SaveSolid("Hand", hand, new Bounds(new Vector3(-0.01f, 0.01f, 0.07f), new Vector3(0.24f, 0.34f, 0.38f)));

            var fist = new SoftSculpt(1);
            fist.Ellipsoid(0, new Vector3(0.04f, 0f, -0.01f), new Vector3(0.048f, 0.064f, 0.078f), 0.04f);
            foreach (float z in new[] { -0.052f, 0f, 0.052f })
            {
                fist.Capsule(0, new Vector3(0.03f, 0.045f, z), new Vector3(-0.036f, 0.034f, z), 0.027f, 0.025f, 0.016f);
                fist.Capsule(0, new Vector3(-0.036f, 0.034f, z), new Vector3(-0.036f, -0.02f, z), 0.025f, 0.023f, 0.016f);
            }
            p.FistMesh = SaveSolid("Fist", fist, new Bounds(new Vector3(0.01f, 0f, 0f), new Vector3(0.26f, 0.24f, 0.26f)));

            var arm = new SoftSculpt(1);
            arm.Capsule(0, Vector3.back, Vector3.zero, 0.1f, 0.052f, 0.01f);
            p.ArmMesh = SaveSolid("Arm", arm, new Bounds(Vector3.back * 0.5f, new Vector3(0.24f, 0.24f, 1.24f)), 0.03f);
        }

        static Mesh SaveSolid(string name, SoftSculpt sculpt, Bounds bounds, float cell = 0.013f)
        {
            var parts = new SkinnedMeshParts(1);
            sculpt.AddTo(parts, 0, bounds, cell);
            string path = $"Assets/NightHaul/Art/Generated/{name}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(parts.Build(name, null), path);
            return AssetDatabase.LoadAssetAtPath<Mesh>(path);
        }

        static SkinnedMeshParts Sculpt()
        {
            var parts = new SkinnedMeshParts(6);
            var body = new SoftSculpt(Bones.Length) { Floor = 0f };
            body.Ellipsoid(Belly, new Vector3(0f, 0.6f, 0f), new Vector3(0.35f, 0.37f, 0.31f), 0.05f);
            body.Ellipsoid(Belly, new Vector3(0f, 0.85f, -0.01f), new Vector3(0.27f, 0.2f, 0.24f), 0.12f);
            body.Ellipsoid(Head, new Vector3(0f, 1.24f, 0.01f), new Vector3(0.33f, 0.37f, 0.31f), 0.07f);
            foreach (int side in new[] { -1, 1 })
            {
                Limbs(body, side);
            }
            body.AddTo(parts, Skin, new Bounds(new Vector3(0f, 0.82f, 0.02f), new Vector3(1.75f, 1.76f, 0.9f)), Cell);
            Face(parts, body);
            HeadTorch(parts, body);
            Sack(parts, body);
            return parts;
        }

        static void Limbs(SoftSculpt body, int side)
        {
            int arm = side < 0 ? LeftArm : RightArm;
            int forearm = side < 0 ? LeftForearm : RightForearm;
            int leg = side < 0 ? LeftLeg : RightLeg;
            Vector3 At(float x, float y, float z) => new Vector3(x * side, y, z);

            body.Capsule(arm, At(0.23f, 0.89f, 0f), At(0.45f, 0.7f, 0.01f), 0.125f, 0.108f, 0.1f);
            body.Capsule(forearm, At(0.45f, 0.7f, 0.01f), At(0.6f, 0.52f, 0.03f), 0.108f, 0.086f, 0.04f);
            body.Ellipsoid(forearm, At(0.645f, 0.465f, 0.035f), new Vector3(0.088f, 0.1f, 0.082f), 0.04f);
            foreach (float z in new[] { -0.03f, 0.035f, 0.1f })
            {
                body.Capsule(forearm, At(0.665f, 0.44f, z), At(0.735f, 0.355f, z * 1.15f), 0.041f, 0.039f, 0.022f);
            }
            body.Capsule(forearm, At(0.61f, 0.48f, 0.09f), At(0.6f, 0.42f, 0.155f), 0.041f, 0.039f, 0.025f);

            body.Capsule(leg, At(0.165f, 0.4f, 0f), At(0.185f, 0.14f, 0f), 0.15f, 0.125f, 0.06f);
            body.Ellipsoid(leg, At(0.195f, 0.06f, 0.055f), new Vector3(0.135f, 0.115f, 0.2f), 0.06f);
        }

        static void Face(SkinnedMeshParts parts, SoftSculpt body)
        {
            var sphere = Resources.GetBuiltinResource<Mesh>("New-Sphere.fbx");
            foreach (int side in new[] { -1, 1 })
            {
                var eye = body.OnSurface(new Vector3(0.112f * side, 1.235f, 0.3f));
                var facing = Quaternion.LookRotation(body.Normal(eye));
                parts.AddMesh(Black, sphere, Matrix4x4.TRS(eye, facing, new Vector3(0.082f, 0.138f, 0.04f)), Eyes);
                var glint = eye + facing * new Vector3(-0.014f, 0.034f, 0.0165f);
                parts.AddMesh(Lamp, sphere, Matrix4x4.TRS(glint, facing, new Vector3(0.018f, 0.024f, 0.008f)), Eyes);

                var brow = new[] { -0.052f, -0.025f, 0f, 0.025f, 0.05f }
                    .Select((x, i) => body.OnSurface(new Vector3((0.122f + x) * side, 1.375f + (i - 1.5f) * -0.006f - x * x * 6f, 0.28f), 0.004f)).ToArray();
                Tube(parts, Brow, body, brow, 0.018f);
            }
            var mouth = Enumerable.Range(-3, 7)
                .Select(i => body.OnSurface(new Vector3(i * 0.019f, 1.1f + i * i * 0.0011f, 0.3f), 0.001f)).ToArray();
            Tube(parts, Black, body, mouth, 0.0105f);
        }

        static void HeadTorch(SkinnedMeshParts parts, SoftSculpt body)
        {
            const int steps = 40;
            var band = Enumerable.Range(0, steps + 1).Select(i =>
            {
                float angle = i * Mathf.PI * 2f / steps;
                return body.OnSurface(new Vector3(Mathf.Sin(angle) * 0.25f, 1.475f - Mathf.Cos(angle) * 0.012f, Mathf.Cos(angle) * 0.24f), 0.001f);
            }).ToArray();
            Ribbon(parts, Strap, body, band, 0.045f, 0.012f);

            var front = band[0];
            var facing = Quaternion.LookRotation(Vector3.Lerp(body.Normal(front), Vector3.forward, 0.75f).normalized);
            var cylinder = Resources.GetBuiltinResource<Mesh>("New-Cylinder.fbx");
            var alongZ = facing * Quaternion.Euler(90f, 0f, 0f);
            parts.AddMesh(Strap, cylinder, Matrix4x4.TRS(front + facing * Vector3.forward * 0.018f, alongZ, new Vector3(0.1f, 0.03f, 0.1f)), Head);
            parts.AddMesh(Lamp, cylinder, Matrix4x4.TRS(front + facing * Vector3.forward * 0.047f, alongZ, new Vector3(0.076f, 0.004f, 0.076f)), Head);
        }

        static void Sack(SkinnedMeshParts parts, SoftSculpt body)
        {
            var sack = new SoftSculpt(Bones.Length);
            sack.Ellipsoid(Belly, new Vector3(0f, 0.66f, -0.33f), new Vector3(0.23f, 0.22f, 0.125f), 0.05f);
            sack.Ellipsoid(Belly, new Vector3(0f, 0.84f, -0.3f), new Vector3(0.17f, 0.12f, 0.1f), 0.08f);
            sack.Capsule(Belly, new Vector3(-0.2f, 0.965f, -0.28f), new Vector3(0.2f, 0.965f, -0.28f), 0.06f, 0.06f, 0.02f);
            sack.AddTo(parts, Canvas, new Bounds(new Vector3(0f, 0.74f, -0.32f), new Vector3(0.62f, 0.7f, 0.4f)), Cell);

            foreach (int side in new[] { -1, 1 })
            {
                var guide = new[]
                {
                    new Vector3(0.13f, 0.98f, -0.2f), new Vector3(0.2f, 0.98f, -0.08f), new Vector3(0.205f, 0.97f, 0.06f), new Vector3(0.185f, 0.89f, 0.2f),
                    new Vector3(0.2f, 0.78f, 0.26f), new Vector3(0.25f, 0.65f, 0.22f), new Vector3(0.33f, 0.56f, 0.08f), new Vector3(0.32f, 0.54f, -0.1f),
                    new Vector3(0.2f, 0.54f, -0.26f),
                };
                var path = Smooth(guide, 5).Select(g => body.OnSurface(new Vector3(g.x * side, g.y, g.z), 0.001f)).ToArray();
                Ribbon(parts, Strap, body, path, 0.05f, 0.012f);
            }
        }

        static Vector3[] Smooth(Vector3[] points, int steps)
        {
            var result = new System.Collections.Generic.List<Vector3>();
            for (int i = 0; i < points.Length - 1; i++)
            {
                var a = points[Mathf.Max(i - 1, 0)];
                var b = points[i];
                var c = points[i + 1];
                var d = points[Mathf.Min(i + 2, points.Length - 1)];
                for (int s = 0; s < steps; s++)
                {
                    float t = s / (float)steps;
                    result.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t));
                }
            }
            result.Add(points[points.Length - 1]);
            return result.ToArray();
        }

        /// <summary>A round bead along a path, closed at both ends.</summary>
        static void Tube(SkinnedMeshParts parts, int material, SoftSculpt body, Vector3[] path, float radius)
        {
            const int sides = 8;
            int previous = -1;
            for (int i = -2; i < path.Length + 2; i++)
            {
                int at = Mathf.Clamp(i, 0, path.Length - 1);
                var tangent = (path[Mathf.Min(at + 1, path.Length - 1)] - path[Mathf.Max(at - 1, 0)]).normalized;
                int beyond = i < 0 ? i : i >= path.Length ? i - path.Length + 1 : 0;
                float squeeze = Mathf.Abs(beyond) == 2 ? 0f : beyond != 0 ? 0.72f : 1f;
                var centre = path[at] + tangent * (Mathf.Sign(beyond) * (Mathf.Abs(beyond) == 2 ? 1f : beyond != 0 ? 0.68f : 0f) * radius);
                var up = body.Normal(path[at]);
                var side = Vector3.Cross(up, tangent).normalized;
                int start = -1;
                for (int s = 0; s < sides; s++)
                {
                    float angle = s * Mathf.PI * 2f / sides;
                    var around = side * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                    int id = parts.AddVertex(centre + around * radius * squeeze, (around * squeeze + tangent * beyond * 0.5f).normalized, Vector2.zero, body.Weights(path[at]));
                    start = s == 0 ? id : start;
                }
                if (previous >= 0)
                {
                    for (int s = 0; s < sides; s++)
                    {
                        int next = (s + 1) % sides;
                        parts.AddQuad(material, previous + s, previous + next, start + next, start + s);
                    }
                }
                previous = start;
            }
        }

        /// <summary>A flat strap that hugs the body.</summary>
        static void Ribbon(SkinnedMeshParts parts, int material, SoftSculpt body, Vector3[] path, float width, float thickness)
        {
            int previous = -1;
            for (int i = 0; i < path.Length; i++)
            {
                bool closed = Vector3.Distance(path[0], path[path.Length - 1]) < 0.001f;
                var before = path[i > 0 ? i - 1 : closed ? path.Length - 2 : 0];
                var after = path[i < path.Length - 1 ? i + 1 : closed ? 1 : i];
                var normal = body.Normal(path[i]);
                var side = Vector3.Cross(normal, (after - before).normalized).normalized;
                var weight = body.Weights(path[i]);
                var left = body.OnSurface(path[i] - side * width * 0.5f, -0.004f);
                var right = body.OnSurface(path[i] + side * width * 0.5f, -0.004f);
                var topLeft = body.OnSurface(path[i] - side * width * 0.42f, thickness);
                var topRight = body.OnSurface(path[i] + side * width * 0.42f, thickness);
                int start = parts.AddVertex(left, -side, Vector2.zero, weight);
                parts.AddVertex(topLeft, (normal - side * 0.6f).normalized, Vector2.zero, weight);
                parts.AddVertex(topRight, (normal + side * 0.6f).normalized, Vector2.zero, weight);
                parts.AddVertex(right, side, Vector2.zero, weight);
                for (int s = 0; previous >= 0 && s < 3; s++)
                {
                    parts.AddQuad(material, previous + s, start + s, start + s + 1, previous + s + 1);
                }
                previous = start;
            }
        }
    }
}
