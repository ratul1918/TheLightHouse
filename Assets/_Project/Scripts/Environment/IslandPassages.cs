using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLightHouse
{
    public static class IslandPassages
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bind()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
        }

        static void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name is "Act1" or "Act2" or "Act3" or "Act4" or "Act5") Apply(scene);
        }

        public static void Apply(Scene scene)
        {
            Transform structure = null, fence = null, deck = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == "Boat" && scene.name is ("Act2" or "Act3" or "Act4")) root.SetActive(false);
                if (root.name == "Architecture Collision Overhaul") structure = root.transform;
                if (root.name == "Island Arrival") fence = root.transform.Find("Rustic Fences");
                if (root.name == "Harrow Rock Master Environment")
                    deck = root.transform.Find("Flooded Courtyard & Boat Shed Master/Raised Wooden Boardwalk Approach/Continuous Boardwalk Deck");
            }
            if (fence && deck) ClearCrossing(fence, deck);
            if (!structure || structure.Find("Entrance masonry")) return;
            var source = structure.Find("Solid Stair Envelope/Closed Masonry Sector 16");
            if (!source || !source.TryGetComponent<Renderer>(out var stone)) return;
            var group = new GameObject("Entrance masonry").transform;
            group.SetParent(structure, false);
            Transform Block(string name, Vector3 center, Vector3 size, float yaw = 0)
            {
                var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                block.name = name;
                block.transform.SetParent(group, false);
                block.transform.SetPositionAndRotation(center, Quaternion.Euler(0, yaw, 0));
                block.transform.localScale = size;
                block.GetComponent<Renderer>().sharedMaterial = stone.sharedMaterial;
                block.layer = source.gameObject.layer;
                block.tag = source.tag;
                return block.transform;
            }

            // Join the three broad cutouts in the stair drum to the narrower door frames.
            void Passage(string name, Vector3 origin, float yaw)
            {
                var frame = Quaternion.Euler(0, yaw, 0);
                foreach (int side in new[] {-1, 1})
                    Block(name + " return", origin + frame * new Vector3(side * 1.37f, 1.31f, 5.59f),
                        new(.72f, 2.64f, 1.61f), yaw);
                Block(name + " soffit", origin + frame * new Vector3(0, 2.61f, 5.61f), new(3.04f, .34f, 1.73f), yaw);
            }
            Passage("Tower", Vector3.zero, 180);
            Passage("Sea", Vector3.forward * .10f, 90);
            // The baked routes are older than this wall and lead from the yard straight through it.
            var shut = Block("Keeper south return", new(-4.21f, 1.31f, -4.14f), new(2.28f, 2.64f, .37f))
                .gameObject.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            shut.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
            shut.size = Vector3.one;
            shut.carving = true;
            Block("Keeper north return", new(-5.22f, 1.31f, -1.86f), new(1.02f, 2.64f, 1.03f));
            Block("Keeper soffit", new(-4.67f, 2.67f, -3.10f), new(2.96f, .36f, 2.51f));

            // Seal the exposed end above grade, leaving the stair and tunnel below intact.
            Block("Cellar stair end", new(-8, 1.37f, 1.53f), new(1.92f, 3.16f, .26f));
            Block("Cellar stair cap", new(-8, 3.01f, .23f), new(2.12f, .19f, 3.06f));
            foreach (Transform piece in structure)
                if (piece.name == "Corridor Barrel Vault")
                    piece.position -= Vector3.up * .32f;
        }

        static void ClearCrossing(Transform fence, Transform deck)
        {
            // Only the right-hand cart fence crosses the angled shed approach.
            foreach (Transform piece in fence)
            {
                if (piece.name is not ("Fence Post Right" or "Right Rail Top" or "Right Rail Bottom" or "Right Support Stake")) continue;
                bool Crosses(Vector3 point)
                {
                    Vector3 local = deck.InverseTransformPoint(point);
                    return Mathf.Abs(local.x) < .5f && Mathf.Abs(local.z) < .5f;
                }
                var half = piece.up * (piece.lossyScale.y * .5f);
                if (Crosses(piece.position) || Crosses(piece.position + half) || Crosses(piece.position - half))
                    piece.gameObject.SetActive(false);
            }
        }
    }
}
