using UnityEngine;
using UnityEngine.UI;

namespace TheLightHouse
{
    /// <summary>
    /// Blood across the lens for every blow Daniel takes, heavier on the side it came from.
    /// It sits under the HUD so no prompt is hidden, and "Reduced flashing and no blood" turns it off.
    /// </summary>
    internal sealed class HitBlood : MonoBehaviour
    {
        const int Layers = 3;
        [SerializeField, Range(0, 1)] float opacity = .94f, washOpacity = .34f;
        [SerializeField, Min(0)] float holdSeconds = 1.1f, fadeSeconds = 2.4f, washSeconds = .55f;
        [SerializeField, Min(0)] float runDown = 26;

        sealed class Splash { internal RawImage Image; internal float At = float.NegativeInfinity, Strength; }
        static Texture2D[] art;
        readonly Splash[] splashes = new Splash[Layers];
        PlayerHealthState health;
        Canvas canvas;
        Image wash;
        float clock, washAt = float.NegativeInfinity, washStrength;
        int next, variant;

        internal static void Attach(PlayerHealthState source)
        {
            var root = new GameObject("Hit blood", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(source.transform, false);
            root.AddComponent<HitBlood>().Bind(source);
        }

        void Bind(PlayerHealthState source)
        {
            health = source;
            canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -1;
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new(1920, 1080);
            art ??= new[] { Resources.Load<Texture2D>("HitBlood1"), Resources.Load<Texture2D>("HitBlood2"), Resources.Load<Texture2D>("HitBlood3") };
            wash = Layer<Image>("Wash");
            for (int i = 0; i < Layers; i++) splashes[i] = new Splash { Image = Layer<RawImage>("Splash") };
            health.Impact += Struck;
            GameEvents.PlayerRespawned += Clear;
            canvas.enabled = false;
        }

        T Layer<T>(string title) where T : Graphic
        {
            var layer = new GameObject(title, typeof(RectTransform)).AddComponent<T>();
            layer.transform.SetParent(transform, false);
            layer.rectTransform.anchorMin = Vector2.zero;
            layer.rectTransform.anchorMax = Vector2.one;
            layer.rectTransform.offsetMin = layer.rectTransform.offsetMax = Vector2.zero;
            layer.raycastTarget = false;
            layer.color = UnityEngine.Color.clear;
            return layer;
        }

        void OnDestroy()
        {
            if (health) health.Impact -= Struck;
            GameEvents.PlayerRespawned -= Clear;
        }

        void Clear()
        {
            washAt = float.NegativeInfinity;
            foreach (var splash in splashes) splash.At = float.NegativeInfinity;
            canvas.enabled = false;
        }

        void Struck(Vector3 from, float lost)
        {
            if (GameSettingsManager.Instance?.CurrentOptions?.reducedFlashing == true) return;
            float weight = Mathf.Clamp01(lost / (health.MaxHealth * .5f));
            washAt = clock;
            washStrength = Mathf.Lerp(.55f, 1, weight);
            var splash = splashes[next++ % Layers];
            splash.At = clock;
            splash.Strength = Mathf.Lerp(.7f, 1, weight);
            splash.Image.texture = art[variant++ % art.Length];
            // The pictures are painted for a blow from the right.
            bool left = Mathf.Abs(from.x) > .2f ? from.x < 0 : Random.value < .5f;
            splash.Image.uvRect = left ? new(1, 0, -1, 1) : new(0, 0, 1, 1);
            splash.Image.transform.SetAsLastSibling();
            canvas.enabled = true;
        }

        void LateUpdate()
        {
            if (!canvas.enabled) return;
            clock += Time.deltaTime;
            float red = washStrength * washOpacity * (1 - Mathf.Clamp01((clock - washAt) / washSeconds));
            wash.color = new(.5f, .008f, .012f, red);
            bool wet = red > 0;
            foreach (var splash in splashes)
            {
                float age = clock - splash.At, gone = Mathf.Clamp01((age - holdSeconds) / fadeSeconds);
                float shown = gone >= 1 ? 0 : splash.Strength * opacity * (1 - Mathf.SmoothStep(0, 1, gone));
                splash.Image.color = new(1, 1, 1, shown);
                splash.Image.enabled = shown > 0;
                if (shown <= 0) continue;
                wet = true;
                float slide = runDown * Mathf.Clamp01(age / (holdSeconds + fadeSeconds));
                splash.Image.rectTransform.offsetMin = new(0, -slide);
                splash.Image.rectTransform.offsetMax = new(0, runDown - slide);
            }
            if (!wet) canvas.enabled = false;
        }
    }
}
