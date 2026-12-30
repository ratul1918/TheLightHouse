using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TheLightHouse
{
    /// <summary>Short controller pulses and a flinch of the view. Off with the reduced shake and motion options.</summary>
    internal sealed class PadResponse : MonoBehaviour
    {
        static PadResponse current;
        float until, flinchAt = float.NegativeInfinity;
        bool running;

        static bool Allowed
        {
            get
            {
                var options = GameSettingsManager.Instance?.CurrentOptions;
                return options == null || !options.motionSicknessReduction && !options.reducedCameraShake;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            if (current) return;
            current = new GameObject("Controller response").AddComponent<PadResponse>();
            DontDestroyOnLoad(current.gameObject);
        }

        internal static void Pulse(float low, float high, float seconds)
        {
            if (!current || !Allowed || Gamepad.current is not { } pad) return;
            pad.SetMotorSpeeds(low, high);
            current.running = true;
            current.until = Time.unscaledTime + seconds;
        }

        void OnEnable()
        {
            GameEvents.PlayerSpotted += Spotted;
            GameEvents.PlayerDeath += Died;
            GameEvents.Thunder += Rolled;
            GameEvents.LampStateChanged += Lamp;
            SceneManager.sceneLoaded += Changed;
        }

        void OnDisable()
        {
            GameEvents.PlayerSpotted -= Spotted;
            GameEvents.PlayerDeath -= Died;
            GameEvents.Thunder -= Rolled;
            GameEvents.LampStateChanged -= Lamp;
            SceneManager.sceneLoaded -= Changed;
            Stop();
        }

        void OnApplicationFocus(bool focus) { if (!focus) Stop(); }
        void Changed(Scene scene, LoadSceneMode mode) => Stop();
        void Spotted(PlayerSpottedEvent e)
        {
            if (Time.unscaledTime - flinchAt < 8) return;
            flinchAt = Time.unscaledTime;
            Pulse(.55f, .7f, .22f);
        }
        void Died() => Pulse(.8f, .35f, .6f);
        void Rolled() => Pulse(.22f, .04f, .45f);
        void Lamp(LampStateChangedEvent e) { if (e.Current == LampState.Extinguished) Pulse(.35f, .12f, .3f); }

        void Update()
        {
            if (running && (Time.unscaledTime >= until || Time.timeScale == 0)) Stop();
        }

        /// <summary>Added to the field of view for a moment after being seen.</summary>
        internal static float Flinch
        {
            get
            {
                if (!current || !Allowed) return 0;
                float t = (Time.unscaledTime - current.flinchAt) / .7f;
                return t is < 0 or >= 1 ? 0 : -3.2f * Mathf.Sin(Mathf.PI * Mathf.Sqrt(t)) * (1 - t);
            }
        }

        void Stop()
        {
            if (!running) return;
            running = false;
            Gamepad.current?.SetMotorSpeeds(0, 0);
        }
    }
}
