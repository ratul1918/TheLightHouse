using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace TheLightHouse
{
    public sealed class NetworkClient : MonoBehaviour
    {
        [Serializable] sealed class DirectorPayload
        {
            public float intensity, thunderIn, multiplier, hearing, search, seconds;
            public int left;
            public string id, text, eventId, status;
            public long sentAt;
        }
        [Serializable] sealed class SocketEnvelope{public string type;public long seq;public DirectorPayload payload;}
        MainThreadDispatcher dispatcher;CancellationTokenSource lifetime;ClientWebSocket socket;bool loggedOffline,offlineFallback;string webSocketUrl;float reconnectInitialSeconds,reconnectMaximumSeconds,pingIntervalSeconds;
        public void Configure(NetworkConfig value,MainThreadDispatcher mainThread){dispatcher=mainThread;offlineFallback=value.OfflineFallback;webSocketUrl=value.WebSocketUrl;reconnectInitialSeconds=value.ReconnectInitialSeconds;reconnectMaximumSeconds=value.ReconnectMaximumSeconds;pingIntervalSeconds=value.PingIntervalSeconds;lifetime=new CancellationTokenSource();}
        public bool IsConnected=>socket!=null&&socket.State==WebSocketState.Open;
        bool connectionStarted;
        readonly SemaphoreSlim sendGate = new(1);
        int queuedSends;
        long nextSequence;
        [Serializable] sealed class CompetitionEnvelope{public CoastClient.Room payload;}
        long receivedSequence;
        const int MaxQueuedSends = 64;
        const int MaxMessageBytes = 16384;
        volatile string connectionToken;
        public void Connect(string token)
        {
            if (token == connectionToken) return;
            connectionToken = token;
            if (string.IsNullOrEmpty(token))
            {
                socket?.Abort();
                NetworkRuntimeState.SetCloudStatus("Local", 0);
                UseOfflineFallback("Signed out");
                return;
            }
            if (connectionStarted)
            {
                socket?.Abort();
                return;
            }
            connectionStarted = true;
            _ = ConnectLoop(lifetime.Token);
        }
        public bool Send(string type, string payloadJson)
        {
            var active = socket;
            if (active == null || active.State != WebSocketState.Open) return false;
            if (Interlocked.Increment(ref queuedSends) > MaxQueuedSends)
            {
                Interlocked.Decrement(ref queuedSends);
                return false;
            }
            _ = SendMessage(type, payloadJson, active, lifetime.Token);
            return true;
        }

        async Task SendMessage(string type, string payloadJson, ClientWebSocket active, CancellationToken cancellation)
        {
            try
            {
                await sendGate.WaitAsync(cancellation);
                try
                {
                    if (active != socket || active.State != WebSocketState.Open) return;
                    string message = "{\"type\":\"" + type + "\",\"seq\":" + (++nextSequence) +
                        ",\"payload\":" + (string.IsNullOrEmpty(payloadJson) ? "{}" : payloadJson) + "}";
                    byte[] bytes = Encoding.UTF8.GetBytes(message);
                    await active.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, cancellation);
                }
                finally { sendGate.Release(); }
            }
            catch (Exception error) when (error is OperationCanceledException or WebSocketException or InvalidOperationException)
            {
                if (active == socket && !cancellation.IsCancellationRequested) active.Abort();
            }
            finally { Interlocked.Decrement(ref queuedSends); }
        }
        public void UseOfflineFallback(string reason)
        {
            string token = connectionToken;
            dispatcher.Enqueue(()=>{if (token != connectionToken) return; NetworkRuntimeState.SetStatus("Offline",false);if(offlineFallback&&!loggedOffline){loggedOffline=true;Debug.LogWarning("Network unavailable ("+reason+"). Continuing with offline gameplay.");}});
        }
        async Task ConnectLoop(CancellationToken cancellation)
        {
            float delay = reconnectInitialSeconds;
            while (!cancellation.IsCancellationRequested)
            {
                string token = connectionToken;
                if (string.IsNullOrEmpty(token))
                {
                    try { await Task.Delay(TimeSpan.FromSeconds(reconnectInitialSeconds), cancellation); }
                    catch (OperationCanceledException) { break; }
                    continue;
                }

                try
                {
                    PublishStatus(token, "Connecting", false);
                    socket = new ClientWebSocket();
                    var active = socket;
                    if (token != connectionToken) continue;
                    var uri = new Uri(webSocketUrl);
                    active.Options.SetRequestHeader("Authorization", "Bearer " + token);
                    using (var connectTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation))
                    {
                        connectTimeout.CancelAfter(TimeSpan.FromSeconds(8));
                        await active.ConnectAsync(uri, connectTimeout.Token);
                    }
                    if (token != connectionToken) continue;
                    nextSequence = 0;
                    dispatcher.Enqueue(() => receivedSequence = 0);
                    loggedOffline = false;
                    PublishStatus(token, "Online", true);
                    delay = reconnectInitialSeconds;
                    using var connected = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
                    Task ping = PingLoop(active, connected.Token);
                    try { await ReceiveLoop(active, token, connected.Token); }
                    finally
                    {
                        connected.Cancel();
                        try { await ping; } catch (OperationCanceledException) { }
                    }
                    if (token == connectionToken) UseOfflineFallback("socket closed");
                }
                catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { break; }
                catch (Exception error) { if (token == connectionToken) UseOfflineFallback(error.GetType().Name); }
                finally
                {
                    socket?.Dispose();
                    socket = null;
                }
                try { await Task.Delay(TimeSpan.FromSeconds(delay), cancellation); }
                catch (OperationCanceledException) { break; }
                delay = Math.Min(delay * 2f,reconnectMaximumSeconds);
            }
        }

        void PublishStatus(string token, string status, bool online)
        {
            dispatcher.Enqueue(() =>
            {
                if (token == connectionToken) NetworkRuntimeState.SetStatus(status, online);
            });
        }

        async Task ReceiveLoop(ClientWebSocket active, string token, CancellationToken cancellation)
        {
            byte[] buffer = new byte[4096];
            using var stream = new MemoryStream();
            while (active.State == WebSocketState.Open && !cancellation.IsCancellationRequested)
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
                timeout.CancelAfter(TimeSpan.FromSeconds(Math.Max(20, 3 * pingIntervalSeconds)));
                WebSocketReceiveResult result = await active.ReceiveAsync(new ArraySegment<byte>(buffer), timeout.Token);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    if (result.CloseStatus == WebSocketCloseStatus.PolicyViolation ||
                        result.CloseStatus == WebSocketCloseStatus.InvalidPayloadData || (int?)result.CloseStatus == 1003)
                        dispatcher.Enqueue(() => FindAnyObjectByType<AuthClient>()?.Invalidate(token));
                    break;
                }
                if (result.MessageType != WebSocketMessageType.Text || stream.Length + result.Count > MaxMessageBytes)
                    throw new WebSocketException("Invalid message size/type");
                stream.Write(buffer, 0, result.Count);
                if (!result.EndOfMessage) continue;
                string message = Encoding.UTF8.GetString(stream.ToArray());
                stream.SetLength(0);
                dispatcher.Enqueue(() =>
                {
                    if (token == connectionToken) HandleMessage(message);
                });
            }
        }
        async Task PingLoop(ClientWebSocket active, CancellationToken cancellation)
        {
            while (active.State == WebSocketState.Open && !cancellation.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromSeconds(pingIntervalSeconds), cancellation);
                if (active == socket)
                    Send("PING", "{\"sentAt\":" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}");
            }
        }

        void HandleMessage(string json)
        {
            try
            {
                var envelope = JsonUtility.FromJson<SocketEnvelope>(json);
                if (envelope == null || envelope.seq <= receivedSequence || string.IsNullOrEmpty(envelope.type)) return;
                receivedSequence = envelope.seq;
                if(envelope.type.StartsWith("CHALLENGE_",StringComparison.Ordinal)){
                    var snapshot=JsonUtility.FromJson<CompetitionEnvelope>(json).payload;
                    CoastClient.Current?.Competition(envelope.type,snapshot);
                    return;
                }
                string payload = envelope.payload == null ? "{}" : JsonUtility.ToJson(envelope.payload);
                NetworkRuntimeState.RaiseDirectorMessage(envelope.type, payload, envelope.seq);
                if (envelope.type == "STORM_STATE" && envelope.payload != null)
                    NetworkRuntimeState.SetStorm(Mathf.Clamp01(envelope.payload.intensity), envelope.seq);
                if (envelope.type == "PONG")
                {
                    long sentAt = envelope.payload?.sentAt ?? 0;
                    if (sentAt > 0) NetworkRuntimeState.SetLatency(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - sentAt);
                }
            }
            catch (ArgumentException) { }
        }

        void OnDestroy()
        {
            if (lifetime == null) return;
            lifetime.Cancel();
            socket?.Abort();
            lifetime.Dispose();
        }
    }
}
