using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLightHouse
{
    // Who lived here, and what each act does to the place. Visual only: no colliders, items or story state.
    public sealed partial class HarrowDressing
    {
        readonly List<(Light light, float full, float phase)> failing = new();
        float dread;

        void Inhabit(int act)
        {
            foreach (var spot in FindObjectsByType<HidingSpot>())
                if (spot.name is "Lantern Cabinet" or "Lamp Base Screen" or "Stair Landing Cabinet") Clad(spot);

            var chalk = Tinted("Chalk", Paper(Finish("old_wood_floor")[0]), new(.80f, .79f, .74f), .05f);
            chalk.SetTexture("_BaseMap", Texture2D.whiteTexture);
            // One stroke a day beside his bed, and a second count below that he hid.
            Hang("Tally", new(0, 8.15f, -.6f), 158, Build("tally", () => HarrowJoinery.Tally(140 + act * 45)), .54f, chalk);
            if (act >= 3) Hang("Tally", new(-8, -2.6f, 4.6f), 90, Build("tally2", () => HarrowJoinery.Tally(310)), .54f, chalk);

            var wool = Tinted("Faded wool", Paper(chalk), new(.20f, .075f, .06f), .03f);
            var hide = Tinted("Small boots", leather ? leather : chalk, new(.13f, .09f, .065f), .35f);
            var iron = Finish("Metal063")[0];
            Hang("A boy's jersey", new(0, 7.6f, -.6f), 240, Build("child", HarrowJoinery.ChildsThings), 0, wool, hide, iron);

            // Something faint to walk towards where a route used to end in black.
            if (act >= 2)
            {
                Lantern(new(-6.72f, -4.2f, 5.35f), act >= 4 ? .8f : 1.15f, 4.2f);
                Lantern(new(-14.55f, .72f, -5.7f), .55f, 2.8f);
            }
            if (act >= 4) Flood(act);

            Keepsake.Place(transform, act, Build, leather ? leather : chalk, Finish("Lantern_01")[0], iron, Finish("weathered_brown_planks")[0]);

            if (act < 3) return;
            foreach (var light in FindObjectsByType<Light>())
                if (light.name.StartsWith("Stair Bulkhead Sconce") || light.name is "Floor 1 Bulkhead Light" or "Upper stair bulkhead light" or "Watchroom Bulkhead Light")
                    failing.Add((light, light.intensity, Mathf.Repeat(light.transform.position.sqrMagnitude * .37f, 40)));
            dread = (act - 2) / 3f;
        }

        void Update()
        {
            if (failing.Count == 0) return;
            float worst = GameSettingsManager.Instance?.CurrentOptions.reducedFlashing == true ? .12f : .62f;
            foreach (var (light, full, phase) in failing)
            {
                if (!light) continue;
                float t = Time.time + phase * 7;
                float sag = Mathf.PerlinNoise(t * .31f, phase), stutter = Mathf.PerlinNoise(t * 9, phase + 3);
                float loss = Mathf.InverseLerp(.62f, .80f, sag) * (.35f + .65f * stutter) * worst;
                light.intensity = full * (1 - .28f * dread) * (1 - loss * dread);
            }
        }

        void Clad(HidingSpot spot)
        {
            bool screen = spot.name == "Lamp Base Screen";
            var planks = new List<Renderer>();
            var box = new Bounds();
            foreach (var r in spot.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled) continue;
                if (planks.Count == 0) box = r.bounds; else box.Encapsulate(r.bounds);
                planks.Add(r);
            }
            if (planks.Count < 4) return;
            // The iron finish mirrors the sky inside the closed tower, so take its response from the painted wood.
            var plate = Tinted("Locker paint", Finish("Metal063")[0], new(.44f, .50f, .45f), .34f);
            plate.SetTexture("_Mask", Finish("old_wood_floor")[0].GetTexture("_Mask"));
            var iron = Tinted("Locker iron", Finish("Metal063")[0], new(.42f, .36f, .31f), .36f);
            iron.SetTexture("_Mask", Finish("old_wood_floor")[0].GetTexture("_Mask"));
            var oilskin = Tinted("Tarred oilskin", Paper(plate), new(.20f, .145f, .045f), .56f);
            var shell = new GameObject(screen ? "Lamp guard" : "Oilskin locker").AddComponent<HarrowLockerTrim>();
            shell.transform.SetParent(transform, false);
            shell.transform.position = box.center;
            shell.Shell(spot, Build(screen ? "guard" : "locker", () => HarrowJoinery.Locker(screen)), new[] { plate, iron, oilskin }, planks.ToArray());
        }

        // Finds the wall from a clear point in the room, so the same call works in every act's scene.
        bool Hang(string label, Vector3 from, float heading, Mesh mesh, float back, params Material[] skins)
        {
            var way = Quaternion.Euler(0, heading, 0) * Vector3.forward;
            if (!Physics.Raycast(from, way, out var wall, 9, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                Mathf.Abs(wall.normal.y) > .1f) return false;
            var piece = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
            piece.transform.SetParent(transform, false);
            var facing = Quaternion.LookRotation(wall.normal, Vector3.up);
            piece.transform.SetPositionAndRotation(wall.point + wall.normal * (skins.Length == 1 ? .1f : .02f) - facing * Vector3.right * back, facing);
            piece.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = piece.GetComponent<MeshRenderer>();
            r.sharedMaterials = skins;
            if (skins.Length == 1) r.shadowCastingMode = ShadowCastingMode.Off;
            return true;
        }

        void Lantern(Vector3 at, float strength, float reach)
        {
            if (Physics.Raycast(at + Vector3.up * .3f, Vector3.down, out var rest, 2, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) at = rest.point;
            if (!Place("Lantern_01", transform, at + Vector3.up * .19f, new(.17f, .38f, .15f), Quaternion.Euler(0, 40, 0))) return;
            var glow = new GameObject("Left burning").AddComponent<Light>();
            glow.transform.SetParent(transform, false);
            glow.transform.position = at + Vector3.up * .34f;
            glow.type = LightType.Point;
            glow.color = new(1, .62f, .30f);
            glow.intensity = strength;
            glow.range = reach;
            glow.shadows = LightShadows.None;
        }

        void Flood(int act)
        {
            var shader = Shader.Find("TheLightHouse/Courtyard Flood");
            if (!shader) return;
            var film = new Material(shader) { name = "Seawater indoors" };
            film.SetColor("_WaterTint", new(.035f, .05f, .055f, act == 5 ? .74f : .58f));
            variants["Seawater indoors"] = film;
            void Sheet(Vector3 centre, Vector2 size, float turn)
            {
                var sheet = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(sheet.GetComponent<Collider>());
                sheet.name = "Seawater indoors";
                sheet.transform.SetParent(transform, false);
                sheet.transform.SetPositionAndRotation(centre, Quaternion.Euler(90, turn, 0));
                sheet.transform.localScale = new(size.x, size.y, 1);
                var r = sheet.GetComponent<MeshRenderer>();
                r.sharedMaterial = film;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            // Pools the evening before, one sheet by the last night. Still below the sole of a boot.
            if (act == 4)
            {
                Sheet(new(-1.2f, .205f, -2.5f), new(3.2f, 2.3f), 20);
                Sheet(new(-8.1f, .205f, -7.2f), new(1.7f, 2.4f), 0);
                Sheet(new(-12.6f, .205f, -3.6f), new(2.8f, 1.9f), 35);
            }
            else
            {
                Sheet(new(0, .215f, 0), new(8.4f, 8.4f), 0);
                Sheet(new(-8.1f, .215f, -6.9f), new(2, 4.4f), 0);
                Sheet(new(-12.05f, .215f, -4.4f), new(6.6f, 6.6f), 0);
            }
        }
    }
}
