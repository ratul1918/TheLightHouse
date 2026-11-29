using System.Collections.Generic;
using UnityEngine;

namespace TheLightHouse.Editor
{
    internal readonly struct CoastalPineMesh
    {
        internal readonly Mesh Wood;
        internal readonly Mesh Needles;

        private CoastalPineMesh(Mesh wood, Mesh needles)
        {
            Wood = wood;
            Needles = needles;
        }

        internal static CoastalPineMesh Create(string directory, int variant)
        {
            var random = new System.Random(785 + variant * 29);
            float Roll(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
            float height = 4.8f + variant * .45f;
            Vector3 Trunk(float t) => new(.82f * t * t, height * t, .24f * Mathf.Sin(t * 4.4f));
            var wood = new Surface();
            var needles = new Surface();

            const int sections = 8;
            for (int i = 0; i < sections; i++)
            {
                float t = i / (float)sections;
                float next = (i + 1f) / sections;
                wood.Tube(Trunk(t), Trunk(next), Mathf.Lerp(.23f, .021f, t), Mathf.Lerp(.23f, .021f, next), 7);
            }
            for (int root = 0; root < 5; root++)
            {
                Vector3 direction = Quaternion.Euler(0f, root * 72f + variant * 15f, 0f) * Vector3.forward;
                wood.Tube(Trunk(.065f), direction * Roll(.48f, .76f) - Vector3.up * .06f, .12f, .035f, 6);
            }

            for (int tier = 0; tier < 6; tier++)
            {
                float level = .34f + tier * .108f;
                int branches = tier < 4 ? 5 : 4;
                for (int branch = 0; branch < branches; branch++)
                {
                    float angle = branch * (360f / branches) + tier * 39f + Roll(-13f, 13f);
                    Vector3 direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                    Vector3 start = Trunk(level + Roll(-.018f, .018f));
                    float spread = Mathf.Lerp(1.68f, .60f, tier / 5f) * Roll(.77f, 1.17f);
                    Vector3 bend = start + direction * spread * .58f + new Vector3(.14f, -.12f, 0f);
                    Vector3 tip = start + direction * spread + new Vector3(.36f, .14f, 0f);
                    wood.Tube(start, bend, .072f, .043f, 5);
                    wood.Tube(bend, tip, .043f, .013f, 5);
                    needles.Spray(tip, direction, spread * .54f, Roll(.36f, .53f), Roll(.24f, .42f), Roll(0f, 11f));
                    needles.Spray(Vector3.Lerp(bend, tip, .53f) + Vector3.up * .11f,
                        Quaternion.Euler(0f, Roll(-37f, 37f), 0f) * direction, spread * .43f, .43f, .31f, 5f);
                }
            }
            needles.Spray(Trunk(.985f), Vector3.right, .53f, .39f, .62f, 10f);
            string name = $"Wind-bent Pine {variant + 1}";
            return new CoastalPineMesh(
                ArchitectureMeshBuilder.Persist(wood.ToMesh(name + " Bark"), $"{directory}/{name} Bark.asset"),
                ArchitectureMeshBuilder.Persist(needles.ToMesh(name + " Needles"), $"{directory}/{name} Needles.asset"));
        }

        internal static Mesh CreateGrass()
        {
            var grass = new Surface();
            for (int blade = 0; blade < 9; blade++)
            {
                float angle = blade * 2.4f;
                Vector3 outward = new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 side = Vector3.Cross(Vector3.up, outward) * .025f;
                Vector3 basePoint = outward * .08f;
                Vector3 midpoint = basePoint + outward * .08f + Vector3.up * (.16f + .029f * (blade % 4));
                Vector3 tip = midpoint + outward * (.18f + .012f * blade) + Vector3.up * .18f;
                grass.Face(basePoint - side, midpoint - side, basePoint + side);
                grass.Face(basePoint + side, midpoint - side, midpoint + side);
                grass.Face(midpoint - side, tip, midpoint + side);
                grass.Face(basePoint - side, basePoint + side, midpoint - side);
                grass.Face(basePoint + side, midpoint + side, midpoint - side);
                grass.Face(midpoint - side, midpoint + side, tip);
            }
            return grass.ToMesh("Coastal marram tuft");
        }

        private sealed class Surface
        {
            private readonly List<Vector3> vertices = new();
            private readonly List<int> faces = new();
            private readonly List<Vector2> uv = new();

            internal void Face(Vector3 a, Vector3 b, Vector3 c)
            {
                faces.AddRange(new[] { vertices.Count, vertices.Count + 1, vertices.Count + 2 });
                vertices.AddRange(new[] { a, b, c });
                uv.AddRange(new[] { Vector2.zero, Vector2.up, Vector2.right });
            }

            internal void Tube(Vector3 start, Vector3 end, float baseRadius, float tipRadius, int sides)
            {
                Quaternion orientation = Quaternion.FromToRotation(Vector3.up, (end - start).normalized);
                for (int i = 0; i < sides; i++)
                {
                    Vector3 a = orientation * (Quaternion.Euler(0f, i * 360f / sides, 0f) * Vector3.forward);
                    Vector3 b = orientation * (Quaternion.Euler(0f, (i + 1f) * 360f / sides, 0f) * Vector3.forward);
                    Face(start + a * baseRadius, start + b * baseRadius, end + a * tipRadius);
                    Face(start + b * baseRadius, end + b * tipRadius, end + a * tipRadius);
                }
            }

            internal void Spray(Vector3 center, Vector3 direction, float length, float width, float height, float twist)
            {
                Vector3 side = Vector3.Cross(Vector3.up, direction);
                var peak = center - direction * length * .12f + Vector3.up * height;
                var bottom = center - Vector3.up * height * .33f;
                const int segments = 11;
                for (int i = 0; i < segments; i++)
                {
                    Vector3 Rim(int index)
                    {
                        float angle = (index * 360f / segments + twist) * Mathf.Deg2Rad;
                        float edge = index % 2 == 0 ? 1f : .69f;
                        return center + (direction * (Mathf.Cos(angle) * length) + side * (Mathf.Sin(angle) * width)) * edge
                            + Vector3.up * (.07f * Mathf.Sin(3f * angle));
                    }
                    var a = Rim(i);
                    var b = Rim(i + 1);
                    Face(a, b, peak);
                    Face(b, a, bottom);
                }
            }

            internal Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(faces, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                return mesh;
            }
        }
    }
}
