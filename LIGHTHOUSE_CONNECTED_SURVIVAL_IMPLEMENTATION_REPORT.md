# Connected Survival v2 implementation and evidence

The branch adds three modes to the existing game. No shared world simulation, standalone build, production database change or scene edit was performed. Measurements come from isolated local QA sessions. Human visual acceptance remains open.

## Integration

```mermaid
flowchart LR
  Story[StoryDirector and RunTracker] --> Client[Unity CoastClient]
  Practice[DeviceShowcase and MiniGameScreen] --> Client
  Client -->|authenticated HTTPS| Service[Spring Boot rooms and rankings]
  Station[Browser watch station] -->|HTTPS and one-use ticket| Service
  Service -->|row locks and atomic writes| DB[(PostgreSQL V8)]
  Service -->|after commit| Registry[SessionRegistry]
  Registry -->|WSS invalidation| Client
  Registry -->|WSS invalidation| Station
  Clock[WorldClock] --> Worker[Bounded deadline worker]
  Worker --> Service
```

1. **Protocol and persistence.** V8 adds coast_rooms, coast_members, coast_commands, ranked_runs and coast_results. Players own runs and rooms. Membership links players to rooms. Commands deduplicate by room, player and UUID. A category, source and player identify a result. The [protocol](LIGHTHOUSE_CONNECTED_SURVIVAL_PROTOCOL.md) defines operations and timing.
2. **Companion.** NetworkBootstrap installs CoastClient and WatchRadio. The Unity client samples the active player, health, stamina, lamp, generator, player-originated acoustic events, objective and campaign device lifecycle. The browser receives the current task only. Advice is text. It has no path to inventory or puzzle completion. The browser uses a second account and a short-lived socket ticket. F3 transmits because F10 already releases control locks.
3. **Rankings.** RunTracker uses the existing start, continue and end path. New authenticated runs opt in. Boards uses server time for campaign and act splits. A3-B05 through B08 are optional and A3-B09 is the actual transition. The final beat is safe to replay if Ending fires before the last listener. Global and personal times use one best row per account per filter.
4. **Challenges.** Private, public and UTC daily rooms launch the production practice station. All seven routes use the same device definitions as practice. Ranked runs suppress restart and early Power Rush finish. The practice stage disables the save system and uses its own equipment. A separate live display shows participant progress and remaining time.
5. **Menu.** Modes / Leaderboards exposes Story Mode, Coastguard, Online Challenge, Leaderboards, Profile and Settings. The active challenge panel must be open for race launch. Story remains available offline. See the [demo guide](LIGHTHOUSE_ONLINE_DEMO_GUIDE.md).
6. **Concurrency.** The existing storm clock schedules deadline sweeps on one Java 21 worker with one queued tick. A busy worker drops redundant ticks. Each operation independently reconciles the deadline. Mutations lock one room or run. Committed changes use existing per-session bounded outbound queues and virtual senders. Room traffic never carries radio text to nonmembers. Unity serializes HTTP work on a bounded 48-entry coroutine queue, with five-second timeouts. Normal gameplay never waits synchronously for a response.

## Local acceptance evidence

| Check | Observed result |
|---|---|
| Java 21 and Spring Boot | 15 Maven tests passed, including account, cloud, profile, concurrency, WebSocket, approval and ordered progress coverage. Maven uses H2. [Test and worker excerpts](docs/reference-previews/connected/server.txt) |
| PostgreSQL 16 | Real server and database on loopback. [Database snapshot](docs/reference-previews/connected/database.txt) includes two API test runs and a two-Editor Power Rush race. Only the Keeper rows shown separately are Unity race results. The very short story and device times are scripted contract submissions. |
| Three-account API run | [220 requests](docs/reference-previews/connected/api.txt), median 5.14 ms, p95 17.59 ms. Eight workers exercised all seven device boards and daily, assisted separation, all 34 beat IDs, five splits, story, ownership, access, duplicate and invalid submissions. [Test source](tools/connected/check.py) |
| Browser recovery | The browser reconnected with a new ticket after a real Spring process restart. Earlier messages survived. Six new messages rendered in 31–126 ms including HTTP, socket invalidation, snapshot fetch and browser automation. [Restart trace](docs/reference-previews/connected/restart.txt) |
| Two independent Unity Editors | [Private Power Rush](docs/reference-previews/connected/race.txt) accepted the same start epoch. Clients entered 978 and 1092 ms after the start, 114 ms apart. Both recorded assisted finishes at 5328 and 5641 ms and agreed on order. These figures include loading and loopback latency. |
| Unity and browser | [Watch recording](docs/reference-previews/connected/watch.mp4) and [socket events](docs/reference-previews/connected/socket.txt). Automated Chromium operator and Unity Play Mode keeper in Act 2. Captured at 5 fps without audio. The first session invoked radio commands through CoastClient. The browser acknowledged, replied and responded to distress. |

## Limits and follow-up

- Results establish authenticated ownership, order, server timing and score bounds. The client reports gameplay, device success, assistance and story events. Fabricated yet plausible reports are possible. These boards are unsuitable for prize adjudication.
- Recovery restores room membership and standings. In-progress device inputs are local. A fresh process cannot resume an interrupted ranked puzzle at the identical frame. A fresh Continue without an active run is unranked. Extended outages can exhaust command retries and prevent ranking. Existing local saves are independent.
- Only Power Rush has a two-Editor online finish in these tests. The other six have protocol coverage and campaign regression evidence. No full real-time five-act authenticated leaderboard run or human playthrough was recorded.
- Operations were local on a single server. Public internet latency, horizontal fan-out, prolonged saturation, hostile traffic, cloud conflicts during a race, accessibility and production TLS deployment remain unqualified. A scheduled batch handles at most 32 due rooms. Membership is durable, live sockets are process-local.

## Campaign regression

The [Unity excerpts](docs/reference-previews/connected/unity.txt) cover nine DesktopReleaseValidation groups and 13 Play Mode interaction cases. The latter include fuse and fuel, reserve lock, equipment grips, generator, rhythm and assisted cranking, finale dynamo, radio, audio routing, pursuit and Retry, refuelling under pursuit, Drowned pressure, photograph framing and investigation through credits. Act 5 reached A5-B06. The campaign contract check and server API exercise are separate from manual acceptance of each story beat.

The Editor ran an isolated copy of the branch with the unrelated local art changes excluded. Test-only scripts used SubjectivePlayMode and a separate product name. The Editor reported a Quick Search indexing ArgumentOutOfRangeException on startup. The validation cases continued. The interaction suite preceded the final watch visibility, challenge result text and final-beat callback adjustments. No generated project, test credentials or standalone players are included.

## Keyboard and timing check

A second Act 2 run used the Unity Input System test keyboard for F3, F8, F7 and F8. An initial queued input attempt produced no transmission. Driving the virtual keyboard on the dynamic input update as in the existing Play Mode tests passed. Both participants acknowledged the other's transmission and the distress state returned to clear. [Browser recording](docs/reference-previews/connected/keyboard.mp4) and [socket and receipt log](docs/reference-previews/connected/keyboard.txt).

In the connected Act 2 session, 300 post-handshake Editor frames at 640×480 measured 16.67 ms mean, 16.69 ms median, 16.72 ms p95 and 16.77 ms p99 using Time.unscaledDeltaTime. This was a short stationary sample under Editor pacing. It does not establish sustained 60 FPS, native device GPU timing or a before-and-after regression result. No standalone players were generated.

## Capture review

The first offscreen render stalled long enough to exceed the capture harness deadline. Subsequent runs warmed the menu camera before joining. In the [missed-strokes recording](docs/reference-previews/connected/missed-strokes.mp4), the automated hold failed to engage during capture. Both clients missed eight strokes and the service marked both failed. This earlier recording exposed the practice header and a zero-point display that was unhelpful during continuous cranking. The online header and exit label now distinguish ranked play, and the live Power Rush strip shows progress toward the charge target. Rhythm points remain the terminal score.

The [final two-Editor capture](docs/reference-previews/connected/power-rush.mp4) shows simultaneous Unity clients, each sampled at 1280×720 and composited side by side. Frame samples play at 2 fps without audio. Capture stalls and the gap while the controls arm mean the clip is unsuitable for measuring timing. See [server times and client entries](docs/reference-previews/connected/recorded-race.txt) and [final standings](docs/reference-previews/connected/standings.jpg). After allowing the station input to arm, both automated keyboards held Interact. Both clients reported the same order, 5676 and 5707 ms. The final query appended to the database snapshot shows the four successful Unity finishes across both races.
