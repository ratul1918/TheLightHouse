# Connected Survival acceptance record

18 December 2026 · codex/harrow-rock-survival · Editor and loopback acceptance only

## Architecture and coverage

```mermaid
flowchart TB
  U[Unity menu and account] --> G[StoryDirector and local saves]
  G --> T[RunTracker and cloud client]
  G --> M[CoastClient telemetry]
  U --> D[Isolated practice device]
  D --> M
  B[Coastguard browser] <--> S[Authenticated Spring REST and WebSocket]
  M <--> S
  T <--> S
  S --> W[WorldClock and bounded workers]
  W --> R[Rooms and Competitions]
  S --> R
  R --> L[Boards]
  L --> DB[(PostgreSQL)]
  R --> DB
  S --> DB
```

* Story Mode retains the local save path, five acts, ordered beat reporting, cloud synchronization and offline access. Story, five chapter and survival boards retain edition 2.1.
* Coastguard retains operator approval, vitals, current objective and active-device telemetry, radio receipts, distress responses and advisory hints. The browser adds Beacon Survival, selectable difficulty and version-aware rankings.
* Online Challenge adds all seven existing devices, Beacon Survival, public and private matches, solo and daily attempts, room recovery, history and global rankings. See the [challenge evidence](LIGHTHOUSE_ONLINE_CHALLENGE_REPORT.md) and [protocol](LIGHTHOUSE_CHALLENGE_PROTOCOL_AND_RULES.md).
* The mode panel adds Exit, difficulty and assistance filters, personal standings, challenge wins, deaths, retries and local checkpoint act. Device totals count persisted ranked results. Aggregate category times can include different difficulty levels. Use the filtered leaderboard for a comparable personal best.

## Validation boundaries

The tests used an isolated project copy, Java 21, PostgreSQL 16 and Spring Boot on loopback. The Unity fixture used project scripts from the branch with these changes and excluded unrelated pending asset work. No scene was authored or regenerated in the production checkout.

| Check | Finding |
|---|---|
| Spring tests | [16 passed](docs/reference-previews/phase34/regression.txt) including cloud conflicts, duplicate receipts, account isolation, logout revocation, private readiness and host transfer. The Maven suite uses a test database. |
| Independent Unity instances | Power Rush countdown, practice input, dual assisted completion and PostgreSQL places recorded. See the [clip](docs/reference-previews/phase34/power.mp4). |
| HTTP integration | [Scripted PostgreSQL exercise](docs/reference-previews/phase34/integration.txt) covers companion authorization, assistance, distress, retries, duplicate IDs, ordering and 16 board categories. It submits device reports and ordered campaign IDs programmatically. |
| Browser | [Headless Chrome](docs/reference-previews/phase34/browser.txt) reauthenticated after reload and reconnected after a real Spring restart. The live indicator returned 12.6 seconds after close. Earlier and six new messages appeared. The keeper in this test was an HTTP client. [Earlier Unity and browser evidence](docs/reference-previews/phase12/watch.mp4) predates this revision. |
| Database outage | A fresh authenticated room read during shutdown initially returned a misleading 401. ApiExceptionHandler now maps resource and transaction startup failures to 503. [Repeating the test](docs/reference-previews/phase34/database.txt) returned 503 and recovered the existing lobby with the same credentials. |
| Concurrency | [Simulated load](LIGHTHOUSE_ONLINE_STRESS_TEST_REPORT.md) exercised 2, 5, 10, 20 and 50 sockets. Ping latency is separate from gameplay, telemetry and database latency. |
| Unity | [Release and physical interaction checks](docs/reference-previews/phase34/regression.txt) used automated Editor fixtures. The campaign validator checks the canonical beat contract. The live cases use staged scenes and automated input. |

## Remaining acceptance work

No full uninterrupted connected campaign with a human keeper and operator was completed. Verify LAN operation, every device in paired Unity instances, forced delayed and reordered delivery, disconnect during countdown and scoring, cloud restoration across machines, real midnight rollover and application shutdown under saturation. A disconnected lobby host can hold the room until expiry. Reconnecting preserves server state and elapsed time, without serializing a half-solved board. Play again creates a new invitation. Browser and Unity performance under prolonged load remain open.

The broader health, fall, regeneration, stealth feedback, mission guidance, hand contact, lip sync and environmental mix still need direct visual and audio review. Editor checks do not constitute human approval. No standalone player was generated or certified. See the [LAN setup](LIGHTHOUSE_LAN_SETUP_GUIDE.md) and [classroom sequence](LIGHTHOUSE_FINAL_ACADEMIC_DEMO_GUIDE.md).

## Final Editor observations

All nine release groups and 13 staged live cases passed, including the courtyard defence, dawn, boat, final ledger and credits. The release test explicitly requires 34 beats. The staged Play Mode log alone emitted 23 distinct beat IDs. The Editor also logged a QuickSearch indexing exception during startup. It did not abort the fixtures. A second paired Editor test for Beacon Survival was stopped during severe disk pressure. Its replacement used a scripted rival.

[Countdown](docs/reference-previews/phase34/countdown.jpg) · [Beacon Survival](docs/reference-previews/phase34/beacon.jpg) · [Results](docs/reference-previews/phase34/results.jpg) · [Client events](docs/reference-previews/phase34/beacon-trace.txt)

One Unity 6000.6.6f1 Metal Editor and one scripted account used Easy Beacon Survival on the real service. The repeat run used a live rival socket and scripted HTTP progress. A temporary QA harness redirected the camera and overlay canvases to each render texture sequentially for approximately nine seconds, after a short warmup. No quality preset changed. These are Editor frame intervals. The low column uses the reciprocal of P99 frame time. Allocations use the Unity GC Allocated In Frame counter.

| Target | Frames | Mean FPS | 1% threshold FPS | P95 ms | P99 ms | Mean GC bytes/frame |
|---|---:|---:|---:|---:|---:|---:|
| 1280 × 720 | 541 | 60.00 | 58.91 | 16.83 | 16.98 | 1202 |
| 1920 × 1080 | 540 | 59.95 | 58.82 | 16.86 | 17.00 | 1275 |

The first sample averaged 60.00 and 59.27 FPS respectively. The first allocation counter returned zero and was replaced for the repeat. Both repeat P99 values exceed 16.67 ms. Sustained 60 FPS remains unverified. These short samples do not isolate networking CPU cost or cover story, watch, radio and ranking workloads at both resolutions.
