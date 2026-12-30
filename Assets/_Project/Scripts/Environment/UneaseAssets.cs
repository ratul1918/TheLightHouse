using UnityEngine;

namespace TheLightHouse
{
    /// <summary>References HouseUnease needs at run time.</summary>
    [CreateAssetMenu(menuName = "The LightHouse/Unease Assets")]
    public sealed class UneaseAssets : ScriptableObject
    {
        public Material footprint;
    }
}
