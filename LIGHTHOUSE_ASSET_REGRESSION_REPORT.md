# Phase 13B · regression and evidence

**Review status — open.** The tests used isolated Unity 6000.6.6f1 Editor projects on an 8 GB Apple M3, generated test identities and a separate PostgreSQL database. The keyboard and mouse came through the Input System using a scripted route driver. Neither a human playthrough nor a standalone test is implied. No user save was used as a write target.

## Integration gates

| Cumulative changes | Restore samples | Result |
|---|---:|---|
| [Vegetation and coastal geometry](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/group1.txt) | 6 | Passed |
| [Add architecture finishes](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/group2.txt) | 6 | Passed |
| [Add furniture](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/group3.txt) | 6 | Passed |
| [Add terrain and material layers](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/group4.txt) | 6 | Passed |
| [Add sky](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/group5.txt) | 26 | Passed |
| [Revised crown and HUD pass](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/final.txt) | 26 | Passed, including live cloud checks |
| [Initial cabinet detailing](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/fittings.txt) | 26 | Passed, including a second live cloud check |

These are cumulative smoke checks, not the entire test suite repeated after each group. The broader tests ran against integrated changes. A later [repeat](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/hardware.txt) correctly identified six upright lockers after excluding a bed, coal bin, crate and alcove, then failed to create a capture directory under disk pressure. That attempt is not counted as a pass. The second Editor was removed from subsequent profiling. Editor Search also logged an index error during import, independent of the game assertions.

## Checkpoints and play

The 26 snapshots include start states and committed states in all acts. Initial spawns can intentionally differ from saved poses. See individual deltas, task names, angles, door totals, fuel, charge and inventory in the matrix files. Testing included a manual slot-two save, inventory removal and yaw perturbation in the test copy, torch and beam restoration, damaged health of 55, and an interrupted transfer that restored 10.42 L in the tank and 54.58 L in the can. During a protected hold the write was rejected. Live account tests checked a receipt during chart discovery, cloud-only restoration and three concurrent slot uploads with 51, 52 and 53 HP. The [scripted checks](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/checks.txt) add damaged-file fallback, failed-write recovery and Retry. This is not a compatibility audit of every historical save or a full AI and cinematic replay comparison at every checkpoint.

[Interior tests](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/interior-routes.md) cover 25 routes. [Movement probes](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/movement.md) and 52 movement and AI assertions supplement them. The first [normal-speed attempt](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/normal.txt) selected a diagonal through Keeper south return. A physics probe found the existing wall at the turning point. The [fixture](tools/minigame-showcase/qa/standalone/stage_campaign.py) now routes the can through the cottage and gate. The repeat physically reached the lamp, transferred fuel, lit it separately and entered Act 2. No wall, collision, NavMesh or door was removed. The baked diagonal remains a risk for other automated path consumers.

The [continuous movie](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/Campaign.mp4) is a silent Play Mode recording from an earlier integrated pass, 11,581 sequential frames at 12 fps, 960 × 540, 16m 05s. The simulation used fixed 1/24 s steps captured every other frame. Its [input trace](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/film4.txt) shows 32 distinct events, five acts and the credits return. It skipped conditional A3-B05 and A3-B08. The QA driver used the available intro skip button. Registration was automated through the client. No claim of an uninterrupted manual account-creation journey is made.

## Connected checks

[Backend suite](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/maven.txt) passed 23 tests. The game connected to a real local Spring Boot instance on port 18134. [API checks](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/api.txt) exercised permissions, assistance, private, public and daily configuration, 16 boards, duplicate handling and difficulty separation. The 450 HTTP requests had a 6.67 ms median and 51.16 ms P95. These are protocol tests. [Recovery](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/recovery.txt) covers cloud contention, isolation, reconnect, ticket consumption, logout and radio deduplication. [Concurrency](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/stress.txt) reached 50 live clients, 700 expected pings with none missed, 149 writes, and 48.35 ms P95 ping. [Java thread samples](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/workers.txt) include telemetry workers, connection pooling and HTTP request workers.

[Browser](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/watch.png) · [Socket updates](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/operator.log) · [Unity](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/crossing.txt) · [Database](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/database.txt)

A second browser account joined the authenticated watch with approval, replied to the emergency, sent radio traffic and used the circuit hint. The operator deliberately left during Act 1. The run remained assisted. This does not demonstrate an operator present for every chapter. The accelerated movie run’s server record stopped at 17 ranked beats. The storm minimum is 85 seconds in [Boards.java](server/src/main/java/com/thelighthouse/server/connected/Boards.java). The recorded simulation ran faster than wall time. No validation threshold was weakened to accept it.

## Device results

[Two-client replay](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/Challenge-pair.mp4) · [Client A](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/host.txt) · [Client B](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/rival.txt) · [16 persisted attempts](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/attempts.csv) · [Cross-check](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/paired.txt)

The two Editor clients used different accounts and one server. The 1920 × 540 split-screen review samples two 960 × 540 feeds at roughly three timestamps per second. The verifier checked matching starts and configuration, two distinct places, completion, score and mistakes against PostgreSQL, plus absence of campaign saves or story progress. Device results are client-reported and server-checked. They are not an independent simulation of every action.

| Challenge | Winner | Runner-up | Scores | Errors |
|---|---|---|---|---|
| circuit-runner | Testbdbffc35 | Test0248a704 | 3 / 3 | 0 / 0 |
| fuel-flow | Test0248a704 | Testbdbffc35 | 6 / 6 | 1 / 1 |
| gear-factory | Testbdbffc35 | Test0248a704 | 1 / 1 | 1 / 1 |
| power-rush | Testbdbffc35 | Test0248a704 | 9161 / 9154 | 0 / 0 |
| signal-escape | Test0248a704 | Testbdbffc35 | 6 / 6 | 0 / 0 |
| mechanical-labyrinth | Test0248a704 | Testbdbffc35 | 3 / 3 | 0 / 0 |
| lost-memories | Test0248a704 | Testbdbffc35 | 4 / 4 | 0 / 0 |
| beacon-survival | Testbdbffc35 | Test0248a704 | 9429 / 9426 | 0 / 0 |

## Normal-speed assisted run

[862 timestamped samples](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/Connected-review.mp4) · [event trace](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/crossing.txt) · [Unity profile response](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/profile.json) · [PostgreSQL rows](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/database.txt)

The corrected input route ran for 1,018.1 seconds wall time, including menu actions, with 970.19 seconds of simulated play. The review stream preserves the time between sampled screenshots, roughly one per second. It cannot show smooth motion. The connected test used the build of the scripts before the final refrigerator, cover filtering, hint-level and radio UI adjustments.

| Scope | Server elapsed | Evidence |
|---|---:|---|
| First Light | 2m 54.389s | Meal, radio, circuit, shed, line, separate ignition |
| Night Watch | 3m 23.163s | Reserve, cellar, wet trail, lock, noise, sight and knock |
| Storm | 2m 58.391s | Power Rush, a catch, normal Retry, lantern-level cover and light recovery |
| Keeper | 2m 55.487s | Pages, radio, tape, ledger, key, photograph and last entry |
| Until Dawn | 4m 31.086s | 14 Drowned, light maintenance, protection, dawn, farewell and departure |
| Story | 16m 42.558s | Completed, eligible, assisted, one death and one retry |

The profile returned five splits, Story and survival records. The cloud row ended at A5-B06, version 75, 100 HP. The server counts 30 required events because it excludes four conditional storm events from ranking. The Unity trace contains 32 distinct events and repeats A3-B07 across the retry. A full scripted pass checks all 34. The main route physically used six devices. Gear Factory is conditional.

## Performance

[Frame-level evidence](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/performance.md) includes sparse actual GPU samples, memory and draw counts. The normal-speed capture logged an Act 2 interval of 20,735.54 ms in the instrumented Editor. This is an unresolved stall. The trace alone cannot separate recorder, Editor, memory pressure and game costs. It must not be removed from the results. Play without capture and a standalone hardware test remain necessary. No standalone certification is claimed.

The [final serial restore run](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/reviewed.txt) passed all 26 samples after the disk failure. It included the final six upright cabinets and enamel shell. The capture camera was rendered into a 1920 × 1080 target. These figures compare 150 samples per scene, with capture and Editor overhead.

| View | P95 before → after | Worst frame before → after | Median draws before → after | Peak allocated before → after |
|---|---|---|---|---|
| Act 1 pier | 16.62 → 16.56 ms | 16.85 → 16.86 ms | 2,986 → 2,941 | 455 → 588 MiB |
| Act 3 crank | 16.65 → 17.79 ms | 23.12 → 30.36 ms | 1,041 → 1,076 | 450 → 581 MiB |

Main thread median was near 16.70 ms across these samples. Only five positive GPU samples per scene were available. Their medians changed from 32.05 to 40.09 ms at the pier and 42.13 to 38.39 ms in the storm. The data is too sparse to establish sustained GPU time or attribute a difference solely to dressing.

## Final follow-up

The repeated [integrated checks](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/final-checks.txt) passed 34 scripted events, 29 objectives, six transitions, five chapter ends, 25 routes, 52 movement and AI assertions, save hardening and structural sound checks. These ran after the last HUD and geometry edits. The [radio test](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/radio.txt) separately verified invite expiry and recall with a live authenticated socket. The dashboard and paired competition suite were not rerun after that presentation-only change.

A separate offline Continue at A3-B04 let the lamp extinguish. [Four figures reached the door and triggered A3-B08](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/dark2.txt). [Dark courtyard recording](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/Dark-courtyard.mp4). A name collision in the first temporary darkness driver prevented compilation. The rerun qualified the driver method and passed. Two A3-B02 offline descents at 24 simulation steps per second ended in catches. [First descent](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/Stair-catch.mp4) · [second trace](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/stairs2.txt). No enemy, damage or detection rule was changed.

[Successful generator descent](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/Generator.mp4) · [Event log](LIGHTHOUSE_VISUAL_ACCEPTANCE_GALLERY/evidence/stairs3.txt). Restoring A3-B02 via Play Offline → Continue, crouching down the spiral at 60 simulation steps per second and interacting with the starter produced Gear Factory completion, score 1, one reward commit and A3-B05. The check stops at the starter. It does not prove an uninterrupted generator-to-lantern return while pursued. The different timing changes encounter opportunities. Two catches and one success cannot establish the cause of the difference. The branch movie samples every fifth simulation frame.

The combined runs observed all 34 distinct events through input and all seven campaign device types. This is aggregate coverage. Per-device cancellation, failure, simultaneous cloud conflict, enemy interruption and recovery were not exhaustively crossed with every act and difficulty.
