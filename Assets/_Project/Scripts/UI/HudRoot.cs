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
        [SerializeField,Min(.1f)] float noiseIdleSeconds=2f;
        [SerializeField,Min(.1f)] float gaugeIdleSeconds=2f;
        [SerializeField,Min(.1f)] float objectiveVisibleSeconds=4f;
        [SerializeField,Min(.05f)] float fadeSeconds=.35f;
        [SerializeField] Color inactiveNoiseColor=new(.16f,.22f,.28f,1f);
        [SerializeField] Color activeNoiseColor=new(.38f,.68f,.82f,1f);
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

        [SerializeField, Min(1f)] float actCardSeconds = 4f;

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
        Coroutine checkpointRoutine,pageRoutine,roomRoutine,noiseRoutine,objectiveRoutine,inventoryRoutine;

        void Awake()
        {
            player=FindAnyObjectByType<FirstPersonController>()?.transform;
            stalker=FindAnyObjectByType<StalkerAI>();
            if (player) gameObject.AddComponent<IslandChart>().Initialize(player.GetComponent<FirstPersonController>());
            ApplySettings();
            SetAlpha(checkpointToast,0);SetAlpha(pageToast,0);SetAlpha(roomToast,0);
            SetAlpha(noiseGroup,0);SetAlpha(staminaGroup,0);SetAlpha(lampGroup,0);SetAlpha(objectiveGroup,0);SetAlpha(inventoryGroup,0);
            if(inventoryRoot)
            {
                var rt=inventoryRoot.GetComponent<RectTransform>();
                if(rt)
                {
                    rt.anchorMin=new Vector2(0.31f,0.16f);
                    rt.anchorMax=new Vector2(0.69f,0.20f);
                    rt.offsetMin=Vector2.zero;
                    rt.offsetMax=Vector2.zero;
                }
            }
        }

        void Start()
        {
            if (!scalableRoot || !theme) return;
            string heading = gameObject.scene.name switch
            {
                "Act1" => "ACT I · ARRIVAL",
                "Act2" => "ACT II · NIGHTFALL",
                "Act3" => "ACT III · THE STORM",
                "Act4" => "ACT IV · THE KEEPER",
                "Act5" => "ACT V · FIRST LIGHT",
                _ => null
            };
            if (heading == null) return;

            var title = new GameObject("Act title", typeof(RectTransform), typeof(CanvasGroup), typeof(TextMeshProUGUI));
            var rect = (RectTransform)title.transform;
            rect.SetParent(scalableRoot, false);
            rect.anchorMin = new Vector2(.20f,.43f);
            rect.anchorMax = new Vector2(.80f,.59f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var label = title.GetComponent<TMP_Text>();
            if (theme.DisplayFont) label.font = theme.DisplayFont;
            var words = heading.Split(" · ");
            label.text = $"<size=55%><cspace=.3em>{words[0]}</cspace></size>\n{words[1]}";
            label.fontSize = 45f;
            label.enableAutoSizing = true;
            label.fontSizeMin = 24f;
            label.fontSizeMax = 45f;
            label.lineSpacing = 8f;
            label.fontStyle = FontStyles.SmallCaps;
            label.overflowMode = TextOverflowModes.Truncate;
            label.alignment = TextAlignmentOptions.Center;
            label.color = theme.Text;
            label.raycastTarget = false;
            var group = title.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            StartCoroutine(FadeActTitle(group));
        }

        IEnumerator FadeActTitle(CanvasGroup group)
        {
            float duration = actCardSeconds;
            float start = Time.unscaledTime;
            while (Time.unscaledTime - start < duration)
            {
                float elapsed = Time.unscaledTime - start;
                group.alpha = Mathf.Min(Mathf.Clamp01(elapsed * 2f), Mathf.Clamp01((duration - elapsed) * 2f));
                yield return null;
            }
            Destroy(group.gameObject);
        }

        void OnEnable()
        {
            GameEvents.NoiseEmitted+=Noise;
            GameEvents.StaminaChanged+=Stamina;
            GameEvents.LampStateChanged+=Lamp;
            GameEvents.LampChargeChanged+=Charge;
            GameEvents.ObjectiveChanged+=Objective;
            GameEvents.ItemCollected+=Item;
            GameEvents.CheckpointReached+=Checkpoint;
            GameEvents.PageRead+=Page;
            GameEvents.RoomEntered+=Room;
            GameEvents.GameStateChanged += OnGameState;
        }

        void OnDisable()
        {
            GameEvents.NoiseEmitted-=Noise;
            GameEvents.StaminaChanged-=Stamina;
            GameEvents.LampStateChanged-=Lamp;
            GameEvents.LampChargeChanged-=Charge;
            GameEvents.ObjectiveChanged-=Objective;
            GameEvents.ItemCollected-=Item;
            GameEvents.CheckpointReached-=Checkpoint;
            GameEvents.PageRead-=Page;
            GameEvents.RoomEntered-=Room;
            GameEvents.GameStateChanged -= OnGameState;
        }

        internal void SetEpiloguePresentation(bool hide)
        {
            if (!scalableRoot) return;
            if (!scalableRoot.TryGetComponent<CanvasGroup>(out var panel))
                panel = scalableRoot.gameObject.AddComponent<CanvasGroup>();
            if (panel) panel.alpha = hide ? 0f : 1f;
        }

        void OnGameState(GameStateChangedEvent state)
        {
            if (state.Current == GameState.Ending && scalableRoot)
                scalableRoot.gameObject.SetActive(false);
        }

        void Update()
        {
            UpdateObjectiveVisibility();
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
            stalker??=FindAnyObjectByType<StalkerAI>();
            float figures=0f;
            if (player)
            {
                // Campaign figures are authored into the scene and retire by deactivating their roots.
                drowned ??= FindObjectsByType<DrownedFigure>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var figure in drowned)
                    if (figure && figure.gameObject.activeInHierarchy)
                        figures = Mathf.Max(figures, 1f - Mathf.Clamp01(Vector3.Distance(player.position, figure.transform.position) / figureRadius));
            }
            float crane=player&&stalker?1f-Mathf.Clamp01(Vector3.Distance(player.position,stalker.transform.position)/stalkerRadius):0f;
            float weak=currentLamp is LampState.Failing or LampState.Extinguished?1f:0f;
            float value=Mathf.Clamp01(figures*figureWeight+crane*stalkerWeight+weak*weakLampWeight);
            composureFill.fillAmount=1f-value;
            if(screenEdgePulse){var color=screenEdgePulse.color;color.a=value*(.25f+.15f*Mathf.Sin(Time.unscaledTime*5f));screenEdgePulse.color=color;}
            if (soundscape && SpatialAudio.Instance.HasClip("movement.heart"))
                soundscape.SetComposure(1f-value);
            else if(heartbeat){SpatialAudio.Route(heartbeat,"SFX","Screen");heartbeat.volume=value;heartbeat.pitch=Mathf.Lerp(.85f,1.3f,value);if(value>.15f&&!heartbeat.isPlaying)heartbeat.Play();else if(value<=.15f&&heartbeat.isPlaying)heartbeat.Stop();}
        }

        public void ApplySettings()
        {
            if(!settings)return;
            if(scalableRoot)scalableRoot.localScale=Vector3.one*settings.HudScale;
            SetActive(noiseRoot,settings.ShowNoise);SetActive(staminaRoot,settings.ShowStamina);SetActive(lampRoot,settings.ShowLamp);SetActive(objectiveRoot,settings.ShowObjective);SetActive(inventoryRoot,settings.ShowInventory);SetActive(interactionRoot,settings.ShowInteraction);SetActive(composureRoot,settings.ShowComposure);
        }

        void Noise(NoiseEmittedEvent value)
        {
            if(!player||!value.Source||value.Source.transform.root!=player.root)return;
            int level=value.Loudness<5f?1:value.Loudness<12f?2:3;
            for(int i=0;i<noiseSegments.Length;i++)if(noiseSegments[i])noiseSegments[i].color=i<level?activeNoiseColor:inactiveNoiseColor;
            ShowGroup(noiseGroup);RestartFade(ref noiseRoutine,noiseGroup,noiseIdleSeconds);
        }
        void Stamina(StaminaChangedEvent value)
        {
            if (staminaFill) staminaFill.fillAmount = value.Capacity > 0f ? value.Current / value.Capacity : 0f;
            ShowGroup(staminaGroup);
            staminaFadeAt = Time.unscaledTime + (value.Capacity > 0f && value.Current >= value.Capacity - .01f ? 0f : gaugeIdleSeconds);
        }
        void Lamp(LampStateChangedEvent value){currentLamp=value.Current;SetLamp(value.IntensityNormalized,value.Current);}
        void Charge(float value)=>SetLamp(value,currentLamp);
        void SetLamp(float value, LampState state)
        {
            if (lampFill)
            {
                lampFill.fillAmount = Mathf.Clamp01(value);
                lampFill.color = state == LampState.Failing ? theme.Warning : state == LampState.Extinguished ? theme.Danger : lampColor;
            }
            if (lampState && displayedLamp != state)
            {
                displayedLamp = state;
                lampState.text = state.ToString();
            }
            ShowGroup(lampGroup);
            lampFadeAt = Time.unscaledTime + (value >= .999f ? 0f : gaugeIdleSeconds);
        }

        void UpdateGaugeFade(CanvasGroup group, float begins)
        {
            if (!group || group.alpha <= 0f || Time.unscaledTime < begins) return;
            group.alpha = Mathf.Clamp01(1f - (Time.unscaledTime - begins) / fadeSeconds);
        }
        void Objective(string value)
        {
            if (objectiveText)
            {
                objectiveText.text = value != null ? value.Trim() : "";
                objectiveText.textWrappingMode = TextWrappingModes.Normal;
                objectiveText.enableAutoSizing = true;
                objectiveText.fontSizeMin = 16f;
                objectiveText.fontSizeMax = 24f;
                objectiveText.overflowMode = TextOverflowModes.Ellipsis;
            }
            ShowGroup(objectiveGroup);
            RestartFade(ref objectiveRoutine, objectiveGroup, objectiveVisibleSeconds);
        }
        void UpdateObjectiveVisibility(){if(objectiveGroup&&Keyboard.current!=null&&Keyboard.current.anyKey.wasPressedThisFrame){ShowGroup(objectiveGroup);RestartFade(ref objectiveRoutine,objectiveGroup,objectiveVisibleSeconds);}}
        void Item(ItemCollectedEvent value)
        {
            if(!inventoryText)return;
            inventoryText.text = JournalUI.ItemName(value.Id);
            ShowGroup(inventoryGroup);
            RestartFade(ref inventoryRoutine,inventoryGroup,toastDuration);
        }
        void Checkpoint(CheckpointReachedEvent value){ShowToast(ref checkpointRoutine,checkpointToast,checkpointText,$"Checkpoint — {value.Id}");}
        void Page(PageReadEvent value){ShowToast(ref pageRoutine,pageToast,pageText,$"Page added — {value.Id}");}
        void Room(RoomEnteredEvent value){if(settings&&settings.ShowRoomNames)ShowToast(ref roomRoutine,roomToast,roomText,$"{value.DisplayName}\n<size=70%>Floor {value.FloorLevel}</size>",false);}
        void ShowToast(ref Coroutine routine,CanvasGroup group,TMP_Text label,string value,bool respectToastSetting=true){if(!settings||(respectToastSetting&&!settings.ShowToasts)||!group)return;if(routine!=null)StopCoroutine(routine);routine=StartCoroutine(FadeToast(group,label,value));}
        IEnumerator FadeToast(CanvasGroup group,TMP_Text label,string value){if(label)label.text=value;RectTransform rect=group.transform as RectTransform;Vector2 end=rect?rect.anchoredPosition:Vector2.zero;if(rect)rect.anchoredPosition=end+Vector2.up*12f;SetAlpha(group,0);float start=Time.unscaledTime;while(Time.unscaledTime-start<.18f){float t=(Time.unscaledTime-start)/.18f;SetAlpha(group,t);if(rect)rect.anchoredPosition=Vector2.Lerp(end+Vector2.up*12f,end,t);yield return null;}yield return new WaitForSecondsRealtime(toastDuration);start=Time.unscaledTime;while(Time.unscaledTime-start<.35f){SetAlpha(group,1f-(Time.unscaledTime-start)/.35f);yield return null;}SetAlpha(group,0);}
        void ShowGroup(CanvasGroup group){if(group)group.alpha=1f;}
        void RestartFade(ref Coroutine routine,CanvasGroup group,float delay){if(routine!=null)StopCoroutine(routine);routine=delay<=0f?StartCoroutine(FadeGroup(group,0f)):StartCoroutine(FadeGroup(group,delay));}
        IEnumerator FadeGroup(CanvasGroup group,float delay){if(!group)yield break;if(delay>0f)yield return new WaitForSecondsRealtime(delay);float start=Time.unscaledTime;while(Time.unscaledTime-start<fadeSeconds){group.alpha=1f-(Time.unscaledTime-start)/fadeSeconds;yield return null;}group.alpha=0f;}
        static void SetAlpha(CanvasGroup group,float value){if(group)group.alpha=value;}
        static void SetActive(GameObject target,bool value){if(target)target.SetActive(value);}
    }
}
