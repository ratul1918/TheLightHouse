using UnityEngine;

namespace TheLightHouse
{
    /// <summary>Waits for a quiet minute, then lets a voice call Daniel's name. Each voice is heard once in a watch.</summary>
    public sealed class NishiNight : MonoBehaviour
    {
        static NishiNight active;
        internal static bool Listening => active && active.call && active.call.Open;
        internal static void Answer() { if (active && active.call) active.call.Answer(); }
        // Answering has a key of its own. A hand on a door must never speak for him.
        internal static bool Waiting => Listening && !(active.health && active.health.IsHidden);
        internal NishiCall Call => call;
        internal string LastOutcome { get; private set; }

        NishiSettings settings;
        int act, current = -1;
        float quiet, due = -1, heardAt;
        DialogueLine spoken;
        NishiCall call;
        AudioSource source;
        SaveSystem save;
        StoryDirector story;
        DrownedManager shore;
        StalkerAI crane;
        PlayerHealthState health;
        FirstPersonController player;
        StormEndCondition storm;

        internal static void Begin(GameObject host, int act)
        {
            var found = Resources.Load<NishiSettings>("NishiCalls");
            if (!found || !System.Array.Exists(found.calls, c => c.act == act)) return;
            var night = host.AddComponent<NishiNight>();
            night.settings = found;
            night.act = act;
        }

        void Start()
        {
            active = this;
            save = FindAnyObjectByType<SaveSystem>();
            story = FindAnyObjectByType<StoryDirector>();
            shore = FindAnyObjectByType<DrownedManager>();
            crane = FindAnyObjectByType<StalkerAI>(FindObjectsInactive.Include);
            health = FindAnyObjectByType<PlayerHealthState>();
            player = health ? health.GetComponent<FirstPersonController>() : null;
            storm = FindAnyObjectByType<StormEndCondition>();
            var mouth = new GameObject("A voice");
            mouth.transform.SetParent(transform, false);
            source = mouth.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.volume = settings.voiceVolume;
            SpatialAudio.Route(source, "Voice", "Shanty");
            call = mouth.AddComponent<NishiCall>();
            call.onPrompt.AddListener(Heard);
            call.onWrongAnswer.AddListener(Wrong);
            call.onRealAnswered.AddListener(Real);
            call.onIgnored.AddListener(Silence);
        }

        void OnEnable() => GameEvents.StoryBeatTriggered += Beat;
        void OnDisable() => GameEvents.StoryBeatTriggered -= Beat;
        void OnDestroy() { if (active == this) active = null; }

        // First light silences them, even in the middle of a name.
        void Beat(StoryBeatTriggeredEvent e)
        {
            if (e.Id != "A5-B04") return;
            if (call) call.Cease();
            if (source) source.Stop();
            if (spoken != null && SubtitleUI.Instance) SubtitleUI.Instance.Skip(spoken);
            spoken = null;
            current = -1;
        }

        string Key(int index) => $"nishi/{act}/{index}";
        NishiSettings.Entry Entry => settings.calls[current];

        // The gallery door and the lamp below are trouble enough while they last.
        bool Ready(NishiSettings.Entry e) => story && !story.HasCompleted("A5-B04") && (string.IsNullOrEmpty(e.afterBeat) || story.HasCompleted(e.afterBeat)) &&
            (e.afterTurns == 0 || storm && storm.TurnsDone >= e.afterTurns && !storm.Blocked);

        bool Troubled => health && (health.IsHidden || health.IsCaught) || DrownedGrasp.Current is { } hand && (hand.Holding || hand.Reaching) ||
            crane && crane.isActiveAndEnabled && !crane.PostRevealMode && crane.CurrentState is StalkerAI.StalkerState.Hunt or StalkerAI.StalkerState.CheckHidingSpot;

        bool Calm => player && !KeeperChoice.Pending && player.MovementEnabled && !player.InteractionBlocked && player.Grounded && !health.IsCaught && !health.IsHidden &&
            !health.IsRecoveringFromCheckpoint && !MiniGameScreen.IsOpen && !DevicePopup.IsOpen && !LogbookReaderUI.Reading &&
            !(SubtitleUI.Instance && SubtitleUI.Instance.Busy) &&
            !(storm && storm.isActiveAndEnabled && storm.Blocked) && !(shore && shore.Summoned) &&
            !(DrownedGrasp.Current is { } hand && (hand.Holding || hand.Reaching)) &&
            !(crane && crane.isActiveAndEnabled && !crane.PostRevealMode && crane.CurrentState is StalkerAI.StalkerState.Hunt or StalkerAI.StalkerState.CheckHidingSpot);

        void Update()
        {
            if (Time.deltaTime <= 0 || !call) return;
            if (call.Running)
            {
                // Nobody calls over a chase or into a cupboard. It waits, and starts again from the first call.
                if (!Troubled) return;
                call.Cease();
                if (source) source.Stop();
                if (spoken != null && SubtitleUI.Instance) SubtitleUI.Instance.Skip(spoken);
                spoken = null;
                due = Time.time + 12;
                quiet = 0;
                return;
            }
            if (current < 0)
            {
                due = -1;
                for (int i = 0; i < settings.calls.Length && current < 0; i++)
                    if (settings.calls[i].act == act && !(save && save.KnowsChartEntry(Key(i))) && Ready(settings.calls[i])) current = i;
                if (current < 0) return;
                due = Time.time + Entry.delay;
                quiet = 0;
            }
            quiet = Calm ? quiet + Time.deltaTime : 0;
            if (Time.time < due || quiet < settings.calm) return;
            if (Taught()) { due = Time.time + 4.8f; return; }
            Place();
            call.Prepare(source, Entry.realPerson ? settings.realVoice : settings.falseVoice, Entry.realPerson, settings.answerWindow, settings.gap);
            call.Begin();
        }

        // He has to know the rule before the first of them, whether or not he stopped to read the page.
        bool Taught()
        {
            if (!save || save.KnowsChartEntry("nishi/rule")) return false;
            save.DiscoverChartEntry("nishi/rule");
            var journal = FindAnyObjectByType<LogbookJournal>();
            if (journal && journal.HasRead("the-caller")) return false;
            Say("Daniel", "Crane left a page about this. They call your name twice. Only the living call a third time.", 4.4f);
            return true;
        }

        // Always from behind him, a little below, where he would have to turn round to look.
        void Place()
        {
            var back = -player.transform.forward;
            source.transform.position = player.transform.position + Quaternion.Euler(0, Random.Range(-50f, 50f), 0) * back * settings.voiceDistance + Vector3.up * .6f;
        }

        void Heard(bool open)
        {
            if (!open) return;
            heardAt = Time.time;
            spoken = Say("", call.Count switch { 1 => "(a voice calls, once)  “Daniel...”", 2 => "(the voice again, twice now)  “Daniel...”", _ => "(a third time)  “Daniel!”" }, settings.answerWindow - .4f);
        }

        static DialogueLine Say(string who, string text, float seconds)
        {
            var line = new DialogueLine(who, text) { duration = seconds, always = true };
            GameEvents.RequestDialogue(line);
            return line;
        }

        void Close(string outcome)
        {
            LastOutcome = outcome;
            if (spoken != null && SubtitleUI.Instance) SubtitleUI.Instance.Skip(spoken);
            spoken = null;
            if (save) save.DiscoverChartEntry(Key(current));
            current = -1;
        }

        void Wrong()
        {
            Close("wrong");
            Say("Daniel", "Hello? Who is there?", 2.2f);
            Say("", act == 2 ? "(on the path, heavy boots stop and turn)" : "(something wet turns toward your voice)", 3);
            // Act II has no dead on the land yet. The one who walks there hears him instead.
            if (act == 2) player.GetComponent<NoiseEmitter>()?.Emit(settings.craneLoudness);
            else if (shore) shore.Summon(player.transform, settings);
        }

        void Real()
        {
            Close("real");
            Say("Daniel", "Here! Up at the light!", 2.2f);
            Say("Boatman", "Three times, and only then. Good lad. Keep her burning, I am standing off until morning.", 5.5f);
            Say("", "(a boat’s horn, and the shapes on the shore draw back)", 3.4f);
            if (shore) shore.Horn(settings.boatHorn);
        }

        void Silence()
        {
            bool real = Entry.realPerson;
            Close("ignored");
            Say("", real ? "(an engine coughs and moves off along the reef)" : "(no third call. Only the water)", 3);
        }
    }
}
