# The LightHouse — Backend, Networking and Java Multithreading

December 3, 2026, Asia/Dhaka.

## Initial inventory and closure work

| Feature | Starting state | Change |
| --- | --- | --- |
| Spring Boot and PostgreSQL | Implemented. Six H2 tests and older load-test evidence existed. | Verified native PostgreSQL 16.15, Flyway migration and isolated Java 21 setup. Kept Spring Boot 3.4.5, JJWT 0.12.6 and Java target 21. |
| Registration and login | Implemented. Success through the current Unity title UI was unverified. | Added distinct duplicate feedback, BCrypt byte validation, authenticated account lookup and server-side logout. Persistent token revocation closes the matching WebSocket session. |
| Cloud checkpoints | Defective. Unity sent its local write counter as the server revision and could automatically choose by clock time. | Slot-scoped, serialized server revisions. Local persistence is independent. Conflicting branches require a choice at the title. Legacy slot 1 and mission payloads remain supported. |
| Run history and telemetry | Partial. Runs could be written but lacked a history query. A self-invoked telemetry method bypassed the transaction proxy. | Added authenticated history, a telemetry intake endpoint and a separate transactional worker. Socket events can carry the verified run context. |
| Java threading | Partial. Shared clock and virtual senders existed. Explicit overlapping application-worker tests and clean drain were missing. | Bounded session admission, two configurable workers, transactional batches, observable accepted/persisted/rejected/failed counters and deterministic overlap/drain tests. |
| WebSocket and adaptation | Partial. Legacy query authentication, invalid session cleanup, client send serialization and reconnect resynchronization needed work. | Added Bearer headers, revocation and expiry handling, bounded serialized client sends, heartbeat and reconnect context. Scope of influence is the authored Act 3 rain/wind layer. |
| Operations and trust boundary | Defective. Default service secrets existed and a username was associated with administrator authority. | Required environment-provided signing key, removed username-derived authority, restricted local listeners, constrained request bodies, and disabled admin access unless explicitly configured. |

## Implementation and data model

Spring MVC exposes account, versioned checkpoints, history and intake. Spring Security resolves the account from the JWT subject. JPA repositories scope save and run access; Spring transactions persist the checkpoint and telemetry changes. Flyway V1–V3 still create the existing game tables. V4 migrates existing saves into slot 1 and adds a unique account/slot pair. V5 persists revocation IDs and expiry. GameSaveData keeps local write counters separate from server revisions and records the last acknowledged local write. SaveSystem continues to own committed flags, inventory, equipment-related state, doors, devices, weather gates and local backup recovery.

Cloud conflict handling compares the acknowledged base revision and received payload. A clean local copy can accept a newer cloud copy. A local-only advance can upload against the same known cloud base. If both branches differ, Continue presents local and cloud metadata with explicit choices. A lost response may produce a 409 on the retry. An identical server copy acknowledges that upload. Invalid or stale data cannot overwrite a higher version. [API reference](docs/backend/API_REFERENCE.md) · [Architecture](docs/backend/BACKEND_ARCHITECTURE.md)

## Execution and concurrency

The world clock is one named platform thread. The connection registry tracks active sockets and limits admission. Virtual senders isolate socket I/O. Each client has bounded ingress and egress queues. The telemetry writer uses two named platform threads and bounded admission. Each batch crosses a Spring transaction boundary. HTTP 202 acknowledges queue admission. The persisted counter advances after the transaction commits. On SIGTERM, the server gives workers a bounded drain window.

The latch test forced both worker loops inside the write boundary together, observed both named threads and a full queue, rejected one additional event, and drained all three accepted events. The separate integration test used two authenticated sockets and real database writes. It also checked duplicate socket sequence handling, invalid message rejection, logout isolation, and persistence for both accounts. [Concurrency details](docs/backend/MULTITHREADING_IMPLEMENTATION.md)

## Environment and academic mapping

The authenticated WebSocket is bidirectional TCP networking. Unity gates weather suggestions with the active authored Act 3 storm. The existing multiplier applies within ±12%, and local weather resumes when the socket is lost. Server pressure stays diagnostic. Movement, AI, devices, story events, supernatural activation, beacon, dawn and ending are locally authoritative. [Networking details](docs/backend/NETWORKING_IMPLEMENTATION.md) · [Academic mapping](docs/backend/ACADEMIC_CONCEPT_MAPPING.md)

## Reproduction and changes

The verified host has eight CPU cores and 8 GiB RAM. Maven 3.9.12, Eclipse Temurin 21.0.13.1, PostgreSQL 16.15 and Unity 6000.6.6f1 were used. The Docker socket was unavailable, so the database ran in an isolated native cluster on port 55439 and the Spring Boot app on port 18089. [Runbook](docs/backend/ACADEMIC_DEMO_RUNBOOK.md)

Changes are in server auth, saves, runs, telemetry, WebSocket, configuration, Flyway and tests. Unity changes are in the network clients, SaveSystem, ActFlowController, title account and Load Game interfaces, and the debug HUD. The tracked Unity scene and canonical story assets were not edited in this phase. The final UI and cinematic changes already present in this working tree remain separate from the backend scope.

## Acceptance checklist

- [x] Spring Boot started on Java 21 against PostgreSQL 16.15. Flyway validated all five migrations.
- [x] A real service restart preserved a slot-3 checkpoint and revision, the owned run, committed telemetry and logout revocation. [PostgreSQL restart trace](docs/reference-previews/backend-production/postgres-restart.txt)
- [x] Unity's Account menu registered, signed out, signed in, verified the authenticated account and opened a real WebSocket. The server suite confirmed protected routes, account isolation, malformed requests and token revocation.
- [x] Unity's New Game reached the authored A1-B02 dock checkpoint and uploaded its save and actual gameplay context. PostgreSQL showed slot 1, Act 1, A1-B02 with its committed flag, one run and eight telemetry rows linked to that run.
- [x] Cloud-only Continue restored the checkpoint, story flags, inventory and server revision. Both conflict choices passed in Play Mode. Use cloud restored the remote field value. Keep local restored the local value and synchronized against the current server revision. [Unity save and conflict trace](docs/reference-previews/backend-production/unity-cloud-conflict.txt)
- [x] An authenticated Act 3 WebSocket consumed actual Spring storm sequence 59. The server sent intensity 0.277412 and Unity observed 0.2774. The resulting weather multiplier was 0.9749. A separate run stopped Spring Boot during a dynamo hold through the real Input System. The dynamo kept turning, authored weather returned, movement was available afterward, and the local checkpoint remained writable. Restart restored the authenticated socket and bounded weather. [Matched server and Unity trace](docs/reference-previews/backend-production/unity-online-and-reconnect.txt) · [Dynamo outage trace](docs/reference-previews/backend-production/unity-dynamo-outage.txt)
- [x] Two named telemetry workers entered the write boundary concurrently. The bounded queue rejected excess work and drained accepted events. PostgreSQL verified real asynchronous commits, run linkage, duplicate positive sequence handling and owner isolation. [Maven and worker trace](docs/reference-previews/backend-production/maven-and-concurrency.txt)
- [x] Ten independently authenticated WebSockets were open at a synchronized barrier. The probe observed ten bounded storm frames, ten independent slot-2 writes, ten runs and ten correctly linked telemetry rows. All clients closed and logged out. [Protocol probe evidence](docs/reference-previews/backend-production/multi-client-postgres.txt)
- [x] Ten Maven tests passed on H2 and the same ten passed on PostgreSQL 16.15. Five suites covered REST auth, conflict behavior, WebSocket exchange, world bounds and concurrency.
- [x] Unity passed nine release validation checks, including 34/34 canonical beats, 29 objectives, six transitions, 51 movement and AI assertions and 25 interior navigation routes. Separate Play Mode checks passed 44 atmosphere assertions, 72 Crane assertions, 13 live mini-game and related scenarios, and 69 UI pointer assertions. The mini-game run included offline cranking, Act 4 investigation and credits. [Unity regression trace](docs/reference-previews/backend-production/unity-regressions.txt)
- [x] Delivered the [API reference](docs/backend/API_REFERENCE.md), [architecture](docs/backend/BACKEND_ARCHITECTURE.md), [multithreading](docs/backend/MULTITHREADING_IMPLEMENTATION.md), [networking](docs/backend/NETWORKING_IMPLEMENTATION.md), [academic concept mapping](docs/backend/ACADEMIC_CONCEPT_MAPPING.md) and [demo runbook](docs/backend/ACADEMIC_DEMO_RUNBOOK.md). Updated the [master handoff](LIGHTHOUSE_MASTER_HANDOFF.md).
- [ ] Repeat the network interruption during Act 4 investigation in a continuous player-driven run. The live interruption test covered the Act 3 dynamo. The separate offline Play Mode fixture completed the Act 4 investigation.
- [ ] Verify production TLS, slow-sender saturation, multi-instance revocation propagation and sustained load on a deployment host. The current results cover loopback and an isolated database on one host.

## Unity screenshots

| Actual capture | Evidence |
| --- | --- |
| Account registration and connected title | [Registration](docs/reference-previews/backend-production/account-registered.jpg) · [Signed in](docs/reference-previews/backend-production/account-connected.jpg) |
| Cloud checkpoint flow | [Committed dock checkpoint](docs/reference-previews/backend-production/online-checkpoint.jpg) · [Cloud-only Continue](docs/reference-previews/backend-production/cloud-only-continue.jpg) · [Conflict choices](docs/reference-previews/backend-production/cloud-conflict.jpg) |
| Authenticated storm and sign-out | [Act 3 live camera](docs/reference-previews/backend-production/live-storm.jpg) · [Account signed out](docs/reference-previews/backend-production/account-signed-out.jpg) |

Screenshots came from the actual Unity Play Mode camera and canvas. The trace pairs the applied storm frame with its server sequence and intensity. Cloud conflict verification exercised the normal button handlers. The separate pointer suite exercised the existing Unity input path. F3 in a development session shows the socket connection number, applied sequence, heartbeat latency, authored fallback, cloud revision and telemetry counts without credentials.

## Security and remaining limitations

Protected operations derive the account from the JWT subject. Account-local revisions and run IDs are validated server-side. Checkpoint bodies, WebSocket frames, session admission and telemetry queues are bounded. A configured operations credential gates admin stats. The production profile exposes health, and requires environment-provided database and signing configuration. The legacy bot query credential still requires query redaction at the reverse proxy. Deploy behind HTTPS/WSS. Revocations persisted across a restart. The live revocation cache is local to each replica, so multi-replica deployment requires propagation. Duplicate protection is scoped to sequenced frames on the current connection. Telemetry is best effort and in-flight work can be lost on an abrupt kill. Current run context is restored after WebSocket reconnect within the same Unity process.

The Docker socket was unavailable, so live verification used native PostgreSQL 16.15. The Compose files and benchmark shell syntax were reviewed. A production Compose launch was outside the verified environment. The disposable batch Unity editor also emitted an engine QuickSearch startup exception. The Play Mode fixtures continued and exited successfully. Windows and macOS standalone packaging and dedicated 60 FPS work remain in the final production phase. The local worktree contains previous production edits. It was left uncommitted and no branch was pushed or merged.

## Files and reproduction

Server changes include the account/API controllers, security configuration and token service, slot save service and entities, run history, telemetry intake and writer, WebSocket handler and session registry, Flyway V4/V5, application configuration, and the integration tests. Unity changes include network clients and state, cloud and local save orchestration, title and Load Game actions, campaign transition authority, development diagnostics and the disposable Play Mode fixture. Setup and evidence live in `.env.example`, Compose, the README, `docs/backend/` and `docs/reference-previews/backend-production/`. The phase made no canonical story or tracked Unity scene edits.

From the repository root, follow the [local startup and QA commands](docs/backend/ACADEMIC_DEMO_RUNBOOK.md). Run `mvn -f server/pom.xml test` with Java 21 for the H2 suite, then repeat with the documented PostgreSQL datasource overrides. Launch Unity's `TheLightHouse.Editor.BackendCampaignValidation.Run` in an isolated Backend QA profile. Set `LIGHTHOUSE_BACKEND_CONFLICT=1` to run both explicit choices and `LIGHTHOUSE_BACKEND_RESTART=1` to use the stop and restart markers. Use the established bot tooling for additional measured runs. Review the scoped diff with `git diff -- server Assets/_Project/Scripts/Network Assets/_Project/Scripts/Core/SaveSystem.cs Assets/_Project/Scripts/Core/ActFlowController.cs` and `git status --short` for new files.
