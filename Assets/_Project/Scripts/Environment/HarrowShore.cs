using System.Collections.Generic;
using UnityEngine;

namespace TheLightHouse
{
    /// <summary>The meeting of land and sea, the meadow, and the small things a walking body should not pass through.</summary>
    sealed partial class HarrowDressing
    {
        const float SeaLevel = -.55f;

        void Landscape(UnityEngine.SceneManagement.Scene scene)
        {
            Physics.SyncTransforms();
            Cliffs();
            Firm(scene);
            Pools(scene);
            Physics.SyncTransforms();
            gameObject.AddComponent<HarrowMeadow>().Grow(Clearings(scene));
        }

        List<Vector4> Clearings(UnityEngine.SceneManagement.Scene scene)
        {
            var list = new List<Vector4>();
            void Keep(Vector3 at, float radius) { Vector4 spot = at; spot.w = radius; list.Add(spot); }
            foreach (Transform piece in transform)
                if (piece.name == "Grave") Keep(piece.position, .95f);
                else if (piece.name == "Broken hull") Keep(piece.position, 1.3f);
            foreach (var root in scene.GetRootGameObjects())
                foreach (var use in root.GetComponentsInChildren<IInteractable>(true))
                    if (use is Component c && c.transform.position.y > -1.5f) Keep(c.transform.position, 1.15f);
            return list;
        }

        static float Rough(float a, float b) => Mathf.PerlinNoise(a + 31.7f, b + 12.9f) * 2 - 1;

        /// <summary>
        /// The land was cut off in one flat face. Broken rock stands in front of that cut, wherever the drop is steep,
        /// and leaves the beaches alone.
        /// </summary>
        void Cliffs()
        {
            var island = GameObject.Find("Harrow Rock Island");
            if (!island || !island.TryGetComponent<MeshCollider>(out var land)) return;
            var heart = new Vector3(0, 0, -6);
            bool Floor(Vector3 at, out float y)
            {
                at.y = 14;
                bool found = land.Raycast(new Ray(at, Vector3.down), out var hit, 24);
                y = found ? hit.point.y : -9;
                return found;
            }

            const int around = 640;
            var rim = new Vector3[around];
            var steep = new float[around];
            var run = new float[around];
            for (int i = 0; i < around; i++)
            {
                float a = i * Mathf.PI * 2 / around;
                var way = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                float far = 70, y = -9;
                while (far > 8 && (!Floor(heart + way * far, out y) || y < SeaLevel + .3f)) far -= .5f;
                float step = .25f;
                for (int k = 0; k < 6; k++, step *= .5f)
                    if (Floor(heart + way * (far + step), out y) && y >= SeaLevel + .3f) far += step;
                // From the waterline, climb back to the lip where the ground levels out.
                float lipAt = far, level = SeaLevel + .3f;
                Floor(heart + way * lipAt, out level);
                float foot = level;
                while (lipAt > far - 4.5f && Floor(heart + way * (lipAt - .3f), out float higher) && higher - level > .11f)
                {
                    lipAt -= .3f;
                    level = higher;
                }
                run[i] = far - lipAt;
                rim[i] = heart + way * lipAt;
                rim[i].y = level;
                Floor(heart + way * (far + .9f), out float beyond);
                steep[i] = Mathf.InverseLerp(.5f, 1f, level - Mathf.Max(beyond, SeaLevel - .3f)) * Mathf.InverseLerp(.3f, .62f, (level - foot) / Mathf.Max(.01f, run[i]));
            }

            // Down the face the rock breaks into courses and blocks, each standing a little in or out of its neighbours.
            const int fine = 2, rows = 25;
            int columns = around * fine;
            static float Pick(int a, int b) { float h = Mathf.Sin(a * 127.1f + b * 311.7f) * 43758.55f; return h - Mathf.Floor(h); }
            var points = new List<Vector3>(columns * rows + rows);
            var faces = new List<int>();
            float length = 0;
            for (int i = 0; i <= columns; i++)
            {
                int k = i / fine % around, next = (k + 1) % around;
                float part = i % fine / (float)fine;
                float calm = 0, slope = 0;
                for (int s = -4; s <= 4; s++) { calm += steep[(k + s + around) % around] / 9; slope += run[(k + s + around) % around] / 9; }
                var edge = Vector3.Lerp(rim[k], rim[next], part);
                if (i > 0) length += Vector3.Distance(edge, Vector3.Lerp(rim[(i - 1) / fine % around], rim[((i - 1) / fine + 1) % around], (i - 1) % fine / (float)fine));
                var way = edge - heart; way.y = 0; way.Normalize();
                float drop = edge.y - (SeaLevel - .05f);
                // Buttresses and gullies along the shore, in place of one straight line.
                float butt = 1.15f * Rough(edge.x * .23f, edge.z * .23f) + .55f * Rough(edge.x * .71f, edge.z * .71f);
                for (int r = 0; r < rows; r++)
                {
                    float down = r < 2 ? 0 : (r - 2) / (rows - 3f) * 1.45f, deep = down * drop;
                    float warp = length + .5f * Rough(length * .35f, deep * .9f);
                    float bed = deep + .28f * Rough(length * .22f, 4) + .1f * Rough(length * 1.3f, 8);
                    int course = Mathf.FloorToInt(bed / .52f), block = Mathf.FloorToInt(warp / (1.0f + .7f * Pick(course, 5)) + Pick(course, 2) * 3);
                    float chip = .62f * Pick(block, course) + .22f * Pick(Mathf.FloorToInt(warp * 2.3f), Mathf.FloorToInt(bed / .23f)) + .14f * Rough(length * 3.1f, deep * 3.3f);
                    float outward = r == 0 ? -1.5f : r == 1 ? -.7f
                        : Mathf.Max(.04f + .1f * down, butt * (.25f + .7f * down) + chip * Mathf.Min(1, .25f + down * 3)) + slope * Mathf.Min(1.1f, down) + .5f * down;
                    var p = edge + way * (outward * calm + (r < 2 ? outward * (1 - calm) : -.2f * (1 - calm)));
                    p.y = edge.y - deep;
                    if (r < 3)
                    {
                        float lip = r == 0 ? -.1f : (.05f + .13f * Pick(block, 77) + .1f * Rough(length * .55f, 7)) * calm;
                        p.y = Floor(p, out float ground) ? Mathf.Max(ground + lip, p.y - .15f) : p.y + lip;
                    }
                    // Where the shore already runs gently into the water the rock sinks out of sight.
                    p.y -= (1 - calm) * (1.1f + .2f * r) * (r == 0 ? .3f : 1);
                    points.Add(p);
                    if (i == columns || r == rows - 1) continue;
                    int q = i * rows + r;
                    faces.AddRange(new[] { q, q + 1, q + rows, q + rows, q + 1, q + rows + 1 });
                }
            }
            for (int r = 0; r < rows; r++) points[columns * rows + r] = points[r];
            var mesh = new Mesh { name = "Broken shore", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(points);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateNormals();
            // Close the seam where the ring meets itself.
            var normals = mesh.normals;
            for (int r = 0; r < rows; r++)
                normals[r] = normals[columns * rows + r] = (normals[r] + normals[columns * rows + r]).normalized;
            mesh.SetNormals(normals);
            built["shore"] = mesh;
            Set("Broken shore", mesh, island.GetComponent<MeshRenderer>().sharedMaterial, Vector3.zero, Quaternion.identity);

            // Fallen blocks at the foot, half in the water.
            var chance = new System.Random(604);
            float Roll(float a, float b) => Mathf.Lerp(a, b, (float)chance.NextDouble());
            for (int i = 0; i < around; i += chance.Next(7, 19))
            {
                if (steep[i] < .6f) continue;
                var way = rim[i] - heart; way.y = 0; way.Normalize();
                var spot = rim[i] + way * (run[i] + Roll(.5f, 2.3f));
                var size = new Vector3(Roll(.9f, 2.7f), Roll(.7f, 1.7f), Roll(.8f, 2.2f));
                spot.y = SeaLevel + size.y * Roll(-.22f, .12f);
                string key = chance.Next(3) switch { 0 => "rock_moss_set_01", 1 => "rock_moss_set_02", _ => "coast_rocks_01" };
                Place(key, transform, spot, size, Quaternion.Euler(Roll(-14, 14), Roll(0, 360), Roll(-14, 14)));
            }
        }

        /// <summary>Posts, stakes and barrels that a body walked straight through.</summary>
        void Firm(UnityEngine.SceneManagement.Scene scene)
        {
            void Post(MeshRenderer r, float radius)
            {
                if (r.TryGetComponent<MeshFilter>(out var shape) && shape.sharedMesh && !r.GetComponentInParent<Collider>())
                {
                    // Local axes: the long side of the piece carries the capsule.
                    var box = shape.sharedMesh.bounds;
                    var own = r.transform.lossyScale;
                    var real = Vector3.Scale(box.size, new(Mathf.Abs(own.x), Mathf.Abs(own.y), Mathf.Abs(own.z)));
                    int along = real.x > real.y && real.x > real.z ? 0 : real.y > real.z ? 1 : 2;
                    float wide = Mathf.Max(Mathf.Abs(own[(along + 1) % 3]), Mathf.Abs(own[(along + 2) % 3]));
                    var body = r.gameObject.AddComponent<CapsuleCollider>();
                    body.center = box.center;
                    body.direction = along;
                    body.height = box.size[along];
                    body.radius = radius / Mathf.Max(.001f, wide);
                }
            }
            foreach (Transform piece in transform)
                if (piece.name == "Net stake" && piece.TryGetComponent<MeshRenderer>(out var stake)) Post(stake, .06f);
            foreach (var root in scene.GetRootGameObjects())
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
                {
                    if (r.name is "Sea-worn fence post" or "Trail marker stake") Post(r, .08f);
                    else if (r.name == "Oak Barrel") Post(r, .33f);
                }
        }

        /// <summary>Standing water in the cellar passage: a shape water would take, in place of three square panes.</summary>
        void Pools(UnityEngine.SceneManagement.Scene scene)
        {
            int n = 0;
            var trail = FindAnyObjectByType<WetFootprints>();
            foreach (var root in scene.GetRootGameObjects())
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
                {
                    // Four painted prints as long as a forearm, under the trail that Act II walks across the same floor.
                    if (r.name.StartsWith("Corridor Footprint")) r.enabled = false;
                    if (!r.name.StartsWith("Corridor Wet Puddle") || !r.TryGetComponent<MeshFilter>(out _)) continue;
                    int id = n++;
                    var at = r.bounds.center;
                    // Act II has to read a trail on this floor. The water lies beside it, never over it.
                    if (trail && Mathf.Abs(at.y - trail.transform.position.y) < .6f && Mathf.Abs(at.x - trail.transform.position.x) < 1.15f)
                        at.x = trail.transform.position.x + (n % 2 == 0 ? 1.15f : -1.15f);
                    r.enabled = false;
                    var water = Tinted("Cellar water", Finish("rocky_trail")[0], new(.13f, .125f, .11f), .92f);
                    if (water.HasProperty("_BumpScale")) water.SetFloat("_BumpScale", .05f);
                    Set("Cellar pool", Build("pool" + id, () => Pool(id)), water, at + Vector3.up * .003f, Quaternion.Euler(0, id * 67, 0));
                }
        }

        static Mesh Pool(int seed)
        {
            const int sides = 40;
            var points = new List<Vector3> { Vector3.zero };
            var normals = new List<Vector3> { Vector3.up };
            var uvs = new List<Vector2> { Vector2.zero };
            var faces = new List<int>();
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2 / sides, x = Mathf.Cos(a), z = Mathf.Sin(a);
                float r = .46f + .26f * Rough(x * .9f + seed * 5, z * .9f) + .10f * Rough(x * 2.7f, z * 2.7f + seed * 3);
                // Skinned over at the edge, so it meets the floor without a step.
                points.Add(new Vector3(x * r * 1.05f, 0, z * r * .8f));
                points.Add(new Vector3(x * (r + .05f) * 1.05f, -.006f, z * (r + .05f) * .8f));
                normals.Add(Vector3.up);
                normals.Add(new Vector3(x, 1.4f, z).normalized);
                uvs.Add(new Vector2(x, z) * r); uvs.Add(new Vector2(x, z) * (r + .05f));
                int k = 1 + i * 2, j = 1 + (i + 1) % sides * 2;
                faces.AddRange(new[] { 0, j, k, k, j, k + 1, k + 1, j, j + 1 });
            }
            var mesh = new Mesh { name = "Cellar pool" };
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetUVs(0, uvs); mesh.SetTriangles(faces, 0);
            return mesh;
        }
    }
}
