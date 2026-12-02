# Architecture overview

The project has two runtime halves:

- **Unity client:** C# scripts under
  [`Assets/_Project/Scripts`](../Assets/_Project/Scripts) own movement, story,
  lamp, storm, Drowned, saves, and the optional network side channel.
- **Spring server:** Java 21 code under
  [`server/src/main/java`](../server/src/main/java) owns authentication,
  cloud saves, runs, WebSocket world state, metrics, and asynchronous telemetry.

The server starts with Spring Boot and Flyway. PostgreSQL is supplied by
[`docker-compose.yml`](../docker-compose.yml), using port 5433 by default.
Unity starts [`NetworkBootstrap.cs`](../Assets/_Project/Scripts/Network/NetworkBootstrap.cs)
before the first scene when a `NetworkConfig` asset is enabled.

## End-to-end message path

1. `AuthClient` registers/logs in through `/auth/register` or `/auth/login`.
2. `NetworkClient` connects to `/ws?token=<JWT>`.
3. `GameWebSocketHandler` validates the token and registers a `GameSession`.
4. `WorldClock` calls `SessionRegistry.tickAll()` once per second.
5. `GameSession` drains its inbound queue, enqueues accepted telemetry, and lets
   its `WorldDirector` update storm pressure and scheduled messages.
6. The session's virtual sender writes `{type, seq, payload}` envelopes to the
   socket. `NetworkClient` receives them and queues handling on
   `MainThreadDispatcher`.
7. `ServerDirectorApplier` applies server storm/pressure/radio messages to
   `StormController`, `DrownedManager`, `StalkerAI`, and `Radio`.
8. If the socket is unavailable or silent, `NetworkClient` and
   `ServerDirectorApplier` return control to the local Unity systems. Local
   `StormController`, `DrownedManager`, story state, and saves continue.

`ServerEventBridge` sends selected local events to the server. `CloudSaveClient`
handles `/save` and `/runs`; `SaveSystem` writes its local JSON snapshot before
attempting a cloud PUT. There is currently no Unity `TelemetryReporter`; server
telemetry is derived from WebSocket messages.
## Campaign transition persistence

Once a required act exit commits and its destination is available in the build, the local resume target becomes
the destination's authored Start checkpoint. A save or checkpoint callback from the departing scene may not
replace that destination while dialogue drains and the next scene loads. This guarantees a valid act-entry
target. Continue and Retry both restore the committed mission checkpoint.

## Mission checkpoint ownership

SaveSystem commits a versioned mission snapshot on act entry and at stable story boundaries.
Continue and campaign Retry both reload the committed state into a fresh scene, then restore story
progress and owner-specific state before gameplay starts. Stable checkpoint positions come from
the authored player spawn or the entry hall's verified standing space. Live movement, reading
overlays, AI paths, stamina and incidental timers reset as part of the reconstruction.

The snapshot stores objective text, inventory, journal pages, door state, persistent pickup state,
lamp fuel and charge, and generator condition. Committed beat IDs reconstruct the cellar clue
sequence, Crane's protective state, finale phase, and campaign completion. StoryDirector seeds its
ordered progress silently. GameStateMachine publishes the reconstructed presentation state once.

| Act | Stable anchors |
| --- | --- |
| 1 | Ferry intro, dock after the warning, station entry, and pre-ignition after Marta's call. The latter two use the cottage entry hall. |
| 2 | Lantern room entry, before investigating the cellar, and after the shanty before inspecting the final print. The last checkpoint preserves the clue while Crane is still inactive. |
| 3 | Lantern room entry before generator failure, then the same landing after failure before the first crank. |
| 4 | Investigation entry, recorder discovery, and the family photograph reveal. Each uses the lantern landing and restores unlocked routes and clues. |
| 5 | Before the courtyard, at the start of the 75-second hold, after Crane's intervention, at dawn before the shoreline farewell, and after the epilogue. Each uses the authored lantern landing. |

Manual saves and settings writes retain the committed snapshot. Saves carry it through the
existing cloud flags payload. Legacy saves resume at their act entry with collected campaign
items and journal pages available. Legacy completed campaigns reopen at the ending.
