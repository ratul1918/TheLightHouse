# The Lighthouse · Backend acceptance and device performance

## Connected backend verification · 18 December 2026

The macOS demo database was backed up before Flyway upgraded it from version 7 through 11. After a managed stop and restart the local health endpoint returned UP. Use `./scripts/keeper-demo.sh start` and `./scripts/keeper-demo.sh stop`. Keep the existing demo credentials private. The foreground command remains supported.

The Java 21 Maven suite passed 22 tests including charge integration, concurrent daily reads and settlement after room expiry. Separate PostgreSQL 16 databases on loopback held the test accounts. The scripts below create data and should only target disposable services.

- [Campaign and competition checks](docs/reference-previews/backend-connected/contract.txt) use `python3 tools/connected/check.py PORT`. The harness explicitly requests Unity's 2.2 campaign edition, submits 34 beat IDs, checks 30 mandatory beats and waits for each minimum interval. Two authenticated accounts complete eight challenge types and a daily room on edition 3.0. [Database totals](docs/reference-previews/backend-connected/database.txt) include the load test cancellations.
- [Restart checks](docs/reference-previews/backend-connected/recovery.txt) use Node 22 with the ws package and `node tools/connected/recovery.cjs PORT --restart`. Restart the isolated JVM at the prompt using the same database and signing secret. Two simultaneous checkpoint writes produced one success and one conflict. The test verifies three slots, profile, revoked token, one-use browser ticket, operator approval, incident handling, live vitals, radio retry, acknowledgement and membership removal. No credentials are written to the trace.
- [Concurrent clients](docs/reference-previews/backend-connected/load.txt) use `node tools/connected/stress.cjs PORT JAVA_PID` with the same Node dependency. Each stage ran about seven seconds. At 50 connections all 700 pings returned, with 23.62 ms P95 round trip and 18.96 ms P95 across 149 HTTP writes. The highest stage P95 ping was 41.93 ms at 20 clients. [Worker traces](docs/reference-previews/backend-connected/workers.txt) show deadlines, progress, vitals, outbound storm events and a committed act result.

Timed scoring now includes the final sampled interval up to the deadline. Existing scores remain unchanged. Daily creation handles a conflicting insert. Expired rooms settle waiting attempts before deletion, and duplicate exits receive a closed receipt. Assistance uses the newest open eligible ranked campaign because the watch protocol lacks an explicit run ID. Concurrent campaigns on one account remain ambiguous.

This pass tested HTTP and WebSocket clients on one host. It does not qualify internet latency, a public deployment, Unity rendering, independent verification of player inputs or a sustained load target. The earlier Unity evidence follows.

17 December 2026 · Dhaka time · Unity Editor and local Spring Boot

**The live academic route works on this host.** Registration, customization, New Game, cloud-only Continue, both conflict choices, an Act 3 outage during Power Rush, local saving and reconnection were exercised. The 60 FPS target remains open. Use the [viva guide](LIGHTHOUSE_JAVA_VIVA_GUIDE.md) with the [Unity event trace](docs/reference-previews/backend-final/unity.txt), [HTTP access log](docs/reference-previews/backend-final/http.txt) and [database results](docs/reference-previews/backend-final/database.txt).

## What ran

The client was Unity 6000.6.6f1, C#, the new Input System, UnityWebRequest and ClientWebSocket on Apple Silicon Metal. The service used Java 21 Corretto, Maven, Spring Boot 3.4.5, Spring MVC and embedded Tomcat, Spring Security, BCrypt, JJWT, Spring WebSocket, Spring Data JPA, Hibernate, JDBC, Flyway, HikariCP, Micrometer and Actuator. See the [Maven manifest](server/pom.xml). The service ran on 127.0.0.1 port 18089 against a dedicated PostgreSQL 16 cluster on port 55473, using all seven project migrations. The isolated cluster kept the running user database and existing campaigns untouched. H2 was confined to the Maven test suite.

### Client and server

~~~mermaid
flowchart LR
    Menu[Unity title and outfit UI] --> Auth[AuthClient and KeeperProfileClient]
    Game[Campaign and seven stations] --> Local[SaveSystem and local slot files]
    Local --> Cloud[CloudSaveClient and RunTracker]
    Auth -->|HTTP JSON| MVC[Spring MVC]
    Cloud -->|Bearer HTTP| MVC
    Game --> Bridge[ServerEventBridge and TelemetryReporter]
    Bridge --> Socket[NetworkClient]
    Socket <-->|WebSocket JSON| Handler[GameWebSocketHandler]
    Socket --> Dispatch[MainThreadDispatcher]
    Dispatch --> Weather[ServerDirectorApplier]
    Weather -->|Act 3 only| Game
    Handler --> Registry[SessionRegistry and GameSession]
    Clock[WorldClock] --> Registry
    Registry --> Director[WorldDirector]
    Director --> Registry
    Registry --> Queue[TelemetryService]
    MVC --> Queue
    Queue --> Worker[TelemetryWriter]
    MVC --> SQL[(PostgreSQL)]
    Worker --> SQL
~~~

The [Unity network folder](Assets/_Project/Scripts/Network) contains the client components. The [server source](server/src/main/java/com/thelighthouse/server) has these responsibilities.

| Package | Classes and responsibilities |
|---|---|
| auth, security | AuthController validates registration and login. SecurityConfig selects BCrypt and stateless HTTP security. JwtAuthenticationFilter resolves the principal. JwtService signs, validates, revokes and prunes sessions. |
| player | Player and PlayerRepository own account data. ProfileController locks the player, writes outfit and difficulty and emits PROFILE_SAVED after the transaction. |
| save | SaveController handles the slot. SaveService validates the envelope and locks the player. SaveRepository stores the revision. SaveConflictException returns the current copy. |
| run | RunController, RunService and RunRepository start, list and finalize runs. A locked owner query serializes concurrent finishes. |
| ws | WebSocketConfig maps /ws. GameWebSocketHandler authenticates the upgrade. SessionRegistry owns connections. GameSession queues envelopes. WorldClock schedules WorldDirector. ServerMetrics records activity. |
| telemetry | TelemetryController and MiniGamePayload validate input. TelemetryService bounds admission, batches and schedules expiry. TelemetryWriter checks ownership and deduplicates game event IDs inside transactions. |
| web, admin | RequestSizeFilter limits bodies. ApiExceptionHandler maps errors. AdminStatsController gates diagnostic aggregates with a separate optional development token. |

### REST inventory

| Method and route | Meaning |
|---|---|
| POST /auth/register | Create account, 201. Bad input returns 400, duplicate 409. |
| POST /auth/login | Exchange credentials for a token, 200. Rejected credentials return 401. |
| GET /auth/me | Read the authenticated username. |
| POST /auth/logout | Revoke this token and close its sessions, 204. |
| GET /profile, PUT /profile | Read or replace jacket, sweater, trousers, boots and difficulty. |
| GET /save?slot=1, PUT /save?slot=1 | Read or version a checkpoint in slots 1–3. Default 1. Missing 404, invalid 400, too large 413, stale 409. |
| GET /runs?page=0 | Up to 25 owned runs per page. |
| POST /runs/start, POST /runs/{id}/end | Open a run or record outcome, duration and deaths once. Foreign ID returns 404. Repeated end returns 409. |
| POST /telemetry | Validate and offer an event. 202 means queued. Full queue returns 503. |
| GET /admin/stats | Separately protected development statistics. |
| GET /actuator/health | Health probe. Info, metrics and Prometheus are configured for management and subject to security and available registries. |

### Database relationships

~~~mermaid
erDiagram
    PLAYERS ||--o| KEEPER_PROFILES : configures
    PLAYERS ||--o{ SAVES : owns
    PLAYERS ||--o{ RUNS : starts
    PLAYERS ||--o{ TELEMETRY_EVENTS : produces
    RUNS o|--o{ TELEMETRY_EVENTS : groups
    PLAYERS {
        bigint id PK
        string username UK
        string password_hash
    }
    KEEPER_PROFILES {
        bigint player_id PK,FK
        int jacket
        int sweater
        int trousers
        int boots
        int difficulty
    }
    SAVES {
        bigint player_id FK
        int slot_index
        int version
        string act
        string checkpoint
        string flags_json
    }
    RUNS {
        uuid id PK
        bigint player_id FK
        int deaths
        int duration_seconds
        string outcome
    }
    TELEMETRY_EVENTS {
        bigint player_id FK
        uuid run_id FK
        uuid event_id
        string type
    }
    REVOKED_SESSIONS {
        string token_id PK
        timestamp expires_at
    }
~~~

The diagram lists selected fields. Saves also carry items, pages and options. The mission snapshot travels inside flagsJson. V4 is a [Java migration](server/src/main/java/db/migration/V4__scope_saves_to_slots.java). The other [migrations](server/src/main/resources/db/migration) define the tables and indexes. Account plus slot is unique. Mini-game event IDs are unique within an account. Revocations use a token ID and expiry independently of the player table.

## Verified behavior and changes

**Accounts.** The Unity Editor fixture operated the real menu fields and buttons programmatically. It checked an unavailable loopback endpoint, guest access, a short password, valid registration, duplicate username, incorrect password, login, logout and reauthentication. It selected Atlantic, Ochre, Slate, Oxblood and Story. The corresponding database values were 1, 4, 5, 3 and 0. SQL checked BCrypt prefixes without printing any hash. The previous database password fallback and fixed bot password were removed. Unity stores the username in preferences, keeps its JWT in memory and sends it in the Authorization header. WebSocket query credentials are no longer accepted. The bot and protocol test now use headers too.

**Local isolation.** [SaveSystem](Assets/_Project/Scripts/Core/SaveSystem.cs) scopes local filenames by a digest of the selected account or a guest prefix. It clears the prior campaign on selection. The first import copies an owned legacy primary or recovery copy, leaving the original in place. Files with no owner go to guest play. The profile identifier is a filename discriminator. Anyone with local filesystem access can still read these JSON files. The UI test signed back into the owner, verified its slot, removed only the disposable test copy, downloaded through Continue, and verified the revision, flags and inventory. It then checked that guest and a second account could not use that slot.

**Cloud.** An upload must match the slot, content and advanced server revision before the sync anchor moves. The client handles malformed responses, checks for stale downloads and keeps a valid local copy. Four rejection cases cover a blank checkpoint, another slot, missing inventory and an invalid revision. A deliberate local versus cloud divergence produced 409 and both choices were exercised. A separate [lost response probe](docs/reference-previews/backend-final/lost.txt) closed HTTP after sending the body. GET returned the committed data. The retry received 409 and revision 1 remained intact. That probe used an independent HTTP client. Unity separately saved while the backend was stopped and resynchronized after restart.

**Responsiveness.** The isolated test held one PostgreSQL player row for seven seconds. The dock PUT overlapped the lock for 2.116 seconds. Unity advanced from frame 3211 to 3339 before marking the save synced. See [frame and Tomcat timing](docs/reference-previews/backend-final/delay.txt). The first run subsequently hit a fixture race after returning to the menu. The fixture now waits for menu initialization and the complete reruns passed. REST waits use asynchronous requests with timeouts. Socket connect has an eight-second deadline and reconnect backoff. MainThreadDispatcher processes up to 32 callbacks or approximately 1 ms per frame by default. A callback already running can exceed that budget. The dispatcher retains excess work in memory.

**Live gameplay.** WebSocket HTTP 101 opens the channel. SESSION_CONTEXT identifies act, checkpoint and run. Gameplay sends noise, lamp, checkpoint, story and MINI_GAME envelopes. The server sends STORM_STATE, pressure, radio, heartbeat and admission messages. Only the authored storm receives a bounded weather adjustment. An Editor run recorded sequence 11 and gain 1.0860. During service shutdown Power Rush continued, generated 3.4% charge, released the controls and saved locally. Weather fell back to authored strength. Unity reconnected and the server stored A3-B04 in slot 1 at revision 8. The fixture stages Act 3 with SkipToAct and disables the pursuer during this specific outage to isolate networking. The threat test is separate.

**Java concurrency.** SessionRegistry uses a concurrent map, admission semaphore and named virtual sender threads. Defaults allow 512 sessions, 32 inbound and 64 outbound envelopes per session. WorldClock runs fixed-delay ticks on lighthouse-storm-clock. A failed tick is logged without cancelling subsequent ticks. Spring schedules expired telemetry and revocation cleanup. TelemetryService uses a bounded 4,096-entry queue, two workers, batches up to 128 and a default eight-second shutdown wait. TelemetryWriter commits through a separate Spring bean. The queue is memory-resident. Abrupt termination can lose uncommitted events. Database and disk save acknowledgements remain separate.

In the [six-client probe](docs/reference-previews/backend-final/probe.txt), 36 HTTP submissions received 202 across two accounts. The database shows 18 CHECKPOINT rows for each. At 20:58:36.297 and .298 the two workers started overlapping batches. Both committed at .321 with active=2. The [worker excerpts](docs/reference-previews/backend-final/workers.txt) include virtual senders and actual transaction counts. The [three-client bot run](docs/reference-previews/backend-final/bots.csv) measured P50 441 ms, P95 957 ms and P99 1,000 ms for application PING/PONG, with zero sequence gaps or reversals. The director polls at one-second intervals, so these figures include scheduling delay. Bot data is test traffic. The bot was compiled directly with Java 21 after offline Maven lacked a bot plugin.


**Run association.** The first two Unity outage runs stored the right player's three events but their run IDs were null after sign-out. RunTracker now remembers the suspended in-process ID without retaining a token. Continue reuses it only for the same account and slot, then republishes context. A fresh authenticated process without a matching run starts a new tracked session. The final Unity rerun used test player 11. It recorded storm gain 1.0852 and 5.9% power. The final SQL join confirms that started, completed and reward_committed all reference that player's single run, including both events delivered after restart. The earlier unlinked rows remain visible in the evidence. The event workers can commit in a different order. Use session and event IDs when interpreting results.

## Device frame timing

The three numbers in each cell are **before / revised / repeat**. All three are real Editor tours. The [metrics CSV](docs/reference-previews/backend-final/performance.csv) also contains an intermediate run named after, plus frame totals, median and 1% lows. The intermediate version preloaded assets before the final separation of station and UI construction. Each raw CSV in the [evidence folder](docs/reference-previews/backend-final) uses the run prefix and vertical resolution, such as confirm1080.csv.

The direct Unity rendering resolution was checked after Play Mode started. Both tours used the unchanged Mac preset and scripted keyboard and mouse inputs in the production showcase. A preliminary 2560 × 1398 Retina sizing attempt was excluded. The sampler measures realtime between Editor frames with a device present, including opening frames and results. It excludes menu and startup. The sample counts differ with frame rate and puzzle duration. Mean FPS is 1,000 divided by mean milliseconds. Percentiles use nearest rank. The 1% low uses the mean of the slowest 1% of frames, rounded up. This is an instrumented batch Editor, with background activity and varying host load. Some initial runs overlapped Java compilation or service startup. The repeat followed those jobs.

### 1280 × 720

| Station | Mean FPS | P95 ms | P99 ms | Worst ms |
|---|---:|---:|---:|---:|
| Circuit Runner | 59.72 / 59.99 / 57.41 | 17.47 / 17.23 / 23.46 | 21.71 / 18.88 / 39.90 | 42.62 / 24.32 / 56.72 |
| Fuel Flow | 59.39 / 59.99 / 59.94 | 17.41 / 17.33 / 18.13 | 19.13 / 17.99 / 21.09 | 88.33 / 23.53 / 29.95 |
| Gear Factory | 59.84 / 60.00 / 59.94 | 18.16 / 17.20 / 21.27 | 19.05 / 19.23 / 25.26 | 35.91 / 20.83 / 27.64 |
| Power Rush | 59.33 / 59.78 / 51.69 | 18.16 / 17.42 / 30.71 | 18.58 / 24.60 / 38.19 | 57.03 / 32.06 / 43.25 |
| Signal Escape | 60.00 / 60.00 / 59.73 | 18.31 / 17.95 / 19.85 | 18.76 / 27.47 / 22.90 | 29.35 / 33.41 / 39.38 |
| Mechanical Labyrinth | 59.84 / 59.81 / 58.53 | 17.58 / 18.61 / 22.27 | 17.92 / 22.43 / 27.94 | 40.71 / 34.08 / 37.69 |
| Lost Memories | 59.90 / 58.19 / 59.66 | 17.77 / 21.30 / 20.43 | 20.42 / 25.72 / 23.01 | 34.67 / 101.10 / 43.98 |
| All devices | 59.82 / 59.68 / 58.91 | 18.07 / 18.12 / 21.27 | 19.11 / 24.60 / 28.70 | 88.33 / 101.10 / 56.72 |

### 1920 × 1080

| Station | Mean FPS | P95 ms | P99 ms | Worst ms |
|---|---:|---:|---:|---:|
| Circuit Runner | 59.43 / 49.86 / 56.36 | 24.96 / 31.44 / 24.55 | 30.29 / 99.13 / 43.82 | 66.90 / 154.28 / 58.60 |
| Fuel Flow | 51.97 / 49.09 / 59.63 | 27.57 / 44.71 / 19.98 | 102.06 / 70.11 / 31.02 | 156.41 / 119.09 / 45.72 |
| Gear Factory | 47.55 / 46.61 / 58.41 | 36.60 / 36.38 / 22.17 | 101.25 / 140.15 / 31.77 | 131.98 / 197.85 / 50.66 |
| Power Rush | 46.79 / 57.24 / 54.60 | 36.09 / 22.87 / 26.11 | 100.05 / 37.77 / 42.21 | 264.93 / 66.39 / 74.05 |
| Signal Escape | 59.10 / 51.78 / 59.44 | 23.20 / 28.88 / 21.55 | 28.84 / 91.11 / 26.49 | 63.87 / 181.41 / 40.86 |
| Mechanical Labyrinth | 58.68 / 59.38 / 59.00 | 21.35 / 21.34 / 22.26 | 25.65 / 23.58 / 25.16 | 136.04 / 51.98 / 43.02 |
| Lost Memories | 58.76 / 53.94 / 59.19 | 21.92 / 22.46 / 21.68 | 24.90 / 117.69 / 24.72 | 69.88 / 181.55 / 31.43 |
| All devices | 56.65 / 52.47 / 58.68 | 23.60 / 27.16 / 22.07 | 37.41 / 90.23 / 31.02 | 264.93 / 197.85 / 74.05 |


**Interpretation.** The most repeatable gain was Fuel Flow. Its worst 720p interval fell from 88.33 ms to 23.53 and 29.95 ms. At 1080p the corresponding timings were 156.41, 119.09 and 45.72 ms. The first board with spoken dialogue reached the voice asset loader during the pour. The menu now starts an asynchronous voice database load. The showcase prepares the existing station prefabs and previews asynchronously and builds the panel on a subsequent update. Fuel Flow reuses its existing mesh when idle, refreshing on edits, cursor movement and each animated test frame. No texture, lighting, sound or quality preset was reduced. The traces cannot attribute every long frame to one subsystem.

**Performance acceptance remains open.** The repeat at 1080p reached 58.68 FPS overall with a 74.05 ms worst frame. The first revised 1080p run reached 52.47 FPS and a 197.85 ms worst frame. Lost Memories showed a 181.55 ms spike in that run. Several P95 and P99 values regressed, especially at 720p in the repeat. The 16.67 ms budget is not sustained. Neither standalone GPU timings nor release thermal behavior were measured.

## Regression scope

- [Test excerpts](docs/reference-previews/backend-final/tests.txt) show 13/13 Spring tests, all nine Unity regression groups, 34/34 story beats, 29 objectives, six scripted transitions and the ending. A missing story document in the disposable copy was restored before the successful Editor runs. Unity also emitted a SearchDatabase indexing exception on some startups. No builds were generated.
- All seven games accepted simulated player input, cancelled without an award in the rejection pass and then completed with exactly one practice reward each. Save hashes stayed unchanged. These are production board mechanics in an isolated showcase. Power Rush was separately played in the authenticated campaign.
- The physical recovery suite checked a fitted cartridge and switches, partial fuel transfer, reserve shackle, generator failure and radio across reloads. The receiver now writes recovery on the first successful tuning threshold for both paths. A real pursuit rose 3.68 m during the open crank test. A staged catch closed the panel and Retry passed. This does not exhaust every enemy and checkpoint combination or prove a separate interrupted tape Continue in this run.
- The simulated lost reply, delayed save, account isolation and Spring restarts were performed against real PostgreSQL. Server restart preserved the profile, save, run statistics and revoked token. No production data was used. This is loopback acceptance, without external TLS, WAN packet loss, database failover or multi-instance token revocation tests. Optional admin diagnostics were left disabled.

## University demonstration

1. **Start the database and service.** From the repository root load the existing DATABASE_PASSWORD and JWT_SECRET into the shell from the operator's secret store. Keep both values stable across restarts. The [Compose configuration](docker-compose.yml) binds PostgreSQL to loopback 5433. With Docker running, use the commands below. For an existing native PostgreSQL installation, set DATABASE_URL and DATABASE_USER for the prepared database, omit Compose and use the same Spring command. Keep the database running through the outage demonstration.

~~~sh
docker compose up -d --wait postgres
cd server
mvn test
mvn spring-boot:run -Dspring-boot.run.arguments=--logging.level.com.thelighthouse.server.telemetry=DEBUG
~~~

2. **Open the Unity Editor.** Use the MainMenu scene. Check that the endpoints match the Spring port. Defaults are localhost port 8080 and /ws. For a separate local port, set LIGHTHOUSE_API_URL and LIGHTHOUSE_WS_URL before launching Unity. Use a fresh demonstration account and avoid overwriting existing slots.
3. **Register, sign out, sign in and customize.** Select an outfit and difficulty. Show the profile row, the PROFILE_SAVED log and the virtual sender name. Start New Game. At the dock compare A1-B02 in Unity with the save row and server revision.
4. **Show communication and concurrency.** Show the HTTP responses and WebSocket upgrade in the evidence. Watch the live Spring telemetry debug log while playing. For simultaneous activity, use multiple authorized local test clients. Point out the worker names and overlapping intervals. Check committed counts independently in PostgreSQL.
5. **Play and recover.** Complete Circuit Runner at the lamp, then Fuel Flow. Light the lamp separately. Return to the menu, sign out and back in and choose Continue. For cloud-only recovery use a second clean Editor data profile with the same account. Keep the original files intact. The automated proof removed only disposable QA files.
6. **Demonstrate the outage.** In Act 3 wait for the generator to fail. Operate Power Rush, hold Interact and stop only the Spring process with Ctrl+C. Show local cranking and the offline state. Finish and save. Start Spring again with the same secrets and database. Watch the socket reconnect and confirm a new checkpoint revision. Show that a second account has its own slots.
7. **Verify without exposing credentials.** Run the queries below in the demonstration database. The [captured results](docs/reference-previews/backend-final/database.txt) include the exact historical joins. The numeric IDs in that file belong to this test only.

~~~sql
SELECT player_id, slot_index, act, checkpoint, version, updated_at FROM saves ORDER BY updated_at DESC;
SELECT player_id, jacket, sweater, trousers, boots, difficulty FROM keeper_profiles;
SELECT player_id, outcome, duration_seconds, deaths FROM runs ORDER BY started_at DESC;
SELECT t.player_id, t.payload_json::json->>'gameId' AS station,
       t.payload_json::json->>'outcome' AS result, r.id IS NOT NULL AS owned_run
FROM telemetry_events t LEFT JOIN runs r ON t.run_id=r.id AND t.player_id=r.player_id
WHERE t.type='MINI_GAME' ORDER BY t.created_at DESC LIMIT 12;
~~~

The [Unity backend fixture](Assets/_Project/Scripts/Editor/BackendCampaignValidation.cs) is restricted to a disposable Backend QA product and port 18089. It can delete a test slot. It should never be used with an existing player's data. The controlled run enabled LIGHTHOUSE_BACKEND_CONFLICT, LIGHTHOUSE_BACKEND_RESTART, LIGHTHOUSE_BACKEND_ISOLATION and LIGHTHOUSE_BACKEND_SKIP. Its external supervisor watched stop-request and restart-request in LIGHTHOUSE_BACKEND_EVIDENCE. The long arrival used for the latency test ran without skip. Human interface approval remains separate from automated acceptance.
