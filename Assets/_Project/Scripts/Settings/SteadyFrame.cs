using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace TheLightHouse
{
    /// <summary>
    /// Holds the frame rate the player chose. Lamps far from the eye stop drawing shadows nobody can see, and a view that is
    /// too heavy is drawn a little smaller until it is not. Nothing here changes a lamp's light or the player's own settings.
    /// </summary>
    [DefaultExecutionOrder(500)]
    public sealed class SteadyFrame : MonoBehaviour
    {
        const float Lowest = .7f, Step = .05f, Beyond = 6;
        const int Window = 40;
        readonly float[] times = new float[Window];
        readonly FrameTiming[] latest = new FrameTiming[1];
        readonly List<(Light light, LightShadows kind)> lamps = new();
        int filled;
        float drop, load, trustAfter, calmSince, nextLamps, gather = -1;
        int quality = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var host = new GameObject("Steady Frame");
            DontDestroyOnLoad(host);
            host.AddComponent<SteadyFrame>();
        }

        void OnEnable()
        {
            SceneManager.activeSceneChanged += Changed;
            gather = Time.unscaledTime + 1.5f;
        }

        void OnDisable()
        {
            SceneManager.activeSceneChanged -= Changed;
            Release();
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp && drop > 0) urp.renderScale = GameSettingsManager.WantedScale;
        }

        void Release()
        {
            // Below High the weather keeps the bare bulbs shadowless.
            bool bulbs = QualitySettings.names[QualitySettings.GetQualityLevel()] is "PC" or "Ultra";
            foreach (var (light, kind) in lamps) if (light && (bulbs || light.type != LightType.Point)) light.shadows = kind;
            lamps.Clear();
        }

        void Changed(Scene from, Scene to)
        {
            lamps.Clear();
            quality = QualitySettings.GetQualityLevel();
            gather = Time.unscaledTime + 1.5f;
            filled = 0;
            // Each act is judged on its own views.
            Set(0);
            trustAfter = Time.unscaledTime + 4;
        }

        void LateUpdate()
        {
            Lamps();
            Scale();
        }

        void Lamps()
        {
            if (Time.unscaledTime < nextLamps) return;
            nextLamps = Time.unscaledTime + .2f;
            var eye = Camera.main;
            if (!eye) return;
            if (quality != QualitySettings.GetQualityLevel())
            {
                quality = QualitySettings.GetQualityLevel();
                Release();
                gather = Time.unscaledTime + .5f;
                return;
            }
            if (gather >= 0 && Time.unscaledTime >= gather)
            {
                gather = -1;
                // The torch goes with the player and the sun is everywhere.
                foreach (var light in FindObjectsByType<Light>(FindObjectsInactive.Include))
                    if (light.type is LightType.Point or LightType.Spot && light.shadows != LightShadows.None && !light.GetComponentInParent<CharacterController>())
                        lamps.Add((light, light.shadows));
            }
            var at = eye.transform.position;
            foreach (var (light, kind) in lamps)
            {
                if (!light) continue;
                float away = Vector3.Distance(light.transform.position, at) - light.range;
                if (light.shadows != LightShadows.None ? away > Beyond + 2 : away < Beyond)
                    light.shadows = light.shadows != LightShadows.None ? LightShadows.None : kind;
            }
        }

        void Scale()
        {
            float now = Time.unscaledTime;
            // A new act or a visit to the settings writes the plain scale back.
            if (drop > 0 && GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp && !Mathf.Approximately(urp.renderScale, Target)) urp.renderScale = Target;
            if (Time.timeScale <= 0 || !Application.isFocused || now < trustAfter) { filled = 0; return; }
            // Only the graphics chip's own time counts. A smaller picture does not help a busy processor.
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, latest) == 0 || latest[0].gpuFrameTime < .5) return;
            times[filled++] = (float)latest[0].gpuFrameTime;
            if (filled < Window) return;
            filled = 0;
            System.Array.Sort(times);
            // One busy moment is not a heavy view, so the reading settles over a few seconds.
            load = load <= 0 ? times[Window / 2] : Mathf.Lerp(load, times[Window / 2], .25f);
            int limit = Application.targetFrameRate;
            float goal = 1000f / (limit > 0 ? Mathf.Min(limit, 60) : 60);
            if (load > goal * .97f)
            {
                calmSince = now;
                if (GameSettingsManager.WantedScale - drop - Step >= Lowest - .001f) Set(drop + Step);
            }
            else if (load > goal * .82f) calmSince = now;
            else if (drop > 0 && now - calmSince > 5)
            {
                calmSince = now;
                Set(drop - Step);
            }
        }

        float Target => Mathf.Max(Mathf.Min(Lowest, GameSettingsManager.WantedScale), GameSettingsManager.WantedScale - drop);

        void Set(float value)
        {
            if (GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset urp) return;
            drop = Mathf.Max(0, value);
            load = 0;
            urp.renderScale = Target;
            trustAfter = Time.unscaledTime + .15f;
        }
    }
}
