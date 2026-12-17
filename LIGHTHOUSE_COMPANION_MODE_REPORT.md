# Coastguard Companion · phase 1

The keeper and operator use separate authenticated accounts. The six-character code initiates a request. Only the keeper approves access. WatchRadio sends prepared calls, category-based requests and acknowledgements and uses the existing device.radio cue. The browser provides free text, context-based guidance, message receipts, request acknowledgement, resolution and departure. Unity continues to own input, inventory, AI, story and rewards.

```mermaid
flowchart LR
    Events[Unity events and live components] --> CoastClient
    CoastClient -->|WATCH_V2| GameWebSocketHandler
    GameWebSocketHandler --> GameSession
    GameSession -->|bounded worker| Rooms
    Dashboard -->|authenticated HTTP commands| Rooms
    CoastClient -->|authenticated HTTP commands| Rooms
    Rooms -->|lock and commit| DB[(PostgreSQL)]
    Rooms -->|after commit| SessionRegistry
    SessionRegistry -->|virtual socket sender| Dashboard
    SessionRegistry -->|room invalidation| CoastClient
```

Read the [wire contract](LIGHTHOUSE_COMPANION_WEBSOCKET_PROTOCOL.md) and [demonstration steps](LIGHTHOUSE_COMPANION_DEMO_GUIDE.md). The existing WorldClock drives room expiry. The existing TelemetryService handles gameplay batches. A separate single consumer validates watch samples, preserving order without running database writes on the socket reader. Active-room snapshots are persisted and routed to the approved operator. V9 adds an auditable watch history. Departure clears live messages before another operator can join.

## Observed in the isolated QA project

- [Unity and browser recording](docs/reference-previews/phase12/watch.mp4) pairs Act 3 camera renders with Chromium screenshots using the closest host timestamps. The composite samples at four frames per second and contains no audio. The Unity harness loaded Act 3 and used virtual keyboard movement, the production device screen and its Start callback. It called the game's radio commands directly. It did not walk the entire route or perform a manual controller test.
- [Unity checks](docs/reference-previews/phase12/unity.txt) recorded 1.3 m of movement. The [browser trace](docs/reference-previews/phase12/watch-trace.txt) shows a 5.925 m acoustic pulse, return to zero, roughly 330 ms intervals, the active Gear Factory, both radio directions, distress and assistance. The dashboard received the real failed generator and lamp readings. The approved operator sent a gear hint and the keeper acknowledged it. The operator left. A final access denial after leaving is expected.
- [PostgreSQL history](docs/reference-previews/phase12/records.txt) shows the incident lifecycle. An early harness issued two acknowledgements with distinct command IDs for one hint. The message remained single. [The follow-up history](docs/reference-previews/phase12/overlap-db.txt) shows one receipt per message. Distinct acknowledgement commands can still create multiple audit entries.
- [Browser recovery](docs/reference-previews/phase12/recovery.txt) retrieved the active watch after reload and reauthentication. A Spring Boot restart closed the socket. A new ticket restored it. Old and new radio entries were visible. Six automated local message-to-render observations ranged from 30 to 60 ms.
- [Thread and transaction evidence](docs/reference-previews/phase12/concurrency.txt) includes telemetry threads 1 and 2 overlapping during the Java test, plus real deadline, watch, HTTP and virtual sender activity. During a separate overlap run, [watch samples](docs/reference-previews/phase12/overlap-watch.txt) continued while the [board subscriber](docs/reference-previews/phase12/overlap-board.txt) received Power Rush commits. An assertion initially looked for the hint after departure had already cleared it. The follow-up test retained the receipt before departure and passed.

## Acceptance limits

The device score and hint path covers all seven device IDs. Only Gear Factory was demonstrated with a live operator here. Unity sends prepared phrases. Browser responses are free text. Human operators can type spoilers despite automatic guidance being limited to current state. No live WAN, prolonged saturation, device-specific audio mix or sustained 60 FPS qualification was performed. Unity Quick Search logged an indexing exception during Play Mode startup. The scenarios continued. The isolated project excluded unrelated working-tree art changes. No scenes, standalone players or production database were changed.
