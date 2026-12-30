using System.Linq;
using UnityEngine;

namespace TheLightHouse
{
    /// <summary>The title view remembers the watch: a dark tower at first, then a lit one, then company on the rocks.</summary>
    internal sealed class MenuProgress : MonoBehaviour
    {
        GameObject beacon;
        Transform figure;
        Material skin;
        Mesh shape;
        int shown = -1;

        void Start()
        {
            var pivot = GameObject.Find("Lighthouse Beacon Pivot");
            beacon = pivot;
            if (pivot)
            {
                // The lamp itself, so a lit tower glows even while the beam points away.
                var flame = new GameObject("Lamp glow").AddComponent<Light>();
                flame.transform.SetParent(pivot.transform, false);
                flame.type = LightType.Point;
                flame.range = 11;
                flame.intensity = 26;
                flame.color = new(1, .78f, .48f);
                flame.shadows = LightShadows.None;
            }
            Read();
        }

        void OnEnable() => GameEvents.KeeperProfileSelected += Read;
        void OnDisable() => GameEvents.KeeperProfileSelected -= Read;

        // Highest act reached in any slot of this profile. A finished watch counts as the last one.
        void Read()
        {
            if (!beacon) return;
            var saves = FindAnyObjectByType<SaveSystem>();
            int reached = 0;
            if (saves && KeeperProfile.Ready)
                for (int slot = 1; slot <= 3; slot++)
                    if (saves.TryPreviewSlot(slot, out var saved))
                        reached = Mathf.Max(reached, Mathf.Max(saved.highestUnlockedAct, SaveSystem.IsAct(saved.act) ? saved.act[3] - '0' : 1));
            if (DeadReckoning.Unlocked) reached = 5;
            Show(reached);
        }

        internal void Show(int reached)
        {
            if (shown == reached) return;
            shown = reached;
            beacon.SetActive(reached >= 2);
            if (reached >= 5) Stand(); else if (figure) figure.gameObject.SetActive(false);
        }

        [SerializeField] Vector3 rock = new(-8.2f, 3.95f, 17.8f);
        void Stand()
        {
            if (!figure)
            {
                shape = Resources.Load<Mesh>("Watcher");
                skin = Resources.Load<Material>("Deckhand");
                if (!shape || !skin) return;
                figure = new GameObject("Someone on the rocks", typeof(MeshFilter), typeof(MeshRenderer)).transform;
                figure.SetParent(transform, false);
                figure.GetComponent<MeshFilter>().sharedMesh = shape;
                figure.GetComponent<MeshRenderer>().sharedMaterials = Enumerable.Repeat(skin, shape.subMeshCount).ToArray();
            }
            figure.gameObject.SetActive(true);
            var toward = Vector3.ProjectOnPlane(transform.position - rock, Vector3.up);
            figure.SetPositionAndRotation(rock, Quaternion.LookRotation(toward));
        }
    }
}
