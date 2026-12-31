using System;
using UnityEngine;

namespace TheLightHouse
{
    /// <summary>
    /// Assets the player rig and tower fetch by hand at run time. Kept in Resources so a
    /// standalone game finds the same files as the Editor.
    /// </summary>
    [CreateAssetMenu(menuName = "The LightHouse/Player Kit")]
    public sealed class PlayerKit : ScriptableObject
    {
        [Tooltip("Pattern thrown by the torch lens.")]
        public Texture2D torchCookie;
        public RuntimeAnimatorController torchHands;
        [Tooltip("Glass for tower windows that were left without a surface.")]
        public Material coldWindow;
        public Material footprint;
        [Tooltip("Finished fuel can shown where the later acts still had a block.")]
        public GameObject fuelCan;
        [Tooltip("Sleeve, cuff, hand and torch surfaces, found by name.")]
        public Material[] surfaces = Array.Empty<Material>();

        static PlayerKit current;
        public static PlayerKit Current => current ? current : current = Resources.Load<PlayerKit>("PlayerKit");

        internal static Material Surface(string name)
        {
            var kit = Current;
            var found = kit ? Array.Find(kit.surfaces, item => item && item.name == name) : null;
            if (!found) Debug.LogWarning($"[PlayerKit] No surface named {name}. A plain one is used.");
            return found;
        }
    }
}
