using UnityEngine;

namespace TheLightHouse
{
    public sealed class PlayerDebugPanel : MonoBehaviour
    {
        FirstPersonController player;
        float loudness;
        bool visible;
        AuthClient auth;
        NetworkClient network;
        TelemetryReporter telemetry;
        public bool IsVisible => visible;
        public void Initialize(FirstPersonController value) => player = value;
        void Awake() => useGUILayout = false;
        public void Toggle()
        {
            visible = !visible;
            useGUILayout = visible;
            if (!visible || !Debug.isDebugBuild) return;
            auth = FindAnyObjectByType<AuthClient>();
            network = FindAnyObjectByType<NetworkClient>();
            telemetry = FindAnyObjectByType<TelemetryReporter>();
        }
        void OnEnable() => GameEvents.NoiseEmitted += Noise;
        void OnDisable() => GameEvents.NoiseEmitted -= Noise;
        void Noise(NoiseEmittedEvent e) { if (e.Source == gameObject) loudness = e.Loudness; }
        void OnGUI()
        {
            if (!visible || !player) return;
            var area = player.Settings.debugPanelRect;
            if (Debug.isDebugBuild) area.height += 96f;
            GUILayout.BeginArea(area, GUI.skin.box);
            GUILayout.Label($"Speed: {player.Speed:0.00} m/s\nGrounded: {player.Grounded}\nStamina: {player.Stamina.Normalized:P0}\nLast noise: {loudness:0.0} m\nSurface: {player.Surface.SurfaceName}");
            if (Debug.isDebugBuild)
            {
                string account = auth && auth.AccountVerified ? "Verified account" : "Local profile";
                string socket = network && network.IsConnected ? $"Socket #{NetworkRuntimeState.ConnectionNumber}" : "Socket closed";
                string storm = NetworkRuntimeState.ServerInfluenceEnabled ? "Remote variation" : "Authored weather";
                GUILayout.Label($"{account} · {NetworkRuntimeState.Status} · {socket}\n" +
                    $"{NetworkRuntimeState.LastMessageType} #{NetworkRuntimeState.LastSequence} · {NetworkRuntimeState.LatencyMilliseconds:F0} ms\n" +
                    $"{storm} · {NetworkRuntimeState.StormIntensity:F3} · applied #{NetworkRuntimeState.AppliedStormSequence}\n" +
                    $"Cloud r{NetworkRuntimeState.CloudRevision} · {NetworkRuntimeState.CloudStatus}");
                if (telemetry)
                    GUILayout.Label($"Telemetry queued {telemetry.QueuedEvents} · sent {telemetry.EventsSent} · dropped {telemetry.DroppedEvents}");
            }
            GUILayout.EndArea();
        }
    }
}
