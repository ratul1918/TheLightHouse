using UnityEngine;
using UnityEngine.UI;

namespace TheLightHouse
{
    public sealed class HideBreathBar : MonoBehaviour
    {
        [SerializeField] Rect area = new(20, 110, 260, 26);
        [SerializeField, Min(10)] int fontSize = 16;
        [SerializeField, Range(.5f,1)] float nightAnchor = .79f;
        GameObject panel;
        Text label;
        int percent = 100;

        void Awake()
        {
            panel = new GameObject("Hiding breath", typeof(RectTransform), typeof(Image));
            panel.SetActive(false);
            var rect = (RectTransform)panel.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(area.x, -area.y);
            rect.sizeDelta = area.size;
            var background = panel.GetComponent<Image>();
            background.color = new Color32(11, 17, 23, 108);
            background.raycastTarget = false;

            label = new GameObject("Breath instructions", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            label.rectTransform.SetParent(rect, false);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            label.font = Resources.Load<Font>("Interface/Inter") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = fontSize;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
        }

        void OnEnable()
        {
            GameEvents.PlayerHidden += Hidden;
            GameEvents.BreathChanged += Changed;
        }

        void OnDisable()
        {
            GameEvents.PlayerHidden -= Hidden;
            GameEvents.BreathChanged -= Changed;
            panel.SetActive(false);
        }

        string breathKey, exitKey, status;
        // The keys are named as he climbs in and when he runs out of air. In between there is only the dark and the slats.
        [SerializeField, Min(1)] float keySeconds = 5;
        float keysUntil;
        CanvasGroup quiet;
        static bool Plain => !HudRoot.Full && GameSettingsManager.Instance?.CurrentOptions?.guidanceLevel != 1;
        void LateUpdate()
        {
            if (!panel.activeSelf) return;
            if (!quiet && !panel.TryGetComponent(out quiet)) quiet = panel.AddComponent<CanvasGroup>();
            if (health && health.CurrentSpot && health.CurrentSpot.RecoveringBreath) keysUntil = Time.unscaledTime + 1;
            quiet.alpha = Mathf.MoveTowards(quiet.alpha, !Plain || Time.unscaledTime < keysUntil ? 1 : 0, Time.unscaledDeltaTime * 3);
        }
        PlayerHealthState health;
        DoorKnocker knocks;
        float sampleAt;
        void Update()
        {
            if(!panel.activeSelf || Time.time<sampleAt)return;
            sampleAt=Time.time+.15f;
            var current=Status();
            if(status==current)return;
            status=current;
            RefreshLabel();
        }
        string Status()
        {
            var spot = health ? health.CurrentSpot : null;
            if (!spot) return "";
            if (spot.EntrySeen && spot.CloseBreathing) return "He saw you enter";
            if (spot.RecoveringBreath) return "Out of breath · let go and recover";
            if (spot.BeingChecked) return "Checking the cabinet";
            if (spot.Approaching) return "Footsteps approaching";
            if (spot.Listened && !spot.CloseBreathing && !spot.Approaching) return "Steps fading";
            if (spot.AfterKnocks && !spot.CloseBreathing)
                return spot.QuietElapsed>0 ? "Knocks stopped · listen for the last steps" : "Stay quiet while he searches";
            if (knocks && knocks.IsKnocking && !spot.CloseBreathing)
                return "They are knocking · stay inside";
            return spot.CloseBreathing ? "Footsteps nearby" : "";
        }
        void Hidden(PlayerHiddenEvent state)
        {
            if (state.IsHidden)
            {
                keysUntil = Time.unscaledTime + keySeconds;
                var owner = FindAnyObjectByType<FirstPersonController>();
                var map = owner?.ChartInput?.actionMap;
                health = owner ? owner.GetComponent<PlayerHealthState>() : null;
                knocks=FindAnyObjectByType<DoorKnocker>();
                status = Status();
                var rect = (RectTransform)panel.transform;
                rect.sizeDelta = health ? new Vector2(area.width * 1.65f, area.height * 2.25f) : area.size;
                rect.anchoredPosition = health ? Vector2.zero : new Vector2(area.x,-area.y);
                rect.anchorMin = rect.anchorMax = health ? new Vector2(.5f,nightAnchor) : Vector2.up;
                rect.pivot = health ? new Vector2(.5f,1) : Vector2.up;
                label.resizeTextForBestFit = health;
                label.resizeTextMinSize = 12;
                label.resizeTextMaxSize = fontSize+2;
                breathKey = Controls.Label(map?.FindAction("HoldBreath"), "Hold breath");
                exitKey = Controls.Label(map?.FindAction("Interact"), "Interact");
                RefreshLabel();
            }
            panel.SetActive(state.IsHidden);
        }

        void Changed(float breath)
        {
            int next = Mathf.RoundToInt(Mathf.Clamp01(breath) * 100f);
            string current = Status();
            if (next == percent && status == current) return;
            status = current;
            percent = next;
            if (panel.activeSelf) RefreshLabel();
        }

        void RefreshLabel()
        {
            var spot=health ? health.CurrentSpot : null;
            if (Plain)
            {
                label.text = spot && spot.RecoveringBreath ? "Out of breath" : $"[{breathKey}] Hold breath   ·   [{exitKey}] Leave";
                return;
            }
            if (spot && spot.EntrySeen && spot.CloseBreathing)
            {
                label.text = $"He saw you enter\n[{exitKey}] Leave now   ·   {percent}%";
                return;
            }
            string breath=spot && spot.RecoveringBreath ? "Recovering" :
                spot && spot.HoldingBreath ? "Holding breath" : $"[{breathKey}] Hold breath";
            label.text=(health && !string.IsNullOrEmpty(status) ? status+"\n" : "")+$"{breath}   ·   {percent}%   /   [{exitKey}] Leave";
        }
    }
}
