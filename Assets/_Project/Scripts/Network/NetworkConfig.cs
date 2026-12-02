using System;
using UnityEngine;

namespace TheLightHouse
{
    [CreateAssetMenu(menuName = "The LightHouse/Network Config", fileName = "NetworkConfig")]
    public sealed class NetworkConfig : ScriptableObject
    {
        [SerializeField] bool enabled = true;
        [SerializeField] bool offlineFallback = true;
        [SerializeField] string baseUrl = "http://localhost:8080";
        [SerializeField] string webSocketUrl = "ws://localhost:8080/ws";
        [SerializeField, Min(.1f)] float reconnectInitialSeconds = 1f;
        [SerializeField, Min(.1f)] float reconnectMaximumSeconds = 15f;
        [SerializeField, Min(1f)] float pingIntervalSeconds = 10f;

        public bool Enabled => enabled;
        public bool OfflineFallback => offlineFallback;
        public string BaseUrl => Endpoint("LIGHTHOUSE_API_URL", baseUrl, "http", "https").TrimEnd('/');
        public string WebSocketUrl => Endpoint("LIGHTHOUSE_WS_URL", webSocketUrl, "ws", "wss");
        public float ReconnectInitialSeconds => reconnectInitialSeconds;
        public float ReconnectMaximumSeconds => reconnectMaximumSeconds;
        public float PingIntervalSeconds => pingIntervalSeconds;

        static string Endpoint(string variable, string fallback, string scheme, string secureScheme)
        {
            string value = Environment.GetEnvironmentVariable(variable);
            if (!TryEndpoint(value, out var uri) && !TryEndpoint(fallback, out uri))
                throw new InvalidOperationException("Network configuration requires a secure endpoint or a loopback development endpoint.");
            return uri.AbsoluteUri;

            bool TryEndpoint(string input, out Uri address) => Uri.TryCreate(input, UriKind.Absolute, out address) &&
                string.IsNullOrEmpty(address.UserInfo) && (address.Scheme == secureScheme ||
                    address.Scheme == scheme && address.IsLoopback);
        }
    }
}
