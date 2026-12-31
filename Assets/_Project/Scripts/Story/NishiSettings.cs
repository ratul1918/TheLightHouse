using System;
using UnityEngine;

namespace TheLightHouse
{
    /// <summary>When the voices call in each act, and what answering one too early brings.</summary>
    [CreateAssetMenu(menuName = "TheLightHouse/Nishi Settings")]
    public sealed class NishiSettings : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            [Range(2, 5)] public int act = 3;
            [Tooltip("A story beat id. The voice waits for it.")] public string afterBeat;
            [Tooltip("Act III only: turns of the crank that must be done and settled first."), Range(0, 2)] public int afterTurns;
            [Min(0)] public float delay = 5;
            public bool realPerson;
        }

        public Entry[] calls = Array.Empty<Entry>();
        public AudioClip falseVoice;
        [Tooltip("Optional. Without one the real caller is read, not heard.")] public AudioClip realVoice;
        [Min(1)] public float answerWindow = 4;
        [Min(1)] public float gap = 6;
        [Min(0), Tooltip("Quiet seconds needed before a voice may start.")] public float calm = 1.5f;
        [Min(1)] public float voiceDistance = 7;
        [Range(0, 1)] public float voiceVolume = .9f;
        [Min(1), Tooltip("Act II has only Crane to send.")] public float craneLoudness = 22;
        [Min(1)] public float boatHorn = 12;
        [Header("The one that comes")]
        public Vector2 arriveFrom = new(7, 22);
        [Min(.2f)] public float pace = 1.25f;
        [Min(5)] public float staysFor = 32;
    }
}
