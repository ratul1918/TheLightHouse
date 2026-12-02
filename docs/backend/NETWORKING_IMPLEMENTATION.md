# Networking implementation

UnityWebRequest handles account and save operations asynchronously. ClientWebSocket maintains a persistent bidirectional TCP connection and sends a Bearer header at upgrade. One bounded send path serializes application packets and heartbeat. Socket status and messages are applied on the Unity main thread. Reconnection uses exponential backoff, repeats the current act/checkpoint and uses a fresh per-socket sequence. Cancellation and token checks prevent earlier requests from publishing into a new authenticated account.

In the Editor or a development build, use the existing F3 movement diagnostics to show account verification, WebSocket state, a local connection number, message and storm sequences, measured heartbeat latency and cloud and telemetry status. The connection number identifies the current socket locally and carries no server credential.

In the approved authored storm, Unity maps STORM_STATE intensity into the existing ±12% rain/wind multiplier. Disconnect clears the network target and the authored environment resumes. Server pressure and story acknowledgments are diagnostics. Unity retains the campaign director and story gates, including the generator failure, Crane transformation and authorized dawn.

A local profile saves first. Cloud uses account and slot revisions, and an unacknowledged divergent local and remote pair reaches an explicit Continue choice. Interrupted uploads cannot overwrite a higher revision. An identical copy returned with 409 is treated as an acknowledged retry. Local recovery remains available during a server timeout or sign-out. Accepted telemetry is best effort and may be dropped on backpressure, failed database transactions or abrupt process termination.
