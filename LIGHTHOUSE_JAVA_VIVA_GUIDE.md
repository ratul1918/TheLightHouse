# The Lighthouse · Java viva guide

Use the [acceptance report](LIGHTHOUSE_BACKEND_FINAL_ACCEPTANCE_REPORT.md) for the measurements and demonstration sequence. The links below lead to the implementation.

## A short opening answer

“Unity runs the campaign and decides whether Daniel has solved a puzzle. My Java 21 Spring Boot service authenticates the player, stores their profile and checkpoints in PostgreSQL and exchanges live messages with Unity. HTTP handles individual requests. A WebSocket carries ongoing events. The server uses a scheduled storm simulation, virtual threads for socket output and two workers for database batches. I can switch off the service during Power Rush, finish cranking, save locally and show the checkpoint upload when the service returns.”

## Questions an examiner can ask

### Where does Spring Boot enter the project?

[LighthouseServerApplication](server/src/main/java/com/thelighthouse/server/LighthouseServerApplication.java) starts the application. Spring creates managed objects called beans. Constructor injection supplies collaborators, for example the player repository, password encoder and JWT service in [AuthController](server/src/main/java/com/thelighthouse/server/auth/AuthController.java). The controller translates HTTP requests. The service layer handles business rules. A repository reads and writes database entities.

### What Java concepts are visible in the source?

- A **record** such as [SaveRequest](server/src/main/java/com/thelighthouse/server/save/SaveRequest.java) describes a request with named fields and validation annotations. A **class** such as [Save](server/src/main/java/com/thelighthouse/server/save/Save.java) represents an entity whose state changes.
- [RunRepository](server/src/main/java/com/thelighthouse/server/run/RunRepository.java) is an interface. Spring Data supplies its implementation from method names and annotations. Optional represents a lookup with no match.
- [GameWebSocketHandler](server/src/main/java/com/thelighthouse/server/ws/GameWebSocketHandler.java) extends TextWebSocketHandler and overrides connection and message callbacks. This is inheritance and polymorphism.
- A generic queue restricts which objects can be submitted. A lambda supplies work to an executor. A finally block releases resources even when an exception interrupts the normal path.

### What happens when I register and sign in?

[MainMenu](Assets/_Project/Scripts/UI/MainMenu.cs) validates the fields. [AuthClient](Assets/_Project/Scripts/Network/AuthClient.cs) sends JSON. The server checks the input again. BCrypt generates a salted password hash. Login uses matches to check a candidate against the stored hash. The hash cannot be used to display the original password. Show the aggregate database check, never a real hash or token.

[JwtService](server/src/main/java/com/thelighthouse/server/security/JwtService.java) signs a token with a subject, ID and expiry. Signing detects changes. The claims are readable, so the project needs HTTPS and WSS away from loopback. Logout revokes the ID and closes the matching sockets. An old token returning 401 after restart demonstrates persistence of revocation. If the server is unreachable at logout, local logout still works but server revocation cannot be guaranteed.

### Why do I need both REST and sockets?

A checkpoint PUT has a natural response containing a revision. A persistent WebSocket lets the server send storm updates without waiting for Unity to poll. The HTTP upgrade returns 101. [NetworkClient](Assets/_Project/Scripts/Network/NetworkClient.cs) supplies a Bearer header, maintains heartbeat and reconnects. JSON envelopes contain type, seq and payload. Positive sequence numbers identify ordering within a connection. A reconnect establishes a new sequence and sends session context again.

### How is this different from multiplayer?

The server knows about multiple authenticated clients. A session has its own director state. The game remains a first-person campaign. [ServerDirectorApplier](Assets/_Project/Scripts/Network/ServerDirectorApplier.cs) limits the effect to an authored storm. The client owns its enemies, inventory, puzzle outcomes and story. A server outage therefore leaves gameplay available.

### Where is meaningful multithreading?

1. Tomcat workers handle simultaneous HTTP requests. Database transactions serialize conflicting changes to the same resource.
2. [WorldClock](server/src/main/java/com/thelighthouse/server/ws/WorldClock.java) schedules the director with a one-second fixed delay. Each invocation starts after the previous invocation finishes and the delay elapses. It is not a precise 1 Hz simulation under load.
3. [SessionRegistry](server/src/main/java/com/thelighthouse/server/ws/SessionRegistry.java) uses a concurrent map, a semaphore and a virtual sender per session. A blocked send can wait without occupying a dedicated platform thread for the whole connection. One sender per socket preserves send order.
4. [TelemetryService](server/src/main/java/com/thelighthouse/server/telemetry/TelemetryService.java) has a fixed pool of platform threads. They take queued submissions, drain nearby events into batches and call [TelemetryWriter](server/src/main/java/com/thelighthouse/server/telemetry/TelemetryWriter.java). Spring starts a transaction around that separate bean. One worker can wait for PostgreSQL while the other works on another batch.

Show the [worker log](docs/reference-previews/backend-final/workers.txt). Find two different telemetry thread names with active=2 and overlapping start and commit times. Two names alone would show thread creation. Overlap establishes concurrent work. The trace cannot show that two CPU cores executed instructions at exactly the same instant.

### Why use a bounded queue?

The producer offers an event instead of waiting indefinitely for database I/O. A bounded queue caps the backlog. If full, REST returns 503 or the socket receipt says queue_full. HTTP 202 or queued means admitted to memory. A later database failure or a forced process kill can still lose that event. The cloud checkpoint has a separate acknowledgement path. A telemetry receipt never grants a second reward.

### Explain one race condition you corrected

Two end requests could read an open run before either updated it. [RunService.end](server/src/main/java/com/thelighthouse/server/run/RunService.java) now locks the owned row inside a transaction. The first request commits the outcome. The second sees the end timestamp and receives 409. Another player sees 404. The [integration test](server/src/test/java/com/thelighthouse/server/BackendFinalizationIntegrationTest.java) aligns requests with a CyclicBarrier. That barrier belongs to the test. The actual server work uses its normal HTTP and database threads.

### How do you recover from a disconnected save?

[SaveSystem](Assets/_Project/Scripts/Core/SaveSystem.cs) writes the local file first. A local version counts writes. The server version identifies the database revision on which an upload is based. If the server committed but the client missed the response, retrying against the old version returns a conflict. The client compares the returned values. Identical content can be acknowledged. Divergent copies require a choice. Sign out and sign back in before demonstrating Continue.

A database transaction keeps a change atomic. A unique key prevents duplicate player and slot pairs. The player row lock also covers concurrent creation when there is no save row to lock yet. A local filename derived from an account ID separates menu slots. The files remain readable on disk. The server checks the authenticated account independently.

### How do I show that the Unity interface is responsive?

The [delay trace](docs/reference-previews/backend-final/delay.txt) includes the frame numbers before and after an intentionally delayed database write. Unity continued processing frames. UnityWebRequest yields while it waits. The socket uses asynchronous I/O and [MainThreadDispatcher](Assets/_Project/Scripts/Network/MainThreadDispatcher.cs) drains queued callbacks within a frame budget. A coroutine by itself does not start a Java thread.

### Which results should I avoid overstating?

Use the latest measured numbers in the report. Separate the bot traffic from player activity, the H2 integration tests from the PostgreSQL run and Editor measurements from a desktop release. Explain why a slow individual frame matters even when the average is near 60 FPS.
