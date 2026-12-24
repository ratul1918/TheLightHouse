# The LightHouse • Campaign acceptance

**Decision — hold release.** Automated offline traversal reached credits and returned to the menu. The optional darkness branch also ran. First-player understanding, human visual approval, complete adverse testing, production client interoperability and sustained performance remain open.

See the [timestamped defect audit](LIGHTHOUSE_COMPLETE_GAMEPLAY_LOGIC_AUDIT.md), [five-act changes and remaining design work](LIGHTHOUSE_FIVE_ACT_REDESIGN_REPORT.md) and [controls, failure and reward matrix](LIGHTHOUSE_MINIGAME_LOGIC_MATRIX.md).

## Evidence and method

[Before, 720p](LIGHTHOUSE_LOGIC_EVIDENCE/before.mp4) · [Before timeline](LIGHTHOUSE_LOGIC_EVIDENCE/before.txt) · [After, 1080p](LIGHTHOUSE_LOGIC_EVIDENCE/after.mp4) · [After timeline](LIGHTHOUSE_LOGIC_EVIDENCE/after.txt) · [Media checks](LIGHTHOUSE_LOGIC_EVIDENCE/media.txt)

The Editor ran in a separate copy with a separate guest profile. An automated driver issued Unity keyboard and mouse input, using known routes and solutions. It chose offline play, started a new campaign and used the ordinary interactions, Retry and credits controls. No inventory grants, forced wins or skipped dependencies were used to establish traversal. Tests that load snapshots or inspect contracts are reported separately.

Each movie plays in game time with the captured stereo game mix. The capture clock advances at 24 Hz and samples one image in four. These 6 fps movies show order and duration, with limited motion detail. The first timestamp on each timeline is media time. Internal real-time counters reflect the capture host. The MP4 chapters provide navigation. Check audio levels in the media log. Listening quality and exact lip sync await review. Differences in deaths, retries and routes preclude a pacing benchmark.

| Act | Before / after scene entry | Observed after |
|---|---|---|
| I | 00:27 / 00:29 | Ferry, arrival, door, meal, radio, circuit service, shed collection, 60 L metered transfer and separate ignition. |
| II | 03:32 / 03:39 | Prepared route, inspected reserve, rejected wrong code, opened lock, footprints, shore watch, retreat and hiding. |
| III | 06:40 / 06:00 | Restart revealed flooding at 07:07. Pursuit led to a catch and normal Retry at 07:21. Two crank visits, withdrawal to cover and A3-B09 at 08:54. A clean single-life escape remains unproven. |
| IV | 10:24 / 09:05 | Wreck investigation, carrier, cellar reel at 10:37, ledger, room access, photograph at 11:41 and final entry. Review the short gap between the last two commits with a new player. |
| V | 13:43 / 12:04 | Fourteen active figures, intervention at 14:21, dawn milestone at 15:13, farewell, boarding, final ledger, credits and menu. Active count alone cannot establish shoreline contact. |

The 16:47 after run committed 33 unique beats with one death and Retry. [Continue from the earned storm checkpoint](LIGHTHOUSE_LOGIC_EVIDENCE/dark.mp4) reached A3-B08 at 00:22.5 ([timeline](LIGHTHOUSE_LOGIC_EVIDENCE/dark.txt)). Together these cover 34 distinct IDs. The 18:29 baseline had two deaths and retries.

## Device comparison

| Device | Previous | Revised |
|---|---|---|
| Circuit Runner | [Before](LIGHTHOUSE_LOGIC_EVIDENCE/clips/circuit-runner-before.mp4) | [After](LIGHTHOUSE_LOGIC_EVIDENCE/clips/circuit-runner-after.mp4) |
| Fuel Flow | [Before](LIGHTHOUSE_LOGIC_EVIDENCE/clips/fuel-flow-before.mp4) | [After](LIGHTHOUSE_LOGIC_EVIDENCE/clips/fuel-flow-after.mp4) |
| Mechanical Labyrinth | [Before](LIGHTHOUSE_LOGIC_EVIDENCE/clips/mechanical-labyrinth-before.mp4) | [After](LIGHTHOUSE_LOGIC_EVIDENCE/clips/mechanical-labyrinth-after.mp4) |
| Gear Factory | [Before](LIGHTHOUSE_LOGIC_EVIDENCE/clips/gear-factory-before.mp4) | [After](LIGHTHOUSE_LOGIC_EVIDENCE/clips/gear-factory-after.mp4) |
| Power Rush | [Before](LIGHTHOUSE_LOGIC_EVIDENCE/clips/power-rush-before.mp4) | [After](LIGHTHOUSE_LOGIC_EVIDENCE/clips/power-rush-after.mp4) |
| Signal Escape | [Before](LIGHTHOUSE_LOGIC_EVIDENCE/clips/signal-escape-before.mp4) | [After](LIGHTHOUSE_LOGIC_EVIDENCE/clips/signal-escape-after.mp4) |
| Lost Memories | [Before](LIGHTHOUSE_LOGIC_EVIDENCE/clips/lost-memories-before.mp4) | [After](LIGHTHOUSE_LOGIC_EVIDENCE/clips/lost-memories-after.mp4) |

Gear Factory's previous clip comes from the older silent Journey recording. The new baseline bypassed that optional restart. The other clips use the two continuous films. Short extracts can include adjacent gameplay.

[Session receipts](LIGHTHOUSE_LOGIC_EVIDENCE/receipts.txt) show six services each issuing one completed and one reward_committed event. The three Power Rush sessions issued no award. The long recording predates the final distinction between partial, interrupted and watch_closed receipts, the cumulative work units and two spoiler-safe labels for the starter and archive. Do not use its generic cancellation labels as final behavior.

[Final Act V Continue replay](LIGHTHOUSE_LOGIC_EVIDENCE/watch.mp4) · [Timeline](LIGHTHOUSE_LOGIC_EVIDENCE/watch.txt) · [Meter](LIGHTHOUSE_LOGIC_EVIDENCE/Watch-final.jpg) · [Actual closing event](LIGHTHOUSE_LOGIC_EVIDENCE/closure.txt)

Starting from the earned flood checkpoint, assisted generation sustained the light. The display separates 99% stored from 6.78 times capacity generated across repeated discharges. No manual accuracy was shown. A5-B04 closed the watch at score zero with no puzzle award. The player reached credits and the menu again. Nine targeted checks cover scoring, bad inputs, reset, concurrent discharge accounting presentation and competitive timing. A manual successful End turn, damage interruption and each partial transfer still need individual end-to-end trials.

## Restoration and regression

[Restore comparisons](LIGHTHOUSE_LOGIC_EVIDENCE/checkpoints.txt) contain 176 passing assertions and zero reported failures across 23 earlier and 23 current snapshots. The 38 positioned comparisons reported zero displacement and zero heading difference. The eight act starts had no saved spawn. Their raw 26.707 m and 180° differences compare authored spawns with unused defaults. They are excluded from position matching. Independently inspect floor placement on those entries.

Compared saved flags, health, inventory membership, equipment, stamina, fuel, charge, doors and current tasks where applicable. [Editor checks](LIGHTHOUSE_LOGIC_EVIDENCE/validation.txt) include 34 story beats, six transitions, 29 objectives, 34 guidance states, 25 interior routes, movement, audio and save hardening. Checks include backup, failed writes, slot recovery and offline cloud selection. These are selective assertions. Exact AI pursuit, locker occupancy, every intermediate repair, every historical schema and complete cloud round trips through Unity remain unverified. No existing player slot was used.

## Connected Survival

The final [Maven run](LIGHTHOUSE_LOGIC_EVIDENCE/network/maven.txt) passed 24 tests. Separate protocol clients contacted a local Spring Boot process using PostgreSQL. [Live results](LIGHTHOUSE_LOGIC_EVIDENCE/network/network.log) report 452 HTTP requests, median 4.70 ms and P95 17.82 ms, companion authorization, hints, emergency lifecycle, seven races, Beacon Survival, daily play, 16 boards, filters and duplicate protection. [Recovery](LIGHTHOUSE_LOGIC_EVIDENCE/network/recovery.log) covers revocation, cloud contention, isolation, room recovery, reconnect and radio deduplication. [Worker sample](LIGHTHOUSE_LOGIC_EVIDENCE/network/workers) includes HTTP executors, scheduling, watch-samples and pool workers. [PostgreSQL statistics](LIGHTHOUSE_LOGIC_EVIDENCE/network/dbcounts) are estimates. Earlier root-level network logs predate the receipt extension.

Clients supplied programmed gameplay events through real interfaces. This verifies protocol handling only. Repeat with signed-in Unity players and the live browser, checking each reported event against what the player sees, including backend loss during a save. Server acceptance cannot independently establish physical player input.

## Editor performance

| Editor checkpoint | Render target | Render callbacks / intervals | FPS | P95 ms | P99 ms | Worst 1% FPS | Worst ms | GC0 |
|---|---|---|---|---|---|---|---|---|
| Act3 | 1280 × 720 | 180 / 180 | 60.0 | 16.91 | 17.00 | 58.6 | 17.12 | 0 |
| Act3 | 1920 × 1080 | 180 / 180 | 60.0 | 17.00 | 19.09 | 49.3 | 21.44 | 0 |
| Act5 | 1280 × 720 | 180 / 180 | 60.0 | 17.13 | 21.09 | 47.3 | 21.17 | 1 |
| Act5 | 1920 × 1080 | 180 / 180 | 60.0 | 17.01 | 17.25 | 52.0 | 21.24 | 0 |

[Frame intervals](LIGHTHOUSE_LOGIC_EVIDENCE/performance.txt) were sampled on macOS at saved storm and finale states after 24 warmup frames. The Editor host was 640 × 480 with the camera rendering to the listed targets. VSync was on, target 60. Each row covers about three seconds. Worst 1% uses the reciprocal of the mean slowest two intervals. Encoding also ran during testing. The worst 21.44 ms frame exceeded budget. These samples cannot certify sustained performance, GC causes, thermal stability, Windows or macOS players. No standalone builds were made.

## Open acceptance work

- Check physical landing signs and landmarks, lost markers at closed doors, and floor routing from unplanned approaches. Guidance code changed. No new scene signage was placed.
- Inspect empty hands, axe defense, finger contacts, hiding camera, lip sync, Crane recognition and the farewell in continuous motion. Existing rigs and voices were retained. No full-body or shoreline animation rebuild was performed.
- Track every Drowned from emergence through pathfinding to submerged retreat. Verify lamp, door, attack and acoustic reactions and safe recovery under simultaneous pressure. Existing automated movement checks cover only part of this.
- Repeat the adverse cases in the device matrix. Verify timed online finishes and legacy saves on actual clients. Treat any mismatch as blocking.
- Recheck the Unity SearchDatabase startup indexing exception and shadow atlas downscaling warnings in the Editor. Neither stopped the recorded campaign.

## First-time player checklist • pending

Give an unfamiliar player a new profile and no route or puzzle guidance. At each task record what changed, why action matters, destination, usable control, expected effect and recovery from failure. Log timestamps, wrong floors, help requests, retries and unexplained waits. Mark any developer intervention as assisted.

- [ ] I — Identify the circuit fault, replace the fuse, transfer fuel and deliberately ignite the lamp.
- [ ] II — Find the tag, operate the lock, follow the prints and explain when leaving cover is safe.
- [ ] III — Explain the failed restart, escape, power the lamp, step away and hide without losing track of charge.
- [ ] IV — Distinguish carrier from recording, play the assembled reel and explain the photograph before reading the final entry.
- [ ] V — Explain the light requirement, identify Thomas's intervention and leave after dawn through credits.
- [ ] Resume after an interruption and recognize the saved objective, supplies and device state without help.
- [ ] Obtain explicit human review of motion, sound, story clarity and overall pacing before sign-off.
