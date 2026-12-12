using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TheLightHouse
{
    public sealed class StudioIntroduction : MonoBehaviour
    {
        [SerializeField, Min(.5f)] float duration = 2.7f;
        [SerializeField, Min(.05f)] float fade = .42f;
        static bool shown;
        GameObject previousSelection;
        CanvasGroup group;
        bool active;

        public static void ShowOnce()
        {
            if (shown || !Application.isPlaying) return;
            shown = true;
            new GameObject("Team_depressed introduction", typeof(RectTransform)).AddComponent<StudioIntroduction>();
        }

        IEnumerator Start()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 500;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new(1920, 1080);
            gameObject.AddComponent<GraphicRaycaster>();
            var field = new GameObject("Studio card", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            field.transform.SetParent(transform, false);
            var rect = (RectTransform)field.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            field.GetComponent<Image>().color = new Color32(10, 17, 23, 255);
            group = field.GetComponent<CanvasGroup>();
            group.alpha = 1f;
            var trim = DeviceSkin.Rect(field.transform,"Studio trim",new(.23f,.405f),new(.77f,.575f));
            KeeperBanner.Mount(trim,KeeperBanner.Style.Title);
            var mark = AddText(field.transform, "Team_depressed", .49f, 48,
                Resources.Load<Font>("Interface/Cinzel"));
            mark.color = new Color32(221, 211, 188, 255);
            AddText(field.transform, "Esc or click to skip", .16f, 21, null).color = new Color32(166, 179, 184, 255);
            if (EventSystem.current)
            {
                previousSelection = EventSystem.current.currentSelectedGameObject;
                EventSystem.current.SetSelectedGameObject(null);
            }
            active = true;

            float start = Time.unscaledTime;
            while (Time.unscaledTime - start < duration && !SkipRequested())
            {
                float elapsed = Time.unscaledTime - start;
                mark.color = new Color(mark.color.r, mark.color.g, mark.color.b, Mathf.Clamp01(elapsed / fade));
                group.alpha = Mathf.Clamp01((duration - elapsed) / fade);
                yield return null;
            }

            yield return null;
            RestoreFocus();
            Destroy(gameObject);
        }

        static Text AddText(Transform parent, string value, float y, int size, Font font)
        {
            var label = new GameObject(value, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            label.transform.SetParent(parent, false);
            label.rectTransform.anchorMin = new(.18f, y - .045f);
            label.rectTransform.anchorMax = new(.82f, y + .045f);
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            label.font = font ?? Resources.Load<Font>("Interface/Inter") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.text = value;
            label.raycastTarget = false;
            return label;
        }

        static bool SkipRequested() => Keyboard.current?.anyKey.wasPressedThisFrame == true ||
            Mouse.current?.leftButton.wasPressedThisFrame == true ||
            Gamepad.current?.buttonSouth.wasPressedThisFrame == true;

        void OnDisable() => RestoreFocus();

        void RestoreFocus()
        {
            if (!active) return;
            active = false;
            if (EventSystem.current && previousSelection && previousSelection.activeInHierarchy)
                EventSystem.current.SetSelectedGameObject(previousSelection);
        }
    }
}
