using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TheLightHouse.Editor
{
    internal static class WorldCollisionLayers
    {
        internal static void ConfigureProject()
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = settings.FindProperty("layers");
            foreach (string name in new[] { "Player", "World", "Props", "Doors", "Interactables", "Triggers", "Stalker", "Drowned" })
            {
                if (Enumerable.Range(0, layers.arraySize).Any(i => layers.GetArrayElementAtIndex(i).stringValue == name)) continue;
                int free = Enumerable.Range(8, layers.arraySize - 8)
                    .First(i => string.IsNullOrEmpty(layers.GetArrayElementAtIndex(i).stringValue));
                layers.GetArrayElementAtIndex(free).stringValue = name;
            }
            settings.ApplyModifiedPropertiesWithoutUndo();

            int player = LayerMask.NameToLayer("Player");
            foreach (string name in new[] { "Props", "Viewmodel", "Drowned" })
                Physics.IgnoreLayerCollision(player, LayerMask.NameToLayer(name));
        }

        internal static void ApplyCurrent()
        {
            foreach (var collider in WorldRepairAudit.Find<Collider>())
            {
                var body = collider.gameObject;
                if (collider.GetComponentInParent<FirstPersonController>())
                {
                    if (collider is CharacterController) Assign(body, "Player");
                    else if (body.layer == LayerMask.NameToLayer("Viewmodel")) collider.enabled = false;
                    continue;
                }

                if (collider.GetComponentInParent<StalkerAI>()) Assign(body, "Stalker");
                else if (collider.GetComponentInParent<DrownedFigure>()) Assign(body, "Drowned");
                else if (collider.GetComponentInParent<Door>() || collider.GetComponentInParent<LockedRoomDoor>()) Assign(body, "Doors");
                else if (collider.isTrigger) Assign(body, "Triggers");
                else if (collider.GetComponentsInParent<MonoBehaviour>().Any(b => b is IInteractable)) Assign(body, "Interactables");
                else if (body.layer == 0)
                {
                    Vector3 size = collider.bounds.size;
                    bool clutter = size.sqrMagnitude > 0f && Mathf.Max(size.x, size.y, size.z) < .3f &&
                        (body.name.Contains("Rope") || body.name.Contains("Bowl") || body.name.Contains("Bottle") ||
                         body.name.Contains("Mug") || body.name.Contains("Driftwood"));
                    Assign(body, clutter ? "Props" : "World");
                }
            }
        }

        private static void Assign(GameObject value, string name)
        {
            int layer = LayerMask.NameToLayer(name);
            if (layer < 0) throw new InvalidOperationException($"Physics layer {name} is missing.");
            value.layer = layer;
        }
    }
}
