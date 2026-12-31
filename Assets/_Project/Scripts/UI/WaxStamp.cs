using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TheLightHouse
{
    /// <summary>A distinction is pressed into the log in red wax, once the danger has passed.</summary>
    internal sealed class WaxStamp : MonoBehaviour
    {
        static readonly Queue<string> waiting = new();
        static WaxStamp current;
        const float Settle = .22f, Rest = 3.6f, Lift = .8f;
        Texture2D wax;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clear() { waiting.Clear(); current = null; }

        internal static void Press(string title)
        {
            waiting.Enqueue(title);
            if (current) return;
            current = new GameObject("Wax stamp").AddComponent<WaxStamp>();
            DontDestroyOnLoad(current.gameObject);
        }

        static JournalUI journal;
        static bool Reading => (journal ? journal : journal = FindAnyObjectByType<JournalUI>()) && journal.IsOpen;
        static bool Calm => !Reading && WatchLog.Current && IslandChart.InPlay && !HudRoot.Announcing && !KeeperChoice.Pending && Time.timeScale > 0 && !IslandChart.Threatened && !MiniGameScreen.IsOpen && !LogbookReaderUI.Reading && !PauseMenu.Open &&
            !(LoadingScreenUI.Instance && LoadingScreenUI.Instance.IsVisible);

        IEnumerator Start()
        {
            wax = Wax();
            while (waiting.Count > 0)
            {
                // Two quiet seconds in a row, so a stamp never lands between two footsteps.
                if (!WatchLog.Current && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "MainMenu") { waiting.Clear(); break; }
                for (float quiet = 0; quiet < 2; quiet = Calm ? quiet + Time.unscaledDeltaTime : 0) yield return null;
                yield return Show(waiting.Dequeue());
            }
            current = null;
            Destroy(gameObject);
        }

        void OnDestroy() { if (wax) Destroy(wax); }

        IEnumerator Show(string title)
        {
            var root = DeviceSkin.Canvas(transform, "Pressed seal", 60);
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            var line = DeviceSkin.Rect(root, "Distinction", new(.5f, .84f), new(.5f, .84f), new(-60, -40), new(420, 40));
            var name = DeviceSkin.Label(DeviceSkin.Rect(line, "Name", Vector2.zero, Vector2.one, new(118, 26), Vector2.zero), title, 31, DeviceSkin.Bone, TextAnchor.LowerLeft, true);
            var note = DeviceSkin.Label(DeviceSkin.Rect(line, "Note", Vector2.zero, Vector2.one, new(118, 0), new(0, -56)), "Entered in the watch log", 17, DeviceSkin.Brass);
            note.font = ChartTypefaces.Serif;
            note.fontSize = 23;
            foreach (var label in new[] { name, note })
            {
                var shade = label.gameObject.AddComponent<Shadow>();
                shade.effectColor = new(0, 0, 0, .9f);
                shade.effectDistance = new(1, -2);
            }
            var seal = DeviceSkin.Rect(line, "Seal", new(0, .5f), new(0, .5f), new(0, -50), new(100, 50)).gameObject.AddComponent<RawImage>();
            seal.texture = wax;
            seal.raycastTarget = false;
            var options = GameSettingsManager.Instance?.CurrentOptions;
            bool still = options != null && (options.motionSicknessReduction || options.reducedCameraShake);
            name.color = note.color = Color.clear;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / Settle)
            {
                seal.transform.localScale = Vector3.one * (still ? 1 : Mathf.Lerp(1.7f, 1, t * t));
                seal.color = new(1, 1, 1, Mathf.Clamp01(t * 2));
                yield return null;
            }
            seal.transform.localScale = Vector3.one;
            seal.color = Color.white;
            GameEvents.RaiseAudioCue(new("ui.toast", Vector3.zero, .34f));
            GameEvents.RaiseAudioCue(new("ui.page", Vector3.zero, .2f));
            PadResponse.Pulse(.25f, .1f, .12f);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .5f)
            {
                name.color = Color.Lerp(Color.clear, DeviceSkin.Bone, t);
                note.color = Color.Lerp(Color.clear, DeviceSkin.Brass, t);
                yield return null;
            }
            for (float t = 0; t < Rest; t += Time.unscaledDeltaTime)
            {
                if (!Calm) break;
                yield return null;
            }
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / Lift) { group.alpha = 1 - t; yield return null; }
            Destroy(root.gameObject);
        }

        // Poured edge, a pressed ring, and the tower with its two beams.
        static Texture2D Wax()
        {
            const int size = 200;
            var height = new float[size, size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2(x - size * .5f, y - size * .5f) / (size * .5f);
                float a = Mathf.Atan2(p.y, p.x), r = p.magnitude;
                float rim = .84f + .055f * Mathf.Sin(a * 3 + .7f) + .035f * Mathf.Sin(a * 7 + 2) + .02f * Mathf.Sin(a * 13);
                float h = Mathf.Clamp01((rim - r) * 9);
                h -= .5f * Mathf.SmoothStep(0, 1, Mathf.Clamp01((.66f - r) * 16));
                h += .18f * Mathf.Clamp01(1 - Mathf.Abs(r - .58f) * 34);
                float half = Mathf.Lerp(.13f, .075f, Mathf.InverseLerp(-.42f, .18f, p.y));
                bool tower = p.y > -.42f && p.y < .18f && Mathf.Abs(p.x) < half || p.y >= .18f && p.y < .32f && Mathf.Abs(p.x) < .06f || p.y >= .32f && p.y < .40f && Mathf.Abs(p.x) < .40f - p.y;
                bool beam = Mathf.Abs(p.x) is > .13f and < .50f && Mathf.Abs(p.y - .25f) < .02f + Mathf.Abs(p.x) * .13f;
                if (tower) h += .34f; else if (beam) h += .2f;
                height[x, y] = h + .03f * Mathf.PerlinNoise(x * .09f, y * .09f);
            }
            var image = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "Red wax", wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float At(int u, int v) => height[Mathf.Clamp(u, 0, size - 1), Mathf.Clamp(v, 0, size - 1)];
                float light = (At(x + 1, y) - At(x - 1, y)) - (At(x, y + 1) - At(x, y - 1));
                float shade = Mathf.Clamp(.62f + light * 1.5f, .22f, 1.35f), shine = Mathf.Clamp01(light * 2.2f - .35f) * .5f;
                image.SetPixel(x, y, new(.60f * shade + shine, .085f * shade + shine * .8f, .07f * shade + shine * .75f, Mathf.Clamp01(height[x, y] > .5f ? 1 : EdgeOf(x, y))));
            }
            image.Apply(true, true);
            return image;

            float EdgeOf(int x, int y)
            {
                var p = new Vector2(x - size * .5f, y - size * .5f) / (size * .5f);
                float a = Mathf.Atan2(p.y, p.x);
                float rim = .84f + .055f * Mathf.Sin(a * 3 + .7f) + .035f * Mathf.Sin(a * 7 + 2) + .02f * Mathf.Sin(a * 13);
                return (rim - p.magnitude) * size * .5f;
            }
        }
    }
}
