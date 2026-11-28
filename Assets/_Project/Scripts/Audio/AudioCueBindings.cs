using System;
using UnityEngine;

namespace TheLightHouse
{
    public sealed class AudioCueBindings : ScriptableObject
    {
        [Serializable]
        public struct Binding
        {
            public string id;
            public AudioClip clip;
        }

        public Binding[] entries = Array.Empty<Binding>();
    }
}
