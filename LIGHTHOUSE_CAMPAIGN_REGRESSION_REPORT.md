# Phase 13E / F · Regression record

Unity 6000.6.6f1, macOS Metal, batch Play Mode with device audio disabled. The test copies have distinct product names, local guest slots and an isolated save directory. No release players were created.

## Coverage

| Exercise | Observed result | Evidence |
|---|---|---|
| Solved campaign | 33 unique callbacks, seven devices, two deaths, two Retry actions, ending and menu return | [Film](LIGHTHOUSE_PHASE13EF_GALLERY/Journey.mp4) · [input](LIGHTHOUSE_PHASE13EF_GALLERY/input-extract.txt) |
| Alternate storm branch | Continue on earned A3-B04. Remaining in darkness led to four at the door and A3-B08. Combined coverage 34 of 34 | [Second run](LIGHTHOUSE_PHASE13EF_GALLERY/Darkness.mp4) · [events](LIGHTHOUSE_PHASE13EF_GALLERY/dark.txt) |
| Editor campaign contract | 34 beats, six transitions, 29 objectives, death/retry and epilogue. 34 HUD cursor states, five clears and hint rebinding. All 25 route checks passed, movement/AI reported zero failures | [Checks](LIGHTHOUSE_PHASE13EF_GALLERY/checks.txt) |
| Checkpoints | 50 assertions passed. 20 current and 10 earlier snapshots were loaded into scenes. Checked saved pose where present, HP, meal, owned items, applicable lamp state, circuit, storm, story and doors. Malformed story flags were rejected | [Comparisons](LIGHTHOUSE_PHASE13EF_GALLERY/reload.txt) |
| Crane | 85 assertions including lure, release, farewell, skip, boarding and completed Continue | [Fixture](LIGHTHOUSE_PHASE13EF_GALLERY/CraneEncounterValidation.txt) |
| Service suite | Local PostgreSQL and Spring Boot, 450 HTTP calls. Median 4.54 ms, P95 17.81 ms. All 16 board filters, isolation, duplicate and out-of-order checks passed | [Network log](LIGHTHOUSE_PHASE13EF_GALLERY/network.log.txt) |

The two Act V entry records contain no saved spawn. The logged 26.707 m and 180° compare the authored spawn to unused zero coordinates. The test only checks pose when hasSpawn is true. Current and earlier A5-B01 and B03 snapshots restore fourteen. A5-B04 and the new B05 restore zero. Attempted manual overwrites during the hold were rejected. The separate Crane fixture covers the completed ending. Tests restore committed checkpoints. They do not serialize every submerged pose, partial footstep or cinematic frame.

## Equipment results

| Station | What actually changed |
|---|---|
| Circuit Runner | Three terminals, one circuit receipt |
| Fuel Flow | Six routes, one transfer receipt, physical ignition afterward |
| Mechanical Labyrinth | Three lock stages, one reserve receipt |
| Gear Factory | One diagnosis, flooded generator retained across Retry |
| Power Rush | Two storm sessions and one finale session generated charge. Closing the station logged cancellation after accumulated charge had committed |
| Signal Escape | Six points, one recovered signal |
| Lost Memories | Four reconstructed sections, one playback receipt |

[Receipt order](LIGHTHOUSE_PHASE13EF_GALLERY/events.tsv) documents the exercised sessions. No repeated one-shot receipt was observed. Full per-device failure, cancellation, retry, enemy interruption and concurrent cloud replay combinations remain open.

## Connected Survival

An isolated PostgreSQL cluster ran on loopback with fresh QA accounts and the existing Spring Boot jar. The [worker snapshot](LIGHTHOUSE_PHASE13EF_GALLERY/workers.txt) shows two telemetry workers, Hikari and multiple concurrent HTTP workers. [Database estimates](LIGHTHOUSE_PHASE13EF_GALLERY/dbcounts.txt) come from pg_stat_user_tables after the workload. They are approximate live tuple counts. The [WebSocket recovery checks](LIGHTHOUSE_PHASE13EF_GALLERY/ws.log.txt) exercised a browser-protocol client and an authenticated second socket, profile, three slots, contested saves, authorization, single-use tickets, watch updates, emergency requests, logout, reconnect, radio deduplication and exit replay. The first concurrent attempt timed out at six seconds. A repeat allowed twelve seconds and passed. Cause remains unisolated.

The HTTP client submitted test progress through the real service. Its board checks establish protocol behavior. The offline film was never posted as a ranked run. No new Unity-to-dashboard joint campaign, external internet test, server restart, full multi-client race certification or cloud upload from the filmed guest session is claimed. Backend implementation and fairness rules were unchanged.

## Remaining gates

An Editor startup SearchDatabase indexing exception and punctual shadow atlas warnings were logged. The first temporary QA copy later lost package references. A fresh copy with the production manifest compiled and ran the follow-up tests. The campaign recording predates the final reach completion guard, duplicate door signal guard and distant arm relaxation. These were checked separately. Silent runs cannot establish voice, footstep or music quality. Manual HUD legibility, pathfinding through occupied cover, per-device failure coverage, performance qualification and personal visual review remain open.

### Recovery follow-up

The [station fixture](LIGHTHOUSE_PHASE13EF_GALLERY/station-recovery.txt) passed fuse and fuel, reserve lock, and pursuit through the open crank panel followed by a staged catch and Retry. The first starter check failed because its old expectation demanded two noise events from a single-use starter. The actual interaction guard blocks the second press. [MiniGameValidation](Assets/_Project/Scripts/Editor/MiniGameValidation.cs) now checks for exactly one noise, explanation and commit after the first action and verifies unchanged counts and a closed panel after a second press. The focused starter and radio reload rerun passed. This was a correction to the test. No gameplay reward or enemy hearing logic was changed.

The final batch compilation used the production script tree after removing capture helpers and their test-only assembly access. The watch validator exited with code zero for all 34 cursor states, five completions, settings and the rebound hint. All 11 video files report a single 1920 × 1080 video stream. The gallery contains 25 selected frames plus original capture stills.
