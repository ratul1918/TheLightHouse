# The LightHouse standalone mini-games

The campaign and Main Menu Showcase share seven fullscreen playable challenges. Campaign Interact opens the board on its existing device, and the game applies the result through that device’s normal authority. The frame, gameplay geometry and preview cards are procedural. The world devices retain their production meshes and first-person grips.

## Games and controls

| Game | Challenge | Campaign outcome |
|---|---|---|
| Circuit Runner | Move the pulse through a validated copper maze. Collect three nodes while avoiding moving shorts. | The circuit consumes the physical spare and restores ignition access. |
| Fuel Flow | Place, rotate and pressure-test a limited set of pipes. | The fuel can pours through the live lamp service and stops at capacity or release. |
| Gear Factory | Assemble gears with matching pitch radii and engage the drive. | The starter runs its existing failed restart. The flooded generator stays offline. |
| Power Rush | Match directional notes or hold the assisted crank. | The existing crank spends stamina, emits noise and generates bounded charge while the world continues. |
| Signal Escape | Steer through interference, gather fragments and pass relays. | The Act 4 radio locates the authored cellar signal. |
| Mechanical Labyrinth | Enter the service combination and rotate the board to guide the ball. | The reserve shackle opens. Fuel stays in the cabinet until collected. |
| Lost Memories | Inspect and splice four strips, listen to Marta and confirm with Stop. | The recorder commits A4-B03 and opens its existing ledger investigation. |

The [design specification](docs/minigames/MINIGAME_DESIGN_SPECIFICATION.md) lists the input, level definitions, algorithms and failure conditions. The [reward contract](docs/minigames/MINIGAME_REWARD_CONTRACT.md) describes capacity, idempotency and compatibility with existing saves.

## Integration

The shared screen takes one control lease and releases it on Escape, focus loss, catch or teardown. Player movement and attacks remain governed by that lease. The world clock, threats and beacon continue under their existing owners. First-person grip cues can render during the modal when it owns the only control lease. The physical key uses its original hold and turn. The opening radio call, reading, hiding, doors, pickups and the five-act story use their existing authorities.

Showcase instantiates a disposable station, runs the same challenge and reward code, then tears down the station. A dedicated demonstration label distinguishes the result. Showcase navigation includes pause, restart, previous and next, and a collapsible explanation. [Architecture](docs/minigames/MINIGAME_ARCHITECTURE.md)

## Academic backend

Authenticated Unity clients publish lifecycle telemetry over the existing bounded WebSocket path. Spring Boot validates identifiers and records queue admission separately from durable persistence. Two fixed Java workers write through the existing transactional writer. PostgreSQL deduplicates UUIDs per authenticated account. Local challenge rewards remain available offline. [Faculty demo](docs/demo/MINIGAME_ACADEMIC_DEMO_RUNBOOK.md)

## Verification

- The full scene builder regenerated Main Menu and all five acts in a disposable Unity 6000.6.6f1 project. The regenerated owners mapped to all seven challenges. The scripted desktop regression passed all nine groups, including the 34 canonical beats, interior routes and save checks. [Bindings](docs/reference-previews/standalone-minigames/regenerated-bindings.txt) · [Desktop regression](docs/reference-previews/standalone-minigames/editor-regression.txt)
- Java 21 ran 11 Maven tests on H2 and 11 on PostgreSQL 16. The socket integration exercised simultaneous authenticated submissions, invalid input, account isolation and resubmission after reconnect. Both named workers committed rows. Repeated IDs for an account added zero rows. [H2 trace](docs/reference-previews/standalone-minigames/backend-h2.txt) · [PostgreSQL trace](docs/reference-previews/standalone-minigames/backend-postgresql.txt)

- The authenticated native ARM64 Metal input tour completed all seven Showcase boards. It solved Fuel Flow while Spring Boot was stopped, then drained the client queue on reconnection. PostgreSQL recorded 21 rows, with one start, completion and reward per game. Unity received server queue acknowledgments. Returning to Main Menu left in-memory campaign state and slot hashes identical, with zero campaign story or checkpoint events. [Native input](docs/reference-previews/standalone-minigames/native-showcase.txt) · [PostgreSQL rows](docs/reference-previews/standalone-minigames/unity-postgresql-rows.txt) · [Unity receipt check](docs/reference-previews/standalone-minigames/unity-receipt.txt)
- A native offline Act 1 run played Circuit Runner at the lamp, collected the existing fuel can, tested and solved Fuel Flow, poured 60.0 L and committed A1-B06. [Act 1 input](docs/reference-previews/standalone-minigames/native-act1.txt)

- The focused Play Mode storm test confirmed real crank noise, stamina use and Crane navigation. The existing catch sequence closed the board, Retry re-armed the committed storm checkpoint, and Escape restored input. A separate finale fixture recorded all fourteen live advances under weak light and recovered the beacon. [Power Rush](docs/reference-previews/standalone-minigames/live-power-rush.txt) · [Fourteen Drowned](docs/reference-previews/standalone-minigames/finale-fourteen.txt)

- The same native campaign resumed from the earned Act 2 checkpoint through Continue. It used the real reserve, crank, radio, recorder and room-key interactions, committed the storm and finale objectives, and reached the final ledger, credits and Main Menu. The continued run took 704.7 seconds with zero deaths or retries. All fourteen Drowned were active at A5-B02. The two native runs observed 32 story beats. The separate scripted pass exercised all 34, including A3-B05 and A3-B08. [Native route](docs/reference-previews/standalone-minigames/native-campaign-continue.txt) · [Final ledger](docs/reference-previews/standalone-minigames/real-act5-ledger.png) · [Credits](docs/reference-previews/standalone-minigames/real-act5-credits.png)

- A separate authenticated world test opened Gear Factory at the actual generator through Interact, submitted an empty gear train, solved the board and committed A3-B05 while the generator remained flooded. The fixture started Daniel at the generator approach. [World Gear Factory](docs/reference-previews/standalone-minigames/world-gear-factory.txt)
- The authenticated lantern pursuit replay lured Crane upstairs with Power Rush and recovered ordinary movement from the cabinet with 13.32 m of separation. It committed A3-B09 and reached Act 4. The extra descent waypoint timed out during the transition. An earlier connected descent ended in a catch. Both local socket tests used a disposable QA player configured for loopback. [Connected lantern replay](docs/reference-previews/standalone-minigames/connected-lantern.txt) · [Connected catch](docs/reference-previews/standalone-minigames/connected-courtyard-attempt.txt)

## Native timing and visual evidence

The 8 GB MacBook Air M3 recorded all seven boards at 1280 × 720 Low with a 60 FPS cap. During the video capture the board averages ranged from 48.44 to 54.67 FPS, with median intervals of 16.68–16.72 ms and P95 of 32.46–49.53 ms. The fixture recorded managed heap size and wall-frame intervals. Mono did not expose a usable allocation delta in this run. These samples include screenshot encoding and scripted interaction. The sustained 60 FPS gate remains open. [Native timing](docs/reference-previews/standalone-minigames/showcase-filming-profile.csv) · [Actual gameplay clips](docs/reference-previews/standalone-minigames/README.md)

The foreground native route sampled both board and first-person intervals. Act 1 averaged 55.93 FPS with a board open and 59.18 FPS in ordinary play. The continued Act 3 samples averaged 24.34 and 23.45 FPS respectively, with P95 of 72.21 and 75.63 ms. Act 5 averaged 23.24 and 21.61 FPS, with P95 of 73.91 and 72.92 ms. The scopes cover different moments in the same route, so the integration cost still needs a matched comparison. Peak sampled resident memory was 528.44 MiB in the continued run. macOS reported no recorded thermal warning in the before and after probes. The CSV carries median, P95, P99, 1% lows, available CPU and GPU times, loading windows and GC counts. [Campaign timings](docs/reference-previews/standalone-minigames/native-campaign-profile.csv) · [Memory and thermal probes](docs/reference-previews/standalone-minigames/native-memory-and-thermal.txt)

## Implementation files

- [Board implementations, input and transaction bridge](Assets/_Project/Scripts/MiniGames/)
- [World dispatch and Showcase](Assets/_Project/Scripts/UI/Devices/)
- [Device binding validation](Assets/_Project/Scripts/Editor/StandaloneMiniGameBindings.cs)
- [Input fixture and campaign adapter](tools/minigame-showcase/qa/standalone/)
- [Backend telemetry](server/src/main/java/com/thelighthouse/server/telemetry/) and [Flyway V6](server/src/main/resources/db/migration/V6__mini_game_event_identity.sql)

Sustained Low and Medium performance, native Windows DX11, the complete campaign video and human acceptance stay open. The native route used an earned Continue between Acts 1 and 2. [Test matrix](docs/qa/STANDALONE_MINIGAME_TEST_MATRIX.md) · [Desktop requirements](LIGHTHOUSE_CROSS_PLATFORM_60FPS_REQUIREMENTS.md)

## Reproduce the native QA

Copy the Unity project to a disposable folder. Set the product name to end in `Native Campaign QA` so saves use a separate profile. Run the [campaign adapter](tools/minigame-showcase/qa/standalone/stage_campaign.py) against that copy and install [LivingQaBuild](tools/living-environment/qa/LivingQaBuild.cs) in its Editor scripts. Execute `TheLightHouse.Editor.LivingQaBuild.Build` with `LIGHTHOUSE_QA_PLAYER` pointing to a temporary app.

Launch the temporary ARM64 Metal player at 1280 × 720. Set `LIGHTHOUSE_STANDALONE_GAMES_QA` to a capture folder for the Showcase input tour, with optional `LIGHTHOUSE_MINIGAME_FILM=1` for sampled gameplay frames. Use `LIGHTHOUSE_PHASE8_CAMPAIGN_CSV` in a separate run for the normal-input campaign. Set `LIGHTHOUSE_STANDALONE_CONTINUE=1` to replay from an earned checkpoint through the real Continue button. `LIGHTHOUSE_STANDALONE_GENERATOR=1` includes the optional flooded restart branch.

Use a development player for the authenticated loopback demonstration. `LIGHTHOUSE_MINIGAME_ONLINE=1` enables the authenticated Showcase probe. With `LIGHTHOUSE_MINIGAME_OUTAGE=1`, stop the disposable server when the probe writes `stop-request` and restart it with the same database and signing key on `restart-request`.
