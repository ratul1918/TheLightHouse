using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class MiniGameScenePass
    {
        [MenuItem("TheLightHouse/Art/Apply Physical Mini-games")]
        public static void ApplyAll()
        {
            for (int act = 1; act <= 5; act++)
            {
                var scene = EditorSceneManager.OpenScene($"Assets/_Project/Scenes/Act{act}.unity");
                Apply(scene);
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
        }

        static void Apply(Scene scene)
        {
            var lamp = Object.FindAnyObjectByType<LampController>();
            var lantern = lamp ? lamp.GetComponent<LanternInteract>() : null;
            if (lantern && scene.name is "Act1" or "Act2")
            {
                Set(lantern, "heldCanPrefab", GameplayPropAssets.Load("FuelJerrycan"));
                var beacon = GameObject.Find("Production FresnelBeacon");
                if (beacon)
                {
                    var inlet = beacon.transform.Find("Fuel inlet") ??
                        Point(beacon.transform, "Fuel inlet",
                            beacon.transform.TransformPoint(new Vector3(-.32f, .52f, .30f)), beacon.transform.rotation);
                    Set(lantern, "serviceAnchor", inlet);
                }
            }
            if (scene.name == "Act1" && lamp) BuildFuse(lamp);
            if (scene.name == "Act2") BuildLock();
            var crank = Object.FindAnyObjectByType<CrankStation>();
            if (crank)
            {
                var data = new SerializedObject(crank);
                data.FindProperty("emergencyOnly").boolValue = true;
                data.FindProperty("rhythmEnabled").boolValue = scene.name is "Act3" or "Act5";
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            if (scene.name == "Act4")
            {
                BuildTapeControls();
                BuildKey();
            }
            EditorSceneManager.MarkSceneDirty(scene);
        }

        static void BuildFuse(LampController lamp)
        {
            var box = GameObject.Find("Production FuseBox");
            if (!box) return;
            var visual = box.GetComponent<GameplayPropVisual>();
            var panel = box.GetComponent<FusePanel>();
            if (!panel)
            {
                var inventory = Object.FindAnyObjectByType<Inventory>();
                panel = box.AddComponent<FusePanel>();
                Set(panel, "visual", visual);
                Set(panel, "inventory", inventory);
                Set(panel, "auxiliary", visual.Anchor("FuseC"));
                Set(panel, "faultLens", visual.Anchor("WarningIndicator")?.GetComponent<Renderer>());
                var door = visual.Anchor("DoorGrip");
                Control(door, "Fuse box latch", panel, 0, door.position, new Vector3(.15f,.18f,.11f), door);
                var group = Point(box.transform, "Circuit contacts", box.transform.position, box.transform.rotation);
                Set(panel, "contacts", group.gameObject);
                for (int i = 0; i < 3; i++)
                {
                    string letter = "ABC"[i].ToString();
                    var fuse = visual.Anchor("Fuse" + letter + "Grip");
                    var button = visual.Anchor("Switch" + letter + "Grip");
                    Control(group, $"Select fuse {letter}", panel, i + 1, fuse.position + box.transform.forward * .026f,
                        new Vector3(.047f,.088f,.09f), fuse);
                    Control(group, $"Set switch {letter}", panel, i + 4, button.position + box.transform.forward * .018f,
                        new Vector3(.047f,.055f,.08f), button);
                }

                var spare = Piece(door.parent, "Spare C cartridge", PrimitiveType.Cylinder,
                    door.position + box.transform.up * .079f + box.transform.forward * .025f,
                    Quaternion.identity, new Vector3(.035f,.043f,.035f), Metal());
                Control(spare.transform, "Spare cartridge holder", panel, 8, spare.transform.position,
                    new Vector3(.09f,.075f,.09f), spare.transform);
                Set(panel, "spare", spare);
                var note = visual.Anchor("DoorInscription");
                if (note)
                {
                    var diagram = Control(note, "Fitted service diagram", panel, 7, note.position,
                        new Vector3(.16f,.15f,.055f), note);
                    Set(panel, "serviceTag", diagram);
                }
            }
            Set(lamp, "ignitionCircuit", panel);
        }

        static void BuildLock()
        {
            var reserve = Object.FindAnyObjectByType<ReserveFuel>();
            var fuel = GameObject.Find("Reserve Fuel Can");
            if (!reserve || !fuel || GameObject.Find("Reserve storage padlock")) return;
            var visual = fuel.transform.Find("Production FuelJerrycan");
            Vector3 floor = visual ? visual.position : fuel.transform.position;
            var root = Point(null, "Reserve storage padlock", floor, Quaternion.Euler(0, 90, 0));
            var cabinet = root.gameObject.AddComponent<FuelStorageLock>();
            Set(cabinet, "reserve", reserve);
            Set(reserve, "storage", cabinet);
            Vector3 height = Vector3.up * .32f;
            var metal = Metal();
            Piece(root, "Reserve cabinet back", PrimitiveType.Cube, floor + height - root.forward * .20f,
                root.rotation, new Vector3(.59f,.64f,.04f), metal);
            foreach (float side in new[] { -1f, 1f })
                Piece(root, "Reserve cabinet side", PrimitiveType.Cube, floor + height + root.right * (.29f * side),
                    root.rotation, new Vector3(.05f,.64f,.41f), metal);
            var lid = Point(root,"Reserve hinged cover", floor + Vector3.up * .63f + root.forward * .22f, root.rotation);
            Piece(lid, "Reserve cover", PrimitiveType.Cube, lid.position - Vector3.up * .29f, root.rotation,
                new Vector3(.59f,.59f,.055f), metal);
            Set(cabinet, "lid", lid);

            Vector3 dial = floor + root.forward * .31f + Vector3.up * .51f;
            Piece(root, "Padlock body", PrimitiveType.Cube, dial - root.forward * .026f, root.rotation,
                new Vector3(.30f,.12f,.05f), metal);
            var shackle = Piece(root,"Padlock shackle",PrimitiveType.Cube, dial + Vector3.up * .10f,
                root.rotation, new Vector3(.21f,.035f,.058f), metal);
            Set(cabinet, "shackle", shackle.transform);
            var wheels = new Transform[4];
            var numbers = new TextMesh[4];
            for (int i = 0; i < wheels.Length; i++)
            {
                Vector3 pos = dial + root.right * ((1.5f - i) * .064f);
                wheels[i] = Piece(root, $"Number wheel {i + 1}", PrimitiveType.Cylinder,
                    pos, root.rotation * Quaternion.Euler(0,0,90), new Vector3(.053f,.025f,.053f), metal).transform;
                numbers[i] = Text(root, $"Digit {i + 1}", "0", pos + root.forward * .029f, root.rotation, .004f);
                Control(root, $"Dial {i + 1}", cabinet, i, pos,
                    new Vector3(.058f,.105f,.105f), wheels[i]);
            }
            SetArray(cabinet, "wheels", wheels);
            SetArray(cabinet, "readout", numbers);
            Control(root, "Test shackle", cabinet, 4, shackle.transform.position + Vector3.up * .03f,
                new Vector3(.24f,.06f,.09f), shackle.transform);

            var note = Text(root, "Service tag", "RESERVE\n1 7 4 6", dial + Vector3.up * .23f + root.right * .30f,
                root.rotation, .0052f);
            Set(cabinet, "serviceTag", note);
            Control(root, "Read storage tag", cabinet, 5, note.transform.position,
                new Vector3(.25f,.20f,.13f), note.transform);
        }

        static void BuildTapeControls()
        {
            var deck = Object.FindAnyObjectByType<RecordedTransmitter>(FindObjectsInactive.Include);
            if (!deck) return;
            Set(deck, "access", Object.FindAnyObjectByType<HiddenCellarRoom>(FindObjectsInactive.Include));
            var ledger = Object.FindAnyObjectByType<Ledger>(FindObjectsInactive.Include);
            if (ledger) Set(ledger, "recording", deck);
            if (deck.transform.Find("Recorder switch bank")) return;
            var metal = Metal();
            var coll = deck.GetComponent<Collider>();
            Vector3 forward = deck.transform.forward;
            float depth = coll ? Vector3.Dot(coll.bounds.extents,
                new Vector3(Mathf.Abs(forward.x), Mathf.Abs(forward.y), Mathf.Abs(forward.z))) : .32f;
            Vector3 baseline = deck.transform.position + forward * (depth + .055f) - Vector3.up * .14f;
            var bank = Point(deck.transform, "Recorder switch bank", baseline, deck.transform.rotation);
            string[] labels = { "POWER", "PLAY", "STOP" };
            for (int i = 0; i < labels.Length; i++)
            {
                Vector3 pos = bank.position + bank.right * ((i - 1) * .12f);
                Piece(bank, labels[i] + " button", PrimitiveType.Cube, pos, bank.rotation,
                    new Vector3(.092f,.054f,.028f), metal);
                Text(bank, labels[i], labels[i], pos + bank.forward * .019f, bank.rotation, .0022f);
                Control(bank, labels[i] + " control", deck, i, pos + bank.forward * .03f,
                    new Vector3(.11f,.09f,.13f), null);
            }
            var led = Piece(bank, "Tape playback indicator", PrimitiveType.Sphere,
                baseline + bank.right * .24f, bank.rotation, Vector3.one * .038f, metal);
            Set(deck, "playbackIndicator", led.GetComponent<Renderer>());
            foreach (var item in Object.FindObjectsByType<ReelRotator>(FindObjectsInactive.Include))
                if (Vector3.Distance(item.transform.position, deck.transform.position) < 3f)
                    Set(item, "transmitter", deck);
        }

        static void BuildKey()
        {
            var door = Object.FindAnyObjectByType<LockedRoomDoor>();
            if (!door || door.transform.Find("Keyway anchor")) return;
            var handle = door.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name.Contains("Handle") || t.name.Contains("Knob"));
            Vector3 location = handle ? handle.position : door.transform.position +
                door.transform.right * .30f + Vector3.up * .90f + door.transform.forward * .07f;
            var keyway = Point(door.transform, "Keyway anchor", location, door.transform.rotation);
            var key = Point(keyway, "Inserted key presentation", location, keyway.rotation);
            var metal = Metal();
            Piece(key, "Key bow", PrimitiveType.Cylinder, location - keyway.forward * .038f,
                keyway.rotation * Quaternion.Euler(90,0,0), new Vector3(.039f,.005f,.033f), metal);
            Piece(key, "Key shaft", PrimitiveType.Cube, location - keyway.forward * .014f,
                keyway.rotation, new Vector3(.012f,.012f,.052f), metal);
            Piece(key, "Key bit", PrimitiveType.Cube, location + keyway.forward * .008f - Vector3.up * .008f,
                keyway.rotation, new Vector3(.011f,.016f,.013f), metal);
            key.gameObject.SetActive(false);
            Set(door, "keyway", keyway);
            Set(door, "visibleKey", key);
        }

        static Material Metal() => AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Props/Shared/Materials/WeatheredPropAtlas.mat");

        static Transform Point(Transform parent, string name, Vector3 position, Quaternion rotation)
        {
            var point = new GameObject(name).transform;
            point.SetPositionAndRotation(position, rotation);
            point.SetParent(parent, true);
            return point;
        }

        static GameObject Piece(Transform parent, string name, PrimitiveType type, Vector3 position,
            Quaternion rotation, Vector3 size, Material material)
        {
            var model = GameObject.CreatePrimitive(type);
            model.name = name;
            Object.DestroyImmediate(model.GetComponent<Collider>());
            model.transform.SetPositionAndRotation(position, rotation);
            model.transform.localScale = size;
            model.transform.SetParent(parent, true);
            if (material) model.GetComponent<MeshRenderer>().sharedMaterial = material;
            return model;
        }

        static TextMesh Text(Transform parent, string name, string text, Vector3 position, Quaternion facing, float size)
        {
            var point = Point(parent, name, position, facing * Quaternion.Euler(0,180,0));
            var label = point.gameObject.AddComponent<TextMesh>();
            label.text = text;
            label.fontSize = 64;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.characterSize = size;
            label.color = new Color(.82f,.75f,.59f);
            return label;
        }

        static GameObject Control(Transform parent, string name, MonoBehaviour owner, int id, Vector3 position, Vector3 size, Transform grip)
        {
            var control = Point(parent, name, position, owner.transform.rotation);
            var hit = control.gameObject.AddComponent<BoxCollider>();
            hit.size = size;
            hit.isTrigger = true;
            var action = control.gameObject.AddComponent<PhysicalControl>();
            Set(action, "owner", owner);
            Set(action, "grip", grip);
            var data = new SerializedObject(action);
            data.FindProperty("control").intValue = id;
            data.ApplyModifiedPropertiesWithoutUndo();
            return control.gameObject;
        }

        static void Set(Object target, string field, Object value)
        {
            var data = new SerializedObject(target);
            data.FindProperty(field).objectReferenceValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetArray<T>(Object target, string name, T[] values) where T : Object
        {
            var data = new SerializedObject(target);
            var field = data.FindProperty(name);
            field.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) field.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
