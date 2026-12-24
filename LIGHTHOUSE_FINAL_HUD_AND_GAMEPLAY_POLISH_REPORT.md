# The Lighthouse — HUD and gameplay polish

## Visual review

Both frames show the warm meal objective near the tower entrance. Camera pose and interaction frame differ.

| Previous | Revised |
|---|---|
| ![Previous HUD](Logs/FinalPolish/before.jpg) | ![Floating HUD on reload](Logs/FinalPolish/restored.jpg) |

[Old opening](Logs/FinalPolish/before.mp4) · [1080p investigation and storm](Logs/FinalPolish/connected1080.mp4) · [Continue and ending](Logs/FinalPolish/recovery720.mp4) · [Evidence and cloud acknowledgement](Logs/FinalPolish/evidence.jpg)

These are local Unity Editor captures from automated play. The movies are silent time samples at roughly 1.33 to 4 source frames per simulated second, repeated for playback. They show route and HUD state. They cannot establish animation smoothness, audio timing or actual frame pacing. The 1080p route includes failed storm detours. The main footage predates the last contrast tuning, additional save validation and suppression of repeated chapter and torch notices. The revised still is from the final reload pass.

## Changes

- Normal navigation, prompts, notices and survival indicators use floating text and restrained colour. The minimap, subtitle backing and physical device screens retain their own treatment. Gameplay settings include higher contrast. Thin gold captions can still lose contrast outdoors.
- The bottom left groups current health, stamina when relevant and acoustic segments. The duplicate stamina display was removed. Exhaustion and recovery use live values. NoiseHeard drives the meter and NoiseRegistered distinguishes detection. No new detection thresholds were introduced.
- The live task fades in from chart state. Confirmations follow actual actions. The centre prompt uses the binding, and torch guidance is conditional. During an encounter survival directions take priority. The chart feeds Coastguard briefing text without granting any operator control.
- [Chapter map and pacing review](LIGHTHOUSE_CHAPTER_1_AND_3_EXPANSION_REPORT.md) and [checkpoint comparison](LIGHTHOUSE_CHECKPOINT_INTEGRITY_REPORT.md) describe the new steps, restoration order and coverage gaps.

## Verification scope

[Backend tests](Logs/FinalPolish/backend.txt) · [Story and save probes](Logs/FinalPolish/scripted.txt) · [Earlier input routes](Logs/FinalPolish/routes.txt) · [Gear and photograph](Logs/FinalPolish/targeted.txt)

The scripted campaign verifier checks 34 beats, six transitions, 29 objective checks, Retry and the ending. The Java suite passed 23 tests including save, competition recovery, telemetry and world events. The Unity client used a disposable authenticated session and a live socket against local Spring Boot. A separate account verified cloud recovery. Six devices were used in campaign play. Gear Factory was exercised separately with a fixture opening the panel and simulated mouse input. Power Rush is a continuous device and can log a committed benefit before cancellation.

No timing rules or mandatory beat set changed. Leaderboard fairness, operator approval and radio, challenge isolation, achievements and ratings still need a combined multi-client replay. No standalone player, production database or human acceptance is claimed. No scene or main branch changes were made.

## Editor performance

[Frame rows](Logs/FinalPolish/frames.tsv) · [Calculation](Logs/FinalPolish/metrics.py) · [Output](Logs/FinalPolish/full-metrics.txt)

Simulation advanced by 1/24 s per frame. Duration is last minus first scene timestamp. Control counts movement-enabled or mini-game-open frames. Locked counts the complement including camera and transition time. These are proxies for active and waiting time. A player can stand still while control is available, particularly while waiting for fuel to fall in Act 2. Rounding and the first frame account for small differences.

FPS uses wall-clock frame intervals in the instrumented Metal Editor including capture, logging and loads. The 1% low is the inverse mean of the slowest 1% of frame intervals. The image export sizes are independent of the Editor game view. These results miss sustained 60 FPS. They cannot isolate the HUD cost or qualify release hardware.

| Act | Sim s | Control s | Locked s | FPS | 1% low | Median ms | P95 ms | P99 ms | Worst ms | Frames over 33.33 ms |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| I | 182.04 | 128.12 | 53.96 | 57.05 | 17.21 | 16.67 | 22.51 | 34.04 | 447.62 | 56 |
| II | 171.58 | 135.54 | 36.08 | 57.05 | 19.73 | 16.67 | 23.63 | 34.40 | 465.47 | 63 |
| III | 103.92 | 86.54 | 17.42 | 56.91 | 18.05 | 16.66 | 24.72 | 32.96 | 385.84 | 22 |
| IV | 201.25 | 178.75 | 22.54 | 56.88 | 21.13 | 16.66 | 25.48 | 34.48 | 452.03 | 93 |
| V | 260.62 | 225.33 | 35.33 | 57.40 | 26.56 | 16.66 | 24.23 | 33.52 | 179.54 | 69 |

## Fresh connected campaign

[All five acts at 720p](Logs/FinalPolish/full720.mp4) · [Authenticated input trace](Logs/FinalPolish/connected.txt)

The automated input route finished in one session with zero deaths and zero retries, 403.0 wall seconds and 957.92 simulation seconds including menu time. The last frame buffer flush can omit up to 59 frames. The client saw 14 active Drowned, played the farewell, closed the final ledger and returned from credits to Main Menu. It registered 32 distinct beats. Optional A3-B05 was verified in the separate generator test. Optional A3-B08, courtyard filling, has scripted coverage only in this pass.

## Human checks still open

- [ ] Read the default and high-contrast objective against dawn sky, lamp glare and dark masonry.
- [ ] Locate the spare, complete the fuel transfer and identify the separate ignition action without coaching.
- [ ] Judge the wait for reserve fuel and the tradeoff between the storm stairs and the dynamo.
- [ ] Check the loudness warning against footsteps and Crane’s actual response.
- [ ] Confirm slot readability and control return on a real keyboard after Retry and Continue.
