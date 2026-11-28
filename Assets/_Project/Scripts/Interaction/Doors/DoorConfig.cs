using UnityEngine;

namespace TheLightHouse
{
    [CreateAssetMenu(menuName = "TheLightHouse/Door Configuration")]
    public sealed class DoorConfig : ScriptableObject
    {
        [Min(1f)] public float width = 1.2f;
        [Min(2.1f)] public float height = 2.2f;
        [Range(20f, 120f)] public float swingAngle = 95f;
        [Min(.05f)] public float openTime = .8f;
        public bool hingeOnRight;
        public bool swingAwayFromOpener = true;
        public bool reverseSwing;
        public bool locked;
        public string keyId;
        public string keyName;
        [Min(0f)] public float openLoudness = 5f;
        [Min(0f)] public float closeLoudness = 5f;
        [Min(0f)] public float slamLoudness = 28f;
        [Min(0f)] public float autoCloseDelay;
        public AudioClip openClip;
        public AudioClip closeClip;
        public AudioClip lockedClip;
        public AudioClip slamClip;
    }
}
