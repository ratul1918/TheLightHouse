using System.Collections.Generic;
using UnityEngine;

namespace TheLightHouse
{
    /// <summary>
    /// The room around an open device: its machine sounds, the voices in a receiver, and an island that does not
    /// wait. Nothing here is heard by Crane, so a flicker or a step behind the keeper never costs them anything.
    /// </summary>
    internal sealed class Workbench : MonoBehaviour
    {
        static readonly string[] Steps = { "footstep.plank.crouch.01", "footstep.plank.crouch.02" };
        static readonly string[] House = { "ambience.stair.creak", "ambience.joist", "ambience.wood.groan", "door.creak.01" };
        [SerializeField, Min(1)] float quietest = 11, longest = 24;
        readonly Dictionary<string, float> loops = new();
        readonly List<string> names = new();
        readonly Dictionary<string, AudioSource> voices = new();
        Component device;
        FirstPersonController player;
        ArcadeBoard board;
        bool haunted;
        float nextEvent, flickerUntil, nextStep;
        int stepsLeft;
        Vector3 stalker;

        Vector3 Place => device ? device.transform.position : transform.position;

        internal void Attach(Component owner, FirstPersonController keeper, ArcadeBoard surface, bool haunt)
        {
            device = owner;
            player = keeper;
            board = surface;
            haunted = haunt;
            nextEvent = Time.time + Random.Range(quietest, longest);
        }

        internal void Cue(string id, float gain, float pitch) => GameEvents.RaiseAudioCue(new(id, Place, gain, pitch));

        internal void Loop(string id, float gain, float pitch)
        {
            if (!SpatialAudio.Instance || gain <= 0 && !loops.ContainsKey(id)) return;
            loops[id] = gain;
            SpatialAudio.Instance.Loop(id, this, Place, gain, pitch);
        }

        /// <summary>A recorded voice held at a level, for a receiver that is being tuned across it.</summary>
        internal void Voice(string clip, float gain, float pitch = 1)
        {
            if (!voices.TryGetValue(clip, out var source))
            {
                if (gain <= 0) return;
                var sound = Resources.Load<AudioClip>("Audio/" + clip);
                source = new GameObject("Receiver voice").AddComponent<AudioSource>();
                source.transform.SetParent(transform, false);
                source.playOnAwake = false;
                SpatialAudio.Route(source, "Radio", "World");
                source.spatialBlend = 0;
                source.loop = true;
                source.clip = sound;
                voices[clip] = source;
            }
            if (!source.clip) return;
            source.volume = gain;
            source.pitch = pitch;
            if (gain > .001f && !source.isPlaying) source.Play();
            else if (gain <= .001f && source.isPlaying) source.Pause();
        }

        internal void Flicker(float seconds) => flickerUntil = Mathf.Max(flickerUntil, Time.time + seconds);

        internal void Hush()
        {
            if (SpatialAudio.Instance && loops.Count > 0)
            {
                names.AddRange(loops.Keys);
                foreach (string id in names) SpatialAudio.Instance.Loop(id, this, Place, 0);
                names.Clear();
            }
            loops.Clear();
            foreach (var source in voices.Values) if (source) source.Pause();
        }

        void Update()
        {
            if (board)
            {
                float dim = 0;
                if (Time.time < flickerUntil)
                    dim = Mathf.PerlinNoise(Time.time * 19, 3) > .46f ? .74f : .12f;
                if (!Mathf.Approximately(board.Dim, dim)) { board.Dim = dim; board.SetVerticesDirty(); }
            }
            if (Time.timeScale <= 0 || !haunted) return;
            if (stepsLeft > 0 && Time.time >= nextStep)
            {
                // Each step lands nearer, then they stop. Nobody is there.
                stalker = Vector3.MoveTowards(stalker, Behind(1.3f), .85f);
                GameEvents.RaiseAudioCue(new(Steps[stepsLeft % 2], stalker, .3f, Random.Range(.86f, .95f)));
                nextStep = Time.time + Random.Range(.62f, .84f);
                if (--stepsLeft == 0) nextEvent = Time.time + Random.Range(quietest, longest);
            }
            if (stepsLeft > 0 || Time.time < nextEvent) return;
            nextEvent = Time.time + Random.Range(quietest, longest);
            switch (Random.Range(0, 4))
            {
                case 0 when player:
                    stalker = Behind(4.2f);
                    stepsLeft = Random.Range(3, 5);
                    nextStep = Time.time;
                    break;
                case 1:
                    GameEvents.RaiseAudioCue(new(House[Random.Range(0, House.Length)], Behind(3.4f), .42f, Random.Range(.84f, 1)));
                    break;
                default:
                    Flicker(Random.Range(.35f, .8f));
                    Cue("device.torch.off", .12f, .8f);
                    break;
            }
        }

        Vector3 Behind(float metres)
        {
            var view = player ? player.transform : Camera.main ? Camera.main.transform : transform;
            return view.position - view.forward * metres + view.right * Mathf.Sin(Time.time) * 1.1f;
        }

        void OnDisable() => Hush();
    }
}
