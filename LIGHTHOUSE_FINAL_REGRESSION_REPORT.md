# Phase 13H | Final regression record

**Automated campaign route passed. Full acceptance is open.** Unity 6000.6.6f1, macOS Metal, isolated QA project and disposable guest profiles. The editor ran muted. Tests did not change the production save directory.

## Campaign and device checks

| Check | Result | Evidence |
|---|---|---|
| Offline New Game through credits | 33 unique callbacks, two catches, two successful Retry actions, final ledger and menu return | [Input receipts](LIGHTHOUSE_PHASE13H_EVIDENCE/input.txt) |
| Optional failure pressure | Continue from earned A3-B04 produced A3-B08 with four figures at the path ends. Combined coverage 34/34. | [Darkness receipts](LIGHTHOUSE_PHASE13H_EVIDENCE/darkness.txt) |
| Contract tests | 34 beats, six transitions, 29 objectives, death and retry, ending and epilogue | [Editor output](LIGHTHOUSE_PHASE13H_EVIDENCE/validation.txt) |
| Guidance and navigation | 34 cursor states, five clears, hint binding, 25 interior routes. Movement and AI suite reported zero failures. | [Checks](LIGHTHOUSE_PHASE13H_EVIDENCE/validation.txt) |
| Fresh pursuit | Crane caught Daniel on the stairs. Retry restored Act 3. Later Daniel hid on the lantern level and the hold completed. Act 4 caught Daniel again after the key turn. Retry restored the unlocked route. | [Journey](LIGHTHOUSE_PHASE13H_EVIDENCE/Journey.mp4) |
| Finale | 14 active figures at flood and protection. Intervention, dawn, walking into the cove, boat prompt, epilogue and menu confirmed. Individual retreat paths remain unscored. | [Events](LIGHTHOUSE_PHASE13H_EVIDENCE/beats.tsv) |
| Save reload | 160 assertions passed. 23 new and 23 earlier scene loads, including malformed flag rejection checks. | [Comparison log](LIGHTHOUSE_PHASE13H_EVIDENCE/checkpoints.txt) |

| Production game | Observed campaign result |
|---|---|
| Circuit Runner | Restored the lamp circuit. Ignition remained separate. |
| Fuel Flow | Transferred 60 L. Entry fuel measured 65 L. The first-light beat fired once. |
| Mechanical Labyrinth | Wrong code denied access. Successful release unlocked the store. Daniel separately collected the can. |
| Gear Factory | The gear test succeeded, the flooded generator stayed offline and the optional beat fired. |
| Power Rush | Started via the world crank. Escape restored control. Charge survived leaving. A restored storm showed 17/90 seconds. The finale showed 0/75 on reopening and 10/75 during the later run. |
| Signal Escape | Recovered the transmission and directed Daniel to the cellar. |
| Lost Memories | Playback and Stop committed the recording and released the hands. |

[Device receipts](LIGHTHOUSE_PHASE13H_EVIDENCE/input.txt) cover the successful route. Each puzzle’s full failure, retry, cancellation, interruption and double-claim matrix remains unverified. No gameplay handler was added to a UI animation.

## Checkpoint scope

The QA harness grouped earned snapshots by act and checkpoint, retained the latest of each and repeated with earlier snapshots from the prior campaign audit. It loaded the real slot into the target scene. A5-B06 was excluded from this reload loop. The ending was verified through play. Synthetic mismatched story flags were limited to test copies.

The comparison checked applicable saved poses, health, meal state, expected inventory membership, committed beat, lamp fuel and charge, generator, circuit, doors, storm seconds and finale presence. A start snapshot without a saved pose uses the authored spawn. The logged delta from an unused zero vector in those rows is not a position comparison. The 38 movement records checked stamina and held-tool state. All had empty hands, so equipped axe and torch restores still need separate testing.

The current actionable task was present after each load. Some saved captions differed from the live guidance, including the old storm wording. A dawn snapshot at lantern height also returned generic pier directions. The final change prioritizes elevation for the descent. The full matrix preceded that last adjustment and the memory hierarchy repair. The later replay starts in Act 4. Exact weather, enemy path, every animation flag, cloud-to-Unity restoration and every individual save version were not exhaustively compared.

## Real connected services

A disposable loopback PostgreSQL cluster and the project’s existing Spring Boot jar served the Python and Node clients in tools/connected. Both services were stopped after testing. No production database was touched.

- [API exercise](LIGHTHOUSE_PHASE13H_EVIDENCE/network.txt) measured 443 requests, median 6.11 ms and P95 86.61 ms. It exercised approvals, isolation, receipts, distress, device assistance, public, private and daily competitions, duplicate handling, difficulty filters and 16 boards.
- [Recovery client](LIGHTHOUSE_PHASE13H_EVIDENCE/recovery.txt) verified live watch messages, single-use tickets, cloud contention, slots, profile persistence, token revocation, reconnect and radio deduplication.
- [Worker snapshot](LIGHTHOUSE_PHASE13H_EVIDENCE/workers.txt) captured the two lighthouse telemetry workers, HTTP executors and connection pool. The snapshot establishes thread presence. It does not measure per-worker throughput.
- [Database statistics](LIGHTHOUSE_PHASE13H_EVIDENCE/dbcounts.txt) included five players, three saves, seven act times and 27 competition results. These are PostgreSQL live-row estimates for the test cluster.

Network clients submitted protocol test events. The offline Unity campaign did not earn these database records. A signed-in Unity campaign with a live browser operator, Unity cloud recovery and end-to-end leaderboard submission remain open. No backend source or authentication logic changed.

## Recording and remaining gates

The QA-only FinalQA driver used Unity keyboard and mouse devices, target-aware path selection and automated puzzle inputs. Time advanced in 1/24 second steps. Every fourth frame was rendered directly at 1920 × 1080 with the gameplay camera, including converted overlay canvases. The [verified file](LIGHTHOUSE_PHASE13H_EVIDENCE/video.json) contains 6,423 frames at 6 fps. It supports sequence review. It cannot qualify animation smoothness, audio, frame pacing or 60 FPS. No standalone benchmark was attempted.

A UnityEditor.Search indexing exception occurred during startup before gameplay. The play sessions continued. Shadow atlas reductions appeared in the Editor log. The dedicated memory replay corrected an off-camera actor seen in the first restored shot. See [before](LIGHTHOUSE_PHASE13H_EVIDENCE/memory-before.jpg) and [after](LIGHTHOUSE_PHASE13H_EVIDENCE/memory.jpg). Final visual, accessibility and unassisted human sign-off remain open.

The [final replay log](LIGHTHOUSE_PHASE13H_EVIDENCE/final-replay.txt) records Continue from A4-B04 through the two remaining Act 4 beats, all six Act 5 beats, the ledger, credits and Main Menu. The [corrected hold](LIGHTHOUSE_PHASE13H_EVIDENCE/active-finale.jpg) appears in the [2,019-frame replay](LIGHTHOUSE_PHASE13H_EVIDENCE/Recognition-to-credits.mp4).
