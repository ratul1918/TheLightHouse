using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLightHouse
{
    /// <summary>
    /// The climb. Lamps with fittings, the speaking tube and feed pipes, the clockwork weight in the well, slit windows
    /// and what the keeper chalked between them. Visual only: nothing here can be used, blocks the stairs or makes noise the AI hears.
    /// </summary>
    sealed partial class HarrowDressing
    {
        const float DrumRadius = 4.99f;
        [SerializeField, ColorUsage(false, true)] Color cottageBlind = new(.72f, .40f, .155f);
        [SerializeField, Range(1, 4)] float stormStairs = 2.3f;
        static Vector3 Drum(float degrees, float height, float radius = DrumRadius) =>
            Quaternion.Euler(0, degrees, 0) * Vector3.forward * radius + Vector3.up * height;

        /// <summary>The cottage windows were black boards inside and the kitchenware was plain white.</summary>
        void Glaze(int act)
        {
            var shader = Resources.Load<Shader>("HarrowPane");
            Material storm = null;
            foreach (var r in FindObjectsByType<MeshRenderer>())
                if (r.sharedMaterial && r.sharedMaterial.name.StartsWith("Storm Glass")) { storm = r.sharedMaterial; break; }
            foreach (var r in FindObjectsByType<MeshRenderer>())
            {
                if (!r.sharedMaterial) continue;
                string room = r.transform.parent ? r.transform.parent.name : "";
                if (shader && room == "Architecture" && r.name == "Recess") r.enabled = false;
                else if (shader && room == "Architecture" && r.name == "Warm Cottage Glass")
                {
                    var glass = new Material(shader) { name = "Cottage pane" };
                    glass.SetColor("_Warm", cottageBlind);
                    glass.SetFloat("_Night", Mathf.InverseLerp(1, 3, act));
                    variants["Cottage pane"] = r.sharedMaterial = glass;
                }
                else if (storm && r.name == "Headland-facing window")
                {
                    r.sharedMaterial = storm;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                }
                else if (r.sharedMaterial.name == "Cottage Ceramic")
                    r.sharedMaterial = Tinted("Chipped enamel", r.sharedMaterial, new(.40f, .375f, .315f), .42f);
            }
        }

        /// <summary>The boat shed stood open to the rain above its walls, and the long walls came up through the slates.</summary>
        void Roof()
        {
            var shed = GameObject.Find("Weathered Coastal Boat Shed");
            var front = shed ? shed.transform.Find("Wall West Lintel") : null;
            var back = shed ? shed.transform.Find("Wall East (Back)") : null;
            if (!front || !back) return;
            foreach (Transform part in shed.transform)
                if (part.name.StartsWith("Roof ")) part.position += Vector3.up * .47f;
            var boards = front.GetComponent<MeshRenderer>().sharedMaterial;
            foreach (var wall in new[] { front, back })
            {
                var b = wall.GetComponent<MeshRenderer>().bounds;
                Set("Shed gable", Build("gable", () => HarrowJoinery.Gable(3, 1.62f, .2f)), boards,
                    new Vector3(b.center.x, b.max.y - .01f, b.center.z), Quaternion.identity);
            }
        }

        void Climb(int act)
        {
            Glaze(act);
            Roof();
            var stairs = GameObject.Find("Upper Tower Spiral");
            if (!stairs) return;
            var iron = Tinted("Stairwell iron", Finish("Metal063")[0], new(.30f, .285f, .265f), .32f);
            iron.SetTexture("_Mask", Finish("old_wood_floor")[0].GetTexture("_Mask"));
            var brass = Tinted("Stairwell brass", iron, new(.52f, .37f, .16f), .5f);
            var hemp = Tinted("Hoist rope", Paper(iron), new(.29f, .235f, .155f), .08f);
            var lead = Tinted("Clock weight", iron, new(.20f, .205f, .21f), .34f);
            var well = new GameObject("Stairwell").AddComponent<HarrowStairwell>();
            well.transform.SetParent(transform, false);

            // Each bare point of light in the well gets a fitting on the wall, where a keeper could reach it.
            int lit = 0;
            foreach (var light in stairs.GetComponentsInChildren<Light>())
            {
                if (light.name != "Upper stair bulkhead light") continue;
                float side = 40 + lit++ * 145;
                Fitting(side, light.transform.position.y + .6f, light);
            }
            // Dead ones between until the storm. Then the keeper lights every landing.
            Fitting(250, 14.6f, act >= 3 ? Lit("Landing light", stairs.transform) : null);
            Fitting(95, 20.4f, act >= 3 ? Lit("Landing light", stairs.transform) : null, act == 3);

            static Light Lit(string name, Transform under)
            {
                var light = new GameObject(name).AddComponent<Light>();
                light.transform.SetParent(under, false);
                light.type = LightType.Point;
                light.color = new(1, .74f, .44f);
                light.intensity = 1.9f;
                light.shadows = LightShadows.None;
                return light;
            }

            void Fitting(float side, float height, Light light, bool upper = false)
            {
                var glass = Tinted(light ? "Stair lamp lit" : "Stair lamp dead", Paper(iron), light ? new(1, .78f, .45f) : new(.10f, .095f, .08f), .7f);
                if (light)
                {
                    glass.EnableKeyword("_EMISSION");
                    glass.SetColor("_EmissionColor", new Color(1, .58f, .24f) * 2.1f);
                }
                var at = Drum(side, height);
                var lamp = Set("Stair lamp", Build("stairlamp", HarrowJoinery.StairLamp), iron, at, Quaternion.LookRotation(-Drum(side, 0)));
                lamp.GetComponent<MeshRenderer>().sharedMaterials = new[] { iron, glass };
                if (!light) return;
                light.transform.position = Drum(side, height - .05f, 4.1f);
                light.range = act >= 3 ? 13.5f : 9.5f;
                if (act >= 3) light.intensity *= stormStairs;
                well.Tend(light, lamp.GetComponent<MeshRenderer>(), act);
                if (upper) well.Mark();
            }

            // Two pipes and a speaking tube run the height of the drum behind the handrail.
            for (int i = 0; i < 2; i++)
            {
                int kind = i;
                float side = i == 0 ? 158 : 302;
                Set("Riser", Build("riser" + i, () => HarrowJoinery.Riser(kind == 0 ? 2 : 1, 18.6f)), i == 0 ? iron : brass,
                    Drum(side, 7.1f, 4.95f), Quaternion.LookRotation(-Drum(side, 0)));
            }

            // The weight that turned the lens before the dynamo came. It hangs where it stopped.
            var fall = Set("Clock weight line", Build("weightline", () => HarrowJoinery.WeightLine(14.4f)), hemp, new(0, 26.1f, 0), Quaternion.identity);
            fall.SetParent(well.transform, true);
            var weight = Set("Clock weight", Build("weight", HarrowJoinery.ClockWeight), lead, new(0, 11.7f, 0), Quaternion.identity);
            weight.SetParent(fall, true);
            well.Hang(fall);

            var shader = Resources.Load<Shader>("HarrowEmbrasure");
            var frame = Tinted("Embrasure stone", Finish("rustic_stone_wall")[0], new(.52f, .50f, .46f), .16f);
            if (shader)
                foreach (var (side, height, id) in new[] { (205f, 12.6f, 1), (25f, 16.3f, 2), (330f, 21.3f, 3) })
                {
                    var pane = new Material(shader) { name = "Slit window " + id };
                    pane.SetTexture("_BaseMap", Finish("rustic_stone_wall")[0].GetTexture("_BaseMap"));
                    pane.SetVector("_Size", new(.52f, 1.25f, .62f, id));
                    pane.SetFloat("_Night", Mathf.InverseLerp(1, 3, act));
                    variants["Slit window " + id] = pane;
                    var hole = Set("Slit window", Build("slit", () => HarrowJoinery.Slit(new(.52f, 1.25f))), pane, Drum(side, height, 4.93f), Quaternion.LookRotation(-Drum(side, 0)));
                    hole.GetComponent<MeshRenderer>().sharedMaterials = new[] { pane, frame };
                    if (id == 2 && act is 3 or 4) well.Watch(hole, pane);
                }

            var chalk = Tinted("Chalk", Paper(iron), new(.80f, .79f, .74f), .05f);
            void Write(string words, float side, float height, float size)
            {
                Set("Keeper's chalk", Build("chalk" + words, () => HarrowJoinery.Chalk(words, size, DrumRadius - .015f, words.Length)), chalk, Vector3.up * height, Quaternion.Euler(0, side, 0))
                    .GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            Write("OIL 4 AM", 118, 9.0f, .17f);
            Write("WIND THE CLOCK", 340, 12.4f, .15f);
            if (act >= 2) Write("COUNT THE STEPS", 75, 15.0f, .15f);
            if (act >= 3) Write("111 UP  112 DOWN", 210, 18.6f, .16f);
            if (act >= 4) Write("HE KNOCKS WHEN IT IS DARK", 20, 20.2f, .14f);
            if (act >= 2)
                Set("Fourteen figures", Build("fourteen" + act, () => HarrowJoinery.Figures(act >= 4 ? 14 : 5 + act * 2, DrumRadius - .015f)), chalk, Vector3.up * 13.55f, Quaternion.Euler(0, 285, 0))
                    .GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    /// <summary>Moves the few things in the stairwell that move.</summary>
    sealed class HarrowStairwell : MonoBehaviour
    {
        readonly List<(Light light, float full, Renderer lamp, float phase)> lamps = new();
        Transform line, window, eye;
        Material pane;
        MaterialPropertyBlock glow;
        int act;
        float shown, dark;
        bool gone;

        internal static HarrowStairwell Landing { get; private set; }
        int upper = -1, doused = -1;
        SiegeLamp landing;
        internal void Mark() { upper = lamps.Count - 1; Landing = this; }
        internal SiegeLamp Reach(StormSiege owner)
        {
            if (upper < 0) return null;
            if (landing) return landing;
            var post = lamps[upper].lamp.gameObject;
            var box = post.AddComponent<BoxCollider>();
            box.size += Vector3.one * .45f;
            landing = post.AddComponent<SiegeLamp>();
            landing.owner = owner;
            landing.flame = on => doused = on ? -1 : upper;
            return landing;
        }
        internal void Hang(Transform t) => line = t;
        internal void Watch(Transform t, Material m) => (window, pane) = (t, m);
        internal void Tend(Light light, Renderer lamp, int chapter)
        {
            act = chapter;
            lamps.Add((light, light.intensity * 1.7f, lamp, lamps.Count * 11.3f));
        }

        void Update()
        {
            if (!eye) { eye = Camera.main ? Camera.main.transform : null; if (!eye) return; }
            var from = eye.position;
            if (from.x * from.x + from.z * from.z > 34 || from.y < 6) return;
            float t = Time.time;
            if (doused >= 0 && lamps[doused].light.enabled || doused < 0 && upper >= 0 && !lamps[upper].light.enabled)
                lamps[upper].light.enabled = doused < 0;
            if (line) line.localRotation = Quaternion.Euler(Mathf.Sin(t * .83f) * .55f, t * 2.2f % 360, Mathf.Sin(t * .71f + 1) * .7f);

            bool calm = GameSettingsManager.Instance?.CurrentOptions.reducedFlashing == true;
            glow ??= new MaterialPropertyBlock();
            foreach (var (light, full, lamp, phase) in lamps)
            {
                float sag = Mathf.PerlinNoise(t * .27f, phase), stutter = Mathf.PerlinNoise(t * 11, phase + 5);
                float loss = act < 2 ? 0 : Mathf.InverseLerp(.66f, .84f, sag) * (.3f + .7f * stutter) * (calm ? .15f : .75f);
                // From the storm on, the lamp ahead goes out once as he climbs to it, then thinks better of it.
                if (act >= 3 && phase > 11 && phase < 12 && dark == 0 && (light.transform.position - from).sqrMagnitude < 16) dark = t;
                if (phase > 11 && phase < 12 && dark > 0 && t - dark < 3.4f) loss = Mathf.Max(loss, Mathf.Clamp01((t - dark) * 6) * Mathf.Clamp01((3.4f - (t - dark)) * 1.4f) * .97f);
                float now = (1 - loss) * (1 - .07f * act);
                if (!light.enabled) now = 0;
                light.intensity = full * now;
                glow.SetColor("_EmissionColor", new Color(1, .58f, .24f) * (2.1f * now));
                lamp.SetPropertyBlock(glow, 1);
            }

            // Seen from below there is a face at the glass. Nobody could stand there. Come close and it has gone.
            if (!window || gone) return;
            var to = window.position - from;
            bool looked = Vector3.Dot(eye.forward, to.normalized) > .86f;
            float gap = to.magnitude;
            shown = Mathf.MoveTowards(shown, gap < 8 && gap > 3.1f ? 1 : 0, Time.deltaTime * (gap < 3.1f ? 2.2f : .5f));
            pane.SetFloat("_Watcher", shown);
            if (gap < 3.1f && shown <= 0 && looked) gone = true;
        }
    }
}
