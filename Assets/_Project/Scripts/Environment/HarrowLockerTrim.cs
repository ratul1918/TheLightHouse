using UnityEngine;

namespace TheLightHouse
{
    public sealed class HarrowLockerTrim : MonoBehaviour
    {
        HidingSpot spot;
        MeshRenderer hardware;
        Renderer[] inner;

        public void Fit(HidingSpot owner, Mesh mesh, Material iron)
        {
            spot = owner;
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            hardware = gameObject.AddComponent<MeshRenderer>();
            hardware.sharedMaterial = iron;
            GameEvents.HidingEntered += Conceal;
            GameEvents.HidingExited += Restore;
        }

        /// <summary>Iron outside, the old plank box from within, so the view through its gap is unchanged.</summary>
        internal void Shell(HidingSpot owner, Mesh mesh, Material[] skins, Renderer[] planks)
        {
            Fit(owner, mesh, skins[0]);
            hardware.sharedMaterials = skins;
            inner = planks;
            Show(true);
        }

        void Show(bool outside)
        {
            hardware.enabled = outside;
            if (inner == null) return;
            foreach (var plank in inner) if (plank) plank.enabled = !outside;
        }

        void Conceal(HidingEnteredEvent e)
        {
            if (e.Spot == spot) Show(false);
        }

        void Restore() => Show(true);

        void OnDestroy()
        {
            GameEvents.HidingEntered -= Conceal;
            GameEvents.HidingExited -= Restore;
        }
    }
}
