# Connected Survival regression • 18 December 2026

[Play recordings](docs/reference-previews/paired/index.html) · [Full evidence directory](docs/reference-previews/paired/)

## Method and results

Unity 6000.6.6f1 Editor on Apple Silicon, separate disposable project copies and product names, Java 21 Spring Boot on loopback and isolated PostgreSQL 16. The drivers used game actions via Unity Input System keyboard and mouse events. They read state to select controls, navigate and time actions. Authentication, approval and radio actions called production client methods. These are automated play sessions. The clips use 960 × 540 camera captures with UI, sampled about every 1.1 seconds in story and 0.32 seconds in competitions, encoded silently at 6 and 4 fps respectively. They cannot establish lip sync, sound quality or normal-speed animation acceptance.

- Paired Editors finished Circuit Runner, Fuel Flow, Gear Factory, Power Rush, Signal Escape, Mechanical Labyrinth, Lost Memories and Beacon Survival. The verifier matched both clients’ starts, configurations, scores, mistakes and podium places against 16 database rows. Both clients reported campaign isolation. A further two-player Fuel Flow run verified 2.0 L each after bounding the ranked transfer. See round2.csv, round3.csv, verified.txt and both pairs of client logs. Earlier driver failures are retained in initial.txt.
- The baseline generator descent ended after three catches. The alternative route used upstairs cover. A recorder-to-ledger input immediately after the tape result failed twice. The driver now waits for release before reaching, checks the reader and retries only while the beat is uncommitted. The assisted player opened the ledger on the first post-release press. No story gate was removed.
- Offline play started with Play Offline, established the logbook link, stopped at the ledger and resumed from A4-B03 via Continue. The link survived. One subsequent death and Retry were recorded. The player reached the photo and diary, the fourteen-Drowned hold, dawn, farewell, boat ledger, credits and main menu. See off1.txt, offline.txt and the two guest clips.
- Assisted ranked play finished on Easy in 949.378 server seconds. The operator joined from Chrome, received approved telemetry, acknowledged radio, responded to distress and sent Circuit Runner advice. The keeper acknowledged the hint. The operator departed near first ignition. The assisted category persisted for all five acts. The actual Act IV catch and checkpoint retry remained on the same timer. The private profile returned crew=true and seven personal badges plus a story record. See connected5.txt, acts.csv, boards.csv and save-watch.csv.
- Java passed 19 tests. The final Unity project validation passed nine groups, including the scripted 34-beat, 29-objective check, death and retry, ending and epilogue. Real connected play encountered 32 unique beats. A3-B05 and A3-B08 did not occur. They are situational rather than required by the server. No missed beat or reward was injected.

## Recorded chapter reports

| Act | Assisted local grade/time | Server split in seconds | Deaths / retries | Evidence | Optional |
|---|---|---:|---|---:|---:|
| I | A 2:42 | 164.827 | 0 / 0 | 1 | 1/2 |
| II | A 2:42 | 170.254 | 0 / 0 | 0 | 1/2 |
| III | B 1:39 | 103.131 | 0 / 0 | 0 | 1/2 |
| IV | B 3:52 | 241.313 | 1 / 1 | 6 | 1/2 |
| V | B 4:11 | 269.797 | 0 / 0 | 0 | 1/2 |

The assisted Editor had already started when the Power Rush correction landed. Its report preserves the original undercount. The later solo run used the correction. The offline finale also counted the retained charge and recorded S with two optional objectives. Server splits include time outside individual scenes. Retry never restarts the server clock.

## Network and concurrency

The filtered watch.txt shows changing chapter counters and devices. browser.txt contains the browser socket observations. PostgreSQL assistance.csv shows radio at revision 192, acknowledgement at 196, response at 199, resolution at 204, device hint at 291 and keeper acknowledgement at 296. The observed 846 ms radio-to-ack interval includes browser automation. It is not a transport-only latency measurement. At 15:29:03 local time the watch-samples worker persisted revision 190 while lh-send workers distributed storm events. See server.txt and threads.txt. The database survived the service restart and V11 migration. editions.csv separates old and new runs.

## Outstanding acceptance

The generator detour, courtyard crowd milestone, illuminated trail and all seven campaign jobs in a single run remain open. Master Mechanic was not unlocked. The two-player match suite preceded the final journal edits. Public/private/daily variants, long disconnects, live JWT restart recovery, cloud conflict restoration, injury-direction feedback and all deduction combinations still need a fresh end-to-end pass. Browser draft retention during overlapping submissions was syntax-checked after the exchange. The Unity search index produced an Editor-only out-of-range exception during startup in some copies. No gameplay stack was present in that trace. This work does not qualify a standalone build or constitute human approval.

## Final unassisted acceptance

The [fresh ranked run](docs/reference-previews/paired/solo.mp4) went from New Game to the credits and back to the menu in one session. The database recorded **900.690 seconds, zero deaths and zero retries** on Easy with no companion. The profile returned crew=false and separate personal bests. It reached all 30 required beats plus A3-B06 and A3-B07. Comparing the two playthroughs does not isolate the effect of assistance. See solo-acts.csv, solo-boards.csv and solo-campaign.txt.

| Act | Solo report | Device count | Optional | 720p FPS / P95 ms | 1080p FPS / P95 ms |
|---|---|---:|---:|---:|---:|
| I | A 2:41 | 2 | 1/2 | 59.91 / 16.90 | 59.81 / 16.92 |
| II | B 2:43 | 1 | 0/2 | 59.43 / 17.03 | 59.75 / 16.97 |
| III | A 1:38 | 1 | 1/2 | 60.01 / 16.84 | 59.94 / 16.83 |
| IV | A 2:56 | 2 | 1/2 | 60.00 / 16.91 | 60.00 / 16.88 |
| V | S 4:15 | 1 | 2/2 | 41.63 / 16.94 | 59.82 / 16.93 |

The 60 FPS target remains open. In Act V after dawn, the 720p sample recorded one **4,928.881 ms** wall interval between captured frames 684 and 685. Another Unity Editor was running validation on the same machine. The trace does not establish the cause. The table retains the stall. Act II peaked at 85.695 ms at 720p. Recheck these areas on an otherwise idle machine before release.

The solo harness periodically assigned the active camera a 16:9 render target without changing quality. Each burst used five warm-up frames then 24 wall-time samples per resolution. There were 288–672 measured intervals per act per target. These are short Editor camera samples. They exclude the cost of a full-resolution native display and do not separately measure GPU execution. The ordinary 640 × 480 Editor window measurements in timing.csv include loading, logging and capture overhead. Device, journal and companion workloads were exercised during play but were not isolated for separate benchmarks. No standalone executable was built.
