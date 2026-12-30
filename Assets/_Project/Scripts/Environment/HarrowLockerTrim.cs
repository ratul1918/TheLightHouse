using System.Collections.Generic;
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

        public static Mesh Build()
        {
            var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            if (!cube) return null;
            var parts = new List<CombineInstance>();
            void Rail(float x, float y, float z, float width, float height, float depth, float pitch = 0)
            {
                parts.Add(new CombineInstance {
                    mesh = cube,
                    transform = Matrix4x4.TRS(new Vector3(x,y,z), Quaternion.Euler(pitch,0,0),
                        new Vector3(width,height,depth))
                });
            }
            Rail(0,0,.551f,.014f,1.96f,.009f);
            foreach (int side in new[] {-1,1})
            {
                Rail(0,.97f*side,0,1.12f,.054f,1.12f);
                Rail(.52f*side,0,.55f,.036f,1.9f,.024f);
                Rail(.063f*side,.02f,.588f,.015f,.18f,.017f);
                foreach (int end in new[] {-1,1})
                {
                    Rail(.063f*side,.02f+.085f*end,.568f,.018f,.018f,.044f);
                    Rail(.475f*side,.68f*end,.554f,.115f,.05f,.014f);
                }
                for (int i=0; i<4; i++)
                    Rail(.26f*side,.76f-i*.055f,.556f,.30f,.015f,.036f,35);
            }
            var mesh = new Mesh { name="Keeper locker fittings" };
            mesh.CombineMeshes(parts.ToArray());
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
