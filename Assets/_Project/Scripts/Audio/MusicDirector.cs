using UnityEngine;

namespace TheLightHouse
{
    public sealed class MusicDirector : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] float stingerGain = .32f;
        [SerializeField, Range(0f, 1f)] float tensionGain = .24f;
        [SerializeField, Range(0f, 1f)] float pressureThreshold = .25f;
        [SerializeField] bool muted;
        float pressure;

        bool Muted => muted || (GameSettingsManager.Instance &&
            GameSettingsManager.Instance.CurrentOptions.musicVolume <= 0f);
        void OnEnable()
        {
            GameEvents.StoryBeatTriggered += Beat;
            GameEvents.DrownedPressureChanged += Pressure;
        }
        void OnDisable()
        {
            GameEvents.StoryBeatTriggered -= Beat;
            GameEvents.DrownedPressureChanged -= Pressure;
        }
        void Pressure(float value) => pressure = value;
        void Beat(StoryBeatTriggeredEvent value)
        {
            if (!Muted) GameEvents.RaiseAudioCue(new("music." + value.Id, Vector3.zero, stingerGain));
        }
        void Update()
        {
            var audio = SpatialAudio.Instance;
            if (!audio) return;
            float gain = Muted || audio.Rooms.Safe ? 0f :
                tensionGain * Mathf.InverseLerp(pressureThreshold, 1f, pressure);
            audio.Loop("music.tension", this, Vector3.zero, gain);
        }
    }
}
