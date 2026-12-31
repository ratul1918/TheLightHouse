using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLightHouse
{
    /// <summary>The sea over the yard. Rooms stay out of it, and sandbags hold it back from three doors.</summary>
    public sealed class RisingWater : MonoBehaviour
    {
        internal static RisingWater Current { get; private set; }

        // Walls, as xMin, zMin, xMax, zMax. The sheet ends inside the masonry.
        static readonly Vector4[] Rooms =
        {
            new(-15.2f, -6.25f, -12.4f, -.95f), new(-12.55f, -9.08f, -5.1f, -1.05f), new(-5.5f, -4.15f, -3.1f, -.9f),
            new(-1.35f, -6.42f, 1.35f, -4), new(4, -1.25f, 6.4f, 1.45f)
        };
        const float TowerRadius = 4.95f;

        /// <summary>A doorway with sandbags round it: where the wall is, which way is out, half width and reach.</summary>
        internal readonly struct Porch
        {
            internal readonly Vector3 at, way;
            internal readonly float half, reach;
            internal Porch(Vector3 at, Vector3 way, float half, float reach) { this.at = at; this.way = way; this.half = half; this.reach = reach; }
            internal Vector3 Across => new(way.z, 0, -way.x);
            internal Vector2 Local(float x, float z)
            {
                var d = new Vector3(x - at.x, 0, z - at.z);
                return new(Vector3.Dot(d, Across), Vector3.Dot(d, way));
            }
            internal Vector3 World(float across, float along) => at + Across * across + way * along;
            internal bool Holds(Vector2 p) => Mathf.Abs(p.x) < half && p.y > -.3f && p.y < reach;
        }
        internal static readonly Porch[] Porches =
        {
            new(new(-8.5f, 0, -9.1f), Vector3.back, 1.55f, 2.05f),
            new(new(0, 0, -6.42f), Vector3.back, 1.55f, 2.05f),
            new(new(6.4f, 0, .1f), Vector3.right, 1.55f, 2.05f)
        };
        internal const float Gap = .78f, Chute = 1.05f;

        FloodSettings settings;
        FloodSettings.Night night;
        MeshCollider bed;
        Mesh sheet;
        Transform player;
        float level;
        internal float Level => level;
        internal float Height => night.height;
        internal FloodSettings Settings => settings;

        static readonly int RoomsId = Shader.PropertyToID("_FloodRooms"), CountId = Shader.PropertyToID("_FloodRoomCount"),
            BeastId = Shader.PropertyToID("_FloodBeast"), ShapeId = Shader.PropertyToID("_FloodBeastShape");

        internal static RisingWater Begin(GameObject host, int act)
        {
            Shader.SetGlobalVector(ShapeId, new(0, 1, 1, 0));
            var found = Resources.Load<FloodSettings>("RisingWater");
            var night = found ? found.For(act) : null;
            var island = GameObject.Find("Harrow Rock Island");
            if (night == null || night.height <= 0 || !found.water || !island || !island.TryGetComponent<MeshCollider>(out var land)) return null;
            var water = host.AddComponent<RisingWater>();
            water.settings = found;
            water.night = night;
            water.bed = land;
            water.level = found.yard + night.height;
            water.Fill();
            Current = water;
            return water;
        }

        void OnDestroy()
        {
            if (Current == this) { Current = null; Shader.SetGlobalVector(ShapeId, new(0, 1, 1, 0)); }
            if (sheet) Destroy(sheet);
        }

        bool Ground(float x, float z, out float y)
        {
            bool found = bed.Raycast(new Ray(new(x, 9, z), Vector3.down), out var hit, 14);
            y = hit.point.y;
            return found;
        }

        // Full height in the yard and round the tower. Beyond it the water runs out over the road and back into the sea.
        float Open(float x, float z, float ground)
        {
            float Away(float x0, float z0, float x1, float z1) =>
                new Vector2(Mathf.Max(x0 - x, 0, x - x1), Mathf.Max(z0 - z, 0, z - z1)).magnitude;
            float out_ = Mathf.Min(Away(-20, -8, 13, 21), Away(-13, -19, 13.4f, -8));
            float held = Mathf.Min(level, ground + night.height + .32f);
            return Mathf.Lerp(held, Mathf.Min(held, ground - .08f), Mathf.SmoothStep(0, 1, out_ / settings.runOut));
        }

        // Dry stone behind the bags, with the breach pouring in through the gap.
        float Behind(Vector2 p)
        {
            float low = Mathf.Min(level, settings.yard + settings.doorstep);
            float fall = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Porches[0].reach - Chute, Porches[0].reach, p.y));
            return Mathf.Lerp(low, level, fall * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Gap - .2f, Gap + .06f, Mathf.Abs(p.x)))));
        }

        internal static bool Indoors(float x, float z)
        {
            if (x * x + z * z < TowerRadius * TowerRadius) return true;
            foreach (var r in Rooms) if (x > r.x && z > r.y && x < r.z && z < r.w) return true;
            return false;
        }

        /// <summary>Mean height of the water here, or minus infinity where there is none.</summary>
        internal float Surface(float x, float z)
        {
            if (Mathf.Abs(x) > 26 || z < -28 || z > 22 || Indoors(x, z) || !Ground(x, z, out float ground)) return float.NegativeInfinity;
            foreach (var porch in Porches) if (porch.Local(x, z) is var p && porch.Holds(p)) return Behind(p);
            float top = Open(x, z, ground);
            return top > ground ? top : float.NegativeInfinity;
        }

        internal float Depth(Vector3 foot)
        {
            if (foot.y > level || foot.y < -.8f) return 0;
            return Mathf.Max(0, Surface(foot.x, foot.z) - foot.y);
        }

        /// <summary>The same swell as the water shader.</summary>
        internal static float Swell(float x, float z)
        {
            float t = Shader.GetGlobalVector("_Time").y;
            return .055f * (.55f * Mathf.Sin(x * .62f + z * .41f + t * 1.15f) + .30f * Mathf.Sin(-x * .95f + z * 1.30f - t * 1.62f) + .15f * Mathf.Sin(x * 2.1f + z * .7f + t * 2.3f));
        }

        void Fill()
        {
            var points = new List<Vector3>();
            var tones = new List<Color>();
            var faces = new List<int>();
            const float step = .5f;
            int wide = 96, deep = 98;
            for (int j = 0; j <= deep; j++)
            for (int i = 0; i <= wide; i++)
            {
                float x = -24 + i * step, z = -27.5f + j * step;
                bool land = Ground(x, z, out float ground);
                float top = land ? Open(x, z, ground) : -2;
                points.Add(new(x, top, z));
                tones.Add(new(Mathf.Clamp01((top - Mathf.Max(ground, Yard(x, z) ? settings.yard : -9)) * .5f), 0, 0, land ? 1 : 0));
            }
            for (int j = 0; j < deep; j++)
            for (int i = 0; i < wide; i++)
            {
                int k = j * (wide + 1) + i;
                if (tones[k].a < .5f || tones[k + 1].a < .5f || tones[k + wide + 1].a < .5f || tones[k + wide + 2].a < .5f) continue;
                if (tones[k].r + tones[k + 1].r + tones[k + wide + 1].r + tones[k + wide + 2].r <= 0) continue;
                faces.AddRange(new[] { k, k + wide + 1, k + 1, k + 1, k + wide + 1, k + wide + 2 });
            }
            foreach (var porch in Porches)
            {
                const int nx = 16, ny = 22;
                int first = points.Count;
                for (int j = 0; j <= ny; j++)
                for (int i = 0; i <= nx; i++)
                {
                    var p = new Vector2(Mathf.Lerp(-porch.half, porch.half, i / (float)nx), porch.reach * j / ny);
                    float y = Behind(p), slope = Mathf.Abs(Behind(p + Vector2.up * .04f) - Behind(p - Vector2.up * .04f)) / .08f;
                    var at = porch.World(p.x, p.y);
                    points.Add(new(at.x, y, at.z));
                    tones.Add(new(Mathf.Clamp01((y - settings.yard) * .5f), Mathf.Clamp01(slope * 1.3f), 1, 1));
                }
                for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                {
                    int k = first + j * (nx + 1) + i;
                    faces.AddRange(new[] { k, k + nx + 1, k + 1, k + 1, k + nx + 1, k + nx + 2 });
                }
            }
            sheet = new Mesh { name = "Water over the yard", indexFormat = IndexFormat.UInt32 };
            sheet.SetVertices(points);
            sheet.SetColors(tones);
            sheet.SetTriangles(faces, 0);
            sheet.RecalculateBounds();
            var go = new GameObject("Water over the yard", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = sheet;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = settings.water;
            r.shadowCastingMode = ShadowCastingMode.Off;

            var cut = new Vector4[12];
            Rooms.CopyTo(cut, 0);
            for (int i = 0; i < Porches.Length; i++)
            {
                Vector3 a = Porches[i].World(-Porches[i].half, 0), b = Porches[i].World(Porches[i].half, Porches[i].reach);
                cut[Rooms.Length + i] = new(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z));
            }
            Shader.SetGlobalVectorArray(RoomsId, cut);
            Shader.SetGlobalFloat(CountId, Rooms.Length + Porches.Length);
        }

        static bool Yard(float x, float z) => x > -13 && x < 13 && z > -19 && z < -7;

        // Out in the yard, round the sea side and behind the tower, then back the way it came.
        static readonly Vector2[] Rounds =
        {
            new(-9, -15), new(-3.5f, -16), new(1.5f, -14), new(4.4f, -10.6f), new(9.4f, -7.4f), new(9.8f, -2), new(8.6f, 5), new(3.5f, 9.6f), new(-4, 9), new(-9.5f, 6)
        };
        Vector2 place = new(-9, -15), heading = Vector2.right;
        int goal = 1, direction = 1;
        float presence;

        void Update()
        {
            if (!night.shape || Time.deltaTime <= 0) return;
            if (!player && FindAnyObjectByType<FirstPersonController>() is { } body) player = body.transform;
            if ((Rounds[goal] - place).sqrMagnitude < 3.2f)
            {
                if (goal + direction < 0 || goal + direction >= Rounds.Length) direction = -direction;
                goal += direction;
            }
            var wish = (Rounds[goal] - place).normalized;
            bool near = false;
            if (player && player.position.y < level + 2)
            {
                // It gives way. When he walks at it, it sinks and is somewhere else.
                var away = place + heading * 1.5f - new Vector2(player.position.x, player.position.z);
                near = away.magnitude < settings.shapeDistance;
                if (away.magnitude < settings.shapeDistance * 1.8f) wish = (wish + away.normalized * (1.6f * (1 - away.magnitude / (settings.shapeDistance * 1.8f)) + .3f)).normalized;
            }
            heading = ((Vector2)Vector3.RotateTowards(heading, wish, 34 * Mathf.Deg2Rad * Time.deltaTime, 0)).normalized;
            if (heading.sqrMagnitude < .5f) heading = Vector2.right;
            var next = place + heading * (settings.shapeSpeed * Time.deltaTime);
            var nose = place + heading * (settings.shapeLength * .4f);
            bool room = Surface(nose.x, nose.y) > settings.yard && Surface(place.x, place.y) > settings.yard;
            place = next;
            presence = Mathf.MoveTowards(presence, near || !room ? 0 : 1, Time.deltaTime * (near ? 1.4f : .45f));
            Shader.SetGlobalVector(BeastId, new(place.x, place.y, heading.x, heading.y));
            Shader.SetGlobalVector(ShapeId, new(presence, settings.shapeLength * .5f, settings.shapeWidth * .5f, 1));
        }
        internal Vector2 ShapeAt => place;
        internal float ShapePresence => presence;
    }

    /// <summary>Anything loose that the water has lifted.</summary>
    internal sealed class Afloat : MonoBehaviour
    {
        internal float draught, turn, reach;
        Vector3 home, push;
        Quaternion rest;
        float phase;
        Transform player;

        void Start()
        {
            home = transform.position;
            rest = transform.rotation;
            phase = home.x * 3.1f + home.z * 1.7f;
        }

        void Update()
        {
            if (Time.deltaTime <= 0 || RisingWater.Current is not { } water) return;
            if (!player && FindAnyObjectByType<FirstPersonController>() is { } body) player = body.transform;
            float t = Time.time * .11f + phase;
            var at = home + push + new Vector3(Mathf.Sin(t) * reach, 0, Mathf.Sin(t * .73f + 1.3f) * reach);
            if (player)
            {
                var off = Vector3.ProjectOnPlane(at - player.position, Vector3.up);
                if (off.magnitude < .85f) push += (off.sqrMagnitude > .001f ? off.normalized : Vector3.right) * (.85f - off.magnitude);
            }
            push = Vector3.MoveTowards(push, Vector3.zero, .05f * Time.deltaTime);
            float top = water.Surface(at.x, at.z);
            if (float.IsNegativeInfinity(top)) { push = Vector3.MoveTowards(push, Vector3.zero, .6f * Time.deltaTime); return; }
            float mid = RisingWater.Swell(at.x, at.z);
            float dx = RisingWater.Swell(at.x + .5f, at.z) - mid, dz = RisingWater.Swell(at.x, at.z + .5f) - mid;
            at.y = Mathf.Lerp(transform.position.y, top + mid - draught, 1 - Mathf.Exp(-5 * Time.deltaTime));
            var lean = Quaternion.FromToRotation(Vector3.up, new Vector3(-dx * 2.4f, 1, -dz * 2.4f));
            transform.SetPositionAndRotation(at, lean * Quaternion.Euler(0, Mathf.Sin(t * .6f) * turn, 0) * rest);
        }
    }
}
