using System;
using UnityEngine;

namespace TheLightHouse
{
    /// <summary>The broken piece of the great lens: what its flash costs, and who stands where only it can show.</summary>
    [CreateAssetMenu(menuName = "TheLightHouse/Lens Settings")]
    public sealed class LensSettings : ScriptableObject
    {
        [Serializable]
        public sealed class Watcher
        {
            [Range(3, 5)] public int act = 3;
            public Vector3 at;
        }

        public Watcher[] watchers = Array.Empty<Watcher>();
        public Material glass;
        [Tooltip("Where the piece lies until it is found.")] public Vector3 lies = new(1.5f, 27.4f, .9f);
        [Header("Flash")]
        [Min(.5f)] public float stunSeconds = 3;
        [Range(0, 1)] public float chargeCost = .10f;
        [Range(0, 1), Tooltip("A flash never takes the lamp below this.")] public float chargeFloor = .05f;
        [Min(0)] public float cooldown = 8;
        [Min(1)] public float flashReach = 14;
        [Range(5, 90)] public float flashAngle = 30;
        [Header("In the hand")]
        [Min(.05f)] public float raiseSeconds = .28f;
        [Range(.25f, 1), Tooltip("Size of the second picture against the screen.")] public float pictureScale = .8f;
        [Tooltip("The hand that holds it is out of the torchlight.")] public Color handShade = new(.52f, .52f, .56f, 1);
        [Range(.3f, 1)] public float walkSpeed = .7f;
    }
}
