using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TheLightHouse
{
    public sealed class StudioIntroduction : MonoBehaviour
    {
        [SerializeField, Min(.5f)] float duration = 3.6f;
        [SerializeField, Min(.05f)] float fade = .42f;
        [SerializeField, Range(0f, .1f)] float drift = .038f;
        Font titleFont;
        Texture2D coast;
        static bool shown;
        GameObject previousSelection;
        CanvasGroup group;
        bool active;

        public static void ShowOnce(Font font)
        {
            if (shown || !Application.isPlaying) return;
            shown = true;
            new GameObject("The Lighthouse opening", typeof(RectTransform)).AddComponent<StudioIntroduction>().titleFont = font;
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
            var field = new GameObject("Harrow Rock", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            field.transform.SetParent(transform, false);
            var rect = (RectTransform)field.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            field.GetComponent<Image>().color = new Color32(2, 5, 8, 255);
            group = field.GetComponent<CanvasGroup>();
            group.alpha = 1f;
            coast = DrawCoast();
            var sky = new GameObject("Beacon", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            sky.transform.SetParent(field.transform, false);
            sky.texture = coast;
            sky.raycastTarget = false;
            sky.rectTransform.sizeDelta = new(1920, 1080);
            var article = AddText(field.transform, "T   H   E", .53f, 35, titleFont);
            var mark = AddText(field.transform, "L I G H T H O U S E", .435f, 103, titleFont);
            var skip = AddText(field.transform, "Esc or click to skip", .09f, 21, null);
            skip.color = new Color32(133, 145, 148, 255);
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
                float reveal = Mathf.SmoothStep(0, 1, elapsed / fade);
                float pulse = Mathf.Pow(Mathf.Sin(Mathf.PI * elapsed / duration), 4);
                sky.color = new Color(.38f + .62f * pulse, .86f, .91f, reveal);
                sky.rectTransform.localScale = Vector3.one * (1 + drift * elapsed / duration);
                article.color = new Color(.81f, .65f, .49f, reveal);
                mark.color = new Color(.89f, .87f, .80f, Mathf.SmoothStep(0, 1, (elapsed - fade * .35f) / fade));
                group.alpha = Mathf.SmoothStep(0, 1, (duration - elapsed) / fade);
                yield return null;
            }

            yield return null;
            RestoreFocus();
            Destroy(gameObject);
        }

        // Bake the fog, rocks and lantern once. Only tint and scale change during playback.
        static Texture2D DrawCoast()
        {
            const int width = 768, height = 432;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * height];
            for (int x = 0; x < width; x++)
            {
                float u = Mathf.Abs(x - width * .5f);
                float ridge = 249 + 15 * Mathf.PerlinNoise(x * .039f, 2) - .14f * u;
                for (int y = 0; y < height; y++)
                {
                    float v = y - 329;
                    float haze = Mathf.Clamp01(1 - u * u / 91000 - v * v / 11600);
                    if (haze <= 0) continue;
                    float cloud = Mathf.PerlinNoise(x * .012f, y * .031f) + .28f * Mathf.PerlinNoise(x * .05f, y * .13f);
                    bool tower = v < -7 && u < 7 - v * .055f || Mathf.Abs(v + 8) < 2 && u < 13 ||
                        Mathf.Abs(v) < 7 && u < 6 || v >= 6 && v + u * .7f < 13;
                    float mist = haze * haze * (.18f + cloud);
                    if (y < ridge || tower) mist *= .045f;
                    float glow = 1f / (1 + .012f * u * u + .026f * v * v);
                    glow += .47f * Mathf.Exp(-Mathf.Abs(v) - u * .018f);
                    float lamp = u < 5 && Mathf.Abs(v) < 3 ? 1 : 0;
                    pixels[y * width + x] = new Color(.17f * mist + glow, .26f * mist + .14f * glow + .56f * lamp,
                        .3f * mist + .06f * glow + .33f * lamp, haze);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        void OnDestroy()
        {
            if (coast) Destroy(coast);
        }

        static Text AddText(Transform parent, string value, float y, int size, Font font)
        {
            var label = new GameObject(value, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            label.transform.SetParent(parent, false);
            label.rectTransform.anchorMin = new(.06f, y - .09f);
            label.rectTransform.anchorMax = new(.94f, y + .09f);
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            label.font = font ?? Resources.Load<Font>("Interface/Inter") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.resizeTextForBestFit = true;
            label.resizeTextMaxSize = size;
            label.resizeTextMinSize = 12;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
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
