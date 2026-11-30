using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLightHouse.Editor
{
    internal static class WorldExteriorBuilder
    {
        internal static void ApplyCurrent()
        {
            var dock = GameObject.Find("Dock Jetty");
            var shed = GameObject.Find("Weathered Coastal Boat Shed");
            if (dock)
            {
                RepairDock(dock.transform);
                if (SceneManager.GetActiveScene().name == "Act1")
                {
                    Physics.SyncTransforms();
                    var player = Object.FindAnyObjectByType<FirstPersonController>();
                    var deck = dock.transform.Find("Continuous Dock Deck");
                    if (player && deck && deck.TryGetComponent<BoxCollider>(out var support))
                        player.transform.position = new Vector3(support.bounds.center.x, support.bounds.max.y + .04f, -33.50f);
                }
            }
            if (shed) RepairShedApproach(shed.transform);
            var planks = GameObject.Find("Boardwalk Plank 0");
            if (planks && planks.TryGetComponent<Renderer>(out var timber))
            {
                Transform parent = planks.transform.parent;
                RepairBoardwalk(parent, timber.sharedMaterial);
                Ramp(parent, "Courtyard Boardwalk Ramp",
                    new Vector3(-1.60f, .17f, -12.93f), new Vector3(.16f, .605f, -12.93f), 1.45f, timber.sharedMaterial);
                var existing = parent.Find("Courtyard Boardwalk NavMesh Link");
                var link = existing ? existing.GetComponent<NavMeshLink>() :
                    new GameObject("Courtyard Boardwalk NavMesh Link", typeof(NavMeshLink)).GetComponent<NavMeshLink>();
                link.transform.SetParent(parent, true);
                link.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                link.startPoint = new Vector3(-1.85f, .17f, -12.93f);
                link.endPoint = new Vector3(.8f, .61f, -12.98f);
                link.width = 1.0f;
                link.bidirectional = true;
            }

            var safety = GameObject.Find("Fallback Safety Plane");
            if (safety)
            {
                var movement = Resources.Load<PlayerMovementSettings>("PlayerMovementSettings");
                safety.transform.position = new Vector3(0f, movement.killPlaneY - 1f, -6f);
            }

            foreach (var root in new[] { dock, shed }.Where(value => value))
                foreach (var piece in root.GetComponentsInChildren<Transform>(true))
                {
                    if (piece.name.Contains("Plank") || piece.name.Contains("Sill")) piece.tag = "Wood";
                    else if (piece.name == "Dock Shore Rock") piece.tag = "Stone";
                }
        }

        private static void RepairBoardwalk(Transform boardwalk, Material material)
        {
            Vector3 start = new(-.03f, .605f, -12.77f);
            Vector3 end = new(5.24f, .605f, -14.02f);
            const float width = 1.80f;
            const int plankCount = 24;
            float plankLength = Vector3.Distance(start, end) / plankCount;
            Quaternion rotation = Quaternion.LookRotation(end - start);
            for (int index = 0; index < plankCount; index++)
            {
                string name = $"Boardwalk Plank {index}";
                var existing = boardwalk.Find(name);
                var plank = existing ? existing.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
                plank.name = name;
                plank.transform.SetParent(boardwalk, true);
                plank.transform.SetPositionAndRotation(Vector3.Lerp(start, end, (index + .5f) / plankCount)
                    - Vector3.up * .025f, rotation);
                plank.transform.localScale = new Vector3(width, .05f, plankLength);
                plank.GetComponent<Renderer>().sharedMaterial = material;
                if (plank.TryGetComponent<Collider>(out var collider)) collider.enabled = false;
            }

            var deck = EnsureBox(boardwalk, "Continuous Boardwalk Deck",
                (start + end) * .5f - Vector3.up * .035f,
                new Vector3(width, .07f, Vector3.Distance(start, end) + .04f));
            deck.transform.rotation = rotation;
            deck.tag = "Wood";
        }

        private static void RepairDock(Transform dock)
        {
            if (dock.Find("Continuous Dock Deck")) return;
            var boards = dock.GetComponentsInChildren<BoxCollider>().Where(c => c.name == "Dock Plank").ToArray();
            if (boards.Length == 0) return;
            var bounds = boards[0].bounds;
            foreach (var board in boards.Skip(1)) bounds.Encapsulate(board.bounds);
            var solid = EnsureBox(dock, "Continuous Dock Deck", bounds.center, bounds.size);
            solid.tag = "Wood";
            foreach (var board in boards) board.enabled = false;
            Ramp(dock, "Dock Shore Transition", new Vector3(-3.2f, bounds.max.y, -26.12f),
                new Vector3(-1.85f, .16f, -23.8f), 1.45f, boards[0].GetComponent<Renderer>().sharedMaterial);

            for (int side = -1; side <= 1; side += 2)
            {
                var position = new Vector3(bounds.center.x + side * (bounds.extents.x - .05f),
                    bounds.max.y + .45f, bounds.center.z - .4f);
                EnsureBox(dock, side < 0 ? "Dock West Edge Guard" : "Dock East Edge Guard", position,
                    new Vector3(.12f, .90f, bounds.size.z - .8f));
            }
        }

        private static void RepairShedApproach(Transform shed)
        {
            var floor = shed.Find("Boat Shed Plank Floor");
            if (!floor || !floor.TryGetComponent<BoxCollider>(out var floorCollider)) return;
            Bounds bounds = floorCollider.bounds;
            var top = new Vector3(bounds.min.x + .04f, bounds.max.y, bounds.center.z);
            var bottom = top - new Vector3(1.30f, .06f, 0f);
            Ramp(shed, "Boat Shed Approach Ramp", bottom, top, 2.6f, floor.GetComponent<Renderer>().sharedMaterial);
            foreach (var prop in shed.GetComponentsInChildren<Collider>().Where(c => c.name.StartsWith("Storage Barrel")))
            {
                if (bounds.min.x > prop.bounds.center.x || bounds.max.x < prop.bounds.center.x ||
                    bounds.min.z > prop.bounds.center.z || bounds.max.z < prop.bounds.center.z) continue;
                prop.transform.position += Vector3.up * (bounds.max.y - prop.bounds.min.y);
            }
        }

        private static void Ramp(Transform parent, string name, Vector3 bottom, Vector3 top, float width, Material material)
        {
            const float thickness = .14f;
            var mid = (top + bottom) * .5f;
            Quaternion rotation = Quaternion.LookRotation(top - bottom);
            var step = EnsureBox(parent, name, mid - rotation * Vector3.up * (thickness * .5f),
                new Vector3(width, thickness, Vector3.Distance(bottom, top) + .08f));
            step.transform.rotation = rotation;
            step.tag = "Wood";
            if (!step.TryGetComponent<MeshRenderer>(out var renderer)) renderer = step.AddComponent<MeshRenderer>();
            if (!step.TryGetComponent<MeshFilter>(out var mesh)) mesh = step.AddComponent<MeshFilter>();
            if (!mesh.sharedMesh)
            {
                var primitive = GameObject.CreatePrimitive(PrimitiveType.Cube);
                mesh.sharedMesh = primitive.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(primitive);
            }
            renderer.sharedMaterial = material;
        }

        private static GameObject EnsureBox(Transform parent, string name, Vector3 position, Vector3 size)
        {
            var existing = parent.Find(name);
            var value = existing ? existing.gameObject : new GameObject(name, typeof(BoxCollider));
            value.transform.SetParent(parent, true);
            value.transform.SetPositionAndRotation(position, Quaternion.identity);
            value.transform.localScale = size;
            value.isStatic = true;
            return value;
        }
    }
}
