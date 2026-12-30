using UnityEngine;

namespace TheLightHouse
{
    [CreateAssetMenu(menuName="The LightHouse/Island Arrival")]
    public sealed class IslandArrivalSettings : ScriptableObject
    {
        public Vector3 playerStart=new(.4f,.22f,-25f);
        public Vector3 boatPosition=new(-5.6f,-.45f,-27.5f);
        public Vector3 departureOffset=new(-5,0,-35);
        public float boatmanHeight=1.65f;
        public Vector2 islandRadius=new(24,21);
        public float landHeight=.1f;
        public Vector2 headlandExtension = new(17f, 19f);
        [Min(0f)] public float headlandRelief = 4.0f;
        [Min(1f)] public float headlandTrailWidth = 2.4f;
        public float seaLevel=-.55f;
        [Range(16,128)] public int shoreSegments=64;
        [Range(8,64)] public int shoreRockCount=26;
        [Header("Coastal mesh baking")]
        public Vector3 shoreRockSize = new(3.8f, 2.05f, 2.95f);
        public Vector3 bankRockSize = new(3.15f, 1.85f, 2.3f);
        [Range(.5f, 1.5f)] public float pineWindBend = 1f;
        [Range(.6f, 1.4f)] public float pineSpraySize = 1f;
        [Min(100)] public float seaSize=500;
        [Range(16,128)] public int seaSegments=64;
        [Range(0,.4f)] public float waveHeight=.165f;
        [Header("Waterline and landing")]
        [Range(45, 75)] public float nearSeaExtent = 50;
        [Range(.25f, 1.5f)] public float shingleDensity = 1;
        [Range(7, 14)] public int landingBoards = 10;
        [Min(1.5f)] public float pileEmbedDepth = 1.9f;
    }
}
