using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLightHouse
{
    // Puts finished objects where the later acts still showed plain plank boxes. Every collider, trigger and
    // save key stays on the original object, so routes, interactions and old saves are untouched.
    public sealed partial class HarrowDressing
    {
        // Same order as tools/art/keeper_pages.py.
        static readonly string[] PageOrder = { "marguerite-wreck", "lighthouse-leash", "wrecker-tally", "crane-observation",
            "keeper-selection", "crane-final-entry", "the-caller", "scrap" };

        static MeshRenderer Block(string name)
        {
            var found = GameObject.Find("/" + name);
            return found && found.TryGetComponent<MeshRenderer>(out var r) && r.enabled &&
                found.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh && f.sharedMesh.name == "Cube" ? r : null;
        }

        Transform Stand(MeshRenderer box, Mesh mesh, Vector3 at, Quaternion turn, params Material[] skins)
        {
            var piece = Set(mesh.name, mesh, skins[0], at, turn);
            piece.GetComponent<MeshRenderer>().sharedMaterials = skins;
            box.enabled = false;
            return piece;
        }

        // The parchment's coarse grain suits a map on a wall. On a hand-sized page it read as pebbles.
        Material Smooth(string id, Color tint)
        {
            var mat = Tinted(id, Paper(Finish("old_wood_floor")[0]), tint, .10f);
            foreach (string depth in new[] { "_BumpScale", "_DetailNormalMapScale" }) if (mat.HasProperty(depth)) mat.SetFloat(depth, 0);
            foreach (string map in new[] { "_BumpMap", "_DetailNormalMap", "_DetailAlbedoMap" }) if (mat.HasProperty(map)) mat.SetTexture(map, null);
            mat.SetTexture("_BaseMap", null);
            mat.DisableKeyword("_NORMALMAP");
            return mat;
        }

        void Refit(int act)
        {
            var iron = Tinted("Prop iron", Finish("Metal063")[0], new(.27f, .255f, .24f), .34f);
            iron.SetTexture("_Mask", Finish("old_wood_floor")[0].GetTexture("_Mask"));
            var paint = Tinted("Engine paint", iron, new(.13f, .205f, .165f), .40f);
            var rack = Tinted("Rack paint", iron, new(.20f, .215f, .21f), .30f);
            var brass = Tinted("Prop brass", iron, new(.50f, .36f, .16f), .52f);
            var dial = Smooth("Prop dial", new(.62f, .57f, .44f));
            var wood = Weathered("Prop timber", "weathered_brown_planks", new(.50f, .41f, .33f));
            var grey = Weathered("Yard timber", "wood_planks_grey", new(.46f, .43f, .39f));

            // The generator bay of Act III already holds a finished engine.
            if (Block("Flooded Generator") is { } plant)
            {
                if (GameObject.Find("Diesel generator assembly")) plant.enabled = false;
                else Stand(plant, Build("diesel", HarrowJoinery.Generator), plant.bounds.center, plant.transform.rotation, paint, iron, brass, dial);
            }
            if (Block("Generator room partition") is { } wall)
                Stand(wall, Build("screen", () => HarrowJoinery.Screen(wall.bounds.size.z, wall.bounds.size.y)),
                    wall.bounds.center - Vector3.up * wall.bounds.extents.y, Quaternion.identity, grey, iron);

            if (Block("Hidden signal transmitter") is { } set)
            {
                var valves = Tinted("Warm valves", Paper(iron), new(1, .55f, .22f), .7f);
                valves.EnableKeyword("_EMISSION");
                valves.SetColor("_EmissionColor", new Color(1, .36f, .10f) * 1.6f);
                // It stood waist deep in the headland. Lift it onto the ground, face it to the tower and give it a roof.
                var at = set.transform.position;
                float ground = Below(set, 6, out var rest) ? rest.point.y : at.y - .7f;
                set.transform.position = at = new(at.x, ground + .77f, at.z);
                var facing = Quaternion.Euler(0, Mathf.Atan2(at.x, at.z) * Mathf.Rad2Deg, 0);
                Stand(set, Build("transmitter", HarrowJoinery.Transmitter), at, facing, rack, iron, brass, dial, valves);
                Set("Lean-to", Build("leanto", HarrowJoinery.LeanTo), grey, at - Vector3.up * .77f, facing)
                    .GetComponent<MeshRenderer>().sharedMaterials = new[] { grey, iron };
            }

            if (Block("Crane's Desk") is { } desk && desk.TryGetComponent<BoxCollider>(out var solid))
            {
                var b = desk.bounds;
                float foot = b.min.y;
                Stand(desk, Build("desk", () => HarrowJoinery.Desk(b.size.x, b.size.z, .76f)), new(b.center.x, foot, b.center.z),
                    Quaternion.Euler(0, b.center.z > 0 ? 0 : 180, 0), wood, brass, Smooth("Desk paper", new(.55f, .48f, .35f)), leather ? leather : wood);
                // The desk is taller than the block was. Its collider follows it up from the same floor.
                float rise = .76f / Mathf.Max(.01f, desk.transform.lossyScale.y);
                solid.size = new(solid.size.x, rise, solid.size.z);
                solid.center = new(solid.center.x, rise * .5f - .5f, solid.center.z);
            }

            // Unused blocks from the first layout, buried in the drum wall or hanging over the yard.
            foreach (var r in FindObjectsByType<MeshRenderer>())
            {
                if (r.transform.parent || !r.enabled) continue;
                if (r.name is "Rotating lamp beam placeholder" or "Lamp charge gauge") r.enabled = false;
                else if (r.name.StartsWith("Upper window ") && r.bounds.center.x > 9)
                {
                    r.enabled = false;
                    if (r.TryGetComponent<Collider>(out var hull)) hull.enabled = false;
                }
            }

            var kit = PlayerKit.Current;
            if (kit && kit.fuelCan)
                foreach (var fuel in FindObjectsByType<FuelCan>())
                {
                    if (!fuel.TryGetComponent<MeshRenderer>(out var box) || !box.enabled || box.bounds.size.y < .9f) continue;
                    if (!Below(box, 3, out var floor)) continue;
                    fuel.transform.localScale *= .55f;
                    fuel.transform.position = floor.point + Vector3.up * .275f;
                    var can = Instantiate(kit.fuelCan, floor.point, Quaternion.Euler(0, 205, 0));
                    can.transform.SetParent(fuel.transform, true);
                    box.enabled = false;
                    fuel.Grip(can.TryGetComponent<GameplayPropVisual>(out var visual) ? visual.Anchor("CarryGrip") : null);
                }

            var room = GameObject.Find("Keeper Bedroom Quarters Furnishings");
            var belly = room ? room.transform.Find("Potbelly Stove Belly") : null;
            if (belly && belly.TryGetComponent<MeshRenderer>(out var pot) && pot.enabled)
            {
                var embers = Tinted("Stove coals", Paper(iron), new(.9f, .25f, .05f), .1f);
                embers.EnableKeyword("_EMISSION");
                embers.SetColor("_EmissionColor", new Color(1, .30f, .05f) * 2.2f);
                var foot = pot.bounds.center;
                Stand(pot, Build("stove", HarrowJoinery.Stove), new(foot.x, 6.60f, foot.z), Quaternion.Euler(0, 200, 0), iron, embers);
                foreach (var part in new[] { "Potbelly Stove Top Cap", "Stove Hearth Base" })
                    if (room.transform.Find(part) is { } old && old && old.TryGetComponent<MeshRenderer>(out var spare)) spare.enabled = false;
            }

            var bed = GameObject.Find("Hiding Spots/crane-bed");
            if (bed && bed.TryGetComponent<MeshRenderer>(out var chest) && chest.enabled)
            {
                var b = chest.bounds;
                Stand(chest, Build("seachest", () => HarrowJoinery.SeaChest(b.size)), new(b.center.x, b.min.y, b.center.z), Quaternion.Euler(0, 270, 0), wood, iron, wood);
            }

            if (Block("Crane Room Key") is { } key)
                Stand(key, Build("roomkey", HarrowJoinery.RoomKey), key.bounds.center - Vector3.up * key.bounds.extents.y, Quaternion.Euler(0, 28, 0), iron)
                    .SetParent(key.transform, true);

            // The photograph stood in a slab of planking, and in the last act the slab filled half the room.
            if (GameObject.Find("Family Photo") is { } photo && photo.TryGetComponent<MeshRenderer>(out var frame) && frame.enabled)
            {
                var size = frame.bounds.size;
                if (size.y > .6f)
                {
                    photo.transform.localScale = new(.22f, .26f, .04f);
                    photo.transform.rotation = Quaternion.Euler(350, 20, 0);
                }
                frame.sharedMaterial = Tinted("Photo frame", wood, new(.20f, .115f, .07f), .38f);
                frame.sharedMaterial.SetTextureScale("_BaseMap", new(.18f, .18f));
            }

            // The striker ran straight through the lens. Cut it back to a knob on the housing.
            foreach (var r in FindObjectsByType<MeshRenderer>())
                if (r.name == "Lamp ignition handle")
                {
                    r.transform.localScale = Vector3.Scale(r.transform.localScale, new(.5f, .32f, .5f));
                    r.transform.position += Vector3.back * .085f;
                }
        }

        static bool Below(MeshRenderer of, float reach, out RaycastHit best)
        {
            best = default;
            var from = new Vector3(of.bounds.center.x, of.bounds.max.y + .6f, of.bounds.center.z);
            float near = float.PositiveInfinity;
            foreach (var hit in Physics.RaycastAll(from, Vector3.down, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!hit.collider.transform.IsChildOf(of.transform) && hit.distance < near) { near = hit.distance; best = hit; }
            return best.collider;
        }

        // Pages settle one frame late, after each pickup has found its own place.
        IEnumerator Start()
        {
            yield return null;
            var sheet = Resources.Load<Texture2D>(Bank + "KeeperPages");
            if (!sheet) yield break;
            var written = Smooth("Keeper pages", Color.white);
            written.SetTexture("_BaseMap", sheet);
            written.SetTextureScale("_BaseMap", Vector2.one);
            if (written.HasProperty("_Mapping")) written.SetFloat("_Mapping", 0);
            int turn = 0;
            foreach (var pickup in FindObjectsByType<LogbookPickup>())
                Lay(pickup, written, turn++);
        }

        internal void Lay(LogbookPickup pickup, Material written, int turn)
        {
            if (!pickup.TryGetComponent<Collider>(out var reach)) return;
            if (pickup.TryGetComponent<MeshRenderer>(out var old)) old.enabled = false;
            int cell = System.Array.IndexOf(PageOrder, pickup.PageId);
            if (cell < 0) cell = PageOrder.Length - 1;
            var t = pickup.transform;
            // Two of the last night's pages were left hanging in the air, and one inside the fuel can.
            reach.enabled = false;
            foreach (var fuel in FindObjectsByType<FuelCan>())
                if ((fuel.transform.position - t.position).sqrMagnitude < .5f) t.position += new Vector3(-.2f, .6f, .75f);
            Physics.SyncTransforms();
            var extent = reach.bounds.extents.y > 0 ? reach.bounds.extents.y : .04f;
            var from = t.position + Vector3.up * .25f;
            const QueryTriggerInteraction solid = QueryTriggerInteraction.Ignore;
            bool outside = !Physics.Raycast(from, Vector3.up, 30, Physics.DefaultRaycastLayers, solid);
            bool rests = Physics.Raycast(from, Vector3.down, out var rest, 5, Physics.DefaultRaycastLayers, solid);
            reach.enabled = true;
            if (!rests) return;

            // Outdoors nothing lies loose in that wind: nailed up if there is a wall in reach, or weighted, or bottled.
            if (outside && cell == 2 && Wall(rest.point + Vector3.up * 1.35f, out var plank))
            {
                t.SetPositionAndRotation(plank.point + plank.normal * .03f, Quaternion.LookRotation(Vector3.up, plank.normal));
                t.localScale = new(.42f, .06f, .5f);
                Sheet(plank.point + plank.normal * .004f, Quaternion.LookRotation(Vector3.up, plank.normal) * Quaternion.Euler(0, 3, 0), .55f);
                var nail = Tinted("Prop iron", Finish("Metal063")[0], new(.27f, .255f, .24f), .34f);
                Set("Nail", Build("nail", HarrowJoinery.Nail), nail, plank.point + plank.normal * .008f + Vector3.up * .125f, Quaternion.LookRotation(plank.normal)).SetParent(t, true);
                return;
            }
            t.position = new(t.position.x, rest.point.y + extent + .012f, t.position.z);
            var lie = Quaternion.FromToRotation(Vector3.up, rest.normal) * Quaternion.Euler(0, turn * 67 % 40 - 20, 0);
            Sheet(rest.point + rest.normal * .006f, lie, outside ? .35f : 1);
            if (!outside) return;
            if (cell == 0)
            {
                var glass = Tinted("Bottle glass", Paper(written), new(.07f, .13f, .09f), .86f);
                var cork = Tinted("Bottle cork", Paper(written), new(.36f, .24f, .14f), .1f);
                var bottle = Set("Bottle", Build("bottle", HarrowJoinery.Bottle), glass, rest.point + lie * new Vector3(.02f, .004f, .09f), lie * Quaternion.Euler(0, 25, 0));
                bottle.GetComponent<MeshRenderer>().sharedMaterials = new[] { glass, cork, Smooth("Desk paper", new(.55f, .48f, .35f)) };
                bottle.SetParent(t, true);
            }
            else
                Place("coast_rocks_01", transform, rest.point + lie * new Vector3(.055f, .035f, .085f), new(.13f, .085f, .11f), lie * Quaternion.Euler(0, 130, 0));

            void Sheet(Vector3 at, Quaternion turned, float curl)
            {
                var page = Set("Page", Build("page" + cell + curl, () => HarrowJoinery.Page(cell, curl)), written, at, turned);
                page.SetParent(t, true);
            }
        }

        /// <summary>The timber the keeper kept beside the balcony door, dropped across it.</summary>
        internal static GameObject DoorBar(Vector3 door, Vector3 inward, float width)
        {
            var dress = FindAnyObjectByType<HarrowDressing>();
            var bar = new GameObject("Balcony door bar", typeof(MeshFilter), typeof(MeshRenderer));
            bar.transform.SetPositionAndRotation(door + inward * .11f, Quaternion.LookRotation(inward));
            bar.GetComponent<MeshFilter>().sharedMesh = HarrowJoinery.DoorBar(width + .34f);
            if (dress) bar.GetComponent<MeshRenderer>().sharedMaterials = new[]
            {
                dress.Tinted("Door bar oak", dress.Finish("old_wood_floor")[0], new(.46f, .38f, .29f), .16f),
                dress.Tinted("Door bar iron", dress.Finish("Metal063")[0], new(.24f, .235f, .225f), .3f)
            };
            return bar;
        }

        /// <summary>A thing of iron and oak that the storm needs, dressed like the rest of the house.</summary>
        internal static GameObject Ironwork(string name, Mesh mesh, Vector3 at, Quaternion turned)
        {
            var dress = FindAnyObjectByType<HarrowDressing>();
            var thing = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            thing.transform.SetPositionAndRotation(at, turned);
            thing.GetComponent<MeshFilter>().sharedMesh = mesh;
            if (dress) thing.GetComponent<MeshRenderer>().sharedMaterials = new[]
            {
                dress.Tinted("Storm iron", dress.Finish("Metal063")[0], new(.30f, .285f, .26f), .34f),
                dress.Tinted("Storm boards", dress.Finish("old_wood_floor")[0], new(.34f, .30f, .25f), .14f)
            };
            return thing;
        }

        static bool Wall(Vector3 from, out RaycastHit best)
        {
            best = default;
            float near = 1.9f;
            for (int i = 0; i < 16; i++)
                if (Physics.Raycast(from, Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward, out var hit, near, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                    Mathf.Abs(hit.normal.y) < .15f)
                {
                    near = hit.distance;
                    best = hit;
                }
            return best.collider;
        }
    }
}
