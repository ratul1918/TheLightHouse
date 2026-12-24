# Phase 13 | The LightHouse

**Release decision — hold.** This is Editor and loopback-service evidence. No standalone release, branch operation or human sign-off. The earlier [graphics pass](LIGHTHOUSE_GRAPHICS_OVERHAUL_REPORT.md) and [acceptance notes](LIGHTHOUSE_FINAL_VISUAL_ACCEPTANCE_REPORT.md) remain the reference for rendering comparisons. This round used isolated Unity 6000.6.6f1 project copies, generated QA identities and a separate PostgreSQL database. The player's saves were untouched.

## Phase completion tracker

**13E · Movement verified in controlled Editor tests.** Fourteen submerged returns in three observer recordings. The [motion report](LIGHTHOUSE_PHASE13E_DROWNED_REALISM_REPORT.md) retains the frame spike and visual review items.

**13F · Campaign route exercised.** [Campaign report](LIGHTHOUSE_PHASE13F_GAMIFIED_CAMPAIGN_REPORT.md) covers 33 callbacks in one guest run, the alternate 34th via Continue, all seven devices, two retries and credits. [Open the gallery](LIGHTHOUSE_PHASE13EF_GALLERY/index.html). Human pacing, visual review, full live integration and release certification remain open. The earlier phase evidence below is historical.


| Phase 13 area | Status | Gate |
|---|---|---|
| 1 Campaign | Play Mode routes exercised | Review pacing and route clarity with a player unfamiliar with the island. |
| 2 Responsiveness | Partial | Movement and interaction probes passed. Recheck axe swings, blocking, hand contact and camera transitions at normal speed. |
| 3 Survival | Partial | Health, falls, stealth, hiding and recovery covered. Directional cues and noise readability need visual review. |
| 4 Navigation | Partial | Guided routes and objective changes exercised. Check floor cues, narrow layouts and quiet radio presentation. |
| 5 Mini-games | Seven exercised | Practice cancellation and story outcomes verified separately. Exhaustive interruption and repeated reward checks in each campaign context remain open. |
| 6 Checkpoints | Tested cases passed | No outstanding mismatch in the replay set. Additional legacy versions and network failure cases remain open. |
| 7 Connected Survival | Local integration exercised | Separate clients, database and service restart covered. Long outages and external networks remain open. |
| 8 Visual and audio | Open | Sampled visual inspection and cue tests only. |
| 9 End-to-end journey | Authenticated route passed | Guest completed across restart. The final credits change was checked separately. |
| 10 Report | Evidence assembled | Desktop preparation remains on hold. |

## What changed

- A cloud receipt could serialize newer discoveries inside the mission while leaving its outer flags at the preceding commit. The loader then discarded that file. SaveSystem now writes the committed list to both copies on receipt. Old local version-2 captures may reconcile only chart and watch metadata, retaining the committed list. Inventory, page, story, profile and physical-state checks remain strict. Invalid server data still goes through separate validation.
- Each slot now has its own coalescing upload and retry state. A different profile invalidates the old queues. Empty slot selection drops stale revision data. A failed UI load returns to the previous slot. Load previews reject stale sessions and hide raw revision numbers. A failed explicit cloud choice now reports failure instead of silently taking the local path.
- In-act checkpoints record empty hands, torch off, torch on or axe. Ownership is required. Chapter entry retains the existing hands-free behavior. The held tool restores through existing equipment logic. Attacks, damage, item grants and pickup sounds are never replayed by the restore code.
- Interaction targeting reuses a component list without changing distance or occlusion tests. Night Watch directs players to scout the locker during fuel drain. The storm hint explains a quiet route to the optional starter. A failed starter no longer invites another press or emits repeated restart noise. Restoring a dead generator stops its idle loop. Acknowledged radio traffic collapses while the channel is quiet. The new compact state still needs a dedicated visual pass.
- The existing two-stage lamp supply and ignition sequence, emergency power loop, canonical reveal, weather, voices, enemy detection, online rules and assets were retained. No new scenes or modifications to generated scene files.

## Checkpoint comparisons

The first replay caught a rejected fuel-can checkpoint. A scan found the same discrepancy following the cellar puzzle. The boat shed file had four additional discovery flags and the cellar file had two. Both now reload with zero measured pose difference. Injecting an inconsistent Act 4 story flag into each was rejected. A live test also inserted a discovery during upload and checked that the committed version reloaded after the receipt.

The [repeat matrix](Logs/Phase13/checkpoints.txt) includes 23 loads in one pass and 27 in an expanded one, with overlapping inputs. In the latter, 22 explicit poses matched at logged precision. Five chapter entries used spawn points, so the unused position and rotation sentinels are excluded. Real checkpoints predate the new tool field. Copies were rebound to the isolated test identity. Legacy coverage includes the [save hardening tests](Logs/Phase13/regression.txt), not every historical release.

| Check | Observed |
|---|---|
| Manual save and mutation | 55 HP, inventory and yaw restored. Lit torch came back with its beam. Axe returned alone on a later Act 2 slot. The first axe test incorrectly assumed Act 1 had an axe component. The corrected fixture uses Act 2, where it exists. |
| Concurrent cloud writes | Local copies removed after upload. Slots 1, 2 and 3 recovered 51, 52 and 53 HP respectively. [PostgreSQL rows](Logs/Phase13/database.txt) |
| Supply service | Partial tank 10.42 and remaining can 54.58 matched after reload. |
| Progression | Locked and open doors, lamp state, flooded generator, storm time, meal use, inventory inclusion and selected story flags checked. Manual save during the finale hold was rejected. |
| Navigation | Guest Continue loaded Act 4 after Editor restart. A separate test opened Load Game and clicked the first slot to enter Act 3. The connected staircase death returned to Act 3 through Retry. |

A further 26-load pass, including A5-B06, completed with zero failures. The matrix uses actual scene loads through production APIs. The slot button and Continue tests are separate.

- The [choice dialog](Logs/Phase13/choice.jpg) restored 100 HP through Use cloud and synchronized 57 HP through Keep local. Logout invalidated a pending choice and a duplicate response had no effect. An initial automated click retained the prior mouse state. The [repeat](Logs/Phase13/conflict.txt) used distinct press and release events.
- [Server outage](Logs/Phase13/outage.txt) shut down the service before the local commits to slots 2 and 3. After reconnection both rows reached PostgreSQL once at version 1, with 62 and 63 HP. This covers disconnect before submission. Losing a successful acknowledgement while a request is in flight remains a separate case.
- [Restored final result](Logs/Phase13/finished.jpg) shows the local Act 5 grade S and 4:08 after the credits fade, above Main Menu. [Load verification](Logs/Phase13/ending.txt) confirms the completed checkpoint. The summary reads WatchLog and cannot submit a score. The full campaign started before this UI change and the last cloud choice wording and failure guard. Those changes received separate tests. The failed remote selection branch has no dedicated malformed-response UI recording.

## Campaign and devices

[Signed-in campaign](Logs/Phase13/account.mp4) · [Account and gameplay trace](Logs/Phase13/auth-journey.txt) · [Service restart and sockets](Logs/Phase13/sockets.txt)

The Unity interface registered Testac97ffc7, signed out, signed back in, detected service shutdown, reconnected and fetched the authenticated profile. New Game selected the Atlantic jacket and Story difficulty. PostgreSQL recorded jacket 1 and difficulty 0. The video starts after login to omit account entry. Skip intro dismissed the menu introduction. The ferry itself ran. The character was caught in Act 4 and used the normal Retry button before recovering the photograph.

**Signed-in result — completed in one Editor session.** The 922.6-second UI test includes registration and service restart. It reached the ledger, credits and Main Menu with one death and one retry. The 797 captured frames span customization through menu return. The 32 distinct beats in that playthrough include two optional storm beats. Separate A3-B05 and A3-B08 branches bring total input coverage to 34. The server's Boards.java deliberately counts 30 required events, excluding A3-B05 through A3-B08. All 30 were accepted.

| Persisted category | Server time |
|---|---:|
| Act 1 | 2:44.213 |
| Act 2 | 2:49.050 |
| Act 3 | 1:39.080 |
| Act 4 | 3:05.715 |
| Act 5 | 4:24.963 |
| Story and survival, each | 14:43.094 |

PostgreSQL marked the run completed, eligible and unassisted. The final slot 1 row was Act5 A5-B06, version 74, 100 HP. This confirms synchronization through persistence. The leaderboard screen was not manually reopened after that run. Server timestamps and local WatchLog summaries measure different intervals.

[Guest route through Act 3](Logs/Phase13/offline.mp4) · [Continue through the ending](Logs/Phase13/resume.mp4) · [First connected run](Logs/Phase13/journey.mp4) · [Optional starter route](Logs/Phase13/stairs.mp4) · [Input and story traces](Logs/Phase13/route.txt)

Normal-control testing uses virtual keyboard and mouse events in Play Mode, with automated navigation and aiming. These are silent sampled camera recordings at 960 × 540, approximately one shot per 1.1 seconds played at three frames per second. They establish route, framing and UI state. They do not establish animation smoothness, audio quality or the response of physical peripherals. Before the pause, both original runs reached Act 4. Afterward, test-only Editor audio was disabled and guest Continue resumed at the chapter entrance. The first connected attempt remained incomplete. The guest campaign includes the original Act 4 reveal, all six final-act beats, fourteen Drowned, the farewell, final ledger, credits and normal menu return.

| Act | Actual input evidence | Remaining concern |
|---|---|---|
| 1 | Ferry, tower and keeper doors, meal, radio, cartridge, circuit, shed, fuel transfer and physical ignition | The return climb is long. No required room or item was skipped. |
| 2 | Reserve threshold, cellar, last wet print, labyrinth, acoustic pursuit, hiding and knocking | Gauge and route guidance now encourage scouting. The countdown still runs on lamp drain. |
| 3 | Power loss, real catch and Retry, dynamo, cabinet, window threat and storm end | Walking directly down the spiral led to a catch. A separate crouched run from the earned storm checkpoint reached the real generator with zero deaths and committed A3-B05. No patrol exemptions. |
| 4 | Wreck and leash pages, radio, hidden shelf, tape, ledger, shed key, locked room, photograph and final entry | Preserve the reveal. Darkness in some corners still needs display calibration. |
| 5 | Courtyard flood, hold, protection, dawn, dock, farewell and credits | Hold duration remains authored. No soak or target hardware measurement. |

All seven stations were exercised in campaign gameplay across runs. Gear Factory was tested on the optional branch. [Independent practice tests](Logs/Phase13/devices.txt) cancelled every device without commits, then finished all seven with one reward event per station, unchanged saves and zero campaign beats or checkpoints. Those practice checks are separate from story reward persistence.

| Station and paired recording | Adverse input tested | Campaign result |
|---|---|---|
| [Circuit Runner](Logs/Phase13/online/circuit-runner.mp4) | Missing spare, seat and restart | Lamp circuit restored. Ignition still requires fuel and manual operation. |
| [Fuel Flow](Logs/Phase13/online/fuel-flow.mp4) | Pressure loss and open supply leak | Fuel delivered. Partial tank and can survived reload. |
| [Mechanical Labyrinth](Logs/Phase13/online/mechanical-labyrinth.mp4) | Wrong combination refused | Storage unlocked. Reserve picked up separately. |
| [Gear Factory](Logs/Phase13/online/gear-factory.mp4) | Empty drive stalled, then solved | Flooded starter reported once. No automatic power restoration. |
| [Power Rush](Logs/Phase13/online/power-rush.mp4) | Failure, retry and exit | Each use supplies charge during operation. Exit logs cancellation after a committed stroke. Multiple uses are expected. |
| [Signal Escape](Logs/Phase13/online/signal-escape.mp4) | Failure and retry | Radio location established. |
| [Lost Memories](Logs/Phase13/online/lost-memories.mp4) | Broken splice | Recording recovered before the ledger. |

## Connected Survival

Unity sends gameplay events over authenticated REST and WebSocket connections. Spring Boot checks session membership and ordering, schedules room updates and persists accepted results to PostgreSQL. Chrome observes only the approved companion channel. The server ran locally on Java 25 targeting Java 21. [Room and result events](Logs/Phase13/competition.txt) and [socket activity](Logs/Phase13/sockets.txt) cover independent connections. The thread snapshots show overlapping worker activity, not an attribution of each database operation to a sampled thread.

Spring Boot, the existing Flyway schema, local PostgreSQL and two independent Unity Editors were used. [Database extract](Logs/Phase13/database.txt) · [Session and result trace](Logs/Phase13/network.txt) · [Live REST checks](Logs/Phase13/check.txt) · [Socket recovery](Logs/Phase13/recovery.txt)

- [Browser dashboard](Logs/Phase13/browser/watch.png) and [received watch frames](Logs/Phase13/operator.log) came from an independent Chrome operator. Unity created and approved the watch through its client. The dashboard joined, acknowledged radio traffic, responded to distress and sent a circuit hint. The traces show requested, responding and clear. The player still had to solve the circuit.
- [Two-client cross-check](Logs/Phase13/paired.txt) matched the two real Editor accounts against [16 stored attempts](Logs/Phase13/attempts.csv). Both clients received identical start timestamps and configurations, shared standings and matching scores and mistakes. All seven devices and [Beacon Survival](Logs/Phase13/online/beacon-survival.mp4) completed without story saves or beats. The API run separately checked private, public, daily, act, survival and story filters and duplicate submissions. Its campaign beats were protocol inputs, separate from gameplay evidence.
- [Worker samples](Logs/Phase13/threads.txt) show changing CPU time across Tomcat request threads, scheduling and watch sampling. A separate [load run](Logs/Phase13/stress.txt) reached 50 live socket clients with 700 expected pings, zero missed, zero dropped connections, 9.40 ms p95 ping and 149 measured writes in the last stage. These are local synthetic workloads against the real service. Player gameplay claims remain client-reported. The server controls ordering, timers, membership and database acceptance.
- The existing 23 Maven tests passed. The test suite uses H2. Actual PostgreSQL results above are separate. The backend implementation was retained.

## Movement, threat and survival checks

The automated [campaign verification](Logs/Phase13/regression.txt) reports 34 beats, 29 objectives, six transitions, no movement/AI failures and a passing audio database and cue validation. [Movement traversal](Logs/Phase13/movement.md) passed 47 route probes with door leaves isolated. The input runs additionally opened actual doors. A first headless motion probe missed keyboard events with the Game View unfocused. The batch-mode probe now enables background input temporarily and restores the prior settings. The [repeat test](Logs/Phase13/movement-runtime.md) passed all seven checks including low clearance, standing, a 1.4 m gap, hard-landing noise and the kill plane.

[Survival and fall tests](Logs/Phase13/checks.txt) exercised 12 HP, pause, delayed regeneration while running, damage interruption, duplicate-hit protection, hiding, the 70 HP automatic cap and a single meal to 90 HP. A dock drop fixture measured zero damage from 1.3 m, 21.67 HP from 5 m and 43 HP from 8 m. These were staged drops using the real controller and health component. The Act 2 route produced an actual acoustic pursuit, then cover and the knocking sequence. No change to threat multipliers or damage values.

The [optional storm branches](Logs/Phase13/optional.txt) include the flooded starter and [court filling during darkness](Logs/Phase13/darkness.mp4). The latter loaded an earned A3-B04 checkpoint, allowed the beam to expire and recorded four figures at the door and A3-B08. The two optional routes plus the guest route cover 34 unique beats. They are separate play sessions.

## Review and remaining defects

- The final camera review included the ferry, lamp room, shed, two-handed photograph, storm stairs, device panels, courtyard and ending. Some stair and exterior frames are very dark. Close finger contact, facial movement, natural enemy poses, interpenetration, the noise indicator at every aspect ratio and full-speed visual continuity remain human review items. No speculative changes to approved materials, characters, voice assets or lighting.
- Test-only audio was disabled after the request for silent work. The sound validation checked references and event coverage. No listening approval, mix judgement, synchronization or new audio recording is claimed.
- [Editor frame samples](Logs/Phase13/sampling.txt) are grouped by run and act. Columns are run, act, frame count, median, p95, p99 and maximum milliseconds. These include captures, scene loading and concurrent Editor activity at 640 × 480 with separate camera renders. The signed-in run measured a median of 16.70 ms in each act and p99 values of 18.68, 17.74, 17.16, 19.18 and 17.36 ms respectively. Act 4 included a 4191.07 ms outlier. These samples do not isolate the cause. These data cannot qualify sustained 60 FPS. The prior 1080p storm p99 of 20.84 ms remains unresolved. No target-hardware performance, GPU, thermal or memory qualification.
- Unity Search threw an indexing exception in the disposable projects. The URP additional-light shadow atlas still downsizes shadows. Neither prevented these runs from completing. External networks, prolonged outages, mid-session access token rotation, in-flight response loss and native desktop qualification remain outside the passing evidence.


[Media inventory](Logs/Phase13/media.txt) lists dimensions, frame counts and playback durations. Paired competition videos place the two 960 × 540 views side by side. Gameplay footage is sampled and silent throughout.

## Open bug tracker and release decision

| Priority | Finding | Required acceptance |
|---|---|---|
| Release gate | Progress must survive cancellation, shutdown and interrupted synchronization | Keep the passing slot corpus. Repeat on a historical player save set and interrupt after server commit but before receipt. Any mismatch blocks release. |
| Release gate | Frame pacing remains unqualified | Profile the storm, live pursuit, fourteen-Drowned finale and loads. Isolate capture stalls, shadow pressure and high dock draw counts. |
| High | Human review of the quiet indoor navigation, very dark stairwell and hand transitions remains outstanding | Check with normal input at full speed. Verify the direction of hits, hidden empty hands and tool clearance. |
| High | Sound mix and cue timing have no listening sign-off | Reserve for an authorized audio review. |
| Moderate | Editor search index exception during import | Reproduce outside the test copies and isolate the indexer before shipping. |

No standalone builds, commits, pushes or merges were made. No production audio setting was altered. This evidence supports continued testing. It does not establish desktop release readiness.
