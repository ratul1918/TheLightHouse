using UnityEngine;
using UnityEngine.Rendering;

namespace TheLightHouse
{
    // The last things that still looked like blocks: the gallery door, the slit windows seen from the yard,
    // the bedside table and the wall that stood black at night. Visual only, the originals keep their colliders.
    public sealed partial class HarrowDressing
    {
        [Header("Yard wall lamps")]
        [SerializeField, Min(0)] float yardLampStrength = 2.6f;
        [SerializeField, Min(0)] float yardLampReach = 7.5f;

        void Mend(int act)
        {
            var iron = Tinted("Prop iron", Finish("Metal063")[0], new(.27f, .255f, .24f), .34f);
            var leaf = GameObject.Find("Balcony Door Leaf");
            if (leaf && leaf.TryGetComponent<MeshRenderer>(out var door) && leaf.TryGetComponent<MeshFilter>(out var shape))
            {
                var scale = leaf.transform.lossyScale;
                shape.sharedMesh = Build("gallery door", () => HarrowJoinery.PlankDoor(scale));
                door.sharedMaterial = Weathered("Gallery door", "weathered_brown_planks", new(.27f, .215f, .17f));
            }
            foreach (string part in new[] { "Balcony Door Jamb L", "Balcony Door Jamb R", "Balcony Door Lintel" })
                if (GameObject.Find(part) is { } post && post.TryGetComponent<MeshRenderer>(out var metal))
                    metal.sharedMaterial = Tinted("Gallery door frame", iron, new(.16f, .165f, .16f), .12f);
            // The kitchen's cupboard doors were bare black board in the same plane as the planks behind them.
            if (GameObject.Find("Kitchen") is { } kitchen && kitchen.transform.Find("Recess") is { } board &&
                board.TryGetComponent<MeshRenderer>(out var face))
            {
                face.sharedMaterial = Tinted("Cupboard doors", Finish("weathered_brown_planks")[0], new(.30f, .225f, .165f), .14f);
                if (face.sharedMaterial.HasProperty("_Mapping")) face.sharedMaterial.SetFloat("_Mapping", 1);
                board.position += Vector3.right * .008f;
            }
            Slits(act, iron);
            Bedside();
            Study();
            // One lamp for each length of wall the player walks past.
            YardLamp(new(-9, 1.55f, -13), Vector3.left, act, iron);
            YardLamp(new(-9, 1.55f, -16.4f), Vector3.left, act, iron);
            if (act == 3) foreach (float side in galleryLamps) GalleryLamp(side);
        }

        [Header("Storm lamps on the gallery")]
        [Tooltip("Degrees round the tower from the north, where somebody left a lamp standing at the foot of the rail.")]
        [SerializeField] float[] galleryLamps = { 75, 195, 290 };
        [SerializeField, Min(0)] float galleryLampStrength = 1.7f, galleryLampReach = 5.5f;

        // Low and warm, so that the boards, the rail and the man who walks past them have an edge in the storm.
        void GalleryLamp(float side)
        {
            var away = Quaternion.Euler(0, side, 0) * Vector3.forward;
            StormLamp("Gallery storm lamp", away * 5.72f + Vector3.up * 26.5f, away, galleryLampStrength, galleryLampReach);
        }

        void Lantern(int act)
        {
            var crane = act >= 4 ? FindAnyObjectByType<CraneAnimation>(FindObjectsInactive.Include) : null;
            if (!crane) return;
            var lamp = new GameObject("Crane's lamp").AddComponent<CraneLantern>();
            lamp.transform.SetParent(transform, false);
            lamp.Wear(crane);
            Place("Lantern_01", lamp.Pin, new(0, -.15f, 0), new(.125f, .29f, .11f), Quaternion.identity);
        }

        /// <summary>A lamp somebody has stood on the floor, with its back to the given side.</summary>
        internal void StormLamp(string title, Vector3 foot, Vector3 away, float strength, float reach)
        {
            if (!Place("Lantern_01", transform, foot + Vector3.up * .23f, new(.2f, .46f, .175f), Quaternion.LookRotation(-away))) return;
            var glow = new GameObject(title).AddComponent<Light>();
            glow.transform.SetParent(transform, false);
            glow.transform.position = foot - away * .22f + Vector3.up * .42f;
            glow.type = LightType.Point;
            glow.color = new(1, .64f, .33f);
            glow.intensity = strength;
            glow.range = reach;
            glow.shadows = LightShadows.None;
        }

        void Slits(int act, Material iron)
        {
            var shader = Resources.Load<Shader>("HarrowPane");
            if (!shader) return;
            var stone = Tinted("Window stone", Finish("rustic_stone_wall")[0], new(.50f, .49f, .46f), .16f);
            foreach (var r in FindObjectsByType<MeshRenderer>())
            {
                if (!r.enabled) continue;
                if (r.name.StartsWith("Slit Window Surround")) { r.enabled = false; continue; }
                if (!r.name.StartsWith("Dark Slit Window")) continue;
                var at = r.bounds.center;
                string id = "Tower pane " + Mathf.RoundToInt(at.y);
                if (!variants.TryGetValue(id, out var glass))
                {
                    glass = new Material(shader) { name = id };
                    glass.SetVector("_Room", new(0, at.y, 0, 0));
                    // Stairwell light behind old glass. Not every landing is lit.
                    glass.SetColor("_Warm", act == 1 ? new Color(.045f, .05f, .05f) :
                        at.y is > 14 and < 19 ? new Color(.035f, .03f, .024f) : new Color(.34f, .19f, .075f));
                    glass.SetFloat("_Night", Mathf.InverseLerp(1, 3, act));
                    variants[id] = glass;
                }
                r.sharedMaterial = glass;
                var frame = Set("Slit frame", Build("slit frame", HarrowJoinery.SlitFrame), stone, at, Quaternion.LookRotation(new(at.x, 0, at.z)));
                frame.GetComponent<MeshRenderer>().sharedMaterials = new[] { stone, iron };
            }
        }

        void Bedside()
        {
            var room = GameObject.Find("Keeper Bedroom Quarters Furnishings");
            var foot = room ? room.transform.Find("Bedside Lamp Base") : null;
            var shade = room ? room.transform.Find("Bedside Lamp Shade") : null;
            if (foot && shade && foot.TryGetComponent<MeshRenderer>(out var old) && old.enabled)
            {
                // Clear glass over a stub of brass read as a tube hanging in the air.
                var at = new Vector3(old.bounds.center.x + .04f, old.bounds.min.y, old.bounds.center.z - .29f);
                if (Place("Lantern_01", transform, at + Vector3.up * .17f, new(.15f, .34f, .13f), Quaternion.Euler(0, 25, 0)))
                {
                    old.enabled = false;
                    if (shade.TryGetComponent<MeshRenderer>(out var tube)) tube.enabled = false;
                }
            }
            foreach (Transform piece in transform)
                if (piece.name == "painted_wooden_cabinet")
                    foreach (var part in piece.GetComponentsInChildren<MeshRenderer>())
                        part.sharedMaterial = Tinted("Stained nightstand", part.sharedMaterial, new(.33f, .245f, .18f), .3f);
        }

        // Crane's study: jars like white plastic, a chair that was only a seat and a rail, papers burning white.
        void Study()
        {
            var room = GameObject.Find("Floor 2 Interior Study Furnishings");
            if (room)
            {
                Bounds? chair = null;
                foreach (Transform t in room.transform)
                {
                    if (!t.TryGetComponent<MeshRenderer>(out var r) || !r.enabled) continue;
                    if (t.name.StartsWith("Specimen Jar"))
                        r.sharedMaterial = Tinted("Jar glass", Paper(r.sharedMaterial), t.name.EndsWith("2") ? new(.16f, .10f, .045f) : new(.085f, .12f, .10f), .82f);
                    else if (t.name == "Oil Lamp Glass Chimney")
                    {
                        var warm = Tinted("Sooted chimney", Paper(r.sharedMaterial), new(.30f, .17f, .07f), .8f);
                        warm.EnableKeyword("_EMISSION");
                        warm.SetColor("_EmissionColor", new Color(1, .42f, .11f) * .55f);
                        r.sharedMaterial = warm;
                    }
                    else if (t.name is "Nautical Chart Spread" or "Logbook Left Page" or "Logbook Right Page")
                    {
                        var own = r.sharedMaterial;
                        r.sharedMaterial = Tinted("Study " + own.name, own, new(.36f, .32f, .25f), .06f);
                    }
                    else if (t.name is "Armchair Seat" or "Chair Back Top Rail")
                    {
                        if (chair is { } so) { so.Encapsulate(r.bounds); chair = so; } else chair = r.bounds;
                        r.enabled = false;
                    }
                }
                if (chair is { } b)
                {
                    var from = new Vector3(b.center.x, b.max.y, b.center.z);
                    float floor = Physics.Raycast(from, Vector3.down, out var rest, 2.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && rest.point.y < 3.7f ? rest.point.y : 3.36f;
                    Place("painted_wooden_chair_02", transform, new(b.center.x, floor + .48f, b.center.z), new(.5f, .96f, .5f), Quaternion.Euler(0, 192, 0));
                }
            }
            var rope = GameObject.Find("Coiled Hawser Rope");
            if (rope && rope.TryGetComponent<MeshRenderer>(out var disc) && disc.enabled)
            {
                Set("Hawser coil", Build("coil", HarrowJoinery.Coil), Tinted("Coiled hemp", Paper(disc.sharedMaterial), new(.30f, .235f, .15f), .05f),
                    disc.bounds.center, rope.transform.rotation);
                disc.enabled = false;
            }
        }

        void YardLamp(Vector3 from, Vector3 way, int act, Material iron)
        {
            if (!Physics.Raycast(from, way, out var wall, 7, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                Mathf.Abs(wall.normal.y) > .1f) return;
            var facing = Quaternion.LookRotation(wall.normal);
            var hang = wall.point + wall.normal * .24f;
            if (!Place("Lantern_01", transform, hang + Vector3.down * .02f, new(.2f, .46f, .175f), facing)) return;
            Set("Wall bracket", Build("bracket", HarrowJoinery.Bracket), iron, wall.point + Vector3.up * .25f, facing);
            var glow = new GameObject("Yard wall lamp").AddComponent<Light>();
            glow.transform.SetParent(transform, false);
            glow.transform.position = wall.point + wall.normal * .55f;
            glow.type = LightType.Point;
            glow.color = new(1, .64f, .33f);
            glow.intensity = yardLampStrength * (act == 1 ? .5f : 1);
            glow.range = yardLampReach;
            glow.shadows = LightShadows.None;
        }

        Material[] LockerSkins()
        {
            // The iron finish mirrors the sky inside the closed tower, so take its response from the painted wood.
            var plate = Tinted("Locker paint", Finish("Metal063")[0], new(.44f, .50f, .45f), .34f);
            plate.SetTexture("_Mask", Finish("old_wood_floor")[0].GetTexture("_Mask"));
            var iron = Tinted("Locker iron", Finish("Metal063")[0], new(.42f, .36f, .31f), .36f);
            iron.SetTexture("_Mask", Finish("old_wood_floor")[0].GetTexture("_Mask"));
            return new[] { plate, iron, Tinted("Tarred oilskin", Paper(plate), new(.20f, .145f, .045f), .56f) };
        }

        /// <summary>A finished cupboard in place of a plank box. From inside, the old box is still what is seen.</summary>
        void Cupboard(MeshRenderer box, HidingSpot spot, float facing)
        {
            bool wardrobe = box.name is "keeper-wardrobe" or "library-wardrobe";
            var mesh = Build(wardrobe ? "wardrobe" : "plain locker", () => wardrobe ? HarrowJoinery.Wardrobe() : HarrowJoinery.Locker(false, false));
            var skins = wardrobe
                ? new[] { Weathered("Wardrobe oak", "weathered_brown_planks", new(.36f, .25f, .175f)),
                    Tinted("Wardrobe brass", Finish("Metal063")[0], new(.50f, .36f, .16f), .5f) }
                : LockerSkins();
            var shell = new GameObject("Finished cupboard").AddComponent<HarrowLockerTrim>();
            shell.transform.SetParent(transform, false);
            shell.transform.SetPositionAndRotation(box.bounds.center, Quaternion.Euler(0, facing - 90, 0));
            var size = box.bounds.size;
            shell.transform.localScale = wardrobe ? new(size.x / 1.12f, size.y / 2, size.z / 1.12f) : new(size.x / 1.42f, size.y / 2.22f, size.z / 1.42f);
            shell.Shell(spot, mesh, skins, new Renderer[] { box });
        }
    }

    internal static partial class HarrowJoinery
    {
        /// <summary>Dressed stone round a tower slit, with iron glazing bars. Glass at the origin, outside along +Z.</summary>
        internal static Mesh SlitFrame()
        {
            var b = new Builder(2);
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 4; i++)
                    // Long and short blocks, the way a real reveal is toothed into the wall.
                    b.Box(0, new(side * (i % 2 == 0 ? .29f : .27f), -.51f + i * .34f, .01f), new(i % 2 == 0 ? .17f : .13f, .33f, .23f), .1f + i * .21f, i * .3f);
            b.Box(0, new(0, .76f, .02f), new(.80f, .17f, .26f), .3f, .1f);
            b.Box(0, new(0, -.745f, .05f), new(.86f, .13f, .34f), .6f, .4f);
            b.Box(1, new(0, 0, .065f), new(.024f, 1.36f, .024f), .4f, .2f);
            for (int i = -1; i <= 1; i++) b.Box(1, new(0, i * .34f, .062f), new(.42f, .024f, .02f), .4f, .5f);
            return b.Finish("Slit frame", Vector3.one);
        }

        /// <summary>Panelled wardrobe with a cornice and plinth, front along +X, origin at its centre. 1.12 by 2 by 1.12.</summary>
        internal static Mesh Wardrobe()
        {
            var b = new Builder(2);
            void Wood(Vector3 at, Vector3 size, float row) => b.Box(0, at, size, row, row * 2.3f);
            Wood(new(0, .97f, 0), new(1.2f, .06f, 1.2f), .1f);
            Wood(new(0, .92f, 0), new(1.15f, .05f, 1.15f), .3f);
            Wood(new(0, -.95f, 0), new(1.16f, .1f, 1.16f), .5f);
            Wood(new(-.545f, 0, 0), new(.03f, 1.84f, 1.08f), .7f);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 5; i++) Wood(new(-.436f + i * .218f, 0, side * .53f), new(.212f, 1.84f, .03f), .08f + i * .17f);
                Wood(new(0, .82f, side * .55f), new(1.1f, .1f, .02f), .2f);
                Wood(new(0, -.84f, side * .55f), new(1.1f, .12f, .02f), .4f);
                for (int i = 0; i < 3; i++) Wood(new(.522f, 0, side * (.11f + i * .155f)), new(.016f, 1.8f, .15f), .15f + i * .25f + side * .05f);
                foreach (float z in new[] { .042f, .5f }) Wood(new(.546f, 0, side * z), new(.034f, 1.82f, .078f), .35f + z);
                foreach (float y in new[] { -.86f, -.12f, .86f }) Wood(new(.544f, y, side * .27f), new(.03f, .1f, .39f), .6f + y * .2f);
                b.Box(1, new(.566f, -.02f, side * .05f), new(.006f, .09f, .03f), .4f, .2f);
                b.Box(1, new(.585f, -.01f, side * .05f), new(.034f, .026f, .026f), .4f, .4f);
                foreach (float y in new[] { -.62f, .62f }) b.Box(1, new(.566f, y, side * .52f), new(.008f, .1f, .03f), .4f, .6f);
            }
            return b.Finish("Panelled wardrobe", Vector3.one);
        }

        /// <summary>Turns of rope hung on a peg. Axis along Y.</summary>
        internal static Mesh Coil()
        {
            var b = new Builder(1);
            for (int turn = 0; turn < 9; turn++)
            {
                float radius = .135f + (turn * 7 % 5) * .011f, lift = -.05f + turn * .0125f;
                var ring = new Vector2[9];
                for (int i = 0; i < 9; i++)
                {
                    float a = -i / 8f * Mathf.PI * 2;
                    ring[i] = new(radius + Mathf.Cos(a) * .0125f, lift + Mathf.Sin(a) * .0125f);
                }
                int first = b.Mark;
                b.Lathe(0, ring, 28, true);
                // Each turn hangs a little lower than round.
                b.Turn(first, Quaternion.Euler((turn * 5 % 7 - 3) * 1.6f, 0, (turn * 3 % 5 - 2) * 1.8f), Vector3.zero);
            }
            return b.Finish("Hawser coil", Vector3.one);
        }

        /// <summary>Wall arm for a hanging lantern. Wall at the origin, arm along +Z.</summary>
        internal static Mesh Bracket()
        {
            var b = new Builder(1);
            b.Box(0, new(0, -.05f, .008f), new(.07f, .24f, .016f), .4f, .1f);
            b.Box(0, new(0, 0, .14f), new(.022f, .022f, .27f), .4f, .3f);
            int first = b.Mark;
            b.Box(0, Vector3.zero, new(.018f, .018f, .24f), .4f, .5f);
            b.Turn(first, Quaternion.Euler(-45, 0, 0), new(0, -.075f, .09f));
            b.Box(0, new(0, -.02f, .24f), new(.012f, .05f, .012f), .4f, .7f);
            return b.Finish("Lantern bracket", Vector3.one);
        }
    }
}
