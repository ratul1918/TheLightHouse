using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TheLightHouse
{
    public sealed class HudRoot : MonoBehaviour
    {
        [Header("Theme")]
        [SerializeField] UITheme theme;
        [SerializeField] HudSettings settings;
        [SerializeField] RectTransform scalableRoot;

        [Header("HUD")]
        [SerializeField] Image[] noiseSegments;
        [SerializeField] Image staminaFill;
        [SerializeField] Image lampFill;
        [SerializeField] TMP_Text lampState;
        [SerializeField] TMP_Text objectiveText;
        [SerializeField] TMP_Text inventoryText;
        [SerializeField] GameObject noiseRoot;
        [SerializeField] GameObject staminaRoot;
        [SerializeField] GameObject lampRoot;
        [SerializeField] GameObject objectiveRoot;
        [SerializeField] GameObject inventoryRoot;
        [SerializeField] CanvasGroup inventoryGroup;
        [SerializeField] GameObject interactionRoot;
        [SerializeField] CanvasGroup noiseGroup;
        [SerializeField] CanvasGroup staminaGroup;
        [SerializeField] CanvasGroup lampGroup;
        [SerializeField] CanvasGroup objectiveGroup;
        [SerializeField,Min(.1f)] float gaugeIdleSeconds=2f;
        [SerializeField,Min(.1f)] float objectiveVisibleSeconds=4f;
        [SerializeField,Min(.05f)] float fadeSeconds=.35f;
        [SerializeField] Color staminaColor=new(.42f,.54f,.62f,1f);
        [SerializeField] Color lampColor=new(.88f,.58f,.22f,1f);

        [Header("Toasts")]
        [SerializeField] CanvasGroup checkpointToast;
        [SerializeField] TMP_Text checkpointText;
        [SerializeField] CanvasGroup pageToast;
        [SerializeField] TMP_Text pageText;
        [SerializeField] CanvasGroup roomToast;
        [SerializeField] TMP_Text roomText;
        [SerializeField,Min(.1f)] float toastDuration=2f;

        [SerializeField, Min(1f)] float actTitleSeconds = 6f;

        [Header("Composure")]
        [SerializeField] GameObject composureRoot;
        [SerializeField] Image composureFill;
        [SerializeField] Image screenEdgePulse;
        [SerializeField] AudioSource heartbeat;
        [SerializeField,Min(.1f)] float figureRadius=14f;
        [SerializeField,Min(.1f)] float stalkerRadius=18f;
        [SerializeField,Range(0f,1f)] float figureWeight=.4f;
        [SerializeField,Range(0f,1f)] float stalkerWeight=.4f;
        [SerializeField,Range(0f,1f)] float weakLampWeight=.2f;

        Transform player;
        StalkerAI stalker;
        DrownedFigure[] drowned;
        LampState currentLamp;
        LampState? displayedLamp;
        float staminaFadeAt = float.NegativeInfinity;
        float lampFadeAt = float.NegativeInfinity;
        Coroutine checkpointRoutine,pageRoutine,roomRoutine,inventoryRoutine;

        FirstPersonController controller;
        LogbookJournal logbook;
        readonly System.Collections.Generic.HashSet<string> seenPages = new();

        static void Place(GameObject target, Vector2 anchor, Vector2 pivot, Vector2 offset, Vector2 size)
        {
            if (!target || target.transform is not RectTransform rect) return;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
        }

        static void Notice(CanvasGroup group, TMP_Text label, float y)
        {
            if (!group || !label) return;
            Place(group.gameObject, new(0,1), new(0,1), new(48,y), new(628,62));
            KeeperBanner.Mount(group.transform, KeeperBanner.Style.Notice);

            KeeperBanner.Fit(label,new(0,.18f),new(1,.9f),21);
        }

        /// <summary>Full display, or readings that appear only when they matter.</summary>
        internal static UITheme Theme { get; private set; }
        internal static bool Full => GameSettingsManager.Instance?.CurrentOptions?.fullHud == true;
        internal static void Fade(CanvasGroup group, bool show)
        {
            if (group) group.alpha = Mathf.MoveTowards(group.alpha, show || Full ? 1 : 0, Time.unscaledDeltaTime * (show ? 7 : 1.6f));
        }

        void ApplyTypefaces()
        {
            if (!theme) return;
            var prompt = interactionRoot ? interactionRoot.GetComponentInChildren<InteractionPrompt>(true) : null;
            foreach (var label in new[] { objectiveText, inventoryText, checkpointText, pageText, roomText, prompt ? prompt.Action : null })
            {
                if (!label || !theme.JournalFont) continue;
                label.font = theme.JournalFont;
                label.fontSizeMax += 4;
            }
        }

        void StyleHud()
        {
            if (objectiveRoot && objectiveText)
            {
                Place(objectiveRoot, new(0,1), new(0,1),new(48,-42),new(670,112));
                KeeperBanner.Mount(objectiveRoot.transform, KeeperBanner.Style.Course);
                courseHeader = KeeperBanner.Caption(objectiveRoot.transform,objectiveText,"CURRENT OBJECTIVE",new(0,.66f),new(.92f,.94f));
                KeeperBanner.Fit(objectiveText,new(0,.34f),new(.92f,.69f),25);
                courseFooter = KeeperBanner.Caption(objectiveRoot.transform,objectiveText,"Destination",new(0,.07f),new(.92f,.35f));
                courseFooter.characterSpacing = 0;
                courseHeader.fontSizeMax = 19;
                courseFooter.fontSizeMax = 19;
            }
            Notice(roomToast,roomText,-150);
            Notice(checkpointToast,checkpointText,-214);
            Notice(pageToast,pageText,-150);
            if (inventoryRoot && inventoryText)
            {
                Place(inventoryRoot,new(0,0),Vector2.zero,new(48,209),new(540,78));
                KeeperBanner.Mount(inventoryRoot.transform,KeeperBanner.Style.Notice);

                KeeperBanner.Fit(inventoryText,new(.05f,.07f),new(.85f,.58f),23);
            }
            if (noiseRoot)
            {
                Place(noiseRoot,Vector2.zero,Vector2.zero,new(48,42),new(420,86));
                KeeperBanner.Mount(noiseRoot.transform,KeeperBanner.Style.Instrument);
                foreach (var segment in noiseSegments)
                    if (segment) segment.enabled = false;
                var face = DeviceSkin.Rect(noiseRoot.transform,"Acoustic level",Vector2.zero,Vector2.one);
                face.gameObject.AddComponent<StealthMeter>().Bind(objectiveText);
            }
            if(staminaRoot)
            {
                Place(staminaRoot, Vector2.zero,Vector2.zero,new(294,150),new(218,40));
                KeeperBanner.Mount(staminaRoot.transform,KeeperBanner.Style.Instrument);
                staminaName = KeeperBanner.Caption(staminaRoot.transform,objectiveText,"STAMINA",new(.06f,.32f),new(1,1));
                if(staminaFill)
                {
                    var r=staminaFill.rectTransform;
                    r.anchorMin=new(.06f,.13f); r.anchorMax=new(.96f,.28f);
                    DeviceSkin.Plate(DeviceSkin.Rect(staminaRoot.transform,"Endurance",r.anchorMin,r.anchorMax),DeviceSkin.Slate).transform.SetAsFirstSibling();
                    r.SetAsLastSibling();
                    r.offsetMin=r.offsetMax=Vector2.zero;
                }
            }
            if (lampRoot && lampState && lampFill)
            {
                Place(lampRoot,new(1,0),new(1,0),new(-40,77),new(280,74));
                KeeperBanner.Mount(lampRoot.transform,KeeperBanner.Style.Instrument);
                KeeperBanner.Fit(lampState,new(.06f,.39f),new(.88f,.95f),20);
                var r=lampFill.rectTransform;
                r.anchorMin=new(.06f,.18f); r.anchorMax=new(.84f,.31f);
                r.offsetMin=r.offsetMax=Vector2.zero;
                var track=DeviceSkin.Plate(DeviceSkin.Rect(lampRoot.transform,"Reserve",r.anchorMin,r.anchorMax),DeviceSkin.Slate);
                track.transform.SetSiblingIndex(1);
            }
        }

        void Awake()
        {
            Theme=theme;
            // Lets inline font tags find the serif outside a Resources folder.
            if (theme && theme.JournalFont) MaterialReferenceManager.AddFontAsset(theme.JournalFont);
            controller=FindAnyObjectByType<FirstPersonController>();
            player=controller?.transform;
            logbook=controller ? controller.GetComponent<LogbookJournal>() : null;
            stalker=FindAnyObjectByType<StalkerAI>(FindObjectsInactive.Include);
            if (player) gameObject.AddComponent<IslandChart>().Initialize(player.GetComponent<FirstPersonController>());
            ApplySettings();
            SetAlpha(checkpointToast,0);SetAlpha(pageToast,0);SetAlpha(roomToast,0);
            SetAlpha(noiseGroup,1);SetAlpha(staminaGroup,0);SetAlpha(lampGroup,0);SetAlpha(objectiveGroup,0);SetAlpha(inventoryGroup,0);
            StyleHud();
            if (scalableRoot && controller && controller.TryGetComponent<PlayerHealthState>(out var health))
            {
                var gauge = DeviceSkin.Rect(scalableRoot,"Health",Vector2.zero,Vector2.zero);
                Place(gauge.gameObject,Vector2.zero,Vector2.zero,new(48,136),new(245,63));
                gauge.gameObject.AddComponent<SurvivalGauge>().Bind(health, objectiveText);
            }
            ApplyTypefaces();
        }

        void Start()
        {
            if (!scalableRoot || !theme) return;
            if (gameObject.scene.name is "Act3" or "Act5")
            {
                // Populate the dynamic atlas before the first lamp change.
                var font = lampState ? lampState.font : theme.BodyFont;
                if (font && font.atlasPopulationMode != TMPro.AtlasPopulationMode.Static)
                    font.TryAddCharacters("0123456789% ·/−+ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz", out _, false);
            }
            if (LoadingScreenUI.Instance && LoadingScreenUI.Instance.ChapterDestination == gameObject.scene.name) return;
            int act = ActNames.Of(gameObject.scene.name);
            string heading = act > 0 ? ActNames.Full(act).ToUpperInvariant() : null;
            if (heading == null) return;
            var checkpoint = FindAnyObjectByType<SaveSystem>()?.Data.mission;
            if (checkpoint != null && checkpoint.act == gameObject.scene.name && checkpoint.id != "start") return;

            var title = new GameObject("Act title", typeof(RectTransform), typeof(CanvasGroup), typeof(TextMeshProUGUI));
            var rect = (RectTransform)title.transform;
            rect.SetParent(scalableRoot, false);
            rect.anchorMin = new Vector2(.12f,.63f);
            rect.anchorMax = new Vector2(.88f,.86f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var label = title.GetComponent<TMP_Text>();
            var trim = DeviceSkin.Rect(scalableRoot,"Act trim",new(0,rect.anchorMin.y),new(1,rect.anchorMax.y));
            trim.SetSiblingIndex(rect.GetSiblingIndex());
            KeeperBanner.Mount(trim,KeeperBanner.Style.Title);
            var trimGroup=trim.gameObject.AddComponent<CanvasGroup>();
            trimGroup.blocksRaycasts=false;
            if (theme.DisplayFont) label.font = theme.DisplayFont;
            var saves = FindAnyObjectByType<SaveSystem>();
            string previous = gameObject.scene.name switch
            {
                "Act2" => "A1-B06", "Act3" => "A2-B07", "Act4" => "A3-B09", "Act5" => "A4-B06", _ => null
            };
            string completed = previous != null && saves && saves.HasCommittedStoryFlag(previous) &&
                !saves.HasCommittedStoryFlag("A" + gameObject.scene.name[3] + "-B01")
                ? WatchCourse.Mission(previous[1]) + " complete    ·    " : "";
            if(completed.Length>0 && WatchLog.Current is {} log && log.Summary(previous[1]-'0') is { Length: >0 } report)
                completed=report.Split('\n')[0]+"    ·    ";
            var words = heading.Split(" · ");
            label.text = $"<size=34%><color=#E7BE75><cspace=.3em>{completed}{words[0]}</cspace></color></size>\n<cspace=.08em>{words[1]}</cspace>\n<size=44%>{Story(WatchCourse.Context(gameObject.scene.name[3]))}</size>";
            label.fontSize = 66f;
            label.enableAutoSizing = true;
            label.fontSizeMin = 24f;
            label.fontSizeMax = 66f;
            label.lineSpacing = 8f;
            label.overflowMode = TextOverflowModes.Truncate;
            label.alignment = TextAlignmentOptions.Center;
            label.color = theme.Text;
            label.raycastTarget = false;
            var group = title.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            StartCoroutine(FadeActTitle(group,trimGroup));
            GameEvents.RaiseAudioCue(new("ambience.distant", Vector3.zero, .3f));
        }

        string Story(string line) => theme.JournalFont ? $"<font=\"{theme.JournalFont.name}\">{line}</font>" : line;

        static float announcedUntil;
        /// <summary>An act title owns the middle of the screen.</summary>
        internal static bool Announcing => Time.unscaledTime < announcedUntil;
        IEnumerator FadeActTitle(CanvasGroup group,CanvasGroup trim)
        {
            announcedUntil = Time.unscaledTime + actTitleSeconds;
            float duration = actTitleSeconds;
            float start = Time.unscaledTime;
            while (Time.unscaledTime - start < duration)
            {
                float elapsed = Time.unscaledTime - start;
                trim.alpha = group.alpha = Mathf.SmoothStep(0, 1, Mathf.Min(elapsed / 1.4f, (duration - elapsed) / 1.2f));
                yield return null;
            }
            Destroy(trim.gameObject);
            Destroy(group.gameObject);
        }

        void OnEnable()
        {
            GameEvents.StaminaChanged+=Stamina;
            GameEvents.FuelChanged+=Fuel;
            GameEvents.LampStateChanged+=Lamp;
            GameEvents.LampChargeChanged+=Charge;
            GameEvents.ItemConsumed+=Consumed;
            GameEvents.ItemCollected+=Item;
            SaveSystem.PersistenceReceipt+=Checkpoint;
            GameEvents.PageRead+=Page;
            GameEvents.RoomEntered+=Room;
            GameEvents.GameStateChanged += OnGameState;
        }

        void OnDisable()
        {
            GameEvents.StaminaChanged-=Stamina;
            GameEvents.FuelChanged-=Fuel;
            GameEvents.LampStateChanged-=Lamp;
            GameEvents.LampChargeChanged-=Charge;
            GameEvents.ItemConsumed-=Consumed;
            GameEvents.ItemCollected-=Item;
            SaveSystem.PersistenceReceipt-=Checkpoint;
            GameEvents.PageRead-=Page;
            GameEvents.RoomEntered-=Room;
            GameEvents.GameStateChanged -= OnGameState;
        }

        bool epilogue, modal;
        void LateUpdate()
        {
            bool busy=LogbookReaderUI.Reading || MiniGameScreen.IsOpen || PauseMenu.Open;
            if(busy==modal)return;
            modal=busy;
            SetEpiloguePresentation(epilogue);
        }
        internal void SetEpiloguePresentation(bool hide)
        {
            epilogue=hide;
            if (!scalableRoot) return;
            if (!scalableRoot.TryGetComponent<CanvasGroup>(out var panel))
                panel = scalableRoot.gameObject.AddComponent<CanvasGroup>();
            if (panel) panel.alpha = hide || modal ? 0f : 1f;
        }

        void OnGameState(GameStateChangedEvent state)
        {
            if (state.Current == GameState.Ending && scalableRoot)
                scalableRoot.gameObject.SetActive(false);
        }

        float staminaTarget = 1;
        TMP_Text staminaName;
        bool? contrast;
        [SerializeField, Min(.1f)] float staminaEase = 4;
        void Update()
        {
            bool high = GameSettingsManager.Instance?.CurrentOptions?.highContrastHud == true;
            if (contrast != high && scalableRoot)
            {
                contrast = high;
                foreach (var label in scalableRoot.GetComponentsInChildren<TMP_Text>(true))
                {
                    label.outlineColor = Color.black;
                    bool serif = theme && (label.font == theme.JournalFont || label.font == theme.DisplayFont);
                    label.outlineWidth = (high ? .48f : .36f) * (serif ? .45f : 1);
                    var ink = label.fontMaterial;
                    if (ink && ink.HasProperty("_UnderlayColor"))
                    {
                        ink.EnableKeyword("UNDERLAY_ON");
                        ink.SetColor("_UnderlayColor", Color.black);
                        ink.SetFloat("_UnderlayOffsetY", -.28f);
                        ink.SetFloat("_UnderlayDilate", high ? .72f : .52f);
                        ink.SetFloat("_UnderlaySoftness", .18f);
                        label.UpdateMeshPadding();
                    }
                }
            }
            if (staminaFill && staminaName && controller && controller.Stamina)
            {
                staminaShown = Mathf.MoveTowards(staminaShown,staminaTarget,Time.unscaledDeltaTime * staminaEase);
                Gauge(staminaFill, staminaSpan, staminaShown);
                bool tired = !controller.Stamina.CanSprint;
                staminaName.text = tired ? "EXHAUSTED" : "STAMINA";
                staminaFill.color = tired ? KeeperBanner.Gold : KeeperBanner.Ivory;
            }

            UpdateGaugeFade(staminaGroup, staminaFadeAt);
            UpdateGaugeFade(lampGroup, lampFadeAt);
            var soundscape = SpatialAudio.Instance ? SpatialAudio.Instance.GetComponent<CampaignSoundscape>() : null;
            if(!settings||!settings.ShowComposure||!composureFill)
            {
                if (soundscape) soundscape.SetComposure(1f);
                if (heartbeat && heartbeat.isPlaying) heartbeat.Stop();
                return;
            }
            player??=FindAnyObjectByType<FirstPersonController>()?.transform;
            float figures=0f;
            if (player)
            {
                // Campaign figures are authored into the scene and retire by deactivating their roots.
                drowned ??= FindObjectsByType<DrownedFigure>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var figure in drowned)
                    if (figure && figure.gameObject.activeInHierarchy)
                        figures = Mathf.Max(figures, 1f - Mathf.Clamp01(Vector3.Distance(player.position, figure.transform.position) / figureRadius));
            }
            float crane=player&&stalker&&stalker.gameObject.activeInHierarchy?1f-Mathf.Clamp01(Vector3.Distance(player.position,stalker.transform.position)/stalkerRadius):0f;
            float weak=currentLamp is LampState.Failing or LampState.Extinguished?1f:0f;
            float value=Mathf.Clamp01(figures*figureWeight+crane*stalkerWeight+weak*weakLampWeight);
            composureFill.fillAmount=1f-value;
            if(screenEdgePulse){var color=screenEdgePulse.color;color.a=value*(.25f+.15f*Mathf.Sin(Time.unscaledTime*5f));screenEdgePulse.color=color;}
            if (soundscape && SpatialAudio.Instance.HasClip("movement.heart"))
                soundscape.SetComposure(1f-value);
            else if(heartbeat && heartbeat.clip){SpatialAudio.Route(heartbeat,"SFX","Screen");heartbeat.volume=value;heartbeat.pitch=Mathf.Lerp(.85f,1.3f,value);if(value>.15f&&!heartbeat.isPlaying)heartbeat.Play();else if(value<=.15f&&heartbeat.isPlaying)heartbeat.Stop();}
        }

        public void ApplySettings()
        {
            if(!settings)return;
            if (scalableRoot)
            {
                float scale = settings.HudScale;
                scalableRoot.localScale = Vector3.one * scale;
                scalableRoot.anchorMin = Vector2.one * (.5f - .5f/scale);
                scalableRoot.anchorMax = Vector2.one * (.5f + .5f/scale);
            }
            SetActive(noiseRoot,settings.ShowNoise);SetActive(staminaRoot,settings.ShowStamina);SetActive(lampRoot,settings.ShowLamp);SetActive(objectiveRoot,settings.ShowObjective);SetActive(inventoryRoot,settings.ShowInventory);SetActive(interactionRoot,settings.ShowInteraction);SetActive(composureRoot,settings.ShowComposure);
        }

        float staminaShown = 1;
        void Stamina(StaminaChangedEvent value)
        {
            staminaTarget = value.Capacity > 0f ? value.Current / value.Capacity : 0f;
            ShowGroup(staminaGroup);
            staminaFadeAt = Time.unscaledTime + (value.Capacity > 0f && value.Current >= value.Capacity - .01f ? 0f : gaugeIdleSeconds);
        }
        void Fuel(FuelChangedEvent value)
        {
            if(value.Capacity>0) Gauge(lampFill,lampSpan,value.Current/value.Capacity);
        }
        void Lamp(LampStateChangedEvent value){currentLamp=value.Current;SetLamp(value.IntensityNormalized,value.Current);}
        void Charge(float value)=>SetLamp(value,currentLamp);
        [SerializeField, Min(0)] float lampRoomHeight = 24f;
        [SerializeField, Min(1)] float lampNewsSeconds = 5f;
        [SerializeField] Color lampFull = new(1f, .86f, .56f, 1f);
        [SerializeField, Tooltip("Left and right end of the lamp bar on its plate.")] Vector2 lampSpan = new(.06f, .84f);
        [SerializeField] Vector2 staminaSpan = new(.06f, .96f);
        int displayedPercent = -1;
        // The bars carry no picture, and a filled image without one always draws whole. Their width does the work.
        static void Gauge(Image bar, Vector2 span, float value)
        {
            if (!bar) return;
            var r = bar.rectTransform;
            // The track was made after the bar and would lie over it.
            if (r.GetSiblingIndex() != r.parent.childCount - 1) r.SetAsLastSibling();
            r.anchorMin = new(span.x, r.anchorMin.y);
            r.anchorMax = new(Mathf.Lerp(span.x, span.y, Mathf.Clamp01(value)), r.anchorMax.y);
            r.offsetMin = r.offsetMax = Vector2.zero;
        }
        FinaleDirector finale;
        bool finaleSought;
        bool Dawn
        {
            get
            {
                if (!finaleSought) { finaleSought = true; finale = FindAnyObjectByType<FinaleDirector>(); }
                return finale && finale.CurrentPhase == FinalePhase.Escape;
            }
        }

        void SetLamp(float value, LampState state)
        {
            bool changed = displayedLamp != state;
            if (lampFill)
            {
                Gauge(lampFill, lampSpan, value);
                // Red while it is failing, and paler the fuller it is, so a nearly full lamp reads as one.
                lampFill.color = state == LampState.Extinguished ? theme.Danger : state == LampState.Failing ? theme.Warning :
                    Color.Lerp(lampColor, lampFull, Mathf.InverseLerp(.35f, .95f, value));
            }
            int percent = Mathf.RoundToInt(Mathf.Clamp01(value) * 100);
            if (lampState && (changed || percent != displayedPercent))
            {
                displayedLamp = state;
                displayedPercent = percent;
                lampState.text = !Full ? state switch
                {
                    LampState.Failing => "THE LAMP IS FAILING",
                    LampState.Extinguished => "THE LAMP IS OUT",
                    LampState.Unlit => "THE LAMP IS UNLIT",
                    _ => "THE LAMP IS BURNING"
                } : state switch
                {
                    LampState.FuelLit => $"LAMP  /  FUEL  {percent}%",
                    LampState.CrankPowered => $"LAMP  /  CHARGE  {percent}%",
                    LampState.Failing => $"LAMP  /  LOW  {percent}%",
                    LampState.Extinguished => "LAMP  /  OUT",
                    _ => "LAMP  /  UNLIT"
                };
            }
            if (Dawn) { if (lampGroup) lampGroup.alpha = 0; return; }
            // The charge drifts every frame. Away from the lamp it is only news
            // when its state changes or the beam is about to fail.
            bool beside = player && player.position.y > lampRoomHeight;
            // Without the full display its own light says how it is doing.
            if (!Full && (!changed || !beside && state is not (LampState.Failing or LampState.Extinguished))) return;
            ShowGroup(lampGroup);
            lampFadeAt = Time.unscaledTime + (changed ? lampNewsSeconds : value >= .999f ? 0f : gaugeIdleSeconds);
        }

        void UpdateGaugeFade(CanvasGroup group, float begins)
        {
            if (!group || group.alpha <= 0f || Time.unscaledTime < begins) return;
            group.alpha = Mathf.Clamp01(1f - (Time.unscaledTime - begins) / fadeSeconds);
        }
        TMP_Text courseHeader, courseFooter;
        internal void CourseText(string heading,string task,string destination)
        {
            if (!courseHeader) return;
            courseHeader.text = heading;
            if (objectiveText.text != task && objectiveGroup) objectiveGroup.alpha = 0;
            objectiveText.text = task;
            courseFooter.text = destination;
        }
        internal void CourseVisible(bool show)
        {
            if (objectiveGroup)
                objectiveGroup.alpha = Mathf.MoveTowards(objectiveGroup.alpha,show ? 1 : 0,Time.unscaledDeltaTime * 6);
        }
        internal void ClearCourseFeedback()
        {
            if (pageRoutine!=null) StopCoroutine(pageRoutine);
            if (roomRoutine!=null) StopCoroutine(roomRoutine);
            pageRoutine=roomRoutine=null;
            SetAlpha(pageToast,0);
            SetAlpha(roomToast,0);
        }

        float pageUntil; // Both notices share one line.
        internal void Feedback(string message)
        {
            if (roomRoutine != null) StopCoroutine(roomRoutine);
            SetAlpha(roomToast,0);
            pageUntil = Time.unscaledTime + toastDuration + .6f;
            ShowToast(ref pageRoutine,pageToast,pageText,message);
        }
        void Consumed(string id) => Feedback(JournalUI.ItemName(id) + " used");
        void Item(ItemCollectedEvent value)
        {
            if(!inventoryText || logbook && logbook.HasRead(value.Id))return;
            inventoryText.text = value.Id switch
            {
                "FuelCan" => gameObject.scene.name == "Act1" ? "Fuel secured · return up the spiral" : "Reserve fuel secured",
                "CraneRoomKey" or "CraneKey" => "Key acquired · Opens Crane’s room",
                _ => JournalUI.ItemName(value.Id) + " acquired"
            };
            ShowGroup(inventoryGroup);
            RestartFade(ref inventoryRoutine,inventoryGroup,toastDuration);
        }
        void Checkpoint(string value) => ShowToast(ref checkpointRoutine,checkpointToast,checkpointText,value);
        void Page(PageReadEvent value)
        {
            if (seenPages.Add(value.Id)) Feedback("Evidence added to journal");
        }
        void Room(RoomEnteredEvent value)
        {
            if (stalker && stalker.gameObject.activeInHierarchy && !stalker.PostRevealMode && stalker.CurrentState is
                StalkerAI.StalkerState.Hunt or StalkerAI.StalkerState.Climb or StalkerAI.StalkerState.CheckHidingSpot) return;
            if (settings && settings.ShowRoomNames && (!pageToast || Time.unscaledTime > pageUntil))
                ShowToast(ref roomRoutine,roomToast,roomText,$"{value.DisplayName}   ·   Floor {value.FloorLevel}",false);
        }
        void ShowToast(ref Coroutine routine,CanvasGroup group,TMP_Text label,string value,bool respectToastSetting=true){if(!settings||(respectToastSetting&&!settings.ShowToasts)||!group)return;if(routine!=null)StopCoroutine(routine);routine=StartCoroutine(FadeToast(group,label,value));}
        IEnumerator FadeToast(CanvasGroup group,TMP_Text label,string value){
            // Evidence and save receipts can arrive on the opening edge of the reader.
            SetAlpha(group,0);
            yield return null;
            while(LogbookReaderUI.Reading || MiniGameScreen.IsOpen)
            {
                if(group==roomToast) yield break;
                yield return null;
            }
            if(label)label.text=value;RectTransform rect=group.transform as RectTransform;Vector2 end=new(48,group==checkpointToast?-214:-150);if(rect)rect.anchoredPosition=end+Vector2.up*12f;SetAlpha(group,0);float start=Time.unscaledTime;while(Time.unscaledTime-start<.18f){float t=(Time.unscaledTime-start)/.18f;SetAlpha(group,t);if(rect)rect.anchoredPosition=Vector2.Lerp(end+Vector2.up*12f,end,t);yield return null;}yield return new WaitForSecondsRealtime(toastDuration);start=Time.unscaledTime;while(Time.unscaledTime-start<.35f){SetAlpha(group,1f-(Time.unscaledTime-start)/.35f);yield return null;}SetAlpha(group,0);}
        void ShowGroup(CanvasGroup group){if(group)group.alpha=1f;}
        void RestartFade(ref Coroutine routine,CanvasGroup group,float delay){if(routine!=null)StopCoroutine(routine);routine=delay<=0f?StartCoroutine(FadeGroup(group,0f)):StartCoroutine(FadeGroup(group,delay));}
        IEnumerator FadeGroup(CanvasGroup group,float delay){if(!group)yield break;if(delay>0f)yield return new WaitForSecondsRealtime(delay);float start=Time.unscaledTime;while(Time.unscaledTime-start<fadeSeconds){group.alpha=1f-(Time.unscaledTime-start)/fadeSeconds;yield return null;}group.alpha=0f;}
        static void SetAlpha(CanvasGroup group,float value){if(group)group.alpha=value;}
        static void SetActive(GameObject target,bool value){if(target)target.SetActive(value);}
    }
}
