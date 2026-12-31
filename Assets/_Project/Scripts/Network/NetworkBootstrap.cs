using UnityEngine;

namespace TheLightHouse
{
    public static class NetworkBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Start()
        {
            var config = Resources.Load<NetworkConfig>("NetworkConfig");
            if (!config || !config.Enabled || (!Application.isEditor && !Debug.isDebugBuild &&
                (!config.BaseUrl.StartsWith("https://", System.StringComparison.Ordinal) ||
                 !config.WebSocketUrl.StartsWith("wss://", System.StringComparison.Ordinal))))
            {
                NetworkRuntimeState.SetStatus("Offline", false);
                return;
            }

            var root = new GameObject("Network Runtime");
            Object.DontDestroyOnLoad(root);
            var dispatcher = root.AddComponent<MainThreadDispatcher>();
            var auth = root.AddComponent<AuthClient>();
            var cloud = root.AddComponent<CloudSaveClient>();
            cloud.Configure(config, auth);
            root.AddComponent<RunTracker>();
            root.AddComponent<ServerEventBridge>();
            root.AddComponent<TelemetryReporter>();
            root.AddComponent<ServerDirectorApplier>();
            var client = root.AddComponent<NetworkClient>();
            client.Configure(config, dispatcher);
            root.AddComponent<CoastClient>();
            root.AddComponent<WatchRadio>();
            root.AddComponent<RaceBoard>();
            auth.TokenAccepted += client.Connect;
            NetworkRuntimeState.SetStatus("Logging in", false);
            auth.Authenticate(config, token =>
            {
                if (string.IsNullOrEmpty(token) && string.IsNullOrEmpty(auth.Token))
                    client.UseOfflineFallback("No active sign-in");
            });
        }
    }
}
