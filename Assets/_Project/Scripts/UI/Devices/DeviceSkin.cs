using UnityEngine;
using UnityEngine.UI;

namespace TheLightHouse
{
    internal static class DeviceSkin
    {
        internal static readonly Color Midnight = new Color32(11, 17, 23, 250);
        internal static readonly Color Slate = new Color32(38, 52, 61, 255);
        internal static readonly Color Bone = new Color32(216, 212, 201, 255);
        internal static readonly Color Brass = new Color32(182, 154, 101, 255);
        internal static readonly Color Error = new Color32(230, 140, 124, 255);
        internal static readonly Color Success = new Color32(157, 201, 169, 255);
        static Sprite edge;
        static Font body, heading;

        internal static RectTransform Rect(Transform parent, string name, Vector2 min, Vector2 max,
            Vector2 insetMin = default, Vector2 insetMax = default)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = insetMin;
            rect.offsetMax = insetMax;
            return rect;
        }

        static Sprite Corners()
        {
            if (edge) return edge;
            const int size = 24;
            const int radius = 8;
            var image = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Device panel corners", hideFlags = HideFlags.HideAndDontSave };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x + .5f - Mathf.Clamp(x + .5f, radius, size - radius);
                float dy = y + .5f - Mathf.Clamp(y + .5f, radius, size - radius);
                byte alpha = (byte)(255f * Mathf.Clamp01(radius + .5f - Mathf.Sqrt(dx * dx + dy * dy)));
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
            image.SetPixels32(pixels);
            image.Apply(false, true);
            edge = Sprite.Create(image, new Rect(0,0,size,size), new Vector2(.5f,.5f), 100f, 0,
                SpriteMeshType.FullRect, Vector4.one * radius);
            return edge;
        }

        internal static Image Plate(RectTransform rect, Color color, bool hit = false, bool rounded = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = hit;
            if (rounded)
            {
                image.sprite = Corners();
                image.type = Image.Type.Sliced;
            }
            return image;
        }

        internal static RectTransform Panel(RectTransform area)
        {
            Plate(area, Brass, true, true);
            var face = Rect(area, "Panel", Vector2.zero, Vector2.one, Vector2.one, -Vector2.one);
            Plate(face, Midnight, true, true);
            return face;
        }

        internal static Text Label(RectTransform area, string value, int size, Color color,
            TextAnchor alignment = TextAnchor.MiddleLeft, bool title = false)
        {
            if (!body) body = Resources.Load<Font>("Interface/Inter") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (!heading)
            {
                var chartTypeface = Resources.Load<ChartTypefaces>("Charts/typefaces");
                heading = chartTypeface && chartTypeface.heading ? chartTypeface.heading : body;
            }
            var text = area.gameObject.AddComponent<Text>();
            text.font = title ? heading : body;
            text.fontSize = size;
            text.text = value;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            return text;
        }

        internal static Button Action(RectTransform area, string text, UnityEngine.Events.UnityAction invoke, int size = 19)
        {
            var button = area.gameObject.AddComponent<Button>();
            button.targetGraphic = Plate(area, Color.white, true, true);
            button.colors = new ColorBlock
            {
                normalColor = Slate, highlightedColor = new Color32(74, 77, 73, 255),
                selectedColor = new Color32(101, 82, 52, 255), pressedColor = new Color32(131, 100, 58, 255),
                disabledColor = new Color32(24, 32, 37, 255), colorMultiplier = 1, fadeDuration = .08f
            };
            Label(Rect(area, "Label", Vector2.zero, Vector2.one, new(8,2), new(-8,-2)),
                text, size, Bone, TextAnchor.MiddleCenter);
            if (invoke != null) button.onClick.AddListener(invoke);
            return button;
        }

        internal static RectTransform Canvas(Transform parent, string name, int order)
        {
            var rect = Rect(parent, name, Vector2.zero, Vector2.one);
            var canvas = rect.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = rect.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            rect.gameObject.AddComponent<GraphicRaycaster>();
            return rect;
        }

        internal static Texture2D Preview(DeviceKind kind) => Resources.Load<Texture2D>($"DeviceShowcase/Previews/{kind}");
    }
}
