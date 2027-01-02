
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TheLightHouse
{
    /// <summary>Scene-local projection of the campaign HUD's existing player and objective.</summary>
    [DefaultExecutionOrder(50)]
    public sealed class IslandChart : MonoBehaviour
    {
        static IslandChart active;
        static int cancelFrame = -1;
        static readonly Color Brass = new Color32(182,154,101,255);
        static readonly Color Bone = new Color32(216,212,201,255);
        static readonly string[] FloorKeys = {"chart/exterior","chart/cellar","chart/ground","chart/study","chart/upper","chart/lantern","chart/spiral-low","chart/spiral-high"};
        readonly Texture2D[] sheets = new Texture2D[8];
        readonly bool[] discovered = new bool[8];
        IslandChartData atlas;
        FirstPersonController player;
        PlayerHealthState health;
        SaveSystem save;
        Boatman boat;
        ShorelineEnding farewell;
        GameStateMachine state;
        GameOptionsData defaults = new();
        static readonly int[] FloorOrder={0,1,2,3,4,6,7,5};
        Texture2D exploredCellar;
        CanvasGroup visibility;
        RectTransform frame, arrow, diamond, stair, escape;
        RawImage paper;
        Text title, instruction, arrowLevel;
        Font bodyFont, headingFont;
        RectTransform[] landmarks;
        string[] landmarkKeys;
        Sprite surround;
        InputAction binding;
        int floor, viewed=-1, pendingFloor=-1;
        float floorSince, nextSample;
        float size=-1;
        bool expanded, handling, reading;
        string objective;
        Transform target;
        readonly Dictionary<string,Transform> destinations = new();
        ChartRoom room;
        int width, height;
        GameOptionsData Options => GameSettingsManager.Instance ? GameSettingsManager.Instance.CurrentOptions : defaults;

        internal void Initialize(FirstPersonController owner)
        {
            var json=Resources.Load<TextAsset>("Charts/atlas");
            if (!json || !owner) { enabled=false; return; }
            atlas=JsonUtility.FromJson<IslandChartData>(json.text);
            for(int i=0;i<sheets.Length;i++) sheets[i]=Resources.Load<Texture2D>("Charts/floor"+i);
            player=owner; exploredCellar=Resources.Load<Texture2D>("Charts/cellar-explored");
            bodyFont=Resources.Load<Font>("Interface/Inter");
            TowerLettering.Install(bodyFont);
            headingFont=Resources.Load<ChartTypefaces>("Charts/typefaces").heading;
            health=owner.GetComponent<PlayerHealthState>();
            save=FindAnyObjectByType<SaveSystem>();
            boat=FindAnyObjectByType<Boatman>(); farewell=FindAnyObjectByType<ShorelineEnding>(); state=FindAnyObjectByType<GameStateMachine>();
            binding=owner.ChartInput;
            binding?.Enable();
            Build();
            active=this;
            hud=GetComponent<HudRoot>();
            watch=new WatchCourse(owner);
            hint=binding?.actionMap.FindAction("ShowHint");
            hint?.Enable();
            viewCamera=owner.GetComponentInChildren<Camera>() ?? Camera.main;
            GameEvents.ObjectiveChanged+=Changed;
            GameEvents.StoryBeatTriggered+=Completed;
            GameEvents.ItemCollected+=Item;
            GameEvents.ItemConsumed+=Changed;
            GameEvents.StalkerStateChanged+=Threat;
            GameEvents.PlayerHidden+=Hidden;
            GameEvents.LampStateChanged+=Lamp;
            GameEvents.DoorStateChanged+=DoorChanged;
            GameEvents.ReadingStateChanged+=Read;
            GameEvents.ViewmodelInteractionChanged+=Handle;
            GameEvents.PlayerRespawned+=ResetTracking;
        }

        [SerializeField,Min(5)] float hintDelay = 65f;
        [SerializeField,Min(1)] float hintDuration = 9f;
        InputAction hint;
        WatchCourse watch;
        int reserveReading = -1;
        HudRoot hud;
        Course current;
        string beat, hintKey, hintPath;
        int progress, mode = -1, attempts;
        float stalled, remaining, poll;
        [SerializeField, Min(5)] float nightHintDelay = 24;
        bool suggested, dirty = true, detailed, repeatHint;
        string pendingNote;

        void Dirty() { dirty = true; route.Invalidate(); }
        void Changed(string _) => Dirty();
        void Threat(StalkerAI.StalkerState state)
        {
            if (state is StalkerAI.StalkerState.Hunt or StalkerAI.StalkerState.CheckHidingSpot or StalkerAI.StalkerState.Climb)
            {
                pendingNote=null;
                remaining=0;
                if (hud) hud.ClearCourseFeedback();
            }
            Dirty();
        }
        void Hidden(PlayerHiddenEvent _) => Dirty();
        void Item(ItemCollectedEvent _) => Dirty();
        void Lamp(LampStateChangedEvent _) => Dirty();
        void DoorChanged(DoorStateChangedEvent e)
        {
            if(e.Previous == DoorState.Locked && e.Current != DoorState.Locked)
                pendingNote = e.DoorId == "cellar-door" ? "Cellar unlocked" : "Door unlocked";
            Dirty();
        }
        [SerializeField, Min(0)] float linkedFeedbackSeconds = 1.5f;
        float heardAt = float.NegativeInfinity;
        void Completed(StoryBeatTriggeredEvent e)
        {
            if (e.Id.StartsWith("A2-"))
            {
                pendingNote = null;
                if (e.Id == "A2-B04") heardAt = Time.unscaledTime;
                if (!watch.Danger && Options.guidanceLevel != 2) hud.Feedback(e.Id switch
                {
                    "A2-B01" => "Low reserve · sound below",
                    "A2-B02" => "Humming traced · wet tracks",
                    "A2-B03" => "Print examined · footsteps nearby",
                    "A2-B04" => "Your movement was heard",
                    "A2-B05" => Time.unscaledTime - heardAt <= linkedFeedbackSeconds ? "Steps heard · the figure moved" : "The figure moved",
                    "A2-B06" => "Knocking at the front door",
                    _ => "Hidden safely · Night Watch complete"
                });
            }
            else if (current.Task != null && beat == e.Id && !watch.Danger && current.Task is not ("Break sight and hide" or "Stay still and listen"))
                pendingNote = e.Id switch
                {
                    "A1-B02" => "Harrow Rock · ashore",
                    "A1-B03" => "Tower open · exterior ladder beside entrance",
                    "A1-B04" => "The meal is still warm",
                    "A1-B05" => "Radio contact established",
                    "A1-B06" => "Lamp lit · night watch begins",
                    "A3-B02" => "Diesel failed · emergency dynamo upstairs",
                    "A3-B03" => "First stroke · step away and let the beam dim",
                    "A3-B04" => "They moved · crank the light back up",
                    "A3-B09" => "Beacon steady",
                    "A4-B01" => "Wreck account found · check the storeroom",
                    "A4-B02" => "Cellar unlocked · trace the signal",
                    "A4-B03" => "Recording saved · inspect the ledger",
                    "A4-B04" => "Ledger read · follow Crane’s trail",
                    "A5-B01" => "Yard flooded · up the ladder to the lamp",
                    "A5-B02" => "Beam steady · keep it burning",
                    "A5-B04" => "First light · down through the tower",
                    _ => null
                };
            Dirty();
        }
        internal static bool Focused(IInteractable item) => active && active.target &&
            active.Options.guidanceLevel == 1 && active.Options.objectiveAssistance &&
            item is Component component && (component.transform.IsChildOf(active.target) || active.target.IsChildOf(component.transform));

        internal static string OpenWork() => active ? active.watch.OpenWork() : "No active watch.";

        internal static string CurrentWatch()
        {
            if (!active) return "No active watch.";
            var view = active.watch;
            Course task = view.Read();
            if (task.Task == null || view.Beat == null) return "Watch complete.";
            string counter = view.Counter;
            if (counter.Length > 0) counter = "   ·   " + counter;
            char act = view.Beat[1];
            return "Act " + WatchCourse.Mission(act) + counter + "\n" + WatchCourse.Goal(act) +
                "\n\n" + view.Reason + "\n\nActive   ·   " + task.Task + "\n" + task.Place +
                (view.Danger ? "\n" + task.Hint : "\n\nChoose Task hint for the next action.");
        }

        internal static string Discoveries()
        {
            var text = new System.Text.StringBuilder();
            if (active && active.save)
                for (int i=0; i<active.landmarkKeys.Length; i++)
                    if (active.save.KnowsChartEntry(active.landmarkKeys[i]))
                        text.AppendLine(active.atlas.rooms[i].title);
            return text.Length == 0 ? "No rooms charted yet." : text.ToString();
        }

        internal static string History()
        {
            if (!active) return "";
            var text = new System.Text.StringBuilder();
            string[][] entries = {
                new[]{"Ferry crossing","Dock reached","Tower opened","Meal inspected","Radio answered","First light"},
                new[]{"Low reserve","Shanty below","Wet prints","Footsteps heard","Shallows observed","Knocking","Survived the watch"},
                new[]{"Storm arrived","Generator down","First crank","Darkness","Starter tested","Steps on the stairs","Beacon pulse","Courtyard filling","Storm eased"},
                new[]{"Marguerite","Lighthouse page","Recording recovered","Ledger read","Family photograph","Final entry"},
                new[]{"Courtyard reached","Light held","Crane intervened","Dawn","Last line","Departure"}
            };
            for(int a=0;a<entries.Length;a++)
                for(int b=0;b<entries[a].Length;b++)
                {
                    string id=$"A{a+1}-B{b+1:00}";
                    if (active.watch.Done(id) || active.save && (active.save.HasCommittedStoryFlag(id) || active.save.Data.flags.Contains(id)))
                        text.Append(a+1).Append("   /   ").AppendLine(entries[a][b]);
                }
            return text.Length == 0 ? "No completed objectives yet." : text.ToString();
        }

        internal static string CurrentBrief => active && active.current.Task != null
            ? $"{active.current.Task} · {active.current.Place}" : null;

        internal static string RoomAt(Vector3 position)
        {
            if (!active || active.atlas == null) return null;
            int layer = active.atlas.Locate(position, active.floor, out var area);
            return area?.title ?? active.atlas.layers[layer].title;
        }

        internal static string SavedTask => active ? active.watch?.Read(preview: true).Task : null;
        internal static string NextTask => active ? active.watch?.Read().Task : null;
        // Presentation only. Keep interaction targets and input dispatch live during a warning.
        internal static bool SuppressPrompt(IInteractable item) => KeeperChoice.Choosing || active && active.watch != null &&
            (active.watch.Emergency || active.watch.InCover || active.defensive ||
             item is CrankStation && active.watch.Pursued);
        [SerializeField, Min(3)] float courseSeconds = 10f;
        [SerializeField, Min(2)] float plainSeconds = 6;
        [Tooltip("What the storm asks for is said again after this long, until it is done.")]
        [SerializeField, Min(5)] float remindSeconds = 28;
        string courseTask, shownText;
        bool Plain => !HudRoot.Full && Options.guidanceLevel != 1;
        float lessonUntil;
        string lesson;
        /// <summary>What stands on the screen in quiet play. Each danger explains itself once in a whole story, and never again.</summary>
        string PlainText(string help)
        {
            string now = watch.Clutch ? "grasp" : watch.Pursued ? "crane" : null;
            if (now != null && save && !save.KnowsChartEntry("lesson/" + now))
            {
                save.DiscoverChartEntry("lesson/" + now);
                lesson = now;
                lessonUntil = Time.unscaledTime + plainSeconds;
            }
            if (Time.unscaledTime < lessonUntil)
                return lesson == "grasp" ? $"It has hold of you. {Controls.Label("Shove", "Right mouse")} to shove it off" : "Break his sight, then hide";
            if (watch.Danger || watch.Clutch) return "";
            string aim = watch.Aim ?? current.Task;
            return beat == "A1-B03" && !string.IsNullOrEmpty(help) ? $"{aim}     [{help}] Help" : aim;
        }
        float courseUntil;
        bool courseShown = true;
        bool defensive, covered, exposed;
        bool serviceInterrupted;
        internal static bool InPlay => active && active.isActiveAndEnabled && !active.expanded;
        internal static bool Threatened => active && active.watch != null && (active.watch.Danger || active.watch.Emergency || active.watch.InCover);
        internal static bool ServiceInterrupted => active && active.serviceInterrupted;
        internal static void Report(string message, bool interrupted)
        {
            if (active)
            {
                active.serviceInterrupted = interrupted;
                active.pendingNote = interrupted ? null : message;
                active.Dirty();
            }
        }
        internal static void Blocked()
        {
            if (active && ++active.attempts >= 2 && !active.watch.Danger)
                active.stalled = active.hintDelay;
        }

        void RefreshCourse(bool free)
        {
            var options = Options;
            bool urgent = watch.Emergency, hidden = watch.InCover, seen = watch.SeenEntry;
            if (urgent != defensive || hidden != covered || seen != exposed)
            {
                defensive = urgent;
                covered = hidden;
                exposed = seen;
                dirty = true;
                remaining = 0;
            }
            bool manual = free && !watch.Danger && !covered && hint != null && hint.WasPressedThisFrame();
            if (free)
            {
                remaining -= Time.unscaledDeltaTime;
                if (!watch.Danger && !player.IsHidden) stalled += Time.unscaledDeltaTime;
                if (watch.Danger) { pendingNote=null; remaining=0; }
                else if (pendingNote != null)
                {
                    if(options.guidanceLevel != 2) hud.Feedback(pendingNote);
                    pendingNote = null;
                }
            }
            float delay = beat?.StartsWith("A2-", System.StringComparison.Ordinal)==true ? nightHintDelay : hintDelay;
            bool automatic = free && options.guidanceLevel != 2 && options.objectiveAssistance &&
                !suggested && !player.IsHidden && !watch.Danger && stalled >= (options.guidanceLevel == 1 ? delay * .4f : delay);
            if (manual || automatic)
            {
                repeatHint = suggested;
                remaining = hintDuration;
                suggested = true;
            }
            if (dirty || Time.unscaledTime >= poll || mode != options.guidanceLevel || manual || automatic || detailed != (remaining > 0))
            {
                dirty = false;
                poll = Time.unscaledTime + (watch.Danger || urgent ? .065f : .35f);
                var next = watch.Read();
                if (free && !watch.Danger && !covered && options.guidanceLevel != 2 && save && watch.InspectCover(out var coverKey) &&
                    !save.KnowsChartEntry(coverKey))
                {
                    save.DiscoverChartEntry(coverKey);
                    hud.Feedback("Cover found · break sight before hiding");
                }
                bool refresh = current.Place != next.Place || current.Hint != next.Hint;
                bool coverChanged = next.Target=="near-cover" && target!=watch.NearestCover();
                bool changed = coverChanged || beat != watch.Beat || next.Task != current.Task || next.Target != current.Target;
                if (changed)
                {
                    stalled = attempts = 0;
                    remaining = manual ? hintDuration : 0;
                    if (beat == watch.Beat && current.Task != null && next.Task != null && !watch.Danger &&
                        !player.IsHidden && current.Target != null && next.Target != null && pendingNote == null)
                        pendingNote = current.Task switch
                        {
                            "Restore the electrical circuit" or "Inspect the lamp’s failed circuit" when next.Place == "Boat shed" || next.Task == "Connect the fuel line" => "Power restored",
                            "Take the spare inside the cover" when next.Task == "Fit the spare in slot C" => "Spare recovered",
                            "Connect the fuel line" or "Finish transferring fuel" when next.Task == "Ignite the lamp by hand" => "Tank ready",
                            _ => null
                        };
                    suggested = manual;
                    repeatHint = false;
                    beat = watch.Beat;
                    current = next;
                    SetObjective(next.Target);
                    route.Invalidate();
                }
                else
                {
                    current = next;
                    if (refresh && expanded) SetLegend();
                }
                string path = hint != null && hint.bindings.Count > 0 ? hint.bindings[0].effectivePath : null;
                if (manual || automatic || refresh || changed || detailed != (remaining > 0) || hintPath != path + Controls.Pad || progress != watch.Progress || reserveReading != watch.ReserveReading || mode != options.guidanceLevel)
                {
                    mode = options.guidanceLevel;
                    detailed = remaining > 0;
                    progress = watch.Progress;
                    if(hintPath != path + Controls.Pad) { hintPath = path + Controls.Pad; hintKey = Controls.Label(hint); }
                    if (beat != null && current.Task != null)
                    {
                        char act = beat[1];
                        int step = beat[5] - '0';
                        int count = act == '2' ? 7 : 6;
                        reserveReading = watch.ReserveReading;
                        string counter = watch.Counter;
                        if (counter.Length == 0 && act is '2' or '4' or '5') counter = step + "/" + count;
                        string help = string.IsNullOrEmpty(hintKey) ? "" : "    ·    [" + hintKey + "] Hint";
                        string guidance = watch.Danger ? current.Place : current.Place + help;
                        if (detailed)
                        {
                            bool direct = repeatHint || watch.Danger || options.guidanceLevel == 1;
                            guidance = direct ? current.Hint : watch.Clue(current);
                        }
                        if (Plain && !detailed)
                        {
                            shownText = PlainText(hintKey);
                            hud.CourseText("", shownText, "");
                        }
                        else hud.CourseText("ACT " + WatchCourse.Mission(act) + (counter == "" ? "" : "     /     " + counter),
                            current.Task, guidance);
                        if (!Plain || detailed) shownText = current.Task;
                    }
                }
            }
            // The breath bar owns concealment. Keep the watch and its
            // return instruction visible above it while the timer is live.
            bool listen = beat is "A2-B05" or "A2-B06" or "A2-B07" ||
                (covered && player.gameObject.scene.name=="Act3");
            // A new task stays long enough to read, then leaves the dark alone.
            // Danger, cover and the hint key bring it back. Guided play keeps it.
            if (Plain)
            {
                // One line when the scene asks something new, then nothing but the island.
                if (free && !string.IsNullOrEmpty(shownText) && (courseTask != shownText || detailed ||
                    !watch.Danger && Time.unscaledTime > courseUntil + remindSeconds && current.Target?.StartsWith("siege-") == true))
                {
                    courseTask = shownText;
                    courseUntil = Time.unscaledTime + plainSeconds;
                }
                courseShown = Time.unscaledTime < courseUntil;
                hud.CourseVisible(free && !covered && beat != null && courseShown && !string.IsNullOrEmpty(shownText) && mode != 2 || free && detailed);
                return;
            }
            if (free && (courseTask != current.Task || defensive || covered || detailed))
            {
                courseTask = current.Task;
                courseUntil = Time.unscaledTime + courseSeconds;
            }
            courseShown = HudRoot.Full || options.guidanceLevel == 1 || Time.unscaledTime < courseUntil;
            hud.CourseVisible(free && (!covered || listen && !exposed) && current.Task != null && beat != null &&
                (defensive || mode != 2 || detailed) && courseShown);
        }

        void ResetTracking() { repeatHint=suggested=false; Dirty(); serviceInterrupted=false; pendingNote=null; remaining=stalled=0; Close(); pendingFloor=-1; nextSample=0; handling=reading=false; }
        void Handle(Interactor source,IInteractable item,bool started) { if(source && source.transform.IsChildOf(player.transform)) handling=started; }
        void Read(ReadingStateChangedEvent e) => reading=e.IsReading;
        void OnDisable() { Close(); }
        void OnDestroy()
        {
            if(active==this)active=null;
            GameEvents.ObjectiveChanged-=Changed;
            GameEvents.StoryBeatTriggered-=Completed;
            GameEvents.ItemCollected-=Item;
            GameEvents.ItemConsumed-=Changed;
            GameEvents.StalkerStateChanged-=Threat;
            GameEvents.PlayerHidden-=Hidden;
            GameEvents.LampStateChanged-=Lamp;
            GameEvents.DoorStateChanged-=DoorChanged;
            GameEvents.ReadingStateChanged-=Read;
            GameEvents.ViewmodelInteractionChanged-=Handle;
            GameEvents.PlayerRespawned-=ResetTracking;
            if(surround)Destroy(surround);
        }

        internal static bool ConsumeCancel()
        {
            if(cancelFrame==Time.frameCount)return true;
            if(!active || !active.expanded)return false;
            active.Close(); cancelFrame=Time.frameCount; return true;
        }

        void Close()
        {
            if(!expanded)return;
            expanded=false;
            if(player)player.UnlockControls(this);
            viewed=-1;size=-1;
        }

        void LateUpdate()
        {
            if(!frame || !player)return;
            if ((Time.frameCount & 7)==0) TowerLettering.ShowNearby(player.transform.position+Vector3.up*1.55f);
            bool available=Time.timeScale>0 && player.CanReadChart(this) && !reading && !handling &&
                !(health && health.IsCaught) && !(boat && boat.IsPresenting) && !(farewell && farewell.IsPresenting) &&
                !(state && state.Current==GameState.Ending) && !(LoadingScreenUI.Instance && LoadingScreenUI.Instance.IsVisible);
            if(!available)Close();
            // Resolve the initial sheet and glyphs under the ferry fade. No
            // discovery, time hints, visible markers or save changes here.
            if(size<0 && boat && boat.IsPresenting && gameObject.scene.name=="Act1" &&
               visibility.alpha==0 && Options.chartEnabled && Options.guidanceLevel!=2)
            {
                Layout(Options.chartSize);
                RenderChart(0);
            }
            RefreshCourse((available || DrownedGrasp.Current is { Holding: true } && Time.timeScale > 0 || player.IsHidden && Time.timeScale > 0 && !reading && !(health && health.IsCaught))
                && !expanded && !DevicePopup.IsOpen && !MiniGameScreen.IsOpen && (!HudRoot.Announcing || watch.Danger));
            if ((!available || expanded || Options.guidanceLevel != 1 || !Options.chartEnabled || DevicePopup.IsOpen) && world.gameObject.activeSelf)
                world.gameObject.SetActive(false);
            if(available && binding!=null && binding.WasPressedThisFrame() && cancelFrame!=Time.frameCount)
            {
                if(expanded) Close();
                else if(DeadReckoning.Active) hud.Feedback("No chart on this watch");
                else {expanded=true;player.LockControls(this,true);viewed=-1;size=-1;}
            }
            var options=Options;
            float opacity=available && (expanded||options.chartEnabled && !DeadReckoning.Active && options.guidanceLevel!=2 && courseShown) ? (expanded?1:Mathf.Clamp(options.chartOpacity,.35f,1)):0;
            if (DevicePopup.IsOpen) opacity = 0f;
            visibility.alpha=options.motionSicknessReduction||options.reducedCameraShake?opacity:
                Mathf.MoveTowards(visibility.alpha,opacity,Time.unscaledDeltaTime*6);
            if(!available || DevicePopup.IsOpen)return;
            if(Time.unscaledTime>=nextSample)
            {
                nextSample=Time.unscaledTime+.10f;
                int next=atlas.Locate(player.transform.position,floor,out room);
                if(next!=pendingFloor) {pendingFloor=next;floorSince=Time.unscaledTime;}
                if(next==floor || Time.unscaledTime-floorSince>=.25f)
                {
                    floor=next;
                    Discover(floor);
                    if(room!=null && room.layer==floor && save && !save.KnowsChartEntry(landmarkKeys[System.Array.IndexOf(atlas.rooms,room)]))
                    {
                        save.DiscoverChartEntry(landmarkKeys[System.Array.IndexOf(atlas.rooms,room)]);
                        WatchLog.Current?.Landmark(room.id);
                    }
                }
            }
            if(visibility.alpha<.001f)return;
            if(expanded)
            {
                int step=Keyboard.current?.rightArrowKey.wasPressedThisFrame==true || Gamepad.current?.rightShoulder.wasPressedThisFrame==true ? 1 :
                    Keyboard.current?.leftArrowKey.wasPressedThisFrame==true || Gamepad.current?.leftShoulder.wasPressedThisFrame==true ? -1 : 0;
                if(step!=0)
                    for(int i=1;i<=sheets.Length;i++)
                    {
                        int cursor=System.Array.IndexOf(FloorOrder,viewed<0?floor:viewed);
                        int layer=FloorOrder[(cursor+step*i+sheets.Length)%sheets.Length];
                        if(Known(layer)){viewed=layer;break;}
                    }
            }
            if(size!=options.chartSize || width!=Screen.width || height!=Screen.height) Layout(options.chartSize);
            int selected=expanded && viewed>=0?viewed:floor;
            RenderChart(selected);
        }

        bool Known(int i)=>i==0 || discovered[i] || (save && save.KnowsChartEntry(FloorKeys[i]));
        void Discover(int i)
        {
            if(discovered[i])return;
            discovered[i]=true;
            if(save)save.DiscoverChartEntry(FloorKeys[i]);
        }

        Transform Lookout()
        {
            if (!watch.Shore) return null;
            var marker = new GameObject("Seaward yard lookout").transform;
            marker.SetParent(watch.Shore.transform, false);
            marker.position = watch.Shore.Lookout;
            return marker;
        }

        void SetObjective(string name)
        {
            objective=current.Task;
            target=null;
            if (name=="ladder-up" && player.Escape) target=player.Escape.LowerMark;
            else if(name=="ladder-down" && player.Escape) target=player.Escape.UpperMark;
            else if (name == "near-cover") target = watch.NearestCover();
            else if (name!=null && !destinations.TryGetValue(name,out target))
            {
                // Several decorative objects also have the name Lamp.
                target=name switch
                {
                    "marguerite-wreck" or "lighthouse-leash"=>System.Array.Find(FindObjectsByType<LogbookPickup>(), page=>page.PageId==name)?.transform,
                    "cover"=>System.Array.Find(FindObjectsByType<HidingSpot>(),spot=>spot.Id=="generator-locker")?.transform,
                    "shelf"=>FindAnyObjectByType<HiddenCellarRoom>()?.transform,
                    WatchCourse.BarTarget or WatchCourse.PinTarget =>FindAnyObjectByType<StormSiege>()?.Target,
                    // Each shutter has its own name here, because a mark that has been found is remembered by its name.
                    _ when name.StartsWith(WatchCourse.ShutterTarget)=>FindAnyObjectByType<StormSiege>()?.Target,
                    "tower-step"=>GateInterception.Step,
                    "boat"=>FindAnyObjectByType<BoatEnding>()?.transform,
                    "receiver"=>FindAnyObjectByType<RadioSignalTracker>()?.transform,
                    "recorder"=>FindAnyObjectByType<RecordedTransmitter>()?.transform,
                    "photograph"=>FindAnyObjectByType<FamilyPhoto>()?.transform,
                    "Generator"=>FindAnyObjectByType<Generator>()?.transform,
                    "Lamp"=>FindAnyObjectByType<LanternInteract>()?.transform,
                    "Flooded Generator"=>FindAnyObjectByType<Generator>()?.transform,
                    "Diesel service sign"=>GameObject.Find("Diesel service sign")?.transform,
                    "Crank Station"=>FindAnyObjectByType<CrankStation>()?.transform,
                    "Harbor board ledger"=>FindAnyObjectByType<Ledger>()?.transform,
                    "Crane's Room Door"=>FindAnyObjectByType<LockedRoomDoor>()?.transform,
                    "lookout"=>Lookout(),
                    "hum"=>FindAnyObjectByType<CellarHum>()?.transform,
                    "Radio"=>FindAnyObjectByType<Radio>()?.transform,
                    "Hot Meal"=>FindAnyObjectByType<MealTable>()?.transform,
                    "Wet footprints (Act 2)"=>FindAnyObjectByType<WetFootprints>()?.LastPrint,
                    "keeper-tower-gate" or "tower-front-door" or "cellar-door"=>System.Array.Find(FindObjectsByType<Door>(),door=>door.DoorId==name)?.transform,
                    _=>GameObject.Find(name)?.transform
                };
                if(target)destinations.Add(name,target);
            }
            if(expanded) SetLegend();
        }

        void Layout(float preference)
        {
            width=Screen.width;height=Screen.height;size=preference;
            var host=(RectTransform)transform;
            Vector2 anchor=expanded?new(.5f,.5f):Vector2.one;
            frame.anchorMin=frame.anchorMax=frame.pivot=anchor;
            frame.anchoredPosition=expanded?Vector2.zero:new Vector2(-24,-24);
            frame.sizeDelta=expanded?new Vector2(Mathf.Min(host.rect.width*.76f,900),Mathf.Min(host.rect.height*.82f,850)):
                new Vector2(300,230)*Mathf.Lerp(.8f,1.15f,Mathf.Clamp01(preference/2));
            instruction.gameObject.SetActive(expanded);
            paper.rectTransform.offsetMin=new Vector2(10,expanded?72:12);
            paper.rectTransform.offsetMax=new Vector2(-10,-42);
            if(expanded)SetLegend();
        }
        void SetLegend()
        {
            instruction.text=(string.IsNullOrEmpty(objective)?"":objective+"   ·   "+current.Place+"\n")+"Triangle  Daniel     Diamond  Next turn     Dot  Landmark     Steps  Stairway     ← →  Floors     "+binding?.GetBindingDisplayString()+"  Close";
        }

        readonly CourseRoute route = new();
        Camera viewCamera;
        RectTransform world;
        Text range;
        int metres = -1;
        void RenderChart(int selected)
        {
            var layer=atlas.layers[selected];
            var sheet=selected==1 && save && save.KnowsChartEntry("chart/room/hidden-room")?exploredCellar:sheets[selected];
            if(paper.texture!=sheet)paper.texture=sheet;
            string label=selected==floor && room!=null && room.layer==selected ? room.title:layer.title;

            var uv=layer.Project(player.transform.position);
            float aspect=paper.rectTransform.rect.width/Mathf.Max(1,paper.rectTransform.rect.height);
            float sy=expanded?Mathf.Max(1,1/aspect):Mathf.Min(.95f,1/aspect);
            float sx=sy*aspect;
            var rect=new Rect(expanded?(1-sx)/2:Mathf.Clamp(uv.x-sx/2,0,1-sx),
                expanded?(1-sy)/2:Mathf.Clamp(uv.y-sy/2,0,1-sy),sx,sy);
            if(paper.uvRect!=rect)paper.uvRect=rect;
            Place(arrow,uv,rect,selected==floor);
            var rotation=Quaternion.Euler(0,0,-player.transform.eulerAngles.y);
            if(Quaternion.Angle(arrow.localRotation,rotation)>.08f)arrow.localRotation=rotation;
            bool mark=target && target.gameObject.activeInHierarchy && Options.objectiveAssistance;
            Vector3 waypoint = default;
            int goalFloor=mark?atlas.Locate(target.position,-1,out _):selected;
            bool different=mark && selected==floor && goalFloor!=selected &&
                Mathf.Abs(atlas.layers[goalFloor].elevation-layer.elevation) > 1f;
            if (different && !expanded)
                label = (atlas.layers[goalFloor].elevation > layer.elevation ? "Up to " : "Down to ") + atlas.layers[goalFloor].title;
            // Layers 6 and 7 are two chart slices of the same 2–3 flight.
            // A path corner can fall on the neighbouring turn at identical X/Z.
            bool spiral = !expanded && floor is 6 or 7;
            bool lampAbove = current.Target is "Crank Station" or "Lamp";
            bool ascend = lampAbove || mark && target.position.y > player.transform.position.y;
            bool guideTurn = spiral && mark && (lampAbove || different);
            if (guideTurn) label = ascend ? "↑ 3 Lantern" : "↓ 2 Quarters";
            else if(!expanded && different && !ascend && goalFloor==2)
                label=floor switch {4=>"↓ 1 Study",3=>"↓ G West gate",_=>label};
            else if (!expanded && different && goalFloor==5)
                label = floor switch { 3 => "1 ↑ 2 Quarters", 4 => "2 ↑ 3 Lantern", _ => label };
            if(title.text!=label)title.text=label;
            if(selected!=floor) mark=false;
            if(mark) mark=route.TryPoint(player.transform.position,target,out waypoint);
            // Keep the route marker on this turn of the helix even where
            // the path corners jump to another floor at the same X/Z.
            if (mark && guideTurn)
            {
                var feet=player.transform.position;
                float direction = ascend ? 1 : -1;
                float y=Mathf.Clamp(feet.y+direction*.72f,6.55f,26.5f);
                float angle=(345f+(y-6.55f)*900f/19.95f)*Mathf.Deg2Rad;
                waypoint=new Vector3(Mathf.Sin(angle)*3.94f,y,Mathf.Cos(angle)*3.94f);
            }
            bool routeMeasured = mark;
            var destination=layer.Project(waypoint);
            int distance = routeMeasured ? Mathf.CeilToInt(route.Remaining) : -1;
            if (distance != metres)
            {
                metres = distance;
                range.text = metres < 0 ? "" : metres + " m";
            }
            bool visibleInWorld=false;

            if(mark && visibility.alpha > .7f && !DevicePopup.IsOpen && !expanded && Options.guidanceLevel==1 && viewCamera && !watch.Danger)
            {
                var point=waypoint + Vector3.up * .65f;
                var screen=viewCamera.WorldToViewportPoint(point);
                if(screen.z>2 && screen.x>.06f && screen.x<.94f && screen.y>.21f && screen.y<.72f &&
                    (!Physics.Linecast(viewCamera.transform.position,point,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                        || hit.transform.IsChildOf(target)))
                {
                    world.anchorMin=world.anchorMax=new Vector2(screen.x,screen.y);
                    visibleInWorld=true;
                }
            }
            if (world.gameObject.activeSelf != visibleInWorld) world.gameObject.SetActive(visibleInWorld);
            destination.x=Mathf.Clamp(destination.x,rect.xMin+rect.width*.05f,rect.xMax-rect.width*.05f);
            destination.y=Mathf.Clamp(destination.y,rect.yMin+rect.height*.08f,rect.yMax-rect.height*.08f);
            Place(diamond,destination,rect,mark);
            if (mark)
            {
                var offset = Vector2.Scale(diamond.anchorMin - arrow.anchorMin, paper.rectTransform.rect.size);
                // Keep the heading visible under a nearby turn. Preserve the bearing.
                diamond.anchoredPosition = offset.sqrMagnitude > .01f && offset.sqrMagnitude < 625f
                    ? offset.normalized * 25f - offset : Vector2.zero;
            }
            string level=guideTurn ? (ascend ? "↑" : "↓") : different?(atlas.layers[goalFloor].elevation>layer.elevation?"↑":"↓"):"";
            if(arrowLevel.text!=level)arrowLevel.text=level;
            var ladder=player.Escape;
            bool high=layer.elevation>23;
            bool showEscape=ladder && ladder.Ready && (high || selected==0) && (!mark || target!=(high?ladder.UpperMark:ladder.LowerMark));
            Place(escape,showEscape?layer.Project(ladder.Landing(high)):Vector2.zero,rect,showEscape);
            Place(stair,layer.Project(layer.stair),rect,expanded && selected!=0);
            for(int i=0;i<landmarks.Length;i++)
            {
                var r=atlas.rooms[i];
                bool known=r.id is "dock" or "courtyard" or "boat-shed" or "vestibule" || (save && save.KnowsChartEntry(landmarkKeys[i]));
                Place(landmarks[i],layer.Project(r.bounds.center),rect,expanded && known && (selected==r.layer || selected==0 && r.id is "boat-shed" or "vestibule"));
            }
        }
        static void Place(RectTransform mark,Vector2 uv,Rect view,bool visible)
        {
            Vector2 p=(uv-view.position)/view.size;
            visible &= p.x>=.025f && p.x<=.975f && p.y>=.035f && p.y<=.965f;
            if(mark.gameObject.activeSelf!=visible)mark.gameObject.SetActive(visible);
            if(visible && (mark.anchorMin-p).sqrMagnitude>.00000003f) mark.anchorMin=mark.anchorMax=p;
        }

        void Build()
        {
            frame=Node("Navigation chart",transform);
            frame.gameObject.AddComponent<Canvas>();
            visibility=frame.gameObject.AddComponent<CanvasGroup>();
            visibility.alpha=0;visibility.interactable=visibility.blocksRaycasts=false;
            var texture=Resources.Load<Texture2D>("Charts/brass-frame");
            surround=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(21,21,21,21));
            var rim=frame.gameObject.AddComponent<Image>();rim.sprite=surround;rim.type=Image.Type.Sliced;rim.raycastTarget=false;
            title=Text(frame,"Location",20,Bone,true); Stretch(title.rectTransform,new(25,-39),new(-124,-9),true);
            var north=Text(frame,"N",17,Brass);north.text="N ↑";north.alignment=TextAnchor.MiddleRight;Stretch(north.rectTransform,new(0,-39),new(-24,-9),true);
            paper=Node("Soundings",frame).gameObject.AddComponent<RawImage>();paper.raycastTarget=false;
            paper.rectTransform.anchorMin=Vector2.zero;paper.rectTransform.anchorMax=Vector2.one;
            landmarks=new RectTransform[atlas.rooms.Length];landmarkKeys=new string[landmarks.Length];
            for(int i=0;i<landmarks.Length;i++)
            {
                var r=atlas.rooms[i];landmarkKeys[i]="chart/room/"+r.id;
                var text=Text(paper.transform,r.id,13,Bone);
                text.text="• "+r.title;landmarks[i]=text.rectTransform;text.rectTransform.sizeDelta=new Vector2(105,18);
            }
            escape=Marker("Emergency ladder",ChartSymbol.Shape.Steps,Bone);
            stair=Marker("Stairs",ChartSymbol.Shape.Steps,Brass);diamond=Marker("Objective",ChartSymbol.Shape.Objective,Brass);
            world=Marker("Visible approach",ChartSymbol.Shape.Objective,Brass);
            world.SetParent(transform,false);
            world.gameObject.SetActive(false);
            range=Text(frame,"Distance",17,Bone);
            range.alignment=TextAnchor.MiddleRight;
            Stretch(range.rectTransform,new(0,-39),new(-66,-9),true);
            title.horizontalOverflow=HorizontalWrapMode.Wrap;
            title.verticalOverflow=VerticalWrapMode.Truncate;
            title.resizeTextForBestFit=true;
            title.resizeTextMinSize=13;
            title.resizeTextMaxSize=18;
            arrowLevel=Text(diamond,"Other floor",17,Bone);arrowLevel.rectTransform.anchoredPosition=new Vector2(15,0);
            arrow=Marker("Daniel",ChartSymbol.Shape.Bearing,Bone);
            instruction=Text(frame,"Chart legend",17,Bone);instruction.alignment=TextAnchor.MiddleCenter;
            Stretch(instruction.rectTransform,new(9,6),new(-9,68),false);
        }
        RectTransform Marker(string name,ChartSymbol.Shape shape,Color ink)
        {
            var marker=Node(name,paper.transform).gameObject.AddComponent<ChartSymbol>();
            marker.shape=shape;
            marker.rectTransform.anchoredPosition=Vector2.zero;
            marker.SetAllDirty();
            marker.raycastTarget=false;marker.color=shape==ChartSymbol.Shape.Objective ? new Color32(243,195,104,255) : ink;
            marker.rectTransform.sizeDelta=new Vector2(37,37);return marker.rectTransform;
        }
        Text Text(Transform parent,string name,int points,Color color,bool heading=false)
        {
            var t=Node(name,parent).gameObject.AddComponent<Text>();
            t.font=heading?headingFont:bodyFont;t.fontSize=points;t.color=color;
            t.alignment=heading?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter;
            t.raycastTarget=false;t.horizontalOverflow=HorizontalWrapMode.Overflow;t.verticalOverflow=VerticalWrapMode.Overflow;t.text="";
            return t;
        }
        static RectTransform Node(string name,Transform parent)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);return r;
        }
        static void Stretch(RectTransform r,Vector2 min,Vector2 max,bool top)
        {
            r.anchorMin=new Vector2(0,top?1:0);r.anchorMax=new Vector2(1,top?1:0);r.offsetMin=min;r.offsetMax=max;
        }
    }
}
