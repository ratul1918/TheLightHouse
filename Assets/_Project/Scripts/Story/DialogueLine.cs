using System;
using UnityEngine;
namespace TheLightHouse {
[Serializable] public sealed class DialogueLine {
public string speaker;
[TextArea] public string text;
public AudioClip clip;
[NonSerialized] public AudioSource voiceEmitter;
/// <summary>Shown even with subtitles off, because the line is a rule of play and not only speech.</summary>
[NonSerialized] public bool always;
[Min(0.1f)] public float duration=4f;
public DialogueLine(string speaker,string text) { this.speaker=speaker; this.text=text; }
}}
