using UnityEngine;

namespace TheLightHouse
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class RecordedTransmitter : MonoBehaviour, IInteractable
    {
        [SerializeField] private Voice.VoiceLine martaVoiceLine;
        [SerializeField] private AudioClip loopingGreeting;
        [SerializeField, Min(0f)] private float subtitleDistance = 5f;
        [SerializeField] private float repeatInterval = 6f;
        [SerializeField] private float radioNoise = 7f;

        private bool revealed;
        private float nextRepeat;
        private DialogueLine greeting;
        private Transform player;

        public Voice.VoiceLine MartaVoiceLine => martaVoiceLine;
        public string Prompt => revealed ? "The recorder is stopped" : "Stop the recorder";
        public bool RequiresHold => false;

        private void Awake()
        {
            var source = GetComponent<AudioSource>();
            var library = Voice.VoiceDatabase.LoadRuntime();
            if (!martaVoiceLine && library) martaVoiceLine = library.GetLine("A4_MARTA_REVEAL_001");
            if (martaVoiceLine && martaVoiceLine.Clip) loopingGreeting = martaVoiceLine.Clip;
            greeting = new DialogueLine("Marta (recording)", martaVoiceLine ? martaVoiceLine.Text : "Daniel Hale. You made good time.")
            {
                clip = loopingGreeting,
                voiceEmitter = source
            };
            if (loopingGreeting) repeatInterval = Mathf.Max(repeatInterval, loopingGreeting.length + .5f);
            source.loop = false;
            source.playOnAwake = false;
            SpatialAudio.Route(source, "Radio", "World");
        }

        private void Start()
        {
            var controller = FindAnyObjectByType<FirstPersonController>();
            if (controller) player = controller.transform;
            if (!SpatialAudio.Instance) return;
            SpatialAudio.Instance.Loop("device.reels", this, transform.position, .35f);
            SpatialAudio.Instance.Loop("device.hiss", this, transform.position, .175f);
        }

        private void Update()
        {
            if (revealed || Time.time < nextRepeat) return;
            nextRepeat = Time.time + repeatInterval;
            if (player && (player.position - transform.position).sqrMagnitude <= subtitleDistance * subtitleDistance &&
                (!SubtitleUI.Instance || !SubtitleUI.Instance.IsPending(greeting)))
                GameEvents.RequestDialogue(greeting);
            GameEvents.RaiseNoiseEmitted(new(transform.position, radioNoise, gameObject));
        }

        public void Interact()
        {
            if (revealed) return;
            revealed = true;
            if (SubtitleUI.Instance) SubtitleUI.Instance.Skip(greeting);
            if (SpatialAudio.Instance)
            {
                SpatialAudio.Instance.Loop("device.reels", this, transform.position, 0f);
                SpatialAudio.Instance.Loop("device.hiss", this, transform.position, 0f);
            }
            GameEvents.RequestDialogue(new("Daniel", "The exact same line. It was recorded."));
            GameEvents.RaiseStorySignal("marta-recording");
            GameEvents.RaiseObjectiveChanged("Read the harbor ledger");
        }

        public void StopInteract() { }
    }
}
