using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLightHouse
{
    /// <summary>
    /// Coastal grass over the open ground. Modelled blades drawn in instanced cells, thick in the fields and against
    /// walls, thin toward the salt, and absent from paths, graves and anything the player can use.
    /// </summary>
    sealed class HarrowMeadow : MonoBehaviour
    {
        const float Cell = 8, Level = -.55f;
        [SerializeField, Range(.2f, 1)] float spacing = .27f;
        [SerializeField, Min(8)] float nearRange = 24;
        [SerializeField, Min(20)] float reach = 78;
        static readonly int Tread = Shader.PropertyToID("_GrassTread");

        sealed class Patch
        {
            public Bounds bounds;
            public readonly Matrix4x4[][] stands = new Matrix4x4[3][];
        }

        readonly List<Patch> patches = new();
        readonly Mesh[] close = new Mesh[3], distant = new Mesh[3];
        readonly Vector4[] feet = new Vector4[4];
        readonly Plane[] frustum = new Plane[6];
        readonly List<Transform> walkers = new();
        Material blades;
        Camera eye;
        float nextSearch;
        internal int Count { get; private set; }

        internal void Grow(IReadOnlyList<Vector4> clearings)
        {
            var source = Resources.Load<Material>("HarrowDress/Meadow");
            var island = GameObject.Find("Harrow Rock Island");
            if (!source || !island || !SystemInfo.supportsInstancing || !island.TryGetComponent<MeshCollider>(out var land)) return;
            blades = new Material(source) { name = "Meadow", enableInstancing = true };
            // Laptops and the low setting keep the near blades and give up some of the horizon.
            if (QualitySettings.names[QualitySettings.GetQualityLevel()] is "Low" or "Mac") { nearRange *= .7f; reach *= .85f; }
            blades.SetFloat("_Reach", reach);
            for (int kind = 0; kind < 3; kind++)
            {
                close[kind] = Tuft(kind, false);
                distant[kind] = Tuft(kind, true);
            }
            var habitat = Habitat(island.GetComponent<MeshRenderer>().sharedMaterial, out int side);
            var box = land.bounds;
            var chance = new System.Random(1857);
            float Roll() => (float)chance.NextDouble();
            var stands = new[] { new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>() };
            for (float cz = box.min.z; cz < box.max.z; cz += Cell)
            for (float cx = box.min.x; cx < box.max.x; cx += Cell)
            {
                float low = 99, high = -99;
                foreach (var stand in stands) stand.Clear();
                for (float z = cz; z < cz + Cell; z += spacing)
                for (float x = cx; x < cx + Cell; x += spacing)
                {
                    float px = x + Roll() * spacing, pz = z + Roll() * spacing, pick = Roll(), size = Roll(), turn = Roll() * 360;
                    var zone = habitat == null ? default : habitat[
                        Mathf.Clamp((int)((pz / 100 + .5f) * side), 0, side - 1) * side + Mathf.Clamp((int)((px / 100 + .5f) * side), 0, side - 1)];
                    float path = zone.r / 255f, pines = zone.g / 255f, walls = zone.b / 255f;
                    if (path > .42f + .2f * size) continue;
                    // Thickets with thin places between them, never an even lawn.
                    float broad = Mathf.PerlinNoise(px * .085f + 40, pz * .085f + 70), fine = Mathf.PerlinNoise(px * .41f + 9, pz * .41f + 3);
                    float cover = Mathf.Clamp01(.60f + 1.1f * (broad - .42f) + .6f * (fine - .45f) + .2f * walls) * (1 - .4f * pines) * (1 - path);
                    if (pick > cover) continue;
                    if (!Physics.Raycast(new Vector3(px, 9, pz), Vector3.down, out var hit, 14, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                        || hit.collider != land || hit.normal.y < .74f) continue;
                    float above = hit.point.y - Level;
                    if (above < .42f || above < 1.1f && Roll() > (above - .3f) * 1.1f) continue;
                    bool kept = false;
                    foreach (var clear in clearings)
                    {
                        float dx = clear.x - px, dz = clear.z - pz;
                        if (Mathf.Abs(clear.y - hit.point.y) < 2.5f && dx * dx + dz * dz < clear.w * clear.w) { kept = true; break; }
                    }
                    if (kept) continue;
                    // 0 long marram, 1 short turf, 2 dead stalks and seed heads
                    int kind = path > .1f || pines > .5f || cover < .36f ? 1 : fine > .56f && size > .85f ? 2 : broad > .36f || size > .7f ? 0 : 1;
                    float tall = Mathf.Lerp(.62f, 1.22f, size) * (.8f + .5f * broad) * (1 + .22f * walls);
                    var stand = Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, hit.normal, .7f)) * Quaternion.Euler(0, turn, 0);
                    stands[kind].Add(Matrix4x4.TRS(hit.point - Vector3.up * .015f, stand, new Vector3(tall * .95f, tall, tall * .95f)));
                    low = Mathf.Min(low, hit.point.y);
                    high = Mathf.Max(high, hit.point.y);
                }
                if (low > high) continue;
                var patch = new Patch();
                patch.bounds.SetMinMax(new Vector3(cx - .6f, low - .2f, cz - .6f), new Vector3(cx + Cell + .6f, high + 1.4f, cz + Cell + .6f));
                for (int kind = 0; kind < 3; kind++)
                {
                    // Any leading part of the list has to be an even thinning of the whole.
                    var list = stands[kind];
                    for (int i = list.Count - 1; i > 0; i--) { int j = chance.Next(i + 1); (list[i], list[j]) = (list[j], list[i]); }
                    patch.stands[kind] = list.ToArray();
                    Count += list.Count;
                }
                patches.Add(patch);
            }
        }

        static Color32[] Habitat(Material ground, out int side)
        {
            side = 256;
            var map = ground && ground.HasProperty("_Habitat") ? ground.GetTexture("_Habitat") : null;
            if (!map) return null;
            var target = RenderTexture.GetTemporary(side, side, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var before = RenderTexture.active;
            Graphics.Blit(map, target);
            RenderTexture.active = target;
            var copy = new Texture2D(side, side, TextureFormat.RGBA32, false, true);
            copy.ReadPixels(new Rect(0, 0, side, side), 0, 0);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(target);
            var pixels = copy.GetPixels32();
            Destroy(copy);
            return pixels;
        }

        static Mesh Tuft(int kind, bool far)
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var traits = new List<Color>();
            var faces = new List<int>();
            var roll = new System.Random(71 + kind * 13);
            float Unit() => (float)roll.NextDouble();
            int count = (kind switch { 0 => 17, 1 => 17, _ => 7 }) / (far ? 3 : 1);
            int steps = far ? 1 : 3;
            for (int b = 0; b < count; b++)
            {
                float angle = (b + Unit() * .8f) / count * Mathf.PI * 2, spread = Mathf.Sqrt(Unit()) * (kind == 1 ? .24f : .15f);
                var outward = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                var across = Quaternion.Euler(0, Unit() * 110 - 55, 0) * Vector3.Cross(Vector3.up, outward);
                bool stalk = kind == 2 && b % 2 == 0;
                float tall = kind switch { 0 => .34f + .26f * Unit(), 1 => .14f + .16f * Unit(), _ => stalk ? .62f + .26f * Unit() : .24f + .2f * Unit() };
                float arch = tall * (stalk ? .16f : kind == 0 ? .34f + .55f * Unit() : .3f + .5f * Unit());
                float wide = (stalk ? .0042f : kind == 1 ? .0082f : .0098f) * (far ? 3.4f : 1);
                var trait = new Color(Unit(), stalk ? 1 : Unit() * (kind == 2 ? 1.2f : .9f), 0, 1);
                int start = points.Count;
                for (int s = 0; s <= steps; s++)
                {
                    float t = s / (float)steps;
                    var spine = outward * (spread + arch * t * t) + Vector3.up * tall * (t - .22f * t * t * (arch / tall));
                    var face = Vector3.Cross(across, Vector3.up * tall + outward * (2 * arch * t)).normalized;
                    float w = wide * (s == steps && !stalk ? 0 : 1 - .45f * t);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        points.Add(spine + across * (side * w));
                        // A little curl across the blade gives it a lit edge and a dark one.
                        normals.Add((face + across * (side * .55f)).normalized);
                        uvs.Add(new Vector2(side * .5f + .5f, t));
                        traits.Add(trait);
                    }
                    if (s == 0) continue;
                    int k = points.Count - 4;
                    faces.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 });
                }
                if (!stalk) continue;
                // The seed head, two crossed leaves.
                var tip = (points[^1] + points[^2]) * .5f;
                trait.b = 1;
                for (int leaf = 0; leaf < (far ? 1 : 2); leaf++)
                {
                    var flat = Quaternion.Euler(0, leaf * 90, 0) * across;
                    int k = points.Count;
                    points.AddRange(new[] { tip - Vector3.up * .03f, tip + flat * .006f + Vector3.up * .015f, tip - flat * .006f + Vector3.up * .015f, tip + Vector3.up * .085f + outward * .02f });
                    for (int q = 0; q < 4; q++) { normals.Add(Vector3.Cross(flat, Vector3.up)); uvs.Add(new Vector2(q == 1 ? 1 : q == 2 ? 0 : .5f, 1)); traits.Add(trait); }
                    faces.AddRange(new[] { k, k + 1, k + 2, k + 1, k + 3, k + 2 });
                }
            }
            var mesh = new Mesh { name = "Tuft " + kind + (far ? " far" : "") };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(traits);
            mesh.SetTriangles(faces, 0);
            mesh.UploadMeshData(true);
            return mesh;
        }

        void LateUpdate()
        {
            if (!blades) return;
            if (!eye || !eye.isActiveAndEnabled) eye = Camera.main;
            if (!eye) return;
            if (Time.time >= nextSearch)
            {
                nextSearch = Time.time + 2;
                walkers.Clear();
                foreach (var body in FindObjectsByType<CharacterController>()) walkers.Add(body.transform);
                foreach (var body in FindObjectsByType<StalkerAI>()) walkers.Add(body.transform);
            }
            for (int i = 0; i < feet.Length; i++)
            {
                feet[i] = new Vector4(0, -999, 0, .5f);
                if (i >= walkers.Count || !walkers[i]) continue;
                feet[i] = walkers[i].position;
                feet[i].w = .62f;
            }
            Shader.SetGlobalVectorArray(Tread, feet);

            var at = eye.transform.position;
            GeometryUtility.CalculateFrustumPlanes(eye, frustum);
            foreach (var patch in patches)
            {
                float away = Mathf.Sqrt(patch.bounds.SqrDistance(at));
                if (away > reach || !GeometryUtility.TestPlanesAABB(frustum, patch.bounds)) continue;
                bool far = away > nearRange;
                float keep = far ? Mathf.Lerp(.66f, .30f, Mathf.InverseLerp(nearRange, reach, away)) : 1;
                var draw = new RenderParams(blades)
                {
                    worldBounds = patch.bounds, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, layer = gameObject.layer
                };
                for (int kind = 0; kind < 3; kind++)
                {
                    int count = Mathf.CeilToInt(patch.stands[kind].Length * keep);
                    for (int start = 0; start < count; start += 500)
                        Graphics.RenderMeshInstanced(draw, (far ? distant : close)[kind], 0, patch.stands[kind], Mathf.Min(500, count - start), start);
                }
            }
        }

        void OnDestroy()
        {
            if (blades) Destroy(blades);
            foreach (var mesh in close) if (mesh) Destroy(mesh);
            foreach (var mesh in distant) if (mesh) Destroy(mesh);
        }
    }
}
