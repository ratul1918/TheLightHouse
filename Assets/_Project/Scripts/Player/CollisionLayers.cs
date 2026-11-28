using UnityEngine;

namespace TheLightHouse
{
    internal static class CollisionLayers
    {
        public static int PlayerClearanceMask => Physics.DefaultRaycastLayers &
            ~LayerMask.GetMask("Player", "Viewmodel", "Props", "Triggers");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ConfigurePlayer()
        {
            int player = LayerMask.NameToLayer("Player");
            if (player < 0) return;
            foreach (string name in new[] { "Props", "Viewmodel", "Drowned" })
            {
                int other = LayerMask.NameToLayer(name);
                if (other >= 0) Physics.IgnoreLayerCollision(player, other);
            }
        }

        public static void SetLayer(GameObject value, string name)
        {
            int layer = LayerMask.NameToLayer(name);
            if (layer >= 0) value.layer = layer;
        }
    }
}
