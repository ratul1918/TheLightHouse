using System.Collections;
using UnityEngine;

namespace TheLightHouse
{
    [RequireComponent(typeof(NoiseEmitter))]
    [RequireComponent(typeof(AudioSource))]
    public sealed class Radio : MonoBehaviour, IInteractable, IDanielInteractionPose
    {
        [SerializeField] private DialogueLine greeting = new("Marta", "Daniel... Daniel Hale. You made it before dark. Thomas left the lamp cold. You have to climb the tower and light it now.");
        [SerializeField] private DialogueLine[] reassurance = { new("Marta", "Questions after the lamp, Daniel. You have minutes.") };
        [SerializeField] private TheLightHouse.Voice.VoiceLine martaVoiceLine;
        [SerializeField] private float loudness = 7f;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip radioTransmissionClip;

        public TheLightHouse.Voice.VoiceLine MartaVoiceLine => martaVoiceLine;

        private bool available;
        private bool held;
        private int index;
        private bool greetingPlayed;

        internal bool Available => available;
        public string Prompt => available ? "Operate radio" : gameObject.scene.name == "Act1"
            ? "Radio quiet · inspect the warm meal" : "Radio quiet";
        public bool RequiresHold => false;
        [SerializeField] Transform tuningGrip;
        DanielCue IDanielInteractionPose.ViewmodelCue => DanielCue.RadioTune;
        Transform IDanielInteractionPose.ViewmodelAnchor => tuningGrip;

        private void Awake()
        {
            if (!audioSource) audioSource = GetComponent<AudioSource>();
            if (!audioSource) audioSource = gameObject.AddComponent<AudioSource>();
            SpatialAudio.Route(audioSource, "Radio", "World");
            audioSource.playOnAwake = false;

            var library = Voice.VoiceDatabase.LoadRuntime();
            if (!martaVoiceLine && library) martaVoiceLine = library.GetLine("A1_MARTA_001");
            if (martaVoiceLine && martaVoiceLine.Clip)
            {
                greeting.text = martaVoiceLine.Text;
                greeting.clip = martaVoiceLine.Clip;
            }
            else if (radioTransmissionClip)
            {
                greeting.clip = radioTransmissionClip;
            }
            greeting.voiceEmitter = audioSource;
            foreach (var reply in reassurance) reply.voiceEmitter = audioSource;
        }

        private void OnEnable() => GameEvents.StoryBeatTriggered += Beat;
        private void OnDisable() => GameEvents.StoryBeatTriggered -= Beat;

        private void Beat(StoryBeatTriggeredEvent e)
        {
            if (e.Id != "A1-B04") return;
            available = true;
            StartCoroutine(Call());
        }

        [Header("The first call")]
        [SerializeField, Min(0)] private float quietSeconds = 1.6f;
        [SerializeField, Min(0)] private float crackleSeconds = 1.3f;

        // Daniel is left alone with the plate for a moment. Then the set crackles behind him, and only then she speaks.
        private IEnumerator Call()
        {
            yield return null;
            while (SubtitleUI.Instance && SubtitleUI.Instance.Busy) yield return null;
            yield return new WaitForSeconds(quietSeconds);
            if (greetingPlayed) yield break;
            GameEvents.RaiseAudioCue(new("device.radio", transform.position, 1, .9f));
            GetComponent<NoiseEmitter>().Emit(loudness);
            yield return new WaitForSeconds(crackleSeconds);
            PlayTransmission();
        }

        public void Interact()
        {
            if (held || !available) return;
            held = true;
            GameEvents.RaiseAudioCue(new("device.radio",transform.position,.65f));
            // Her greeting comes before whatever the next beat has her say, however quickly he answers.
            bool greeted = greetingPlayed;
            PlayTransmission();
            GameEvents.RaiseStorySignal("radio");

            if (greeted && (!SubtitleUI.Instance || !SubtitleUI.Instance.IsPending(greeting)) && reassurance.Length > 0)
            {
                var reply = reassurance[index % reassurance.Length];
                if (!SubtitleUI.Instance || !SubtitleUI.Instance.IsPending(reply))
                {
                    index++;
                    GameEvents.RequestDialogue(reply);
                }
            }
        }

        internal void ReplayKnownTransmission()
        {
            if (greeting.clip && (!SubtitleUI.Instance || !SubtitleUI.Instance.IsPending(greeting)))
                GameEvents.RequestDialogue(greeting);
        }

        internal void RestoreGreeting() => available = greetingPlayed = true;

        public void StopInteract() => held = false;

        private void PlayTransmission()
        {
            if (greetingPlayed) return;
            greetingPlayed = true;
            GameEvents.RequestDialogue(greeting);
        }

        public void ReceiveServerMessage(string id, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            GameEvents.RaiseAudioCue(new("device.radio", transform.position, .5f, .9f));
            // From Act IV the set answers by itself. Nobody signs those lines.
            GameEvents.RequestDialogue(new(id != null && id.StartsWith("marta") ? "Marta" : "Radio", text) { voiceEmitter = audioSource });
        }

    }
}
