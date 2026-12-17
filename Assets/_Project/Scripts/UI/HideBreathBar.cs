using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TheLightHouse
{
    public sealed class HideBreathBar : MonoBehaviour
    {
        [SerializeField] Rect area = new(20, 110, 260, 26);
        [SerializeField, Min(10)] int fontSize = 16;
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
            background.color = new Color32(11, 17, 23, 215);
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

        string breathKey, exitKey;
        void Hidden(PlayerHiddenEvent state)
        {
            if (state.IsHidden)
            {
                var map = FindAnyObjectByType<FirstPersonController>()?.ChartInput?.actionMap;
                breathKey = map?.FindAction("HoldBreath")?.GetBindingDisplayString(0) ?? "Hold breath";
                exitKey = map?.FindAction("Interact")?.GetBindingDisplayString(0) ?? "Interact";
                RefreshLabel();
            }
            panel.SetActive(state.IsHidden);
        }

        void Changed(float breath)
        {
            int next = Mathf.RoundToInt(Mathf.Clamp01(breath) * 100f);
            if (next == percent) return;
            percent = next;
            if (panel.activeSelf) RefreshLabel();
        }

        void RefreshLabel() => label.text = $"Hold {breathKey}: breath {percent}% — {exitKey}: exit";
    }
}
