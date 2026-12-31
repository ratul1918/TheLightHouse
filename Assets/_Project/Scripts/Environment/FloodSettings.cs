using System;
using UnityEngine;

namespace TheLightHouse
{
    /// <summary>How high the sea stands in the yard on each night, and what moves in it.</summary>
    [CreateAssetMenu(menuName = "TheLightHouse/Flood Settings")]
    public sealed class FloodSettings : ScriptableObject
    {
        [Serializable]
        public sealed class Night
        {
            [Range(1, 5)] public int act = 3;
            [Range(0, .9f), Tooltip("Metres of water above the yard stones.")] public float height = .1f;
            [Range(0, 40)] public int flotsam = 6;
            [Tooltip("The long shape under the surface. It never attacks.")] public bool shape;
        }

        public Night[] nights = Array.Empty<Night>();
        public Material water;
        [Tooltip("Height of the yard stones.")] public float yard = .15f;
        [Range(.2f, 1), Tooltip("Walking speed in deep water.")] public float deepPace = .6f;
        [Min(.1f), Tooltip("Depth that counts as deep.")] public float deep = .38f;
        [Min(1), Tooltip("How much further a step in deep water is heard.")] public float stepLoudness = 1.85f;
        [Min(1), Tooltip("Metres over which the water runs out beyond the yard.")] public float runOut = 6;
        [Range(0, .3f), Tooltip("Water left behind the sandbags at a door.")] public float doorstep = .06f;
        [Header("The shape")]
        [Min(1)] public float shapeLength = 8.4f;
        [Min(.2f)] public float shapeWidth = 1.5f;
        [Min(.1f)] public float shapeSpeed = 1.05f;
        [Min(1), Tooltip("It keeps this far from Daniel.")] public float shapeDistance = 4.5f;

        internal Night For(int act) => Array.Find(nights, n => n.act == act);
    }
}
