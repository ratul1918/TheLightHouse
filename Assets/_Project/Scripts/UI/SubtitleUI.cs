using System.Collections;
using System.Collections.Generic;
using TheLightHouse.Voice;
using UnityEngine;
using UnityEngine.UI;

namespace TheLightHouse
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class SubtitleUI : MonoBehaviour
    {
        public static SubtitleUI Instance { get; private set; }

        [SerializeField] private Text label;
        [SerializeField] private Image background;
        [SerializeField, Min(0f)] private float horizontalPadding = 48f;
        [SerializeField, Min(0f)] private float verticalPadding = 18f;
        [SerializeField, Range(.35f, .8f)] private float subtitleWidthFraction = .64f;
        [SerializeField, Min(0.1f)] private float fallbackDuration = 4f;

        private readonly Queue<DialogueLine> queue = new();
        VoiceLine recordingNow;
        internal VoiceLine Performance => activeVoice && !skipActiveLine ? recordingNow : null;
        internal float PerformanceSeconds { get; private set; }
        private bool playing;
        private DialogueLine activeLine;
        private AudioSource activeVoice;
        private bool skipActiveLine;
        private Coroutine autoHideCoroutine;
        Image subtitleRule;
        private bool layingOut;
        private bool deviceSpace;
        private Vector2 normalAnchorMin, normalAnchorMax;

        internal bool Saying(string who)
        {
            if (activeLine != null && !skipActiveLine && activeLine.speaker == who) return true;
            foreach (var line in queue) if (line.speaker == who) return true;
            return false;
        }

        public bool Busy => queue.Count > 0 || playing || autoHideCoroutine != null;

        internal void Bind(Text caption, Image plate)
        {
            label = caption;
            background = plate;
        }

        internal void SetDeviceSpace(bool showPanel)
        {
            if (!label || deviceSpace == showPanel) return;
            var rect = label.rectTransform;
            if (showPanel)
            {
                normalAnchorMin = rect.anchorMin;
                normalAnchorMax = rect.anchorMax;
            }
            deviceSpace = showPanel;
            rect.anchorMin = new Vector2(showPanel ? .235f : normalAnchorMin.x, normalAnchorMin.y);
            rect.anchorMax = new Vector2(showPanel ? .235f : normalAnchorMax.x, normalAnchorMax.y);
            if (label.enabled && !string.IsNullOrEmpty(label.text)) LayoutSubtitle();
        }

        private void Awake()
        {
            if (Instance == null) Instance = this;
            EnsureRaycastTargetOff();
            if (label)
            {
                var font = Resources.Load<Font>("Interface/Inter");
                if (font) label.font = font;
                label.color = new Color32(0xD8,0xD4,0xC9,0xFF);
            }
            Hide();
        }

        private void OnEnable()
        {
            if (Instance == null) Instance = this;
            EnsureRaycastTargetOff();
            GameEvents.DialogueRequested += Enqueue;
        }

        private void OnDisable()
        {
            GameEvents.DialogueRequested -= Enqueue;
            StopAllCoroutines();
            queue.Clear();
            if (activeVoice) activeVoice.Stop();
            if (activeVoice && VoiceoverDirector.Instance) VoiceoverDirector.Instance.FinishVoice();
            activeVoice = null;
            recordingNow = null;
            activeLine = null;
            skipActiveLine = false;
            playing = false;
            autoHideCoroutine = null;
            if (Instance == this) Instance = null;
        }

        public void ApplySettings(HudSettings settings)
        {
            if (!settings) return;
            if (label) label.fontSize = Mathf.RoundToInt(26f * settings.SubtitleScale);
            if (background)
            {
                Color color = background.color;
                // Blending is linear, so a plain three quarters let a lantern burn straight through the words.
                color.a = 1 - Mathf.Pow(1 - settings.SubtitleBackgroundOpacity, 2.2f);
                background.color = color;
            }
            EnsureRaycastTargetOff();
            if (activeLine != null) Show(activeLine.speaker, activeLine.text);
            else Hide();
        }

        private void EnsureRaycastTargetOff()
        {
            if (label != null) label.raycastTarget = false;
            if (background != null) background.raycastTarget = false;

            var canvas = GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                var bg = canvas.transform.Find("Subtitle Background");
                if (bg != null && bg.TryGetComponent<Image>(out var bgImg))
                {
                    bgImg.raycastTarget = false;
                }
            }

            var allGraphics = GetComponentsInChildren<Graphic>(true);
            foreach (var g in allGraphics)
            {
                if (g && !g.GetComponentInParent<Selectable>(true))
                {
                    g.raycastTarget = false;
                }
            }
        }

        public bool IsPending(DialogueLine line) => activeLine == line || queue.Contains(line);

        public void Skip(DialogueLine line)
        {
            if (activeLine == line)
            {
                skipActiveLine = true;
                return;
            }

            int pending = queue.Count;
            while (pending-- > 0)
            {
                var queued = queue.Dequeue();
                if (queued != line) queue.Enqueue(queued);
            }
        }

        private void Enqueue(DialogueLine line)
        {
            if (line == null) return;
            queue.Enqueue(line);
            if (!playing) StartCoroutine(Play());
        }

        private IEnumerator Play()
        {
            playing = true;
            while (queue.Count > 0)
            {
                activeLine = queue.Dequeue();
                skipActiveLine = false;
                var library = VoiceDatabase.LoadRuntime();
                var recording = library ? library.FindDialogue(activeLine) : null;
                var clip = activeLine.clip;
                if (!clip && recording) clip = recording.Clip;
                Show(activeLine.speaker, activeLine.text);
                var director = VoiceoverDirector.Instance;
                if (clip)
                {
                    activeVoice = director ? director.PlayVoice(activeLine, clip, recording) :
                        activeLine.voiceEmitter ? activeLine.voiceEmitter : GetComponent<AudioSource>();
                    if (!director && activeVoice) activeVoice.PlayOneShot(clip);
                    recordingNow=recording;
                    PerformanceSeconds=0;
                    if (recording) GameEvents.RaiseVoiceLineStarted(recording);
                }

                float duration = clip && activeVoice ? clip.length / Mathf.Max(.1f, Mathf.Abs(activeVoice.pitch)) :
                    (activeLine.duration > 0 ? activeLine.duration : fallbackDuration);
                float remaining = duration + .24f;
                bool paused = false;
                while (!skipActiveLine && remaining > 0)
                {
                    bool stop = Time.timeScale <= 0 && CinematicView.Current && CinematicView.Current.Busy;
                    if (paused != stop && activeVoice)
                    {
                        if (stop) activeVoice.Pause();
                        else activeVoice.UnPause();
                    }
                    paused = stop;
                    if (activeVoice && !stop)
                        PerformanceSeconds = activeVoice.clip == clip && activeVoice.isPlaying && clip
                            ? activeVoice.timeSamples / (float)clip.frequency
                            : Mathf.Max(0, duration + .24f - remaining) * Mathf.Abs(activeVoice.pitch);
                    if (!stop) remaining -= Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Time.unscaledDeltaTime;
                    yield return null;
                }

                if (activeVoice)
                {
                    if (skipActiveLine) activeVoice.Stop();
                    if (director) director.FinishVoice();
                    if (recording) GameEvents.RaiseVoiceLineEnded(recording);
                }
                activeVoice = null;
                recordingNow = null;
                activeLine = null;
            }
            Hide();
            playing = false;
        }

        public void Show(DialogueLine line)
        {
            if (line == null) return;
            float dur = line.clip != null ? line.clip.length + 0.5f : Mathf.Max(2.5f, line.text.Length * 0.06f);
            Show(line.speaker, line.text, dur);
        }

        public void Show(string speaker, string text, float duration = 0f)
        {
            if (autoHideCoroutine != null)
            {
                StopCoroutine(autoHideCoroutine);
                autoHideCoroutine = null;
            }

            if (!label) label = GetComponent<Text>();
            if (!label) return;
            if (!GameSettingsManager.ActiveAudioOptions.subtitlesEnabled && activeLine is not { always: true })
            {
                Hide();
                return;
            }

            EnsureRaycastTargetOff();
            label.text = string.IsNullOrEmpty(speaker) ? text : $"{speaker}: {text}";
            label.enabled = true;

            LayoutSubtitle();
            if (background)
            {
                background.enabled = true;
                if (!subtitleRule)
                {
                    subtitleRule = DeviceSkin.Plate(DeviceSkin.Rect(background.transform,"Dialogue rule",
                        Vector2.zero,Vector2.up,Vector2.zero,new(3,0)),KeeperBanner.Gold);
                }
                subtitleRule.enabled = true;
            }

            if (duration > 0f && gameObject.activeInHierarchy)
            {
                autoHideCoroutine = StartCoroutine(AutoHideRoutine(duration));
            }
        }

        private void OnRectTransformDimensionsChange()
        {
            if (label && label.enabled && !string.IsNullOrEmpty(label.text)) LayoutSubtitle();
        }

        int reserved;
        Vector2 baseMin,baseMax,basePosition,basePivot;
        void LateUpdate()
        {
            if(!label)return;
            int mode=MiniGameScreen.WatchVisible ? 1 : LogbookReaderUI.Reading ? 2 :
                MiniGameScreen.IsOpen && !CourtyardIntervention.Showing ? 3 : 0;
            if(mode==reserved)return;
            var r=label.rectTransform;
            if(reserved==0)
            {
                baseMin=r.anchorMin; baseMax=r.anchorMax;
                basePosition=r.anchoredPosition; basePivot=r.pivot;
            }
            reserved=mode;
            r.pivot=mode==0?basePivot:new(.5f,mode==1 ? 1 : 0);
            r.anchorMin=mode==0?baseMin:new(.5f,mode==1?.835f:.024f);
            r.anchorMax=mode==0?baseMax:r.anchorMin;
            r.anchoredPosition=mode==0?basePosition:Vector2.zero;
            if(label.enabled && !string.IsNullOrEmpty(label.text)) LayoutSubtitle();
        }

        private void LayoutSubtitle()
        {
            RectTransform labelRect = label.rectTransform;
            if (layingOut || labelRect.parent is not RectTransform area || area.rect.width <= 0f) return;

            layingOut = true;
            try
            {
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                label.verticalOverflow = VerticalWrapMode.Overflow;
                float widthFraction = reserved!=0 ? .84f : deviceSpace ? Mathf.Min(subtitleWidthFraction, .44f) : Mathf.Min(subtitleWidthFraction, .49f);
                float maxWidth = Mathf.Max(1f, area.rect.width * widthFraction - horizontalPadding);
                float width = Mathf.Clamp(label.preferredWidth, 1f, maxWidth);
                labelRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
                float height = Mathf.Max(1f, label.preferredHeight);
                labelRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);

                if (background && background.rectTransform.parent == labelRect.parent)
                {
                    var frame = background.rectTransform;
                    frame.anchorMin = labelRect.anchorMin;
                    frame.anchorMax = labelRect.anchorMax;
                    frame.pivot = labelRect.pivot;
                    frame.anchoredPosition = labelRect.anchoredPosition;
                    frame.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width + horizontalPadding);
                    frame.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height + verticalPadding);
                }
            }
            finally { layingOut = false; }
        }

        private IEnumerator AutoHideRoutine(float delay)
        {
            yield return new WaitForSeconds(delay);
            Hide();
            autoHideCoroutine = null;
        }

        public void Hide()
        {
            if (autoHideCoroutine != null)
            {
                StopCoroutine(autoHideCoroutine);
                autoHideCoroutine = null;
            }

            if (label)
            {
                label.text = "";
                label.enabled = false;
            }
            if (background)
            {
                background.enabled = false;
                if (subtitleRule) subtitleRule.enabled = false;
            }
        }
    }
}
