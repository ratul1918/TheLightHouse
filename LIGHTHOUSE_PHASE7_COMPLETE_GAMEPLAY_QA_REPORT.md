# The LightHouse · Phase 7 gameplay QA

December 3, 2026, Asia/Dhaka. Baseline commit 74dc801fc on main. Unity 6000.6.6f1 on Apple Silicon, Java 21, Spring Boot 3.4.5 and an isolated native PostgreSQL 16 database. Each Unity run used a separate QA product and save profile. The worktree started clean.

## Verified baseline and scope

The previous phase reported 34 canonical beats, 29 objectives, six transitions, 51 movement/AI assertions, 25 navigation routes, 44 atmosphere checks, 72 focused Crane checks, 13 physical scenarios, 69 pointer assertions, 35 gameplay UI checks, and 13 display/menu checks. It also established authenticated WebSocket and cloud save operation and verified outage recovery during Act 3 cranking. Those prior results are baseline data. The Phase 7 re-runs and gaps are listed below. [Backend baseline](LIGHTHOUSE_BACKEND_NETWORKING_MULTITHREADING_REPORT.md) · [UI and cinematic baseline](LIGHTHOUSE_FINAL_UI_CINEMATIC_POLISH_REPORT.md) · [Campaign test matrix](docs/qa/FULL_CAMPAIGN_TEST_MATRIX.md)

## Fresh offline campaign run

A virtual keyboard and mouse selected New Game, walked the authored routes, opened blocking doors and operated physical controls. The driver read scene coordinates and the baked navigation path to aim and move. It did not reposition Daniel, send story signals, grant items, change timers or alter enemies.

The instrumented run took **133.1 seconds from Play Mode entry to Act 2**, with **zero deaths and zero retries**. It waited for the studio card and natural ferry handoff, walked from the dock to the entrance, entered the cottage, inspected the meal, operated Marta's radio, climbed to the lantern, replaced the burned fuse, switched on A/B/C, descended to collect the real boat-shed can, climbed back and refueled the lamp. First light committed A1-B06 at 126.7 seconds and the normal transition opened Act 2. Earlier attempts stopped when the driver tried to walk through closed doors. The final run opened them through Interact. [Input and timing trace](docs/reference-previews/phase7-qa/fresh-offline-act1.txt) · [Dawn arrival](docs/reference-previews/phase7-qa/continuous-arrival.jpg) · [Dock](docs/reference-previews/phase7-qa/continuous-dock.jpg) · [First light](docs/reference-previews/phase7-qa/continuous-first-light.jpg)

A separate continuous run reached the natural low-fuel A2-B01 milestone at 201.8 seconds and opened the cellar door. Its navigation driver sampled the wrong floor for the shanty trigger. Continuing normally from the same QA save with the downstairs route reached A2-B02 and A2-B03, read the locker tag, attempted the shackle, dialed the correct code and collected the real reserve can. That 84.7-second continuation had zero deaths and no Retry. It stopped before the player-noise beat. [Fresh Act 2 extension](docs/reference-previews/phase7-qa/fresh-offline-act2.txt) · [Continued Act 2 trace](docs/reference-previews/phase7-qa/act2-continue.txt)

A further Act 2 Continue used ordinary movement to produce a sound Crane accepted, then observed A2-B05 when the Drowned advanced and A2-B06 when they knocked. Crane caught Daniel at 52.9 seconds. This was one death with no Retry in that attempt. The separate Act 3 pursuit fixture verified the actual Retry flow. [Act 2 live pursuit trace](docs/reference-previews/phase7-qa/act2-live-pursuit.txt) · [Footprints](docs/reference-previews/phase7-qa/act2-tracks-after-continue.jpg)

A final Act 2 Continue selected the nearest navigable wardrobe as soon as the Drowned advanced. That 52.9-second attempt also ended in a real catch before the driver reached the wardrobe. Safe hiding and the following Act 3 transition remain unverified as part of normal traversal. [Act 2 hiding attempt](docs/reference-previews/phase7-qa/act2-hide-attempt.txt)

## Investigation under a real outage

The isolated Spring Boot service was stopped with SIGTERM during the live Act 4 recording. The scripted setup selected Act 4 and positioned Daniel at authored controls. Normal inputs tuned the radio, collected pages and opened the hidden shelf. The actual socket dropped during playback. Daniel stopped the tape, read and closed the ledger and regained controls offline. The local save contained A4-B03 and five unique pages. The same server and PostgreSQL database restarted, the WebSocket reconnected, and REST returned the exact synchronized checkpoint and revision. Run history still contained one run. The fixture also registered, signed in, uploaded and restored the real Act 1 dock checkpoint, exercised both explicit cloud conflict choices and signed out. [Outage trace](docs/reference-previews/phase7-qa/act4-outage.txt)

## Defects and changes

The hidden recorder emitted gameplay noise before it became accessible. The beacon switch printed a hardcoded E alongside the rebound G and incorrectly presented a tap as a hold. A long recording subtitle also extended underneath the lamp meter. The runtime changes are limited to recorder gating, interaction hint formatting and subtitle layout. Editor QA changes add a fresh normal-input Act 1 driver, focused regressions and a real Act 4 restart case. No authored story IDs, survival thresholds, enemy counts, production scenes or animation assets were changed. [Bug tracker](docs/qa/BUG_TRACKER.md)

## Regression results

| Suite | Phase 7 result |
| --- | --- |
| Saved scenes and regenerated scenes | All nine DesktopReleaseValidation groups passed on both. Main Menu and all five acts regenerated in isolation. The story suite retained 34/34 beats, 29 objectives and six transitions, plus death/retry and ending. |
| Movement, AI, routes and saves | 51 movement/AI assertions and 25 authored interior routes passed. Save hardening exercised missing and corrupt files, backups, legacy and emergency recovery. |
| Environment | 44 staged Play Mode assertions passed. Covered 06:00 arrival, authored afternoon/night/storm changes, rain, thunder delay, predawn and authorized sunrise. |
| Crane | 72 staged encounter assertions passed. Covered both forms, authorized A3-B04, reduced eye flare, protection, kneel/sink, actor retirement and completed Continue. |
| Defensive combat | The established staged harness passed 34 checks for both forms, stamina, durability, obstacle interception, stagger, recovery and equipment. It calls attack coroutines for the hit checks. An exploratory raw-click probe against a staged actor did not establish attack hits. The separate equipment fixture verified a raw-click swing pose. [Defense trace](docs/reference-previews/phase7-qa/defensive-checks.txt) |
| Physical mini-games | All 13 staged input scenarios passed. Held crank noise brought a live Crane up the mesh from 0.23 m to 2.92 m, caught Daniel and entered Retry. An independent Act 5 fixture verified 14 live advances before or during beacon recovery. The staged Act 4 investigation carried through the diary into credits. |
| Survival timing | The isolated Act 3 timer accumulated exactly 90.00 healthy seconds and then transitioned to Act 4. The fixture isolated light and adjusted its test actor's recovery separately from the live pursuit case. The staged Act 5 run reached authorized dawn with its production 75-second requirement. This run used staged approach and controlled stamina. |
| UI and accessibility | 75 pointer checks passed, plus 35 gameplay cinematic/UI and 13 menu/display assertions. Covered inventory equipment authority, reader and pause restoration, photograph cancellation and FOV recovery, shoreline skip, and the 15-second rollback and persistence. Night listening, subtitles and hold-to-crank had independent automated coverage. |
| Audio | The production audio fixture passed. All 65 voice entries reference clips. The 01 ferry, 02 storm and 03 tape recordings measured file peaks of 0.1521, 0.4332 and 0.3044. They did not clip. The tests also verified tape transport cues, foreground priority and pause/resume mix. Headphone and ordinary-speaker listening remain open. |
| Backend | Ten Java 21 Maven tests passed on H2 and another ten passed on PostgreSQL 16. The separate ten-client probe verified concurrent authenticated sockets, independent writes, one run per client and ten owned telemetry rows. |
| Rendered hand contact | All 32 sampled left/right contact checks passed across complete Act 3 and Act 5 dynamo turns. The staged fuel and axe fixtures also passed. |

[Regression log](docs/reference-previews/phase7-qa/regressions.txt) · [PostgreSQL clients](docs/reference-previews/phase7-qa/multi-client-postgres.txt) · [First-person posture report](docs/qa/FIRST_PERSON_HAND_POSTURE.md) · [Listener output](docs/reference-previews/phase7-qa/audio-output.txt)

## Visual and audio evidence

[Eight-second recording from the live dawn ferry game camera](docs/reference-previews/phase7-qa/dawn-ferry.mp4). The clip contains 80 frames at 640 × 360 and has no audio track. The separate listener clip preserves the ferry sound.

| Scene or system | Actual Unity evidence |
| --- | --- |
| Continuous Act 1 | [Ferry](docs/reference-previews/phase7-qa/continuous-arrival.jpg) · [Dock](docs/reference-previews/phase7-qa/continuous-dock.jpg) · [First light](docs/reference-previews/phase7-qa/continuous-first-light.jpg) · [Act 2 entry](docs/reference-previews/phase7-qa/continuous-act2-entry.jpg) |
| Staged early survival | [Reserve lock](docs/reference-previews/phase7-qa/act2-reserve-padlock.jpg) · [Axe animation](docs/reference-previews/phase7-qa/act2-axe-swing.jpg) · [Storm](docs/reference-previews/phase7-qa/act3-storm.png) · [Crane form](docs/reference-previews/phase7-qa/act3-crane-reveal.png) · [Dynamo contact](docs/reference-previews/phase7-qa/act3-dynamo-contact.jpg) |
| Staged investigation | [Radio](docs/reference-previews/phase7-qa/act4-radio.jpg) · [Family photograph](docs/reference-previews/phase7-qa/act4-photograph.jpg) · [Diary](docs/reference-previews/phase7-qa/act4-diary.jpg) |
| Staged finale | [Predawn](docs/reference-previews/phase7-qa/act5-predawn.png) · [Crane protection](docs/reference-previews/phase7-qa/act5-crane-protection.png) · [Sunrise](docs/reference-previews/phase7-qa/act5-sunrise.png) · [Kneel](docs/reference-previews/phase7-qa/act5-crane-kneeling.png) · [Sink](docs/reference-previews/phase7-qa/act5-crane-sinking.png) · [Ferry](docs/reference-previews/phase7-qa/act5-ferry.png) · [Ledger](docs/reference-previews/phase7-qa/act5-ledger.jpg) · [Credits](docs/reference-previews/phase7-qa/act5-credits.jpg) |
| Live network test with staged approach | [Online](docs/reference-previews/phase7-qa/act4-investigation-online.jpg) · [Corrected offline subtitle](docs/reference-previews/phase7-qa/act4-subtitles-after.jpg) · [Reconnected](docs/reference-previews/phase7-qa/act4-investigation-reconnected.jpg) |
| Actual listener recordings | [Morning ferry](docs/reference-previews/phase7-qa/01-morning-ferry.m4a) · [Storm and restart](docs/reference-previews/phase7-qa/02-storm-and-generator.m4a) · [Investigation tape](docs/reference-previews/phase7-qa/03-investigation-tape.m4a) |

## Acceptance

- [x] Fresh ordinary-input New Game, complete Act 1 and authentic transition to Act 2, with no Retry.
- [x] Physical mini-games, real staged pursuit, catch and Retry, focused UI and cinematics, and save hardening.
- [x] Real Unity online account, save conflict choices, Act 4 outage and reconnected cloud synchronization.
- [x] Isolated scene regeneration and complete scripted campaign contract.
- [x] Three verified P2 corrections. The completed fixtures did not reproduce a P0 or P1 defect.
- [ ] An uninterrupted offline or online New Game to credits run with natural traversal and survival. The Act 1 run and later-act fixtures are distinct.
- [ ] Continuous active defensive combat with light, heavy, block, shove and escape against both Crane forms.
- [ ] Human first-visit pacing, representative headphones/speakers listening, and remaining close-up hand and animation review.
- [ ] Remove confirmed unused Play On Awake defaults after auditing the legacy sound emitters. The regression recorded the startup warnings separately from listener output.
- [ ] Target-device frame pacing, sustained 60 FPS and standalone acceptance. Act 5 stalls and Metal URP shader compile time remain in the later desktop phase.

No balance values, survival timers or enemy counts were changed. Stair navigation, input and collision were validated with the designated fixtures. Phase 7 changes remain local. No standalone build or dedicated optimization was run.

## Files and desktop follow-up

- Runtime changes are in SubtitleUI, Interactor, BeaconKnifeSwitch and RecordedTransmitter. Editor changes are in PhaseSevenArrivalValidation, MiniGameValidation and BackendCampaignValidation.
- The event, UI and backend contracts were updated alongside the QA reports. New evidence is under docs/reference-previews/phase7-qa. Scene and production asset files stayed untouched.
- Carry the same story and save fixture into the dedicated desktop phase. Measure scene-load latency and storm, pursuit and finale frame times on Windows DX11 and macOS Metal. Record 1% lows, P95/P99, memory and thermal behavior on the reference M3. Keep the native display, shader compilation and platform acceptance checks separate from the Unity editor results. [Desktop release requirements](LIGHTHOUSE_CROSS_PLATFORM_60FPS_REQUIREMENTS.md)

## Reproduce

In a disposable Unity 6000.6.6f1 project, set a fresh product name ending in Campaign QA and launch TheLightHouse.Editor.PhaseSevenArrivalValidation.Run. Enable LIGHTHOUSE_UI_EVIDENCE to write its camera captures. Run DesktopReleaseValidation in a profile ending in Release QA. Set LIGHTHOUSE_MINIGAME_CHECK to sealed recorder, rebound beacon, or dynamo alignment with MiniGameValidation.Run for the corresponding focused case. To reproduce the live interruption, use BackendCampaignValidation.Run with LIGHTHOUSE_BACKEND_ACT4_OUTAGE=1 in the isolated PostgreSQL setup. [Manual checks](docs/qa/MANUAL_PLAYTEST_CHECKLIST.md) · [Backend runbook](docs/backend/ACADEMIC_DEMO_RUNBOOK.md)
