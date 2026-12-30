using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLightHouse
{
    /// <summary>
    /// What the island keeps outside, and what has been at the walls. Graves, a broken boat, nets, things half taken
    /// by the ground, and marks that were not there an act ago. Nothing here is a clue or can be used.
    /// </summary>
    sealed partial class HarrowDressing
    {
        enum Trace { Hands, Nails, Dragged, Damp }
        Material traces;

        void Haunt(int act)
        {
            Bury(act);
            Strand();
            if (act >= 2) Mark(act);
            Weep(act);
            if (act >= 2) Mist(act);
        }

        static bool Ground(Vector3 at, out RaycastHit hit)
        {
            at.y = 9;
            return Physics.Raycast(at, Vector3.down, out hit, 14, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                hit.normal.y > .7f && hit.collider.name.Contains("Island");
        }

        Material Weathered(string id, string finish, Color tint)
        {
            var mat = Tinted(id, Finish(finish)[0], tint, .12f);
            if (mat.HasProperty("_Mapping")) mat.SetFloat("_Mapping", 0);
            return mat;
        }

        Transform Set(string label, Mesh mesh, Material skin, Vector3 at, Quaternion turn, bool solid = false)
        {
            var piece = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer)).transform;
            piece.SetParent(transform, false);
            piece.SetPositionAndRotation(at, turn);
            piece.GetComponent<MeshFilter>().sharedMesh = mesh;
            piece.GetComponent<MeshRenderer>().sharedMaterial = skin;
            if (solid) piece.gameObject.AddComponent<BoxCollider>();
            return piece;
        }

        void Bury(int act)
        {
            var wood = Weathered("Grave wood", "wood_planks_grey", new(.40f, .37f, .33f));
            var earth = Weathered("Grave earth", "forest_ground_04", new(.34f, .29f, .24f));
            var fresh = Weathered("Fresh earth", "forest_ground_04", new(.19f, .145f, .11f));
            // The keepers' plot behind the tower, and the ones who came ashore beside the landing.
            // Each act there is one more by the landing, and it is newer.
            var plot = new List<(Vector2 at, float turn)>
            {
                (new(-9.6f, 17.4f), 8), (new(-7.5f, 18.1f), -5), (new(-5.4f, 17.2f), 3), (new(-9.1f, 21), -9), (new(-6.7f, 21.4f), 6), (new(-4.2f, 20.7f), -2)
            };
            for (int i = 0; i < 1 + act; i++) plot.Add((new(4.75f + .2f * (i % 2), -25.3f - i * 1.55f), 84 + i * 7 % 13));
            for (int i = 0; i < plot.Count; i++)
            {
                var (at, turn) = plot[i];
                if (!Ground(new(at.x, 0, at.y), out var rest)) continue;
                bool newest = act >= 3 && i == plot.Count - 1;
                var lie = Quaternion.FromToRotation(Vector3.up, rest.normal) * Quaternion.Euler(0, turn, 0);
                Set("Grave", Build("mound", HarrowJoinery.Mound), newest ? fresh : earth, rest.point, lie);
                int kind = i % 4;
                var head = rest.point + lie * new Vector3(.03f, 0, 1.16f);
                if (Ground(head, out var foot)) head = foot.point;
                Set("Driftwood cross", Build("cross" + kind, () => HarrowJoinery.Cross(kind)), wood, head,
                    Quaternion.Euler(-7 + i * 5 % 13, turn, newest ? 1 : -11 + i * 7 % 23), i < 6);
            }
        }

        void Strand()
        {
            var tarred = Weathered("Tarred timber", "weathered_brown_planks", new(.23f, .205f, .185f));
            var grey = Weathered("Grave wood", "wood_planks_grey", new(.40f, .37f, .33f));
            if (Ground(new(-24.4f, 0, -7.2f), out var hull))
                Set("Broken hull", Build("wreck", HarrowJoinery.Wreck), tarred, hull.point - Vector3.up * .16f,
                    Quaternion.FromToRotation(Vector3.up, hull.normal) * Quaternion.Euler(0, 152, -14));

            var net = Trans("Torn net", "TornNet", .1f);
            net.SetFloat("_Cull", 0);
            Sling(new(-17.2f, 0, -4.6f), new(-19.6f, 0, -3.1f), 3);
            Sling(new(-19.6f, 0, -3.1f), new(-21.7f, 0, -4.0f), 8);
            Sling(new(5.6f, 0, 13.6f), new(7.9f, 0, 14.7f), 5);

            void Sling(Vector3 a, Vector3 b, int seed)
            {
                if (!Ground(a, out var p) || !Ground(b, out var q)) return;
                var stake = Build("stake", HarrowJoinery.Stake);
                Set("Net stake", stake, grey, p.point, Quaternion.Euler(6, seed * 40, -5));
                Set("Net stake", stake, grey, q.point, Quaternion.Euler(-4, seed * 70, 7));
                Vector3 from = p.point + Vector3.up * 1.6f, to = q.point + Vector3.up * 1.5f;
                Set("Torn net", Build("net" + seed, () => HarrowJoinery.Net(to - from, seed)), net, from, Quaternion.identity)
                    .GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }

            // What the sea gave back and the ground is taking.
            Sink("wooden_crate_02", new(-21.3f, 0, -9.4f), new(.75f, .6f, .75f), new(24, 30, 11), .16f);
            Sink("wooden_crate_01", new(4.2f, 0, 17.4f), new(.9f, .5f, .6f), new(-19, 70, 16), .12f);
            Sink("dead_tree_trunk", new(-15.6f, 0, 8.6f), new(3.4f, .42f, .40f), new(4, 28, 6), .1f);
            Sink("wooden_crate_01", new(-13.1f, 0, 13.8f), new(.8f, .55f, .6f), new(31, 12, -8), .2f);
            Sink("painted_wooden_chair_02", new(-16.8f, 0, 11.4f), new(.5f, .95f, .5f), new(63, 140, 20), .12f);
            Sink("dry_branches_medium_01", new(1.4f, 0, 15.2f), new(1.7f, .5f, 1.4f), new(0, 80, 0), .02f);
        }

        void Sink(string key, Vector3 at, Vector3 size, Vector3 turn, float depth)
        {
            if (Ground(at, out var rest)) Place(key, transform, rest.point + Vector3.up * (size.y * .5f - depth), size, Quaternion.Euler(turn));
        }

        Material Trans(string id, string picture, float smoothness)
        {
            if (variants.TryGetValue(id, out var mat)) return mat;
            var source = Resources.Load<UneaseAssets>("UneaseAssets");
            mat = new Material(source.footprint) { name = id };
            var image = Resources.Load<Texture2D>(Bank + picture);
            mat.SetTexture("_BaseMap", image);
            mat.SetTexture("_MainTex", image);
            mat.SetTexture("_BumpMap", null);
            mat.DisableKeyword("_NORMALMAP");
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", smoothness);
            // Dry marks. Kept highlights would show the whole square they are painted on.
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.SetFloat("_BlendModePreserveSpecular", 0);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            return variants[id] = mat;
        }

        /// <summary>Lays a mark on whatever is really there, corner by corner, so it bends with a curved wall.</summary>
        bool Press(Trace trace, Vector3 from, Vector3 way, float width, float height, float roll = 0, float reach = 3, bool ground = false, bool shaft = false)
        {
            if (!Physics.Raycast(from, way, out var middle, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            if (ground ? middle.normal.y < .7f : Mathf.Abs(middle.normal.y) > .35f) return false;
            // The shaft tapers and its collider does not. Doors and windows in it are left alone.
            if (shaft && !middle.collider.name.StartsWith("Closed Masonry") && !middle.collider.name.StartsWith("Upper Tower")) return false;
            traces ??= Trans("House traces", "HouseTraces", .42f);
            Vector3 up = ground ? Vector3.ProjectOnPlane(Quaternion.Euler(0, roll, 0) * Vector3.forward, middle.normal).normalized
                                : Quaternion.AngleAxis(roll, middle.normal) * Vector3.up;
            var right = Vector3.Cross(middle.normal, up).normalized * (ground ? 1 : -1);
            const int cells = 6;
            var points = new Vector3[(cells + 1) * (cells + 1)];
            var normals = new Vector3[points.Length];
            var map = new Vector2[points.Length];
            float cu = trace is Trace.Hands or Trace.Dragged ? 0 : .5f, cv = trace is Trace.Hands or Trace.Nails ? .5f : 0;
            for (int y = 0; y <= cells; y++)
            for (int x = 0; x <= cells; x++)
            {
                float u = x / (float)cells, v = y / (float)cells;
                var at = middle.point + right * ((u - .5f) * width) + up * ((v - .5f) * height);
                if (!Physics.Raycast(at + middle.normal * .5f, -middle.normal, out var hit, 1, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                    Vector3.Dot(hit.normal, middle.normal) < .6f) return false;
                int k = y * (cells + 1) + x;
                points[k] = hit.point + hit.normal * (ground ? .02f : .014f);
                normals[k] = hit.normal;
                if (shaft)
                {
                    var round = new Vector3(at.x, 0, at.z).normalized;
                    points[k] = round * (6.512f - .0498f * at.y) + Vector3.up * at.y;
                    normals[k] = round;
                }
                map[k] = new(cu + .5f * Mathf.Lerp(.01f, .99f, u), cv + .5f * Mathf.Lerp(trace == Trace.Dragged ? 0 : .01f, trace == Trace.Dragged ? 1 : .99f, v));
            }
            var faces = new List<int>();
            for (int y = 0; y < cells; y++)
            for (int x = 0; x < cells; x++)
            {
                int k = y * (cells + 1) + x;
                bool front = Vector3.Dot(Vector3.Cross(points[k + cells + 1] - points[k], points[k + 1] - points[k]), normals[k]) > 0;
                faces.AddRange(front ? new[] { k, k + cells + 1, k + 1, k + 1, k + cells + 1, k + cells + 2 }
                                     : new[] { k, k + 1, k + cells + 1, k + 1, k + cells + 2, k + cells + 1 });
            }
            var mesh = new Mesh { name = trace.ToString(), vertices = points, normals = normals, uv = map, triangles = faces.ToArray() };
            mesh.RecalculateBounds();
            built["trace" + built.Count] = mesh;
            var r = Set("Trace of " + trace.ToString().ToLowerInvariant(), mesh, traces, Vector3.zero, Quaternion.identity).GetComponent<MeshRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            return true;
        }

        void Haul(int act, params Vector3[] line)
        {
            const float step = 1.5f;
            for (int i = 1; i < line.Length; i++)
            {
                var run = line[i] - line[i - 1];
                int pieces = Mathf.Max(1, Mathf.RoundToInt(run.magnitude / step));
                float heading = Mathf.Atan2(run.x, run.z) * Mathf.Rad2Deg;
                for (int k = 0; k < pieces; k++)
                    Press(Trace.Dragged, line[i - 1] + run * ((k + .5f) / pieces) + Vector3.up * 2.2f, Vector3.down, 1.25f, run.magnitude / pieces, heading, 4, true);
            }
        }

        void Mark(int act)
        {
            // From the water to the yard, and from the plot to the foot of the tower.
            Haul(act, new(-8.6f, -.4f, -24.6f), new(-7.4f, 0, -20), new(-5.9f, 0, -15.6f));
            if (act >= 3) Haul(act, new(-5, .6f, 16.2f), new(-2.6f, .2f, 11.4f), new(-1.4f, 0, 7));
            if (act >= 4) Haul(act, new(5.4f, .1f, -24.6f), new(3.6f, .2f, -18), new(1.2f, .2f, -11));

            // The outside of the tower at the height of a man, more of it on the weather side each act.
            for (int i = 0; i < act * 3; i++)
            {
                float turn = 200 + i * 137.5f;
                var way = Quaternion.Euler(0, turn, 0) * Vector3.forward;
                Press(i % 3 == 1 ? Trace.Nails : Trace.Hands, way * 8 + Vector3.up * (1.45f + .3f * (i % 2)), -way, i % 3 == 1 ? .85f : .70f, i % 3 == 1 ? 1.2f : .70f, -14 + i * 11 % 29, 3.4f, shaft: true);
            }
        }

        void Weep(int act)
        {
            // Climb the flight itself, so every mark is one he passes at eye height.
            var random = new System.Random(act * 31);
            for (int i = 0; i < 26; i++)
            {
                float turn = i * 47;
                var way = Quaternion.Euler(0, turn, 0) * Vector3.forward;
                float top = 9.5f + i * .72f;
                bool damp = i % 2 == 0;
                if (damp) { Press(Trace.Damp, new Vector3(0, top, 0) + way * 4.4f, way, 1.7f, 2.3f, 0, 1.2f); continue; }
                if (act < 2 || random.NextDouble() > .22 * act) continue;
                if (!Physics.Raycast(way * 4.1f + Vector3.up * top, Vector3.down, out var tread, 4, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                bool nails = i % 4 == 1;
                Press(nails ? Trace.Nails : Trace.Hands, tread.point + Vector3.up * 1.4f, way, nails ? .85f : .66f, nails ? 1.25f : .66f, random.Next(-24, 24), 1.4f);
            }
            for (int i = 0; i < 9; i++)
            {
                var way = Quaternion.Euler(0, i * 40 + 12, 0) * Vector3.forward;
                Press(Trace.Damp, way * 8 + Vector3.up * (4.4f + i % 3 * 1.6f), -way, 2.6f, 3.6f, 0, 3.4f, shaft: true);
            }
        }

        void Mist(int act)
        {
            var fog = FindAnyObjectByType<FogCards>();
            if (!fog) return;
            // Behind where they come ashore, so that they stand in front of something.
            foreach (var at in new Vector3[] { new(-14, 0, -33), new(8, 0, -36), new(27, 0, -24), new(29, 0, -4), new(-27, 0, -20) })
                fog.Bank(at, act == 2 ? .55f : 1);
        }
    }
}
