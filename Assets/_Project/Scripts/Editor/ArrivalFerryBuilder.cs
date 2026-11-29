using UnityEngine;

namespace TheLightHouse.Editor
{
    internal static class ArrivalFerryBuilder
    {
        private const float LampPostX = -4.46f;

        internal static void FitDockLamp(Transform gallows)
        {
            var post = gallows.Find("Vertical Post");
            if (!post) return;
            gallows.position += Vector3.right * (LampPostX - post.position.x);
            var chimney = gallows.Find("Lantern Glass Chimney");
            if (chimney && chimney.TryGetComponent<Renderer>(out var glass))
                glass.sharedMaterial = ReferenceSurfaceLibrary.Solid("Dock Lantern Glow", new(1f, .70f, .38f), 2.4f);
        }
    }
}
