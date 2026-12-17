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

        internal static CoastalPineMesh Create(string directory, int variant, IslandArrivalSettings settings)
        {
            var random = new System.Random(785 + variant * 29);
            float Roll(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
            float height = 4.8f + variant * .45f;
            float lean = settings.pineWindBend * (1.32f - .38f * variant);
            Vector3 Trunk(float t) => new(lean * t * t + .075f * Mathf.Sin(t * 8f),
                height * t, .21f * Mathf.Sin(t * 4.4f + variant) * t);
            var wood = new Surface();
            var needles = new Surface();
            const int sections = 9;
            for (int i = 0; i < sections; i++)
            {
                float t = i / (float)sections;
                float next = (i + 1f) / sections;
                wood.Tube(Trunk(t), Trunk(next), Mathf.Lerp(.21f, .014f, t), Mathf.Lerp(.21f, .014f, next), 8, Vector3.up);
            }
            for (int root = 0; root < 5; root++)
            {
                Vector3 direction = Quaternion.Euler(0f, root * 72f + variant * 15f, 0f) * Vector3.forward;
                wood.Tube(Trunk(.069f), direction * Roll(.42f, .69f) - Vector3.up * .14f, .12f, .027f, 5, direction);
            }

            // Stagger branch collars along a spiral. The windward side loses more of its lower growth.
            int branches = 29 + variant * 2;
            for (int i = 0; i < branches; i++)
            {
                float tier = (i + Roll(0, .85f)) / branches;
                float level = Mathf.Lerp(.30f + .025f * variant, .975f, tier);
                float angle = i * 137.508f + variant * 58f + Roll(-18f, 18f);
                Vector3 radial = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                Vector3 start = Trunk(level);
                float reach = (1.51f - 1.28f * Mathf.Pow(tier, 1.45f)) * Roll(.75f, 1.14f);
                Vector3 sweep = (radial + Vector3.right * (.29f * lean)) * reach;
                Vector3 bend = start + sweep * .47f + Vector3.up * (Roll(-.19f, .13f) + .18f * tier);
                Vector3 tip = start + sweep + Vector3.up * (Roll(-.32f, .18f) + .40f * tier);
                float radius = Mathf.Lerp(.063f, .022f, tier);
                bool broken = i < 3 && radial.x < 0f;
                Vector3 grain = tip - start;
                wood.Tube(start, bend, radius, broken ? .007f : radius * .64f, 4, grain);
                if (broken) continue;
                wood.Tube(bend, tip, radius * .64f, .009f, 4, grain);

                Vector3 axis = (tip - bend).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, axis).normalized;
                float length = Mathf.Lerp(.80f, .39f, tier) * settings.pineSpraySize;
                for (int j = 0; j < 7; j++)
                {
                    float along = (j + Roll(0f, .45f)) / 7f;
                    Vector3 fork = Vector3.Lerp(bend, tip, along);
                    float offset = (j % 2 == 0 ? 1f : -1f) * (1f - along * .66f);
                    Vector3 shoot = (axis * .55f + side * offset + Vector3.up * Roll(-.52f, .33f)).normalized;
                    float span = length * Roll(.68f, 1.19f);
                    needles.Spray(fork, shoot, span, Roll(-55f, 55f));
                    needles.Spray(fork + shoot * span * .17f, (shoot + Vector3.up * Roll(.31f, .91f)).normalized,
                        span * .81f, Roll(45f, 135f));
                }
                needles.Spray(tip, axis, length * .86f, Roll(-40f, 40f));
            }

            for (int i = 0; i < 11; i++)
            {
                Vector3 heading = Quaternion.Euler(0, 137.508f * i, 0) * Vector3.forward;
                Vector3 shoot = (Vector3.up + heading * Roll(.19f, .86f) + Vector3.right * lean * .34f).normalized;
                needles.Spray(Trunk(.925f + i * .0075f), shoot, Roll(.35f, .61f) * settings.pineSpraySize, i * 61f);
            }
            string name = $"Maritime Pine {variant + 1}";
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

            internal void Tube(Vector3 start, Vector3 end, float baseRadius, float tipRadius, int sides, Vector3 grain)
            {
                // Both sides of a bend share the same ring plane to keep the joint closed.
                Quaternion orientation = Quaternion.FromToRotation(Vector3.up, grain.normalized);
                for (int i = 0; i < sides; i++)
                {
                    Vector3 axis = orientation * (Quaternion.Euler(0f, i * 360f / sides, 0f) * Vector3.forward);
                    int a = vertices.Count;
                    int b = i == sides - 1 ? a - 2 * i : a + 2;
                    vertices.Add(start + axis * baseRadius);
                    vertices.Add(end + axis * tipRadius);
                    uv.Add(new Vector2((float)i / sides, start.y));
                    uv.Add(new Vector2((float)i / sides, end.y));
                    faces.AddRange(new[] { a, b, a + 1, b, b + 1, a + 1 });
                }
            }

            internal void Spray(Vector3 stem, Vector3 direction, float length, float roll)
            {
                // The twig atlas converges at (1,0). Fold its broad end into a tapered, uneven tip.
                Vector3 width = Quaternion.AngleAxis(roll, direction) *
                    Vector3.Cross(Vector3.up, direction).normalized * (length * .32f);
                Vector3 spine = direction * length;
                int first = vertices.Count;
                vertices.Add(stem);
                vertices.Add(stem + spine * .65f - width);
                vertices.Add(stem + spine * .79f + width);
                vertices.Add(stem + spine + Vector3.up * (length * .13f));
                uv.Add(Vector2.right);
                uv.Add(new Vector2(.17f, 0));
                uv.Add(new Vector2(.13f, .87f));
                uv.Add(new Vector2(.01f, .47f));
                faces.AddRange(new[] { first, first + 1, first + 2, first + 2, first + 1, first + 3 });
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
