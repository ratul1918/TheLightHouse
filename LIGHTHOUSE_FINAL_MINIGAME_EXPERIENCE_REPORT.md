# The Lighthouse | Final mini-game experience

17 December 2026 · Unity 6000.6.6f1 · Apple Metal Editor

[Play the seven recordings and compare both voice mixes](docs/reference-previews/device-review/index.html) · [Test excerpts](docs/reference-previews/device-review/validation.txt) · [Device rules](docs/minigames/MINIGAME_REWARD_CONTRACT.md)

## Demonstration route

Use the campaign locations below for story progression. For a short university demonstration, open **Mini-Game Showcase** from the main menu. **How it works** explains each algorithm. The practice copy uses isolated equipment and leaves campaign inventory, checkpoints and story beats alone. The linked videos show that practice route with Unity game sound. They use automated keyboard and pointer events, including timed strokes and drags. They do not show a person walking between locations.

| Act and station | Demonstrate | Expected outcome and recorded result |
|---|---|---|
| I · [Circuit Runner](docs/reference-previews/device-review/circuit-runner.mp4) · lamp panel | Take the spare. Move along the wires to light three rings, avoid the moving shorts and reach the output. | The panel removes the burned cartridge, fits one spare and closes the three switches. Only a live circuit completes the task. Ignition remains separate. |
| I and II · [Fuel Flow](docs/reference-previews/device-review/fuel-flow.mp4) · lamp with a can | Join arrows with the limited pipe rack. Rotate with R. Test for leaks, then watch the pour. | The actual can feeds the tank. Practice delivered 60.0 L. Stop retains the measured amount. Back in Act I, interact with the repaired, fueled lamp to light it. |
| II · [Mechanical Labyrinth](docs/reference-previews/device-review/mechanical-labyrinth.mp4) · reserve store | Match the service tag, then drag or tilt and settle the ball through three catches. | The shackle unlocks. Collect the reserve supplies in the world. Opening the lock alone gives no fuel. |
| III · [Gear Factory](docs/reference-previews/device-review/gear-factory.mp4) · flooded generator | Fit gears between the two shafts and engage the drive. | The restart attempt registers once. The flooded generator stays down by design. The result directs Daniel to emergency power. |
| III and V · [Power Rush](docs/reference-previews/device-review/power-rush.mp4) · dynamo | Match the arrows on the brass line or hold Interact for assisted cranking. Finish after generating power. | The station owns noise, stamina and charge. The recorded timed strokes generated 31.8% of capacity. Further runs require more work. |
| IV · [Signal Escape](docs/reference-previews/device-review/signal-escape.mp4) · radio | Steer between channels to catch three fragments and cross three relays. | The radio locates the signal. The practice hint leads to the cellar. Campaign clues still gate the investigation. |
| IV · [Lost Memories](docs/reference-previews/device-review/lost-memories.mp4) · hidden recorder | Inspect fragments, align torn edges, join the tape, listen and press Stop. | The transmitter confirms recovered evidence after playback. The ledger and family photograph keep their separate gates. |

## What changed

The screens now use a common brass frame, dark instrument surface, equipment preview, task line and resource readout. The controls, status and result stay in consistent positions. The campaign fades in and fades out on Continue. Escape and a catch can interrupt immediately. Cleanup releases the input lock, hand pose, cursor and temporary sound. The existing HUD and minimap stay in place. Prompt text distinguishes a press to open equipment from a sustained physical action. Objective hints cover lamp service, fuel, emergency power, the cellar ledger and dawn evacuation.

In [the mini-game scripts](Assets/_Project/Scripts/MiniGames), CircuitRunner gives the player 50 seconds and warns of the next short. FuelFlow invalidates a tested route after edits. GearFactory previews contact radii. PowerRush shows the timing window. SignalEscape ends an unwinnable sweep on a missed required pickup. MechanicalLabyrinth gives junctions more settling time. LostMemories indicates adjacent matching seams. MiniGameScreen gates terminal input and publishes the result once. MiniGameRewards checks physical ownership and spreads fuse contacts over separate 0.34 s intervals. Closing early preserves completed physical steps.

DanielViewmodel curves the reach and starts recovery at the actual reach distance. Key insertion and rotation ease separately, and the key gauge confirms the unlock. The shared treatment works with existing equipment sockets, door surfaces, pickup poses and inspection animations. It does not add individual finger IK or re-rig the food, photograph or evidence poses. The existing device Foley and character recordings remain in use.

## Boatman listening comparison

[Earlier game mix](docs/reference-previews/device-review/boatman-before.wav) · [Revised game mix](docs/reference-previews/device-review/boatman-after.wav)

The original A5_BOAT_DEPARTURE recording was intelligible. In the earlier ending capture “Sit down” was clear, then “We leave Harrow Rock behind” lost consonants. The line crosses the moving boarding shot. The spatial occlusion path can apply a 900 Hz low-pass filter. The exact obstructing collider was not logged. Boatman.DepartInFinale now centers just this line on the existing source, bypasses its low-pass filter and restores blend, filter state, volume and distance in finally. No second voice, new take or global mixer edit was needed.

I listened to the matched 4.5 s windows starting 16 s into the ending. The second phrase is clearer. In the 1.60–3.55 s segment of each excerpt, the energy ratio of 2–6 kHz to 200–900 Hz rose from −26.2 to −13.2 dB (mono sum averaged, Hann window). This measures the full mix, including ocean, and is supporting evidence only. The earlier WAV came from the existing soundscape review. The new recording uses the same line at frames 390–479.

## Backend and threading

Every station uses the same lifecycle events. Gameplay state belongs to the Unity device. In authenticated play TelemetryReporter forwards MINI_GAME records over the existing WebSocket. Spring Boot [TelemetryService](server/src/main/java/com/thelighthouse/server/telemetry/TelemetryService.java) queues submissions and uses a fixed worker pool for batched persistence. Defaults are two workers, 4,096 queue entries and batches of 128. Queue admission acknowledges receipt. It cannot give fuel, unlock a door or grant evidence. The binding check verified receipt handling and all nine act-to-owner mappings. Java 21 offline Maven tests passed 12/12 with the test database. The recorded sessions were offline. A live authenticated WebSocket outage and PostgreSQL replay were not tested here.

## Validation scope

- The nine Editor groups passed, including level anchors, 25 interior routes, props, campaign, movement and AI, saves, controls, voice resources and spatial audio. Scripted campaign verification covered 34/34 beats, 29 objectives, six transitions, death and Retry, ending and epilogue.
- Thirteen physical Play Mode cases passed through credits. These cover fuse and fuel, reserve lock, torch and axe grips, generator restart, timed and assisted crank, finale dynamo, radio, master audio, pursuit and Retry, refueling under pursuit, Drowned pressure, photograph framing and the investigation. These fixtures stage player positions and can bypass boards. A separate arrival run passed the dock, meal, radio, repair and physical First Light handoff.
- An open crank panel kept emitting noise during pursuit. A staged catch closed it. Separate live contact and Retry passed. The skip and Continue run preserved customization and difficulty. Crane encounter verification passed 77 checks including protection and retirement on Continue.
- The seven MP4s use 1280 × 720 camera capture at 24 fps with stereo AAC from Unity. Audio and video durations differ by less than 20 ms per file. The Editor game view was 640 × 480, so some overlay text is soft. The capture clock is separate from the performance test.
- The [input fixture](tools/minigame-showcase/qa/standalone/StandaloneMiniGameInputQa.cs) now includes an offline LIGHTHOUSE_SERVICE_RETRY mode. The Editor adapter opened every board twice. It cancelled each one after a blocked start, interrupted contact, bad placement or failure. No cancelled attempt emitted a reward. Checks covered the missing spare and seated cartridge, open fuel path, disconnected drive, zero charge, missed radio pickup, wrong combination and empty splice. Power and radio also restarted from the failure screen. On the next tour each board emitted one reward, seven total. Save hashes stayed identical and no campaign beat or checkpoint fired in practice.

## Performance

[Before frames](docs/reference-previews/device-review/frames-before.csv) · [After frames](docs/reference-previews/device-review/frames-after.csv)

One uncaptured Play Mode tour per version, same Mac quality preset and 640 × 480 batch game view. All device frames are included, including the first frame of each screen. Menu samples are excluded. FPS is 1,000 divided by mean milliseconds. Percentiles use nearest rank. The 1% low uses the mean duration of the slowest 1% rounded up to whole frames. The Editor input sampler runs on the main thread. The allocation column returned zero throughout and cannot establish zero allocation.

| Device | Run | Frames | FPS | Median ms | P95 ms | P99 ms | 1% low FPS | Max ms |
|---|---|---:|---:|---:|---:|---:|---:|---:|
| All | Before | 3296 | 59.9 | 16.68 | 16.77 | 17.07 | 42.0 | 82.24 |
| All | After | 3419 | 59.9 | 16.68 | 16.79 | 17.15 | 41.3 | 79.87 |
| Fuse | Before | 286 | 59.8 | 16.67 | 16.81 | 18.51 | 33.2 | 47.75 |
| Fuse | After | 389 | 59.9 | 16.68 | 16.79 | 17.97 | 38.0 | 43.51 |
| Fuel | Before | 388 | 59.5 | 16.68 | 16.77 | 17.39 | 27.1 | 82.24 |
| Fuel | After | 388 | 59.6 | 16.68 | 16.81 | 17.27 | 28.2 | 79.87 |
| Generator | Before | 278 | 60.0 | 16.68 | 16.77 | 19.29 | 43.9 | 28.41 |
| Generator | After | 275 | 59.8 | 16.68 | 16.75 | 17.12 | 34.9 | 49.52 |
| Dynamo | Before | 161 | 60.0 | 16.69 | 16.77 | 17.33 | 40.5 | 32.06 |
| Dynamo | After | 160 | 59.9 | 16.68 | 16.77 | 18.05 | 37.4 | 35.48 |
| Radio | Before | 1150 | 60.0 | 16.69 | 16.74 | 16.79 | 56.5 | 22.90 |
| Radio | After | 1150 | 60.0 | 16.67 | 16.78 | 16.96 | 50.5 | 35.83 |
| Padlock | Before | 502 | 60.0 | 16.67 | 16.83 | 17.07 | 45.3 | 37.74 |
| Padlock | After | 529 | 59.9 | 16.68 | 16.81 | 17.12 | 44.9 | 45.30 |
| Tape | Before | 531 | 59.9 | 16.68 | 16.78 | 16.93 | 46.1 | 40.17 |
| Tape | After | 528 | 60.0 | 16.68 | 16.77 | 16.96 | 50.3 | 30.25 |

Mean rate held at 59.9 FPS. P95 increased 0.02 ms and P99 increased 0.08 ms. The 1% low fell from 42.0 to 41.3 FPS. The generator, dynamo, radio and padlock saw longer worst frames on opening. The longest remaining hitch was 79.87 ms during Fuel Flow. A single tour cannot attribute individual spikes to a code change. The 16.67 ms budget was exceeded on some frames. Sustained 60 FPS, GPU cost, full-resolution play and standalone release acceptance remain unverified.

## Act I recovery and remaining checks

An additional isolated campaign probe used Interact at the lamp, solved the board, pressed Escape after seating the spare, reloaded Act I and reopened the panel. The cartridge was still fitted. The second solve restored the circuit without consuming a second spare. Daniel collected the can, failed the open-line pressure test, corrected it and transferred 60.0 L. The panel released controls and the next press was a separate ignition action. The ordered arrival fixture independently verified a single First Light beat. In the first probe the staging helper disabled the controller and its Move action. The corrected Editor adapter enabled that action for board input. No production input override was needed.

Some batch runs logged an ArgumentOutOfRangeException in UnityEditor.Search.SearchDatabase during startup indexing. The named checks completed. The disposable projects used separate product names, an Editor entry adapter, and game audio capture settings. The test excerpts omit engine stack traces. No production scene, quality preset, backend or save format change was required. No player builds were made.

### Human acceptance remains open

- [ ] Walk the five-act route on the demonstration machine. Check text at presentation distance and confirm each exit restores look, movement and torch state.
- [ ] Review fingers, wrists and props at close range, including the room key, door swing, food, photograph and ledger. The grip checks cover selected anchors only.
- [ ] Repeat enemy interruption and checkpoint recovery at each eligible station. The automated runs covered representative combinations. They did not exhaust every enemy, failure mode, checkpoint and device pairing.
- [ ] Compare the centered farewell against the ocean on speakers and headphones. Confirm the original performance and subtitle timing feel natural.
- [ ] Profile first-open spikes and fuel transfer at the target display resolution. Repeat online with an authenticated test account for the networking demonstration.
