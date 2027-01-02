<h1 align="center">The LightHouse</h1>
<p align="center"><strong>Keep the light burning. Never answer the singing.</strong></p>

![The lantern beam cuts through storm clouds over Harrow Rock. Original main menu artwork.](Assets/_Project/Resources/Interface/WatchCoast.png)

<p align="center">First-person survival horror &nbsp; · &nbsp; Five acts &nbsp; · &nbsp; Unity 6 URP &nbsp; · &nbsp; Rafiur Rahman and teams</p>
<p align="center">
  <a href="#project-status">Status</a> ·
  <a href="#characters">Characters</a> ·
  <a href="#gameplay">Gameplay</a> ·
  <a href="#play">Play in Unity</a> ·
  <a href="#connected-survival">Online modes</a> ·
  <a href="#demonstration">Demo</a> ·
  <a href="#engineering">Engineering</a> ·
  <a href="#integration-results">Test results</a> ·
  <a href="AGENTS.md">Agent handoff</a> ·
  <a href="#credits">Credits</a>
</p>

## Three weeks of radio silence

Thomas Crane has stopped answering calls from Harrow Rock. You arrive on the morning ferry as **Daniel Hale**, the sailor sent to take over his watch. The tower door is unlocked. The lamp is warm. Someone has laid out a hot meal.

Then a woman on the radio greets you by name.

By nightfall, wet footprints lead down to the cellar. None lead back up.

## Project status

**Version 1.0.0 · Playable in the Unity Editor · Desktop release on hold**

The guest campaign runs from the ferry to the credits without a server. For a connected demonstration, start Spring Boot and PostgreSQL, then sign in for cloud checkpoints, operator assistance and timed competition.

| What works | Latest verification · 31 December 2026 to 1 January 2027 |
| --- | --- |
| Five acts, seven mini-games and an ending the player chooses | A simulated player finished New Game → credits → menu twice without errors. One run took 17.6 minutes at normal speed. |
| Hits and death | Crane killed Daniel in two blows in Act II, and a Drowned hand did it in two bites in Act V. Scripted hits covered the other acts. Every Retry started at full health. |
| Mini-games | All seven open. 100 dealt boards of each were played to a solution. |
| Playing without the server | The server was stopped during Act III. The campaign carried on to the credits. |
| Connected Survival | All 35 Java tests passed. 40 simulated keepers shared one server. |

| Before a release | Where it stands |
| --- | --- |
| Windows and Mac builds | None made for this version. The game has only been tested in the Editor. |
| Frame rate | Not proven outside the Editor. See [frame pacing](#frame-pacing). |
| Online play for released copies | Needs a public HTTPS server address in `Resources/NetworkConfig.asset`. Released copies refuse plain HTTP. |
| Owner review | Sound, visuals and Crane’s heavy night swing still need a person to play them. |

**Start here** · [Play in Unity](#play) · [Run a faculty demo](#demonstration) · [Review the evidence](#integration-results) · [Story, API and event contracts](#contracts)

## Characters

| Daniel Hale | The Boatman | Thomas Crane | The Drowned |
| :---: | :---: | :---: | :---: |
| ![Daniel in his keeper jacket](docs/showcase/daniel.jpg) | ![The Boatman holding a lantern on the crossing](docs/showcase/boatman.jpg) | ![Old Thomas Crane in his keeper’s coat and cap](docs/showcase/crane.jpg) | ![A Drowned sailor with white eyes and torn skin reaching for Daniel](docs/showcase/drowned.jpg) |
| A former sailor who still hears the men he left behind. | He knows the crossing and when to turn back. | The missing keeper left a warm lamp and an unfinished watch. | They wait in the shallows. Look away and they move. From the storm on, they take hold. |

**Marta** is the voice on the other end of the radio. She knows the island, the equipment and more about Daniel than he expects.

<details>
<summary><strong>Thomas Crane · The keeper after dark</strong> — Act III spoilers</summary>

The generator falls silent. Across the courtyard, the keeper steps out of the dark as a drowned captain.

| His face at night | The drowned captain |
| :---: | :---: |
| ![Close view of the drowned captain’s face under his cap](docs/showcase/crane-undead.jpg) | ![Front, side and back views of the drowned captain in a torn coat](docs/showcase/crane-night-form.jpg) |

*Model previews.* By day he stands, walks and kneels like an old man. At night his coat swings with his stride and his boots stay planted on the ground.

</details>

## Gameplay

The generator fails in a storm. You can keep the beacon alive by turning the emergency crank, but every turn makes a sound that Crane can follow. Stop to listen and the light starts to fade.

- **You are not armored.** One or two blows kill Daniel. A hit throws blood across the screen and drops him to a knee. When he dies he falls to the floor.
- **The dead take hold.** From Act III a Drowned hand can grab you. Shove it off before it bites, or keep the lamp lit. In Act V they hunt you across the yard and climb the stairs when the lamp goes out.
- **The night does not wait.** Stand still too long and something comes to look.
- **They know your name.** The Drowned call “Daniel” twice and stop. A living person calls a third time. Do not answer too early.
- **The water rises.** The yard floods deeper through Acts III, IV and V. Deep water slows you and makes your steps louder.
- **A shard of the lens** shows the Drowned your eyes cannot see. Its flash stops them for three seconds and costs lamp charge.
- **The house changes** while nobody is looking.
- **The screen stays quiet.** One short goal appears and fades. Press H to see it again. **Settings** can bring back the full display or step-by-step guidance.
- **Difficulty changes the hunters, never the blows.** Nightmare lets Crane hear further, search longer and speak less. Story does the opposite.

| The crossing | First light |
| :--- | :--- |
| [![The tower, cottage and boat shed seen from the pier in Act I](docs/showcase/arrival.jpg)](docs/showcase/arrival.jpg) | [![The lamp ready to be lit in the lantern room](docs/showcase/beacon.jpg)](docs/showcase/beacon.jpg) |
| Learn the route from the dock to the tower while you can still see it. | Carry fuel upstairs, check the feed and ignite the lamp by hand. |
| **The crank** | **The escape ladder** |
| [![The emergency crank beside the lamp during the storm](docs/showcase/crank.jpg)](docs/showcase/crank.jpg) | [![Daniel gripping the exterior ladder at night](docs/showcase/ladder.jpg)](docs/showcase/ladder.jpg) |
| Three turns bring the light through the storm. The second sends you down the dark tower for a spare pin, the third out onto the gallery in the wind. | Take the outside route between the gallery and courtyard when the stairs are unsafe. |
| **The lens shard** | **The grasp** |
| [![A Drowned man on the gallery, visible only through the glass shard](docs/showcase/lens-shard.jpg)](docs/showcase/lens-shard.jpg) | [![A Drowned sailor holding Daniel with both arms](docs/showcase/drowned-grasp.jpg)](docs/showcase/drowned-grasp.jpg) |
| Look through the glass when the gallery seems empty. | Shove it off with the right mouse button. |

[![Crane striking Daniel in the lantern room, with blood across the screen](docs/showcase/crane-strike.jpg)](docs/showcase/crane-strike.jpg)

*Crane lands a blow in Act II. **Settings → Accessibility** can turn the blood off.*

*Gameplay stills are Unity Editor captures from 31 December 2026 and 1 January 2027. Select a gameplay image to inspect it at full resolution.*

### Seven tasks that keep the watch running

| [![Daniel Hale’s wardrobe in character customization](docs/showcase/wardrobe.jpg)](docs/showcase/wardrobe.jpg) | [![Circuit Runner with three contacts on the fuse board](docs/showcase/circuit.jpg)](docs/showcase/circuit.jpg) |
| :--- | :--- |
| Choose Daniel’s clothing and difficulty before boarding. | Restore the auxiliary circuit at the fuse box. |

| Game | What you do | Campaign result |
| --- | --- | --- |
| Circuit Runner | Light three contacts in a woven circuit while sparks follow your path. | Repair the auxiliary circuit with the spare fuse. |
| Fuel Flow | Place and rotate a limited set of pipes, then pressure-test the route. | Transfer fuel from the can into the lamp. |
| Gear Factory | Choose gears and bearings that carry the drive. Every board has more than one answer. | Run the restart procedure on the flooded generator. |
| Power Rush | Match four directional notes or hold assisted crank. | None. In the story Daniel turns the crank by hand, in the room, with Crane behind him. |
| Signal Escape | Find a voice under the static and hold still on it. Something else is on the band. | Trace the transmission to the cellar. |
| Mechanical Labyrinth | Set the cabinet combination and pull the shackle. | Unlock the reserve cabinet so its supplies can be collected. |
| Lost Memories | Join six strips by their tears and by ear, play the line, and confirm with Stop. | Recover Marta’s recording and add it to the evidence journal. |

Practice and online challenges leave story inventory and progress untouched. In the campaign, check the cabinet for supplies after unlocking it.

## Play

Install Git LFS and the Editor version in `ProjectSettings/ProjectVersion.txt`. A shallow clone skips historical revisions of the project.

```sh
git lfs install
git clone --depth 1 --single-branch --branch main https://github.com/ratul1918/TheLightHouse.git
cd TheLightHouse
git lfs pull
```

1. Open the project root in **Unity 6000.6.6f1**. Let the initial import finish.
2. Select **TheLightHouse → Play Game (MainMenu)** in the Unity editor.
3. After the studio introduction, sign in at **Keeper’s Log**, choose **Create account** to register and confirm your password, or use **Offline guest**.
4. Choose **New Game** to dress Daniel, select Story, Survival or Nightmare and board the ferry. **Continue** resumes a checkpoint.

For an existing checkout, save your local work, close Unity, switch to `main`, run `git pull --ff-only origin main` and then `git lfs pull`. The guest campaign works without a server. Use **Settings → Display** for resolution and quality. Confirm a display change within 15 seconds to keep it.

<details>
<summary>Keyboard, mouse and controller</summary>

| Keyboard and mouse | Controller | Action |
| --- | --- | --- |
| W, A, S, D and mouse | Left and right stick | Move and look |
| Left Shift, C, Space | Left stick press, B, A | Sprint, crouch, jump. On a controller sprint and crouch stay on until pressed again. |
| Z and X | Not bound | Lean left and right |
| E | Y | Interact. Hold when the prompt calls for it, such as at the crank. |
| G | D-pad down | Answer a voice that calls your name |
| Right mouse | Right bumper | Shove Crane at close range, or push off a Drowned hand. Each shove in one chase costs more stamina than the last. |
| F | D-pad up | Draw and light the pocket torch, or switch it off and pocket it |
| R while hidden | Left bumper | Hold Daniel’s breath while the inspection passes |
| H | Right stick press | Show the current goal and how to reach it |
| M and left/right arrows | Select | Open the chart and browse discovered floors |
| J | D-pad left | Open the inventory and journal |
| Hold V, then left mouse | Hold left trigger, then right trigger | Look through the lens shard, then flash it. Available after you find it in Act III. |
| P / hold Space during cinematics | Keyboard only | Pause or resume / skip |
| Esc | Start | Pause, back or close the active interaction |
| E, then W/S | Y, then left stick | Mount the emergency ladder and climb |

</details>

## Campaign

Watch the noise meter near Crane. Slow down or crouch to reduce sound. After 15 safe seconds, recovery restores up to 70 HP at 2 HP per second on the default settings. That is not enough to survive two quick blows, so avoid the first one. Use supplies for additional healing. Watch the figures in the shallows and keep the beacon running.

Continue resumes committed progress. Manual saves copy the last committed checkpoint. During a pursuit or siege, finish the immediate danger first. Retry restores a checkpoint after death with full health. Keep a local copy before resolving a cloud conflict. Saves made before version 1.0.0 are copied to the game’s new save folder once, and the originals stay where they were.

<details>
<summary>Five-act route and objectives · contains story spoilers</summary>

| Act | Route and purpose |
| --- | --- |
| I · Arrival | Enter the tower, inspect the meal and radio, repair the circuit and fetch the fuel can from the boat shed. After Fuel Flow, close the result and interact with the lamp to ignite it. |
| II · Night watch | Follow the wet prints and inspect any one of them. Use the radio and cellar clues, open the reserve cabinet and hide from Crane. |
| III · Storm | Follow the generator marker into the utility bay. Return to the lamp when the generator fails and give the crank three turns of 15 seconds. After the first, bar the balcony door. After the second, take the bar off and relight the landing lamp. Pick up the lens shard beside the crank. |
| IV · Truth | Investigate the recording, ledger and family photograph. Follow Crane’s protection through the gate. |
| V · Dawn | Keep the light alive through the siege. Then choose where the lamp points: on Crane, on the door, or on neither. Your choice decides who stands at the shore. Follow the dock marker for the farewell, departure and ledger ending. |

</details>

## Connected Survival

| Mode | Who plays | How it works |
| --- | --- | --- |
| **Story** | One keeper | Play locally as a guest or sign in for cloud saves and timed rankings. |
| **Coastguard Companion** | Keeper and browser operator | Approve a trusted operator to monitor the watch on a live map, answer radio calls, sound the horn and send puzzle hints. Daniel still has to operate the equipment. |
| **Online Challenges** | Competing players | Join public, private or daily challenges. Every racer gets the same board, across seven mini-games and Beacon Survival. |

The server manages room access, countdowns and leaderboards. Unity reports gameplay events. Server timing alone cannot verify every player action.

<details>
<summary>Start the optional Spring Boot server and connect two players</summary>

For a background server on macOS, run `./scripts/keeper-demo.sh start`. Wait for the health check, then open [Coastguard](http://127.0.0.1:8080/coastguard.html) or connect Unity. Run `./scripts/keeper-demo.sh stop` to stop the managed service and database. The packaged server and log live under `~/Library/Application Support/TheLightHouse-Demo`. Run `./scripts/keeper-demo.sh test` for Maven verification using isolated test data.

For the local macOS faculty demonstration with Java 21, Maven and Homebrew PostgreSQL 16, run `./scripts/keeper-demo.sh` from the project root. In another terminal, run `./scripts/keeper-demo.sh records` after boarding. This uses a dedicated loopback database on port 55438. Stop Spring with Ctrl+C and then run `./scripts/keeper-demo.sh stop`. Use one backend at a time on port 8080.

The server uses **Java 21**, **Maven 3.9+**, **Spring Boot 3.4.5**, and **PostgreSQL 16**. Copy `.env.example` to `.env`, choose a local database password, and set `JWT_SECRET` to the output of `openssl rand -hex 32`. Export the settings before launching Maven.

```sh
set -a
. ./.env
set +a
docker compose up -d --wait postgres
mvn -f server/pom.xml spring-boot:run
```

With the editor open, use **Account** to register or sign in. The default development endpoints are `http://localhost:8080` and `ws://localhost:8080/ws`. Set `LIGHTHOUSE_API_URL` and `LIGHTHOUSE_WS_URL` before launch to use another backend. Release players require HTTPS and WSS.

1. Register two different accounts. Start a watch in Unity, then sign in as the operator at [Coastguard](http://127.0.0.1:8080/coastguard.html). Enter the temporary code and approve the operator in the game.
2. Check live telemetry, acknowledge a radio message, request help and send a device hint. The operator cannot complete the puzzle or issue inventory.
3. For a race, join the same challenge from two accounts, wait for the server countdown and compare the submitted results. Use the same difficulty and assistance filters when comparing personal and global records.

</details>

## demonstration

1. **Player journey.** Start the [local backend](#connected-survival), register a keeper, customize Daniel and start Story. At the dock, show the first checkpoint and the objective on the chart.
2. **Physical interaction.** Restore the fuse board in Circuit Runner. Show the repaired circuit, then the fuel transfer and separate lamp ignition. The result panel confirms what changed.
3. **Networking.** Open the Coastguard dashboard with a second account. Approve the operator, move Daniel, exchange a radio message and acknowledge it. Request a puzzle hint. The keeper retains control of the device.
4. **Java concurrency.** During the watch, use `jcmd -l` and `jcmd <server-pid> Thread.print` with the local JDK. Look for the storm scheduler, telemetry workers and room deadlines. Compare live messages with the persisted records from `./scripts/keeper-demo.sh records` when using the demo service.
5. **Recovery.** With a test account and the isolated demo service, stop the server after a successful sync. Reach another checkpoint offline, restart with the same database and wait for synchronization. Confirm the checkpoint with Continue.
6. **Competition.** Use two accounts in a private challenge. Show the shared countdown, finish order and filtered leaderboard. Return to Story and confirm that the challenge did not issue campaign items.

## Engineering

| Location | Responsibility |
| --- | --- |
| `Assets/_Project/Scenes` and `Assets/_Project/Scripts` | Main menu, campaign, input, local state, enemies, objectives and device rewards |
| `server/src/main/java` | Authentication, profile, saves, telemetry, rooms and ranking transactions |
| `server/src/main/resources` | Server configuration, database migrations and browser dashboard |
| `tools/connected` | Multi-client integration and recovery checks |
| `Assets/_Project/Scripts/Audio` and `tools/audio` | Runtime mixing, spatial cues, voice routing and source attribution |
| `Assets/_Project/Scripts/Core/SaveSystem.cs` | Local checkpoint snapshots, atomic replacement, validation and cloud revisions |
| `Assets/_Project/Scripts/Editor` | Unity validation routines and scene tooling |

```text
Unity client ── REST / JWT ── Spring Boot ── PostgreSQL
      └──────── /ws ───────── SessionRegistry ── browser operator
                              WorldClock · telemetry workers · room deadlines
```

Use `/auth` for accounts, `/profile` for customization and `/save` for three account-scoped slots. A stale save revision returns HTTP 409. Resolve conflicting branches explicitly. The WebSocket carries storm and room events. `/v2/ticket` issues a single-use connection ticket. `/v2/rooms`, `/v2/runs/{id}` and `/v2/boards` serve challenges, timed runs and rankings. Keep secrets out of source control.

- Run `mvn -f server/pom.xml test` on Java 21. The suite covers authentication, ownership, save conflicts, WebSockets, and bounded concurrent telemetry. The demo runbook explains how to repeat it against PostgreSQL.
- Run `TheLightHouse.Editor.DesktopReleaseValidation.Run` as a Unity batch execute method in a disposable copy with a product name ending in `Release QA`. The suite checks scenes, campaign beats, navigation, movement, AI, saves, audio, and controls.
- Run `TheLightHouse.Editor.StandaloneMiniGameBindings.Validate` to check the seven campaign device bindings and Unity’s parsing of the server queue receipt.
- Run `TheLightHouse.Editor.MiniGameBoardValidation.Validate` (menu **TheLightHouse → Validation → Mini-game Boards**) to deal 400 seeded boards of each device and play them to the end.

### Where the Java work happens

The [Spring Boot service](server/src/main/java/com/thelighthouse/server) authenticates clients and owns persistence, room permissions and competition timing. Unity owns movement, enemy encounters and the local story. An operator sees the watch through a browser. There is no shared 3D simulation.

| Component | Responsibility | What to observe |
| --- | --- | --- |
| [SessionRegistry](server/src/main/java/com/thelighthouse/server/ws/SessionRegistry.java) | Tracks authenticated sockets in a concurrent map. Bounded workers handle watch samples and race progress. | Player and operator receive messages while HTTP requests continue. |
| [WorldClock](server/src/main/java/com/thelighthouse/server/ws/WorldClock.java) | Schedules environmental updates on `lighthouse-storm-clock`. | Connected sessions receive server weather updates. |
| [Nights](server/src/main/java/com/thelighthouse/server/night/Nights.java) and [TickLanes](server/src/main/java/com/thelighthouse/server/ws/TickLanes.java) | Keep each keeper’s watch on the server and share all connected players between four worker threads. | The night report survives a dropped connection. |
| [RoomClock](server/src/main/java/com/thelighthouse/server/connected/RoomClock.java) | Processes room deadlines on a bounded worker. | Participants share countdowns and race deadlines. |
| [TelemetryService](server/src/main/java/com/thelighthouse/server/telemetry/TelemetryService.java) | Uses a bounded queue and a fixed executor for event processing. | Request handling can continue while workers persist accepted events. |
| [PostgreSQL migrations](server/src/main/resources/db/migration) | Define accounts, profiles, saves, room state, runs and results. | Records survive service restarts and remain scoped to the account. |

## Integration results

**31 December 2026 to 1 January 2027 · Version 1.0.0** · Simulated player and scripted checks in the Unity Editor on an Apple M3. No standalone build was made.

| Area | Result | Evidence |
| --- | --- | --- |
| Campaign | Passed | New Game → credits → menu twice without errors. The guest run took 17.6 minutes at normal speed. The signed-in run used 2.5× speed, with two deaths and Retry. |
| Server loss | Passed | The server was stopped in Act III of the guest run. |
| Devices | Passed | All seven mini-games open. 100 seeded boards of each solved on 1 January, 300 of each on 31 December. |
| Hits and death | Passed, one gap | Scripted hits in all five acts, including Act I falls. Crane killed in two blows and a Drowned hand in two bites. Crane’s single-blow night swing was not seen landing. |
| Shoreline | Passed | About 94 sprint-and-jump walks outward per act. None ended in the sea and every one could walk back. |
| Spring Boot | Passed | 35 Maven tests, 40 simulated keepers and one race against a scripted rival. |
| Not checked | Open | A Windows or Mac build, two Unity players at once, and play over the internet. |

<details>
<summary>Earlier results · 28 December 2026 · V10</summary>

**V10** · Automated Editor and local service tests. The full run used keyboard and mouse input automation. Focused checks also used existing checkpoints and isolated fixtures. Owner audio and visual review remains open.

| Area | Result | Evidence |
| --- | --- | --- |
| Campaign | Passed | Guest New Game through all five acts, farewell, credits and main menu. All 34 final story flags matched. No missing beats across 69 sampled save revisions. |
| Devices | Passed | Circuit Runner, Fuel Flow, Gear Factory, Mechanical Labyrinth, Signal Escape and Lost Memories each committed one reward. Power Rush generated charge during two partial sessions and closed the final 73-second watch. No duplicate completions. |
| Recovery | Passed | Gear Factory cancel and reopen, interrupted Power Rush, two Act III deaths and Retry. The committed beat, torch and fuel can returned with 100 HP. Separate checks covered Continue, safe healing, falling and ladder dismounts. |
| Movement and enemies | Passed in fixtures | 60 movement and AI tests, 47 movement routes, 25 interior routes, 83 Crane encounter checks and 25 protection checks. All 14 Drowned had continuous position tracks on approach and retreat. |
| Audio | Passed technical checks | 258 catalog slots, 55 contact pairs, seven mixer controls, ferry pause, resume and skip. All six 1080p30 review clips decoded with stereo game audio. Recordings and local QA data stay out of clones. |
| Spring Boot | Passed | 24 Maven tests. Separate clients exercised authentication, ownership isolation, operator approval, radio receipts, assistance, distress, duplicate handling and restart recovery. |
| Competition | Passed protocol checks | Seven games plus Beacon Survival, 16 board categories, public, private and daily races. Local clients made 554 HTTP requests at 15.09 ms median and 25.28 ms P95. PostgreSQL statistics showed 18 race attempts and three ranked runs. |
| Live recovery | Passed in one Unity client | The authenticated socket disconnected after the dock sync. The player continued offline. Local and cloud versions both reached 3 after restart. Two simultaneous Unity instances and WAN conditions remain unverified in V10. |
| Performance | **Hold** | The 1% low and frame-time targets were missed. The Editor also logged a SearchDatabase indexing exception before play. It did not interrupt the campaign. |

</details>

<details>
<summary>V10 sound and character changes</summary>

- Replaced speech-contaminated wind and rumble beds. All three Act I Marta transmissions came from the same positional radio with subtitles.
- Tied Daniel’s breath to effort, injury, threat, concealment and recovery. Holding breath suppresses the cosmetic channel. Cosmetic breaths do not create new AI evidence.
- Separated ladder contact sounds from AI noise. The stationary checks were silent. Fuel Flow uses one cap release and distinct valve feedback.
- Adjusted Crane’s strike and protection timing, cabinet sightlines, the farewell camera, the existing humming take and water contact. The voice identity and final dialogue are unchanged. Night silhouettes, finger contact and distant foot placement need owner review.

</details>

### Frame pacing

**31 December 2026.** At 1080p on Medium in the Editor, the game’s own work took 7 to 9 ms on a typical frame and 13 to 19 ms at P95, depending on the act. A 60 FPS frame allows 16.7 ms. Most remaining stutter in that run came from the Editor’s own windows. A standalone build is needed to prove the frame rate.

The V10 figures below are the last full wall-clock measurement. They predate the new environment, characters and `SteadyFrame`.


Unity 6000.6.6f1 Editor on Apple M3 with 8 GiB, Metal, unchanged graphics settings, 1920 × 1080 and a 60 FPS cap. Wall-clock timing includes input automation and offline audio rendering. Video capture was disabled. The 1% low is the reciprocal of the mean duration of the slowest 1% of frames.

| Scope | Average FPS | 1% low | P95 ms | P99 ms | Worst ms | Frames >50 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| V9 campaign | 59.54 | 36.93 | 20.38 | 23.46 | 79.57 | 11 |
| **V10 campaign** | **58.50** | **26.30** | **22.18** | **29.45** | **139.62** | **40** |
| Act I | 54.70 | 16.97 | 29.09 | 36.75 | 139.62 | 26 |
| Act II | 59.63 | 38.78 | 20.62 | 23.62 | 40.89 | 0 |
| Act III | 59.51 | 38.05 | 20.73 | 23.35 | 51.88 | 2 |
| Act IV | 58.53 | 27.49 | 22.66 | 27.65 | 97.28 | 7 |
| Act V | 59.43 | 35.13 | 20.95 | 23.78 | 81.88 | 5 |

The campaign sample includes all 44,488 active frames over 760.51 seconds. Including loading, V10 averaged 58.08 FPS and peaked at 1,476 ms. Peak active Unity allocation was 623 MiB. The busiest frame reached 3,193 draw calls.

The largest active stall occurred at the dock. Eighteen of 40 stalls coincided with major memory faults. None coincided with a GC increment. Save processing, asset loading and host memory pressure need further isolation. GPU timing coverage was only 3.1%. **Standalone performance is unknown.**

## Contracts

The story table is machine-read by `SpatialAudioValidation`. Keep one row per canonical ID in order. Expand the reference sections for spoilers, integration details and development rules.

<details>
<summary>Five acts and 34 story beats · spoilers</summary>

### Story Beat Contract

`StoryDirector` is the only authority that marks beats complete. IDs never change after implementation begins. A trigger is evaluated only after all earlier required beats in the same act are complete.

#### Act 1 — Arrival

Implementation clarification: the low-fuel inspection and boat-shed fuel trip are intermediate interactions before A1-B06, not new beat IDs. Marta's automatic greeting follows the meal inspection per chapter1-script.md and sends Daniel to the lamp. The lamp supplies the boat-shed fuel guidance after the circuit is ready. The cellar shanty and footprints remain Act 2 content and are disabled in the Act 1 scene. Only the first six beats are implemented in StoryDirector's Act 1 asset list.

| ID | Beat | Trigger condition | Unlocks |
|---|---|---|---|
| A1-B01 | Ferry at dawn | New game begins and Intro completes. | Player look; boatman sequence. |
| A1-B02 | Boatman's warning | Daniel reaches the dock marker. | Player movement; island path; objective to reach tower. |
| A1-B03 | Unlocked tower | Front door is opened. | Tower ground floor; meal and radio interactions. |
| A1-B04 | Hot meal | Player inspects the warm meal. | Context clue; radio call becomes available. |
| A1-B05 | Marta knows Daniel | Player operates the radio after A1-B04. | Lamp room access; objective to light the lamp. |
| A1-B06 | First light | Lamp reaches `FuelLit` before the dusk deadline. | Night state; fuel drain; Act 2 eligibility. |

#### Act 2 — Cellar and Stalker

| ID | Beat | Trigger condition | Unlocks |
|---|---|---|---|
| A2-B01 | Fuel runs low | Daniel checks the reserve cellar during Night or fuel reaches the low threshold. | Investigate the sound via the keeper’s house cellar door. |
| A2-B02 | Shanty below | Player enters the cellar audio zone. | Shanty clue; deeper cellar route. |
| A2-B03 | Footprints with no return | After A2-B02, the player focuses and inspects the final print. | Activate Crane at the baked spawn. Leave via the cellar stairs. |
| A2-B04 | Hunted by sound | After A2-B03, Crane accepts player-generated noise with a complete navigation path. | Track sightings in the shallows, including earlier ones. |
| A2-B05 | Figures in the shallows | Player observes a Drowned figure and then looks away long enough for one advance. | Retreat to cover while the approach continues. |
| A2-B06 | Knocking | A figure reaches the front door after A2-B05. | Escalating door-knock sequence; objective not to open the door. |
| A2-B07 | Hide success | After the committed knock sequence ends, remain hidden and uncaught through a fresh breathing interval. | Act 3 transition. |

Act 2 test scene starts directly at Night, with the Act 1 chain already bypassed for testing.
A2-B01 unlocks the cellar. The night lamp requests reserve inspection once, either on a deliberate handle check or at its serialized low-fuel threshold (30 units by default). Both paths use the legacy fuel-low signal. The handle does not remove fuel. The reserve can becomes accessible once the storage lock opens.
A2-B02 reveals the final print's non-blocking focus target. It is available only until A2-B03.
Each required beat is gated by the previous entry in the ordered Act 2 chain. Early Act 2 signals are not buffered.
Each Act 2 figure stays within its initial observation route until seen once. Once observed it can advance when out
of view and the lamp fails, after A2-B04. The knock ends when its timer elapses or the lamp is restored. The hiding
interval starts after that event, including for a player already hidden. Time spent hiding earlier does not count.

#### Act 3 — Storm and Crank

| ID | Beat | Trigger condition | Unlocks |
|---|---|---|---|
| A3-B01 | Storm breaks | A2-B05 is complete and the player returns to the lamp room. | Storm state; heavy weather builds toward the generator failure. |
| A3-B02 | Generator dies | Storm timer expires or the authored lightning strike occurs. | Generator disabled; lamp decay; crank interaction. |
| A3-B03 | Hand-cranked light | Player completes the first effective crank stroke. | Crank-power loop; loud crank noise events. |
| A3-B04 | Darkness advances them | Lamp reaches `Failing` or `Extinguished`, causing a Drowned advance. | Sustained lamp-versus-noise pressure; Act 4 clue access; Crane’s supernatural presentation and darkness checkpoint. |
| A3-B05 | Restart fails | Generator restart is attempted after A3-B02. | Confirms generator is permanently flooded this act. |
| A3-B06 | Crane on the stairs | Crane pauses during a climb after A3-B03. | Footstep warning; lantern-room hiding pressure. |
| A3-B07 | First pulse | High charge is held long enough to pulse after A3-B03. | Demonstrates the lighthouse leash. |
| A3-B08 | Courtyard filling | Configured number of figures reach courtyard path ends after A3-B04. | Courtyard warning. |
| A3-B09 | Storm eases | Three turns of the crank are finished, with A3-B04 complete. | Act 4 investigation; storm pressure stops. |

Act 3 opens at the foot of the tower and the generator fails while the player climbs. Its primary order is A3-B01 → B02 → B03 → B04. B05–B09 are optional/conditional assets,
checked once by StoryDirector after their explicit prerequisiteId; they do not block the primary sequence.
The test scene begins directly in Storm; StormBeats requests B01, and the generator fails after a delay.
For an integrated Night sequence, StormBeats makes B01 eligible after A2-B05 and return to lantern height.
The end condition is three turns of the crank, 15 seconds of turning each (`CrankSiege`), after the first darkness advance. After turn 1 the Drowned strike the balcony door until it is barred. After turn 2 the bar has to come off again and the landing lamp below relit. Turning is heard across the yard and brings the Drowned on. Letting go stops it. `StormSiege` runs both interruptions.

Voices call Daniel by name in Acts II to V (`NishiNight`, timing in `Resources/NishiCalls.asset`). The Drowned call twice and stop. A living person calls a third time. The journal page `the-caller` in Act II gives the rule. Answering the first or second call brings one of them to where he stood, or Crane in Act II. Every call has a subtitle, and no voice blocks a story beat.

The yard floods in Acts III, IV and V (`RisingWater`, depths in `Resources/RisingWater.asset`: 0.1, 0.4 and 0.8 m). Water deeper than 0.38 m slows him to 60% and makes his steps louder. Rooms stay ankle deep behind sandbags (`HarrowFlood`), and the cellar is dry. The large shape under the surface never attacks.

The lens shard lies beside the crank from Act III (`LensShard`). Hold V to look through it at Drowned the eye cannot see. The left mouse button flashes it. A flash stops every Drowned in reach for 3 seconds, costs 10% charge, never takes the lamp below 5% and needs 8 seconds to clear.

After A5-B03 the crank closes and one lamp must serve two men (`KeeperChoice`). Five seconds of beam on Crane saves him and lets the Drowned through the balcony door. Five seconds on the door keeps Daniel safe and Crane walks into the sea. After 20 seconds without an answer Crane walks in by himself. The result is saved with the checkpoint. If Crane is gone, the farewell at the shore is Daniel alone with the lullaby. No beat ID changes.
Retry or Continue from the generator-failure checkpoint restores normal Crane and re-arms storm completion. The A3-B04 darkness checkpoint uses the authored Act 3 entry stance and restores supernatural Crane silently. The turn and its interruption are saved with the checkpoint. Older saves map their healthy-light seconds to the matching turn. Committed A3-B04 carries into later acts, including the protective turn and farewell. Older saves without the darkness beat restore normal Crane.
The transition opens Act 4. The gameplay state starts in Storm and moves to Finale at A4-B06. The peak storm gives way to residual rain and fog. Pursuit and figure pressure ease, and the lamp is stabilized.
Figures still freeze while observed, even when extinguished. Pulse pushes back only unobserved figures,
preserving the existing observation contract.

#### Act 4 — Truth

| ID | Beat | Trigger condition | Unlocks |
|---|---|---|---|
| A4-B01 | The *Marguerite* | Player reads the relevant logbook entry after A3-B04. | Wrecker history; lighthouse-leash clue. |
| A4-B02 | Lighthouse as leash | Player completes the second logbook page or linked inspection. | Hidden-room mechanism. |
| A4-B03 | Marta is a recording | Hidden cellar room opens, the player reconstructs and plays the original line, then confirms it with Stop. | Ledger interaction and the recorded line in the evidence journal. |
| A4-B04 | Daniel was chosen | Player reads his pre-written ledger entry. | Crane's locked room can be opened. |
| A4-B05 | Father and son | After the ledger revelation, player inspects the photograph in Crane’s quarters. | Stalker reinterpretation; final diary interaction. |
| A4-B06 | Crane's bargain | Player reads Crane's final entry. | Finale state and courtyard route. |

Act 4 retains these six stable IDs. Cellar unlocking, signal tuning, hidden-room discovery, key pickup,
and Crane-room unlocking are interaction signals and objective changes inside the chain, not additional beats.
This resolves the implementation request for more granular milestones without renumbering the source-of-truth act.

The direct Act 4 scene starts in `Storm` immediately after its Act 3 pressure test, with the lamp already in
charge mode. Reading the *Marguerite* and leash pages commits A4-B01 then A4-B02; two unique pages also satisfy
the serialized cellar gate. The recorder commits A4-B03, the ledger commits A4-B04, the photograph commits
A4-B05 and unlocks Crane's sealed final entry, and that entry commits A4-B06. `GameStateMachine` transitions
to `Finale` for A4-B06, then the campaign loads Act 5.

The two required pages are reachable in the production cottage. The *Marguerite* page sits on the
keeper-room window bench and the leash page sits on the storeroom floor just before the cellar.
Act 4 replaces the two original greybox positions when loading an older scene with that layout. Their
focus volumes allow normal reading and leave the cellar door's swing clear.
The room key and keeper-selection page sit in the boat shed's entrance aisle, clear of the rowboat cradle.
The lull at the end of Act 3 carries through the descent to the first clue. Crane resumes his patrol
when A4-B01 commits, or immediately when loading a checkpoint where that beat is already complete.

At least six journal pages are placed across the keeper's room, stair landing, storeroom, boat shed, cellar,
and Crane's quarters. Their exact facts are: the *Marguerite* was deliberately wrecked by island wreckers; the
lighthouse is a leash holding the Drowned in the water; keepers are chosen for guilt; Crane offered himself
to the sea for his son and was taken but not allowed to rest. The final entry is unavailable before A4-B05.
The final entry is authored on the nightstand beside the photograph in Crane's quarters. Older scenes with the entry at either former lantern landing position place it on the same nightstand when loaded. Restoring the A4-B05 checkpoint restores a standing spot in the quarters, the journal's diary access and Crane's protective behavior.

#### Act 5 — Dawn

| ID | Beat | Trigger condition | Unlocks |
|---|---|---|---|
| A5-B01 | Courtyard floods | Player enters the authored courtyard volume in Act 5. | Finale pursuit; Drowned courtyard formation. |
| A5-B02 | Hold the light | Beacon is healthy for 32 accumulated seconds after entering the courtyard. | Crane's protective route and door slams. |
| A5-B03 | Crane remembers | Crane reaches a valid protective lure point and issues the lure. | Dawn countdown. |
| A5-B04 | First light | Finale objective completes and dawn threshold is reached. | `DawnReached`; Drowned retreat; Crane doorway block. |
| A5-B05 | Last line | Daniel reaches the dock trigger and Crane completes the lullaby. | Crane's rest; morning boat transition. |
| A5-B06 | The next keeper | The morning ferry departs and the player closes the ledger epilogue. | Ending and credits. |

These six IDs already cover every requested Finale phase, so no additional IDs were added. `FinaleDirector`
maps Flood to A5-B01, completion of the authored Hold duration to A5-B02, Crane's intervention/lullaby to
A5-B03, DawnController's completed lit interval to A5-B04, the shoreline sequence to A5-B05, and the boat-ledger
epilogue to A5-B06. `StoryDirector` publishes `DawnReached` only after committing A5-B04.

The direct Act 5 scene starts in `Finale` with charge mode active at 0.18. Fourteen Drowned figures press the
courtyard while Hold progress raises their advance cadence; observed figures still freeze. The act opens at the head of the pier, where Act IV
ends, so Daniel crosses the flooded yard while Crane holds the nearest figures back. After A5-B01 the
player has a 55-second approach window to climb to the crank. The first effective crank stroke or expiry of
that window arms the ordinary extinguished-beacon failure rule. A courtyard checkpoint restore grants the
same approach window. The Drowned advance throughout the approach and the 32-second hold remains in force.
Crane protects Daniel through his slams and lures, carrying forward `CraneHerding` and `PostRevealMode`.
A5-B04 disables catch pressure and opens the dock route. A5-B05 resolves Crane at the
shoreline, and A5-B06 transitions `Dawn` to `Ending`. Continue from A5-B04 resumes the
shoreline farewell. A completed A5-B06 save restores Crane already retired.

The cellar's authored lock releases at A2-B01 in Act 2 and at the existing Act Four Gate in Act 4. It remains locked during Act 1 and is available in Acts 3 and 5. The tower front door is held by the knocking sequence while it is active in Act 2.

</details>

<details>
<summary>Backend API reference</summary>

### Backend API reference

Authenticate with a Bearer token. Save requests are scoped to the authenticated account and the selected slot, where omitted slot means slot 1 for existing callers. Revisions are assigned by the server. A stale revision returns 409 with the current copy. Unity keeps local and server revision counters separate. Cloud and local branches that differ require an explicit choice.

WebSocket uses the existing JSON envelope over TCP. Unity, bot clients and protocol tests send credentials in the Authorization header. Deployment access logs must redact query strings and credentials.

| Method and path | Authorization | Behavior |
| --- | --- | --- |
| POST /auth/register | Public | 201 with token. 400 invalid input, 409 duplicate. |
| POST /auth/login | Public | 200 with token. Wrong credentials return 401. |
| GET /auth/me | Bearer | 200 with current username. |
| POST /auth/logout | Bearer | 204, persist revocation and close that session’s sockets. |
| GET /save?slot=1 | Bearer | 200 with checkpoint, server revision and update time. 404 for absent owner/slot. |
| PUT /save?slot=1 | Bearer | 200 with saved checkpoint. 400 invalid data, 409 stale revision, 413 body beyond the limit. |
| GET /runs?page=0 | Bearer | Up to 25 own records in descending start order. |
| POST /runs/start | Bearer | Starts a run with a server UUID. |
| POST /runs/{id}/end | Bearer | Completes owned run. Foreign run returns 404. |
| POST /telemetry | Bearer | 202 accepted, 400 invalid, 503 full. |
| GET /actuator/health | Public | Service and datasource health without detail. |
| GET /admin/stats | Explicit ops credential | Disabled by default. |



Incoming WebSocket types include SESSION_CONTEXT, CHECKPOINT, BEAT_REACHED, LAMP_STATE, NOISE_EMITTED, NOISE_BATCH, PLAYER_HID, DEATH and PING. LAST_WORDS carries only the number of a fixed phrase. Server types include STORM_STATE, PRESSURE_DELTA, RADIO_MESSAGE, FOGHORN, LAST_WORDS, STORY_BEAT, CHECKPOINT_SAVED and PONG. The per-socket positive sequence rejects replay in that connection. Legacy clients may use sequence zero. CHECKPOINT_SAVED acknowledges a game event. Only a successful cloud PUT or an identical current server copy acknowledges database save persistence.

##### Mini-game telemetry

POST `/telemetry` accepts `MINI_GAME` with an object containing `eventId`, `sessionId`, `gameId`, `mode`, `outcome`, `attempt`, `score` and `durationSeconds`. IDs are UUIDs. Game IDs are `circuit-runner`, `fuel-flow`, `gear-factory`, `power-rush`, `signal-escape`, `mechanical-labyrinth` and `lost-memories`. Mode is `campaign` or `showcase`. Outcomes are `started`, `completed`, `failed`, `cancelled` and `reward_committed`. HTTP 202 records queue admission. WebSocket `MINI_GAME_RECEIPT` carries the submitted event ID and `queued` or `queue_full`. Persistence can be confirmed from the database after worker commit.

#### Keeper profile

Authenticated `GET /profile` returns the current principal's preferences. The default is original clothing and Survival. Authenticated `PUT /profile` replaces all five fields and returns the stored values. Missing fields and out-of-range indices return 400. The server identifies the owner from the token.

```json
{"jacket":1,"sweater":4,"trousers":5,"boots":3,"difficulty":0}
```

Palette order is Original, Atlantic, Pine, Oxblood, Ochre, Slate. Difficulty order is Story, Survival, Nightmare. The WebSocket sends `PROFILE_SAVED` with payload `{"status":"saved"}` after commit. The ferry can depart upon a successful REST response even when the socket is disconnected.

Concurrent POST /runs/{id}/end requests serialize on the owned run. One succeeds and all later attempts return 409. A run outside the signed-in account returns 404. DATABASE_PASSWORD must be supplied by the operator.

Native clients use a Bearer header for /ws. Browser operators present a one-use ticket through the coast.v2 WebSocket subprotocol. Query string credentials are no longer supported. Credentials must not appear in request URLs or evidence files.

</details>

<details>
<summary>Development and desktop release rules</summary>

#### Code rules

- Write C# under the `TheLightHouse` namespace.
- Give each script one responsibility.
- Place scripts in `Assets/_Project/Scripts/<System>/`.
- Use Unity's new Input System; do not add legacy `Input` API usage.
- Expose tunable values through serialized fields instead of magic numbers.
- Communicate between systems with the contracts in `the Game Event Contracts appendix`; prefer events over direct references.
- Add comments only when logic is non-obvious; do not narrate straightforward code.
- Treat the contracts in this README as source-of-truth contracts. Update the contract before changing behavior.
- Do not edit Unity scene files unless the user explicitly assigns scene work.

#### Weekly rules

- Always keep a playable build.
- Fix a broken build before starting new features.
- Deliver vertical slices that run end to end.
- Greybox with boxes and placeholders before adding art.
- Cut scope early when a weekly slice is at risk.

#### Desktop release requirements

- Ship Windows x86-64 as TheLightHouse.exe with the complete Unity data folder and runtime libraries. Validate on Windows using DirectX 11. Qualify DirectX 12 separately before offering it.
- Ship TheLightHouse.app with a native Apple Silicon Metal build. Produce a Universal Apple Silicon and Intel app when modules and native dependencies support both slices. Preserve bundle permissions and verify the packaged app outside Unity.
- Target sustained 60 FPS at a 16.67 ms frame budget on an 8 GB MacBook Air M3 at 1280 × 720 on optimized Low and Medium, and on documented suitable Windows hardware. Verify gameplay frame pacing and memory on each standalone player.
- Run the storm, live pursuit, the fourteen-Drowned finale, scene loading and extended gameplay. Record mean FPS, median/P95/P99, 1% lows, CPU and GPU times where available, peak memory, GC stalls and thermal behavior. Keep release acceptance open until measured.

</details>

<details>
<summary>Game Event Contracts · implementation history</summary>

### Game Event Contracts

#### Crane navigation at act entry

Acts 3–5 start with Crane present. His serialized NavMeshAgent binds during actor initialization, after the scene surface has registered its baked data and before patrol or checkpoint restoration. Act 2 still activates Crane at the authored footprint beat. A restored farewell can retire the agent for the remainder of the scene.

#### Hiding feedback

The act HUD shows the breath percentage and exit control while `PlayerHidden` is true. `BreathChanged` updates the displayed percentage. The indicator accepts no input.

#### Voice System Additions

- `DialogueRequested: Action<DialogueLine>` queues dialogue in the active scene. An optional audio source anchors speech to a world object. The runtime voice database resolves authored lines by text and speaker when a clip has not been supplied.
- `VoiceLineStarted: Action<VoiceLine>` and `VoiceLineEnded: Action<VoiceLine>` report when a catalogued line begins and ends. Spoken lines and their subtitles advance together. Skipping the boatman's dialogue stops the current take. Story-driven act transitions let queued dialogue finish before loading the next act, up to the configured wait.
- One foreground dialogue line plays at a time. Ambience and sound effects duck during speech. Ongoing environmental vocal sounds use their own spatial emitters and do not emit additional AI noise from the dialogue queue.

#### Shared level and HUD additions

- `FlashlightToggled: Action<bool>` reports effective torch illumination. The FPV controller is the sole publisher for a hand rig; the legacy controller delegates to it. Holstering and disabling cut illumination immediately; flicker cannot relight a pocketed torch.
- `TorchEquippedChanged: Action<bool>` reports draw completion or the start of holstering. The torch is owned from scene start but stays pocketed with its light off. F or D-pad Up draws and lights it, then switches it off and pockets it on the next press. Inputs are ignored during transitions, pause, reading, or unlocked cursor UI.
- `RoomEntered: Action<RoomEnteredEvent>` is published by `RoomTrigger` when the player enters a generated room volume. The immutable payload carries stable `RoomId`, display-safe `DisplayName`, and integer `FloorLevel`. HUD subscribers may show a temporary room/floor label; it is not a minimap and does not own progression.
- Noise, stamina, lamp, objective, inventory, checkpoint, journal, and interaction HUD elements remain presentation subscribers to their existing owning events. HUD settings never suppress gameplay events.

#### Act 5 additions

- `FinalePhaseChanged: Action<FinalePhaseChangedEvent>` publishes the current `FinalePhase` (`Flood`, `Hold`, `CraneIntervenes`, `DawnCountdown`, `Escape`) and normalized phase progress. `DrownedManager` uses Hold progress only to raise its serialized pressure multiplier.
- `DrownedLureRequested: Action<DrownedLureEvent>` carries immutable world `Position` and `Radius`. Crane's protective slams and courtyard route publish it; DrownedManager redirects only unobserved figures in range.
- `CheckpointReached: Action<CheckpointReachedEvent>` carries stable checkpoint `Id` and world `Position`. SaveSystem writes JSON at Finale entry and Dawn-countdown entry.
- `DawnThresholdReached: Action<float>` is published by DawnController after its authored duration. StoryDirector consumes it, commits `A5-B04`, and then remains the sole gameplay publisher of `DawnReached` with the elapsed duration.
- `LedgerEndingRead: Action` announces that the boat ledger epilogue was completed after departure. BoatEnding also requests the `next-keeper` story signal; StoryDirector alone commits `A5-B06`.

`SaveSystem` serializes act/scene, checkpoint ID and position, collected item IDs, journal page IDs,
completed beat flags, and accessibility/sensitivity/volume options to `Application.persistentDataPath`.
`DawnReached` stops pressure and starts every active Drowned figure's water-return/sink routine.
The watched-figure freeze contract remains in force during Finale pressure and Crane lures.

#### Act 4 additions

- `PageRead: Action<PageReadEvent>`: `LogbookJournal` publishes the immutable page `Id` and `StoryFlag` when a collected page is opened. `ActFourBeats` translates approved flags into story signals; `StoryDirector` remains the only beat publisher.
- `LedgerRead: Action<LedgerReadEvent>`: the ledger publishes its stable `EntryId` once. The guilt flashback is a presentation subscriber and does not own progression.
- `ReadingStateChanged: Action<ReadingStateChangedEvent>`: reader and journal UI publish `IsReading`, `ThreatSpeed`, and `LampDecayFactor`. Player movement/look are locked so movement noise is zero; time, Crane, Drowned, and lamp simulation continue. Crane locomotion and Drowned advance cadence use the threat multiplier. Lamp charge decay uses the decay factor.

Act 4 story signals are `marguerite`, `lighthouse-leash`, `cellar-unlocked`, `signal-tuned`,
`hidden-room-found`, `marta-recording`, `daniel-chosen`, `crane-key-found`,
`crane-room-unlocked`, `father-son`, and `crane-bargain`. Intermediate signals update gates and objectives;
only the six canonical `A4-B01`–`A4-B06` IDs in the Story Beat Contract above are committed as beats.

`PageReadEvent` fields are readonly `string Id` and `string StoryFlag`. `LedgerReadEvent` contains readonly
`string EntryId`. `ReadingStateChangedEvent` contains readonly `bool IsReading`, `float ThreatSpeed`, and
`float LampDecayFactor`. Default reading threat speed is 0.35, reading lamp decay is 0.30, and each newly
read page grants 0.08 normalized charge once. These are authored in `ActFourSettings`.

#### Act 3 additions

- `NoiseHeard: Action<NoiseEmittedEvent>`: only NoiseManager publishes this routed, immutable payload.
  NoiseEmitted remains the raw producer event. PlayerAction identifies player-operated world sounds. StalkerAI now consumes NoiseHeard
  in all slices. NoiseManager preserves the original radius when no NoiseMasking is installed.
- `Thunder: Action`: StormController announces thunder after a lightning delay.
  NoiseMasking opens a 3-second window, applying a 0.25 multiplier before NoiseManager forwards player and
  player-operated crank sources to NoiseHeard. Generator, knocking and Crane's own sounds are not masked.
  Example: a 20 m crank pulse becomes a 5 m hearing radius before Crane's hearing curve. Raw debug gizmos remain 20 m.
- `LampChargeChanged: Action<float>`: LampController publishes normalized 0–1 charge for the gauge/end condition.
- `LampPulse: Action`: LampController publishes after charge exceeds 0.85 for 3 seconds, with a 15-second cooldown.
  DrownedManager pushes back unobserved figures by one path point.
- `CrankActiveChanged: Action<bool>`: CrankStation publishes held/released state so Crane can catch Daniel when his climb brings him within the existing contact distance. Reaching a stair waypoint on another floor continues the existing search.

Storm crank noise = 20 m × serialized crankNoiseCurve(speed), emitted once per second while speed is positive.
Default curve ranges from 0.1 at rest to 1 at maximum speed; zero speed emits nothing.
Charge gain defaults to 0.16 × speed per second, and charge decays by 0.025 per second independently.
Healthy charge ≥ 0.35 maps to CrankPowered; 0.02 < charge < 0.35 maps to Failing; charge ≤ 0.02 maps to Extinguished.
LampStateChanged fields and existing states are preserved. Fuel pickups cannot power the lamp in charge mode.
Generator failure stays at 24 m; restart attempts use 10 m; stair warning footsteps use 6 m.

Storm signals: storm-start, generator-dies, first-crank, storm-darkness, generator-restart-fails,
stalker-stairs, lamp-pulse, courtyard-filling, storm-end. StoryDirector alone publishes their beat IDs.
The contract's watched-figure freeze rule takes precedence over the request to ignore sight when extinguished.

#### Act 2 additions

- `PlayerDeath: Action`: CatchSequence announces a catch/death for telemetry. It does not replace
  `CatchRequested`, which remains the gameplay request event.

- `CatchRequested` signals a catch after detection. Daniel can use a close frontal shove while he has stamina. Health and contact checks govern damage.
- `PlayerRespawned: Action`: PlayerHealthState announces checkpoint recovery; StalkerAI returns to Patrol.
- `HidingEntered: Action<HidingEnteredEvent>`: immutable payload with readonly `HidingSpot Spot`. PlayerHealthState owns the hidden state and publishes the existing PlayerHidden payload.
- `HidingExited: Action`: request to leave hiding, from the player or Crane's hiding-spot check.
- `BreathChanged: Action<float>`: normalized hold-breath reserve for HideBreathBar.
- `FigureAtDoor: Action<FigureAtDoorEvent>`: immutable payload with readonly `DrownedFigure Figure` identifying the figure at its last path point.
- `FrontDoorTried: Action`: blocked front-door interaction during Act 2; requests a warning and one figure step back.
- `StalkerStateChanged: Action<StalkerAI.StalkerState>`: state transition notification; logs contain no herding bias information.

New StorySignal IDs: `fuel-low`, `cellar-hum`, `footprints`, `stalker-noise`, `figure-advanced`, `knocking`, `hide-success`.
StoryDirector remains the only publisher of StoryBeatTriggered. Existing payloads are unchanged.
FigureAtDoor and HidingEntered carry identity references for a local interaction handoff; no receivers discover scene objects.

Act 2 noise defaults (radius in metres): calm hidden breathing 1; nearby-Crane breathing 5; held breath 0.1;
front-door knock 10; singing-lure alert 18; locked handle/rattle 5. These use the existing NoiseEmitted payload.
Hold R to reduce breathing for a finite reserve, then recover after a lockout. Hidden footsteps/jumps remain silent.
Crank pulses stay at the existing 20 m; hard landings may be louder. Sound travels by radius and hearing curve,
without wall attenuation in this greybox slice. Crane has no sight and pursues a last-heard position, not an unseen moving player.
Close-presence sensing and confirmed hiding-spot checks can still expose a quiet player.
An extra lure advance obeys observation and healthy-lamp freezing; the lure alert noise can still fire when movement is blocked.

#### Act 1 additions

All existing payloads remain unchanged. Fuel is measured in authored units (capacity defaults to 100).

- `GameStateChanged: Action<GameStateChangedEvent>`: GameStateMachine publishes immutable `Previous` and `Current` GameState fields after transition.
- `LampNotLitInTime: Action`: DuskTimer publishes once when dusk expires without a lit lamp. For Act 1 it logs and requests a warning subtitle.
- `StorySignal: Action<string>`: interaction/sequence components request evaluation using stable signal IDs (`arrival`, `dock`, `meal`, `radio`, `find-fuel`). Only StoryDirector commits beat IDs.
- `DialogueRequested: Action<DialogueLine>`: queues speaker, text, optional AudioClip and fallback duration in SubtitleUI.
- `ObjectiveChanged: Action<string>`: StoryDirector or an unsuccessful lamp interaction requests objective text.

Example: `GameEvents.RaiseStorySignal("meal");` requests evaluation; it does not directly complete a story beat.

This document is the source of truth for cross-system communication. Event payloads are immutable value types. Publishers raise events through a single event hub; subscribers subscribe and unsubscribe in matching Unity lifecycle methods. Scene objects do not discover one another to bypass these contracts.

#### Shared types

```csharp
namespace TheLightHouse
{
    public enum LampState { Unlit, FuelLit, CrankPowered, Failing, Extinguished }
    public enum DoorState { Closed, Open, Locked, Blocked }
}
```

Identifiers are stable serialized strings, not display text. Positions are world-space `Vector3` values. Loudness is a non-negative gameplay radius in meters, not decibels.

#### Event hub signature

```csharp
using System;

namespace TheLightHouse
{
    public static class GameEvents
    {
        public static event Action<NoiseEmittedEvent> NoiseEmitted;
        public static event Action<LampStateChangedEvent> LampStateChanged;
        public static event Action<FuelChangedEvent> FuelChanged;
        public static event Action<FigureAdvancedEvent> FigureAdvanced;
        public static event Action<PlayerHiddenEvent> PlayerHidden;
        public static event Action<PlayerSpottedEvent> PlayerSpotted;
        public static event Action<StoryBeatTriggeredEvent> StoryBeatTriggered;
        public static event Action<ItemCollectedEvent> ItemCollected;
        public static event Action<DoorStateChangedEvent> DoorStateChanged;
        public static event Action<DawnReachedEvent> DawnReached;
        public static event Action<RoomEnteredEvent> RoomEntered;
    }
}
```

The implementation may expose narrowly named `Raise...` methods, but only the owning system publishes each event. Public code never invokes C# events directly.

#### Payload specifications

##### `NoiseEmitted`

Published by Player, Interaction, Lamp, or physics-backed item systems. Consumed primarily by `NoiseManager`, which decides which listeners can hear it.

```csharp
public readonly struct NoiseEmittedEvent
{
    public readonly Vector3 Position;
    public readonly float Loudness;
    public readonly GameObject Source;
    public readonly bool PlayerAction;
}
```

Example: `GameEvents.RaiseNoiseEmitted(new(position, 18f, gameObject));`

##### `LampStateChanged`

Published by Lamp when its discrete operating state changes.

```csharp
public readonly struct LampStateChangedEvent
{
    public readonly LampState Previous;
    public readonly LampState Current;
    public readonly float IntensityNormalized;
    public readonly bool IsLit;
}
```

Example: `GameEvents.RaiseLampStateChanged(new(previous, current, intensity, isLit));`

##### `FuelChanged`

Published by Lamp after fuel is consumed, added, or set. Values use one consistent project unit selected during Step 3.

```csharp
public readonly struct FuelChangedEvent
{
    public readonly float Previous;
    public readonly float Current;
    public readonly float Capacity;
    public readonly float Delta;
}
```

Example: `GameEvents.RaiseFuelChanged(new(previous, current, capacity, current - previous));`

##### `FigureAdvanced`

Published by `DrownedManager` after one pale figure completes an advance.

```csharp
public readonly struct FigureAdvancedEvent
{
    public readonly string FigureId;
    public readonly Vector3 From;
    public readonly Vector3 To;
    public readonly int AdvanceIndex;
}
```

Example: `GameEvents.RaiseFigureAdvanced(new("shallows-west-01", from, to, 2));`

##### `PlayerHidden`

Published by Player when the authoritative hidden state changes.

```csharp
public readonly struct PlayerHiddenEvent
{
    public readonly bool IsHidden;
    public readonly string HidingSpotId;
}
```

Example: `GameEvents.RaisePlayerHidden(new(true, "cellar-coal-bin"));`

##### `PlayerSpotted`

Published by an observing AI when it confirms the player is visible.

```csharp
public readonly struct PlayerSpottedEvent
{
    public readonly string ObserverId;
    public readonly Vector3 PlayerPosition;
}
```

Example: `GameEvents.RaisePlayerSpotted(new("crane-stalker", playerPosition));`

##### `StoryBeatTriggered`

Published only by `StoryDirector` after it validates a beat's prerequisites. Each ID must exist in the Story Beat Contract above.

```csharp
public readonly struct StoryBeatTriggeredEvent
{
    public readonly string Id;
}
```

Example: `GameEvents.RaiseStoryBeatTriggered(new("A1-B04"));`

##### `ItemConsumed`

Inventory publishes the item ID after successful consumption. SaveSystem removes it from live
inventory and records the scene pickup as taken so checkpoint hydration can hide it without publishing a pickup event.

##### `ItemCollected`

Published by Interaction after a collectible enters player ownership or is consumed as a story pickup.

```csharp
public readonly struct ItemCollectedEvent
{
    public readonly string Id;
}
```

Example: `GameEvents.RaiseItemCollected(new("cellar-fuel-can-01"));`

##### `DoorStateChanged`

Published by the door interaction when its authoritative state changes.

```csharp
public readonly struct DoorStateChangedEvent
{
    public readonly string DoorId;
    public readonly DoorState Previous;
    public readonly DoorState Current;
}
```

Example: `GameEvents.RaiseDoorStateChanged(new("tower-front-door", previous, current));`

##### `DawnReached`

Published once by `StoryDirector` when the Finale-to-Dawn transition is committed.

```csharp
public readonly struct DawnReachedEvent
{
    public readonly float NightElapsedSeconds;
}
```

Example: `GameEvents.RaiseDawnReached(new(nightElapsedSeconds));`

#### Subscription example

```csharp
private void OnEnable() => GameEvents.NoiseEmitted += HandleNoise;
private void OnDisable() => GameEvents.NoiseEmitted -= HandleNoise;
```

#### Noise loudness table

Initial greybox tuning values; change this table before changing implementation defaults.

| Source | Loudness radius | Notes |
|---|---:|---|
| Crouch step | 2 m | Before surface multiplier. |
| Walk step | 6 m | Normal indoor traversal. |
| Sprint step | 12 m | Repeated impulse per footfall. |
| Door opened carefully | 5 m | Standard interaction. |
| Door opened quickly | 10 m | Includes latch and impact. |
| Door slammed | 18 m | Deliberate distraction or AI action. |
| Lamp hand-crank pulse | 20 m | Earlier acts use a fixed pulse; Storm scales this maximum by the speed curve before masking. |
| Dropped small item | 8 m | Metal/stone default. |
| Dropped large item | 14 m | Fuel can or similar prop. |
| Radio | 7 m | Active voice at its world position. |
| Generator failure | 24 m | One-shot story noise. |
| Player landing | 10 m | Default fall/step-down landing. |
| Jump takeoff | 3 m | One impulse when a jump actually succeeds; before surface multiplier. |
| Scaled landing | 10 × impact speed / 6 m | Only at impact speeds of at least 3 m/s; cap base radius at 30 m, then apply surface multiplier. No fall damage. |
| Calm hidden breathing | 1 m | Repeated only while hidden. |
| Scared hidden breathing | 5 m | Crane is within the configured danger radius. |
| Held breath | 0.1 m | While R is held and breath reserve remains. |
| Front door knock | 10 m | Each knock is a separate event. |
| Singing lure alert | 18 m | Only when the player approaches after singing. |
| Sliding false shelf | 10 m | One-shot hidden-room reveal noise. |
| Crane protective door slam | 28 m | Very loud cover noise; also requests a Drowned lure around the slammed door. |

##### Surface multipliers

Wood/default: 1.0; Stone (wet stone baseline): 1.2; Metal: 1.5; Water: 1.3; Sand: 0.6.
These multiply step, takeoff and landing radii. Unknown tags use 1.0. AudioClip arrays remain empty.
Examples: sprint on Metal is 18 m; crouch on Sand is 1.2 m; landing at 6 m/s on Wood is 10 m.
Standing still, leaning, intro-locked movement and jumping while hidden emit no movement noise.
Footsteps follow half-cycle crossings of the head-bob phase only while actually moving on the ground.
Disabling visual bob does not change audible gameplay events.

##### ServerStormState

`NetworkClient` publishes `Action<ServerStormStateEvent>` via `GameEvents.ServerStormState` on Unity's main thread after receiving `STORM_STATE`. The immutable payload contains normalized `float Intensity` and per-session `long Sequence`. `ServerDirectorApplier` also applies the server intensity to `StormController` only during the authorized Act 3 storm. The existing rain and wind multiplier stays within ±12% of the authored values. `StormController` returns to authored intensity after disconnection or silence. `PRESSURE_DELTA` carries three dials for Acts III to V: `multiplier` (how often the Drowned advance, 0.75 to 1.5), `hearing` (how far Crane hears) and `search` (how long he looks). Acts I and II always receive 1. All three return to 1 within five seconds of silence, so the offline game is unchanged. Story acknowledgments stay diagnostic. The server never commits a beat, a reward or an item.

##### The server's night

`night/Night` holds one keeper's watch on the server, keyed by account and run, and outlives the socket. `ws/TickLanes` shares every connected player between four worker threads. A player always lands on the same lane, so one night is never worked on by two threads, and a lane that is still busy skips a beat. `Nights` writes changed records to `night_reports` from its own thread every five seconds. `GET /v2/night` returns the owner's report and `GET /v2/rooms/{code}/night` returns it to the approved coastguard. Radio lines in `Dispatches` answer what the keeper just did and are used once a night. A coastguard may send `horn` twice a night while figures are ashore. It turns them back one step and holds them for eight seconds. `node tools/connected/night.cjs PORT 60 20` checks all of this with simulated keepers on a disposable service.

##### ServerConnectionChanged

`NetworkClient` publishes `Action<ServerConnectionChangedEvent>` via `GameEvents.ServerConnectionChanged` on Unity's main thread. The payload contains display-safe `string Status` and `bool Connected`. Expected statuses are Logging in, Connecting, Online and Offline. Offline mode preserves all local gameplay. A new authenticated connection republishes the current act and checkpoint as session context and starts a new sequence. Checkpoint transport acknowledgments are separate from cloud database commits.

##### StaminaChanged

PlayerStamina publishes `Action<StaminaChangedEvent>` via `GameEvents.StaminaChanged`.
The immutable payload contains `float Current`, `float Capacity`, and `bool Exhausted`.
`Exhausted` describes the temporary sprint/jump lockout after reaching zero.
Example subscription: `GameEvents.StaminaChanged += HandleStamina;`; unsubscribe on disable.
No changes were made to the NoiseEmitted payload or existing 2/6/12 m movement bases.

#### Reference atmosphere presentation

`ReferenceRain` consumes `GameStateChanged` only: drizzle during arrival/night, heavier rain during storm/finale, fading to zero at dawn/ending. This exterior-only visual system does not emit gameplay noise or replace StormController's lightning, wind, accessibility settings or beat timing.

#### Island access

DoorStateChanged retains its payload and existing `tower-front-door` ID. `tower-seaward-door` identifies the separate east lighthouse entrance; `Keeper House Front Door` retains the house entrance ID. The indoor cottage passage uses `keeper-tower-gate`. Opening either the front door or the indoor gate satisfies A1-B03 once its prerequisites are met. Doors continue to emit NoiseEmitted through NoiseEmitter. Door colliders move with leaves so Closed blocks traversal and Open clears the doorway. No additional arrival or departure events are introduced.

Interaction raycasts ignore colliders belonging to the player, including when looking down at a handle. Enabled hiding spots can use a trigger as their interaction target. The closest remaining solid hit still occludes interaction; doors behind walls cannot be used.

#### Audio presentation

- `AudioCueRequested: Action<AudioCueEvent>` carries a catalog ID, world position, linear gain and pitch. Gameplay owners publish it when an interaction succeeds. Audio never emits gameplay noise in response.
- `AudioSubmersionChanged: Action<bool>` selects the underwater mix when a sequence submerges or resurfaces the listener.
- Footsteps use the same final surface-adjusted radius for NoiseEmitter and audio. Audio maps this radius to linear source gain using the serialized reference radius. Clip selection and pitch do not modify the radius. Small gain variation is applied to both outputs together.
- Room volumes continue to publish `RoomEntered` on entry. Acoustics reads the same volumes to resolve overlaps and detect exits. Audio room changes, reading, hiding, storm, finale and dawn affect presentation. Thunder audio selects an indoor or outdoor clip when the sound arrives. NoiseMasking uses the existing duration and reduction.
- `DrownedPressureChanged: Action<float>` reports normalized presentation pressure from DrownedManager. `StormAudioChanged` reports the scene atmosphere owner and normalized rain, wind, ocean and morning ambience values. `CampaignSoundscape` uses these values to mix its existing loops and selects its indoor or outdoor mix using room acoustics.
- `LightningAudioRequested: Action<float>` carries audio travel time in seconds at the flash. At the end of that delay the soundscape plays thunder and the authorized Act 3 storm publishes `Thunder` for gameplay masking.
- Mechanical owners publish cue IDs at accepted actions and use owner-scoped loops while the mechanism is in motion. The fuel stream loop follows measured transfer and stops on release, interruption or depletion. Recorder motor and hiss follow the accessible playback state. Audio never publishes an extra gameplay noise event for these cues.
- The sealed Act 4 recorder publishes no gameplay noise or dialogue. Opening the hidden shelf makes the existing playback loop and its ordinary noise event available. STOP still owns the recording discovery signal.
- Music uses committed reveals, weather, visible pursuit events, finale progress and dawn. Hidden and reading mix states take priority. Scene entry clears transient music and acoustic state. Drowned source pulses come from actual movement or the committed retreat. Crane's alternate breathing is selected from the existing actor's applied form.
- The existing subtitle queue owns foreground playback. Dialogue ducking trims the music and ambience beds. The Voice control also trims spoken radio and tape playback, while Radio retains its device volume. Subtitles and night listening are saved preferences. Night listening lowers the loudest effects and environmental beds without changing emitted noise or dialogue timing.

#### Campaign environment

The scene atmosphere controller owns directional light, ambient light, sky, fog, weather presentation and global volume weights. The campaign selects fixed targets from the current act and committed beats. Elapsed play time only blends to the authorized target. The Act 1 dusk deadline still records a missed beacon and the Act 5 dawn countdown still authorizes the first-light signal. The timers do not write lighting values.

| Scene | Presentation milestones |
|---|---|
| Act 1 | Dawn during the ferry, morning at A1-B02, daylight at A1-B04, late afternoon at A1-B05 and sunset begins at first light. |
| Act 2 | The live sky carries across the Act 1 loading screen. First light authorizes a gradual sunset, twilight and dry night even while Daniel stays upstairs. Low fuel accelerates twilight. The cellar shanty brings dry night and inspecting the last print starts drizzle. No later beat returns the sky to daylight. |
| Act 3 | Storm front on entry, peak storm after the generator fails at A3-B02, eased weather at A3-B09. |
| Act 4 | Quiet, foggy night until A4-B06, then predawn. |
| Act 5 | Predawn on entry, dim predawn during the authorized countdown, sunrise only after A5-B04. |

Continue and Retry select the saved milestone from existing story flags and generator state before the first rendered frame. Earlier saves need no migration. Remote storm messages can vary presentation within the authorized Act 3 storm. Only Act 3's storm thunder drives its existing noise mask. Rain stops at sheltered interiors. Weather does not change beacon charge, flood height or Drowned behavior. Window glass reads the same blended rain intensity as the outdoor weather presentation. Exposed surface smoothness follows the existing wetness controller. Window streaks and surface wetness publish no gameplay events.

#### Player control ownership

Timed scripted sequences acquire movement and look locks by owner and release only their own locks. Transient claims expire and clear on phase changes. Pause, reading, hiding and death retain their claims until their UI or gameplay lifecycle closes. Respawn resets player control claims, and F10 clears them during debugging.

#### Door checkpoint state

Manual saves copy the last committed checkpoint. They are unavailable while Crane is pursuing or checking a hiding spot, during the active finale threat, or after a catch. Pause and the save picker report the reason. Story and physical transaction autosaves keep their existing authority. Checkpoint restore and retry give Daniel a short attack recovery window. Dawn and story gates continue to control enemy behavior.

Each active hinged door preserves its stable ID. Checkpoint saves scope its lock, opening and signed swing direction to the act in the existing save flags. Continue and campaign Retry restore the saved pose directly without replaying door noise. A save without a door entry uses the authored state, with the Act 4 cellar gate and Crane's key remaining the story authorities. `DoorStateChanged` continues to describe interactive state changes and keeps the close, slam and story triggers intact.

The hidden rack stores its revealed state with the active act's door snapshot. The rack and ordinary door leaves restore before the player resumes. Retry restores the story unlocks committed with the checkpoint.
The `A4-B03` recorder checkpoint resumes on a clear standing spot inside the secret room. The `A4-B05` photograph checkpoint uses a clear standing spot in Crane's quarters. Older saves of either checkpoint that point at the Act 4 entry use the matching room spot.

#### Act 2 encounter and Crane perception

- A committed `A2-B02` opens the footprint trail as one target, any print of it usable. Only inspection emits `footprints`.
- `stalker-noise` comes from reachable player-originated noise accepted by Crane after his spawn.
- `ActTwoKnockingFinished` marks the end of the committed knock or its interruption by restored light. Hiding spots start a fresh continuous survival interval after it.
- Crane remains primarily acoustic. Close presence still applies nearby. Torch light only extends visual range inside his frontal field of view and with an unobstructed line of sight.
- Combat stagger and the post-reveal pause are timed independently of detection. During either, noise, light and proximity cannot change Crane's state. A hostile catch holds Crane until retry. The reveal disarms catch behavior, releases an in-progress hostile pursuit or hiding check, and preserves acoustic investigation and protective routing. The finale retains its separate protective control.

#### Thomas Crane animation

- `CraneAnimationRequested: Action<Transform, CraneAnimationCue>` identifies the gameplay root and a presentation cue. StalkerAI publishes light and heavy hit cues after accepting a stagger, and catch after the existing catch request marks the player caught. ShorelineEnding places the same actor on the shoreline and centers Daniel's limited view before publishing farewell. The existing water pose, line, timing and skip retain their authority.
- The visual adapter reads the owning agent's planar velocity and Crane's current state. It derives the protective presentation from the restored reveal flag or the presence of CraneFinale. A retry starts with the current gameplay state and no pending animation cues.
- The animator drives the rig in place. Navigation, the catch sequence, combat recovery, the shoreline translation, story signals and audio keep their existing gameplay owners. If the production visual is unavailable, the actor shows its procedural fallback.
- Visible Crane locomotion can hold a planted foot against nearby floor geometry for the duration of its stance. This adjusts only the active visual rig's leg joints. The foot fit releases during swings, scripted poses, staggers, catches, form changes and farewell.
- The farewell samples the dock deck for the kneel and compensates the authored kneel's leg penetration while Crane is supported by the deck. He clears the end of the dock before descending to the authored water pose. Daniel's existing look limits follow the actor's framing during this motion. The sea's local opacity masks submerged geometry while the sequence owns the presentation and is cleared on completion or interruption.
- The dawn doorway sequence releases Crane before the shoreline can take control of his transform. A restored dawn checkpoint applies the completed doorway clearance immediately.
- Drowned advance and divert commit gameplay position as before. The authorized visual spends its stride moving into that position. When observed, the moving visual holds its current position. Dawn takes over from the visible position and follows the coastal route back to water.
- The Stalker trigger preserves player clearance. Solid walls and obstacles still block contact.

#### Boatman presentation

- `BoatmanPresentationChanged: Action<Boatman, BoatmanPose>` carries the speaking actor and its current presentation. The existing dialogue sequence selects seated talk, the warning gesture or seated idle. The first departure may request a seated wave.
- The visual binding observes the actor-scoped cue and owns only animation and fallback visibility. The ferry path, dialogue timing, player controls, departure interaction and ledger remain owned by their existing scripts. Session recovery starts the visual in seated idle and reconstructs presentation from the normal arrival or departure flow.

#### Shallows presentation

- Storm and finale settings provide authored approach paths by figure ID. The storm has east, west and southern approaches. The finale spreads its fourteen actors across those approaches. Earlier scenes retain their authored reveal. Eligible figures take one step per pressure interval, with short offsets between steps. Every step rechecks the existing observation and weak-beacon gates. Only the courtyard routes count toward the door and courtyard thresholds.
- Each `DrownedFigure` forwards its accepted path steps, repels, lures and dawn phases to the visual bound to that actor. The production rig never moves the gameplay root or emits story signals.
- `DrownedManager` supplies the existing weak-beacon, threat and phase permission to play. `DrownedFigure.CheckVisibility` forwards its existing `Seen` result as part of that gate. The animator pauses at the current pose when authorization closes. A healthy beacon or global freeze keeps the pose held, including after a light-pulse repel. The visibility test and its polling interval are unchanged.
- The authored dawn movement can play retreat and submerge independently of the pressure gate. Checkpoint dawn restoration still deactivates the actor immediately. The existing per-actor detail budget selects between two meshes on the same skinned renderer and rig.

#### Crane supernatural form

- Crane’s form adapter selects a visual and Animator on the same actor. A switch preserves the existing animation state or accepted cue phase. Stalker AI, navigation, damage, the finale and the shoreline sequence remain the gameplay owners.
- Production authorizes the reveal on the live Act 3 `A3-B04` darkness beat. Development controls can request either form. The generator-failure checkpoint restores normal Crane. The darkness checkpoint and subsequent snapshots restore the supernatural form from the committed story flag without replaying the cue. A save without the flag restores normal. The photograph changes protection independently of the visual form.
- A live opted-in reveal cues the existing positional Crane hum before the swap. Reduced flashing skips the eye flare and reduces the optional mist. A form change stops the outgoing breath before starting the new one. Direct restoration starts in the committed form without reveal audio, mist or an eye flare.
- The optional still beat applies to stationary presentation only. Accepted hit, catch and farewell cues retain priority and no form change gates damage or changes the gameplay root.

#### Daniel first-person presentation

- The camera-mounted Daniel adapter reads the player controller’s current movement, stance and stamina. The existing torch presenter supplies its equipped fraction and clearance. Only one procedural or production hand visual is shown. The existing URP overlay continues to composite the torch and hands.
- `ViewmodelInteractionChanged` carries the owning Interactor, its accepted focus, and whether interaction has started. It drives transient hand presentation. Existing interactions own inventory, lamp charge, prop state, damage and story progression.
- Swapping, reading, hiding, obstruction and respawn can cancel a visual cue without granting items or changing gameplay.

#### Production gameplay prop presentation

The radio, crank, beacon and fuel art bind to existing interaction owners. The
radio dial reads the tracker's normalized frequency. Crank grip targets and
gauge read CrankStation angle and LampController charge. Beacon glass and
chamber illumination follow the canonical lamp and dawn state. Mechanical
controls on the fuse box expose presentation only.

Daniel's right hand follows the dynamo handle through its turn. His left hand braces against the casing, leaving the handle clear. At the lamp, the cap and can supports use separate contacts. Hand presentation follows the accessible side of the mechanism and leaves the existing controls and charge state intact.

Daniel uses an unarmed defensive shove. Legacy saves may contain `FireAxe`. `SaveSystem.RetireAxe` removes that item from both inventory mirrors and clears its held state after validation. The compatibility fields remain readable.

#### Physical mini-game transactions

Small fuse, reserve lock and tape controls favor an exact ray hit. A near miss can select the closest visible control in the same interaction area. Read-only controls may show information without a key label or hand motion. The crank prompt distinguishes the available tap timing window from assisted hold.

Act 1 ignition requires the auxiliary fuse installed and the three circuit switches closed when the circuit panel is bound. Small fuse-panel controls accept a near-center aim when the same control has an unobstructed line of sight. Exact control hits take priority. The fuse panel clears outdated fault feedback after each successful action and saves the repair objective together with the completed circuit. Holding Interact on the blocked lamp services the same fuse panel one operation at a time. Each completed cartridge or switch action uses the panel’s normal inventory, feedback and save transaction. Releasing Interact or losing focus cancels the unfinished step. The lamp supplies the current repair or fuel prompt. Decorative HUD graphics never intercept pointer input from paused menus. The existing lamp state still commits first light. Act 2 reserve storage opens only at the correct four-wheel combination. The low-fuel event remains the authority for reserve availability. A tap on the authored crank contributes a timed stroke. Holding the same interaction uses the original accessible continuous charge loop. Interrupted focus never submits a tap. Refueling transfers an actual measured amount into the lamp and preserves fuel left in the can when released or interrupted. Durable panel, padlock and refueling state is stored inside the existing checkpoint flags. The existing recorder and room-access story gates retain authority.

The recorder's control bank faces the secret-room entrance. A bank authored toward the back wall is remounted on the accessible face when the recorder initializes.

##### First-person grip and torch ownership

In the production hand rig, drawing and pocketing use the same transition fraction for the palm and torch. Daniel holds the rear of the torch in his right palm with the fingers wrapping over the barrel and the cuff entering from the lower right. The beam samples the resolved grip after the hand is posed. The torch roll is independent of the interaction poses. The existing button and pocket ownership are unchanged.

The campaign starts with Daniel's hands empty and the pocket torch switched off, including after a scene reload. Empty hands rest below the normal horizon. Ordinary movement keeps empty hands out of view. Equipped tools and accepted physical interactions show the hands. The existing Flashlight input draws and lights the torch, or switches it off and pockets it. The beam keeps publishing the existing flashlight event. The imported torch mesh supplies the primary grip and lens positions. The fuel can uses its authored primary and support grips. Two-handed actions free the occupied hand before taking the crank or can. Single-handed controls retain the free hand and use the active interaction's authored contact. Item, fuel, combat and story owners retain their existing authority.

One Interact press reaches for an eligible world pickup or readable prop. The pickup stays in the world until the grab commits. A small aim tolerance applies to pickups with a clear line of sight. Moving out of focus, being caught or disabling the interactor cancels an unfinished grab. Collection uses the authored item ID once and retains its current inventory and save rules. Readable props open their existing reader or inspection after the reach. Release is required before another press can collect or open anything else.

The pickup hand uses the Interactor's reach duration to approach the authored grip or the focused surface and close its fingers near contact. Handled items use a palm grip and the room key uses a pinch. The hand retracts from its last pose after collection or a lost focus, even when the item has already disappeared. Reading, death and player control locks clear the pose immediately.

##### Evidence reading and interruption

The journal registers pages once by their authored IDs and permits re-reading. Escape closes an open reader or photo inspection before it can open the pause menu. Page inspection, the journal and the family photograph release their own control locks when the existing death event interrupts them. The morning ledger displays Daniel's name with a visual strike through the first line. The next keeper text and the existing close-to-ending trigger retain their authored wording and behavior.

Daniel rotates the upper sleeve and forearm toward contact and bounds sleeve travel to keep the cuff and rear arm in frame at close controls.
The Act 4 diary sits beside the photograph in Crane's quarters. Its paper finish distinguishes it from the nightstand. The keeper-selection page stays in the boat shed beside the room-key pickup. Death screen lookup reuses an inactive screen in the current scene while a catch sequence is preparing it.
The repaired Act 4 photo inspection camera faces the actual framed portrait in its current bedside location.


In Act 1 the radio prompt states that the set is quiet until the meal has been inspected. After the first call, the lamp-room guidance still comes from the existing story objective. In Act 3, inspecting the running generator and attempting its failed restart use the existing Generator interaction and noise events. A restart attempt directs Daniel back to the emergency crank without repeating the failure dialogue on every press.

First-person presentation closes the fingers further around small controls. During preparation for a pour the support hand moves to the cap and then returns to the can body as the pour begins. The private-room key turn aligns to the moving bow. These visual targets have no effect on equipment, fuel transfer, or door timing.

The emergency crank measures the hold from the first accepted input update. A long rendered frame immediately before the press does not count toward starting the accessible hold.
Reading Crane's last entry commits the existing beat immediately. The Act 4 to Act 5 transition waits for the open evidence reader to close, so the player can finish the diary at their own pace.

Main Menu Continue checks the existing primary, backup and fallback saves. When neither local nor cloud continuation can be loaded, the menu remains available and reports the failure. Choosing offline play returns to the campaign menu, where New Game retains its overwrite confirmation. The menu camera follows the saved reduced-motion and reduced-flashing preferences.

The inventory and journal read the current Inventory and LogbookJournal. Journal re-reading displays the collected page directly and does not publish clues or unlock story gates. Opening the journal from Pause keeps the session paused. Opening it from the gameplay binding uses the existing reading grace.

Pause exposes the campaign settings, inventory and journal, and confirmation dialogs for leaving or retrying. The settings panel uses the shared campaign controls. Returning to the main menu or retrying does not write over the committed checkpoint. The credits expose a return-to-menu action after the closing fade.

The loading overlay is owned by the existing ActFlowController. Cloud lookup shows status without a progress bar. During scene loading the bar reflects the asynchronous operation and clears when gameplay is ready.

The account panel uses the existing username and password endpoints. Signing out clears the active token, ends the director connection and leaves local saves available. Cloud requests and queued save retries are scoped to the token that started them.
##### Cinematic presentation

Skipping an arrival, farewell or departure advances presentation through its normal completion path. The arrival still commits dock, the farewell still commits the last line, and departure still opens the physical ledger. Photograph inspection can be completed with Space or cancelled with Escape. Both release the camera; only completion commits the revelation. The beacon's ignition light eases into place without delaying lamp state or the story event. Shoreline kneeling precedes the sinking movement on the same Crane actor. The sunrise atmosphere remains driven by the authorized campaign phase.

##### Act 4 photograph and Act 5 farewell presentation

- The photograph becomes selectable in the evidence journal when A4-B05 unlocks Crane’s final entry. The journal and the physical inspection use the same texture. Restoring the committed reveal restores access through the existing journal unlock.
- During the Act 5 farewell, the shoreline owner stages the kneel, applies the contact pose and carries Crane toward open water before retiring the actor. The local sea mask follows Crane only during the descent. Ending, skip and disable clear that mask.

##### Graphics quality and visibility sampling

The saved graphics values 0, 1 and 2 continue to select Low, Medium (Mac) and High (PC). Value 3 selects Ultra. Value -1 selects Auto and resolves against the local platform, graphics device and memory each launch. Fresh settings and Reset Defaults select Auto. The active quality asset caps internal render scale while the output resolution and overlay UI retain their own settings. Checkpoint restore uses the local render-scale preference when a settings manager is present. Lower-cost rendering features must not gate weather, lamp or enemy simulation.

With no valid confirmed mode, Windows and macOS desktop players choose a borderless display size that fits the current monitor. HD, Full HD and higher output sizes, including the desktop size, remain available in Display settings. Explicit startup screen arguments take precedence for profiling and QA. Manual display changes retain the confirmation and rollback flow.

The Drowned manager samples the active camera's six frustum planes once for each observation, pulse or lure pass. Each figure applies the same angle, frustum and obstruction rules. Detail ranking sorts a separate array so camera distance has no effect on the next figure to advance. Observation freezes presentation under the same conditions.

Low keeps scene depth for water and excludes the full-resolution SSAO pass and opaque color copy. The main light keeps shadows on every tier. Low still shades punctual lights, with no punctual shadow-map pass. Medium keeps punctual shadows, SSAO and depth. High and Ultra retain the authored high-detail feature set.

Checkpoint restoration applies the same internal scale ceiling as the options menu. The desktop pipelines omit Unity Terrain-hole and URP lens-flare support because the current campaign uses mesh terrain and authored glow meshes or sprites.

The desktop pipelines disable dithering variants for LOD cross-fades. Production LOD groups select geometry at their existing thresholds and use the None fade mode. Assets that introduce cross-fades require a matching pipeline and build audit before integration.

The navigation chart observes ObjectiveChanged, ReadingStateChanged and ViewmodelInteractionChanged. Its markers describe the active task. Chart discovery travels with mission checkpoint flags and never triggers story signals.

#### Device panels and demonstrations

The focused production device remains the owner of each mini-game. Interact opens a panel for grouped fuse, reserve lock and recorder controls and for the active fuel, restart, crank, tuning and key operations. The panel takes one player control lease and sends the original control indices, hold ticks and release edges to the existing owners. Use their published state and viewmodel cues. A close, catch, pause or scene change releases the lease. Cancelled holds stop without a release stroke. The lamp switch, conventional pickups, pages, hiding and doors remain contextual. Time and enemy authority continue while a panel is open.

The Main Menu demonstration activates a disposable device and inventory in a separate staging scene. Persistence and campaign event routing are gated for the duration of staging. Demonstration sounds and hand or prop feedback remain local. Loading a new sample destroys the previous device and its partial state. The menu and the real campaign save remain available afterwards.

#### Standalone mini-game sessions

Circuit Runner, Fuel Flow, Gear Factory, Power Rush, Signal Escape, Mechanical Labyrinth and Lost Memories use the existing device bindings in each act. The challenge session holds the existing player-control lease and the world clock continues. Escape, a catch, focus loss and scene unload release input and stop any active physical operation. The conventional room key and the opening Act 1 radio remain physical interactions.

The local challenge result authorizes a transaction on the owning device. Before that authorization, the puzzle may open a fuse cover, collect the physical spare, or set reserve wheels, but it cannot install a fuse, transfer fuel, unlock the reserve, issue a radio signal or register evidence. Power Rush is continuous. Each judged hit is eligible for one normal crank stroke and Interact retains the accessible hold. Lost Memories authorizes playback first. The original Stop transaction registers A4-B03 after the recovered line has played.

Every board is dealt from one seed by `Dice`. A practice or story visit draws a new seed. A race or a daily challenge takes its seed from the server, so all players work on the same board. `CircuitRunner.Deal` plays each candidate circuit before showing it and redraws one that its own expert cannot finish. Boards from edition 4.0 rank apart from the older 3.0 and earlier records, which stay readable on the leaderboard page.

`Workbench` owns the sounds of an open device and the small house events behind it, such as a dip in the light or steps on the floor. It never emits gameplay noise. The worn glass over the panel is baked by `tools/art/instrument_glass.py`.

Showcase uses the same boards with disposable device authorities. Its state is discarded on restart and navigation. Optional bounded telemetry publishes MINI_GAME lifecycle events outside campaign save and story state. A WebSocket receipt reports queue admission only.

The evidence journal exposes Marta’s recovered recording once A4-B03 commits. Its entry reads the original voice line and derives availability from the existing story flag on Continue. Inspecting it publishes no story or inventory events.

Arrival echoes and the cellar trail consume existing story beats and use AudioCueRequested for spatial playback. They never emit gameplay noise, advance AI or publish objectives. Only the player's own movement counts toward the dock echo.

HUD banners present the existing objective, room, page, checkpoint and item events. Recalling an objective only changes HUD visibility. Action prompts and meters stay presentation-only.

#### Keeper setup

The wardrobe alone uses the Sculta stance guide for Daniel’s portrait. The stock humanoid animation resumes for difficulty and departure.

The account gate carries the lighthouse and the motto “Keep the light burning. Never answer the singing.” Outerwear, Shirt, Trousers and Footwear retain the four draft palettes. Accessories selects None, Pocket Watch or Compass for the portrait lapel, persisted on this device per profile on departure. The first-person body excludes the upper chest. The accessory never grants an inventory item or changes the server payload. A/D selects a garment, up/down changes the option, R resets the outfit only, Escape returns and Enter continues to difficulty. Left/right and drag rotate Daniel. Scroll to zoom.

The coast behind the account gate moves. `Living Coast` (`Shaders/LivingCoast.shader`) rolls the sea, drifts the cloud, turns the lamp across the water and flickers the windows over the original painting. `tools/art/living_coast.py` prepares its night view and mask from `WatchCoast.png`. Reduced motion calms the sea and rests the lamp.

Startup shows a skippable THE LIGHTHOUSE title once over a fogbound tower with a fading red beacon. Studio attribution stays in the credits. The title fades out, then the account gate until login, registration or explicit guest entry. Logout clears the live account. New Game opens the outfit editor followed by difficulty and the departure cinematic. Existing save confirmation still precedes any replacement. Only departure commits the draft and calls StartNew. Continue and chapter selection stay on their existing routes.

Authenticated GET and PUT /profile use the JWT principal only. Jacket, sweater, trousers and boots are palette indices 0–5. Difficulty is 0–2. A missing row returns defaults. A committed write emits PROFILE_SAVED with status saved on the account's existing authenticated WebSocket. The REST response is authoritative. Clients cache non-secret preferences per account or guest and never silently substitute guest access for an authentication failure.

##### Shallows spawn and door pressure

Before the first observation, each figure uses the first point and horizontal heading of its final configured route, including scene-only routes. A diversion removes door pressure until an unseen advance returns the figure to its last point. Returning from a diversion cannot repeat the initial door story trigger. Side routes never attack. Dawn, global freeze and disabled figures reject lures. A door approach ends in a single reach towards the tower. Looking at the figure or powering the beacon pauses its presentation. Retreat cancels the reach. Finale failure requires uninterrupted door pressure for the configured grace period, outside checkpoint protection.

During Act 2, find-fuel repeats the active investigation objective. The Act 1 lamp retains early ignition until its ordered prerequisites commit. Act 2 checks fuel-low before the empty-tank return, including after checkpoint restore. FuelChanged updates beam strength and the gauge between LampStateChanged transitions. Extinction repeats the active cellar guidance when appropriate. A healthy refuel and the storm charge system retain their existing ownership.

##### First Light interaction handoff

In Act 1, Fuel Flow authorizes a metered transfer only. Closing the result restores the world interaction. A fresh Interact on the ready lamp or its power switch requests ignition. The result panel never fires a story beat. If fuel is below the ignition minimum the player may resume the pour. An interrupted pour keeps both the measured tank level and the can remainder. A new fuel can is consumed only when empty.

LampStateChanged remains the source of First Light. An early flame is recorded in the current checkpoint and held through the meal and radio. The lamp-service signal requests a reminder of the current ordered objective without advancing it. Continuing an old fueled but unlit checkpoint offers ignition again when the saved circuit and tank permit it. Act 2 inherits the actual fuel at the First Light handoff.

ActFlowController passes the received terminal StoryBeatTriggered event to the act-entry save. Its ID belongs in the new checkpoint even if SaveSystem's own listener runs later in the same multicast. A direct scene selection does not imply a completed story beat.

##### Campaign device and investigation recovery

A modal interaction must return the current objective to the player after it closes, including after cancellation. Re-display the HUD locally, without republishing a beat, reward or telemetry event. The two logbook clues, receiver, shelf, tape, ledger, key, photograph, last entry and dock use their actual scene targets. Signal Escape can locate the transmitter early, but must not replace an outstanding page objective. The cellar can still open at the authored two-page threshold. Discovering Marta's evidence requires the ordered wreck and leash clues and a completed reconstruction. The room unlock points to the photograph.

Checkpoint recovery seeds the one-time page reward set with saved page IDs. A physically committed flooded restart preserves the earned optional A3-B05 flag for the current Act 3 checkpoint. A failed puzzle or a cancelled attempt cannot earn that flag. An exhausted generator must identify the emergency crank as the next power source.

The night watch uses the fuel lamp. Its knock prompt points to cover and the subsequent breathing interval. The storm and finale use the crank. Follow a decoded signal to the false shelf, then board the actual boat after the farewell. These chart markers do not change eligibility.

Only the Act 4 investigation publishes its page, shelf and room prompts. Act 5 reuses island objects but must retain its courtyard and dawn objectives. A4-B03 through A4-B06 publish objective text once through the authored beats.

#### Subjective campaign sequences

- The player camera is leased by one foreground owner at a time. Cinematics use the existing listener, voice queue, hands and weather. Hold Space or gamepad South for 1.2 seconds to finish the active presentation. A tap cannot commit a beat. Escape pauses the ferry and farewell. Escape retains its photograph cancellation role. P also toggles pause during these sequences. Skip progress resets on pause and release.
- Only the live Act 1 arrival sends arrival and dock. Keep the player capsule on the authored landing during the voyage. Move its eye point aboard the ferry, return under closed lids and release the original dock stance before publishing dock. A restored arrival bypasses the sequence. The committed A1-B06 still saves Act 2 immediately. Its presentation may delay the existing scene handoff after ignition.
- A2-B03, A3-B02, the production A3-B04 form request and A5-B03 permit additive reactions. They never acquire control locks, move an enemy, force an observation, apply damage or repeat a trigger. Observation and active danger take precedence.
- A4-B04 makes the existing photograph available. Only completion or deliberate skip reports father-son. A blink can frame a subjective view of the human Crane during inspection. Restore the visual, camera and original mix before publishing the signal. A4-B05 remains the first public confirmation and commits protection. A5-B04 authorizes the farewell. Only the shoreline owner completes last-line. Boarding still leads to the ledger and only its close can report next-keeper.
- The live owner represents in-progress presentation. Committed story flags represent completion on load. Transient camera, eyelid and hand poses are never serialized. No new story ID or save field is needed.

##### Cinematic performance and audio

- Voice timing belongs to the subtitle queue. The active audio source may drive compatible expression shapes only while its own line plays. A gesture cannot trigger another voice. The Boatman keeps the lantern socket and the existing seated coat correction. Facial correctives may target only the matching imported skin.
- During the crossing, the conversation takes priority over the first island glance until the warning ends. Reduced motion keeps the single slow turn. The return ferry settles behind the same eyelid overlay before the boarding view changes.
- Family recognition, first light, intervention and the farewell keep their event owners. The shore performance waits for Daniel, then the hum and final vocal before retirement. Presentation timing never changes the dawn gate, enemy counts or a checkpoint.
- The storm pitch change applies only to the active intervention. At dawn the shared Crane emitter must stop the loop and return to normal pitch before the shoreline queue plays the hum and the last line.
- During the existing mist interval Crane lowers his head and recovers his gaze across the rig change. Keep the same actor, navigation, animation phase and reveal event.
- The farewell and boarding keep their spatial voice sources. During those lines a larger minimum distance protects intelligibility from the player side of the dock. Return the shared emitter settings on release or interruption.

##### Actor performance and facial controls

- Existing VoiceLineStarted and VoiceLineEnded events delimit the performance. A face may read a matching line's phoneme track and active playback clock. It cannot request dialogue, play a sound, change a subtitle or change a story beat. Stop on cancellation, lost ownership and actor disable. Keep the storm hum distinct from the spoken farewell.
- Rest-space facial controls attach to the specific Boatman and Crane skins, including the supernatural LOD pair. Preserve their original skeletal bindings, seated corrective and controller state. Eyelids, brow and lip controls are local visual animation only.
- Sculta teeth and tongue follow the active speaker’s jaw and phonemes. Closed lips conceal the mouth interior. Each eye aims from its own origin with restrained convergence and lid occlusion. Gaze uses presentation transforms only and never steers a character, camera or AI sensor.
- Body layers may refine the animated posture and settling during an authorized performance. They never move a gameplay root, change collision, timing, reach, pursuit, a Drowned observation lock or the player's controls. Honor reduced motion and pause.
- SubtitleUI exposes read-only elapsed clip time and the active recording to facial animation consumers. The clock runs with the queued voice, including pitch, capture time and pause. This is the same interval as the existing start and end events. A skipped, disabled or silent line supplies no performance.

##### First-person movement and actor weight

- Daniel’s visible jacket, trousers and boots share KeeperProfile dye choices. The local body follows actual capsule displacement, facing and ground contact. Only the original arm rig presents fingers, tools and interactions. A body pose cannot move the camera, the capsule, inventory or an interaction target.
- Presentation reads the active stance, stamina, injury, hiding and StalkerStateChanged. Reduced motion suppresses extra sway and reactions. Pause freezes the poses. A reader, camera owner or equipment handler keeps priority. Hand contact reads the authored grip or hit on the moving surface. Only the original interaction commits an action.
- The existing animator and agent remain responsible for Crane’s clips and navigation. Recognition, the oar brace, stance locks and kneeling adjustments apply to visual bones only. Drowned variations respect the observation lock, update culling, detail level and authorized retreat.


##### Cinematic transfers and the last tide

- CinematicView retains one player eye and listener. Mandatory changes of position pass through closed lids. Destination framing is established before opening. Pausing holds the current closure. Optional reactions respect reduced motion and flashing settings.
- Act 5 maps each existing figure ID to a surveyed lane and a submerged start. The number of accepted advances, side pressure, door milestones, lure ownership and observation gate stay with DrownedManager and DrownedFigure. Emergence runs from the submerged first point to the lane’s shallow shelf. It grants no steps or pressure.
- On live DawnReached, each active figure turns at its own delay, reverses from the visible position along its lane and retires under open water. A restored dawn is already complete. Contact sounds and surface effects send no AI noise or story events. The existing four full-detail slots limit foot fitting.
- Crane's existing agent owns the protective lure. The doorway hands off to the shore under the same checkpoint rules. The player retains the final gaze after the farewell. No new camera state or transient animation progress is saved.

##### Spoken performances and receiver audio

- The foreground queue owns the only copy of each spoken line. Use the bound recording and its elapsed samples for the performance clock where available. Skip, pause and scene unload must release the same emitter and return the mix. The Boatman can finish a thought before another cue. No actor moves a story milestone.
- Marta's dry take feeds the live radio. The Act 4 recorder plays a tape treatment of that same arrival performance. While tuning, one preview of the known transmission can emerge through the carrier. Strength, detuning and distance affect fidelity. Only the existing tracker can publish signal-tuned. Stop the preview on exit, recovery, another foreground voice or loss of reach. A preview never advances dialogue or publishes AI noise.
- Physical sounds use the current Body, Thomas Crane and The Drowned routes. Observe stamina, motion, damage, concealment, threat, weather and the existing form and protection signals. Leave space around speech and suppress extra reactions during a held breath. Keep the final line and the quiet after it clear.
- Offline cinematic recording must establish stereo at 44.1 or 48 kHz before gameplay starts. Reject low-rate or drifting takes. Keep the original source sample rate on disk and label render rates separately.
- Brief close vocal sounds follow their moving emitter for the sample lifetime. The pool clears the follow target on reuse. A form change can advance the next breath only after the previous clip ends. Surface breaths share a cooldown and retain local attenuation.

##### Environmental audio and material contact

- Keep gameplay noise, stimuli, surface multipliers, step cadence, story and item grants on their existing owners. The renderer may substitute acoustic surfaces and vary takes without changing the event sent to AI. Stationary, airborne or camera-owned movement must not start walking Foley.
- ItemCollected updates state. A physical interaction emits its own material cue once at the accepted contact. Restoring inventory, showing notifications and restoring a checkpoint must not play the pickup again. Device motion controls sustained sound. Travel, impact and release are distinct events.
- The listener room, nearby pine stands, daylight, precipitation, threat state and foreground performance shape the mix. Use sparse, positioned incidentals. Hiding, dialogue and the farewell create quiet intervals. World ambience, body movement and the score retain their mixer sliders and the existing accessibility options. No incidental, music or capture routine may emit gameplay noise or change a puzzle condition.
- Editor comparison recordings use isolated saves and the live stereo listener mix. Keep deterministic mixer capture separate from real-time frame pacing tests.

##### Device presentation and boarding clarity

- Explain the physical goal before the timer starts. Accepted contacts and live device values drive the display. A failed test leaves editable parts in place. A terminal result freezes the board and has only one receipt. Restart clears transient input. Emergency close releases control immediately, even during a visual fade.
- The final boarding instruction has a clear direct path from the Boatman on deck. Keep the current voice source, sample, position and playback clock. Restore its ordinary obstruction response after the line.

##### Final network and station verification
Only one authenticated end request may finalize an owned run. Subsequent ends return 409 and other accounts see 404. Unreadable or stale save replies cannot advance the local sync anchor or replace the local checkpoint. A failed director tick must not cancel subsequent ticks. Station preloading may prepare visual assets only. It must not activate a device, consume inventory, start a voice or grant a reward.

KeeperProfileSelected fires after the title accepts an account or guest profile. SaveSystem switches the local file prefix, clears the prior in-memory campaign and selects that profile’s slots. Unscoped legacy files are copied once, only when the saved cloud account matches. Unclaimed legacy files belong to offline play. The source files stay in place. A new guest session cannot upload another player’s local state.

Queued Unity network callbacks run FIFO with a per-frame count and elapsed-time budget. A backlog carries over to later frames. Authentication changes still invalidate stale callbacks.

After a successful Continue, RunTracker reattaches its last in-process run only when both account and slot match. It publishes SESSION_CONTEXT before further gameplay. A fresh process without a matching run starts a new tracked session on authenticated Continue. Logout clears the active reference and retains no credentials. Restoring context never changes a reward or story flag.

##### Watch guidance
The HUD, chart and journal project the active StoryDirector cursor, committed beats and live equipment. Never persist a separate objective cursor or advance story from a hint. Refresh after story, door, inventory, lamp, respawn and objective events. Use live physical state for interrupted work. Standard shows the current task and chart, Guided adds visible approach cues, Immersive keeps the watch in the journal. ShowHint is a rebindable player action. Suppress unsolicited hints during modal input and pursuit. Only successful reward transactions warrant completion copy. Cancellation and catch describe retained work separately.

After local profile selection, refresh Continue against the selected slot before assigning menu focus. Never infer checkpoint availability from the previous profile.

##### Player injury and presentation
PlayerHealthState owns HP, bleeding and safe recovery. Its HealthChanged event publishes values after mutations. Impact publishes a camera-local direction and HP lost for discrete hits only. PlayerDeath and the existing catch sequence remain mutually exclusive. The mission snapshot carries optional HP, bleeding time and meal consumption. Missing health data restores full HP. Recovery restarts after restoration and danger. Reduced Flashing suppresses blood. One or two blows kill Daniel: Crane and the gate breach take 55 HP, Crane's heavy swing takes 100, and a Drowned hand bites for 55. `HitBlood` throws blood across the lens on each Impact, `CameraEffects.Buckle` drops him to a knee, and every death goes through `CatchSequence`, which lays him on the floor. The "Reduced flashing and no blood" option hides the blood. Retry after a death starts at full HP.
Daniel's exploration pose has no visible free hands. Interaction and cinematic owners retain their existing contact signals, rewards and Foley. The boat shed approach has no decorative primitive Drowned. Live Drowned remain gameplay entities.

##### Daniel FPV Tripo replacement
The shared DanielHale_FPV prefab presents two independently skinned arms. Both follow the existing Motion hierarchy and cue and contact events. The flashlight lens follows the barrel. Posing is presentation-only and cannot issue interaction, inventory, audio or damage events. Exploration remains empty-handed. Jacket customization targets the sleeve submesh of each arm.

##### Stealth meter
NoiseEmittedEvent carries an optional PlayerAction flag for player-operated world objects. NoiseManager preserves source identity and existing masking rules, marking the routed NoiseHeard payload for player and crank sources as well. The meter displays the resulting radius in metres. Quiet is below 4 m, normal starts at 4 m, loud at 9 m and dangerous at 16 m. These are presentation thresholds only. Silence returns to quiet. The HUD may warn on a dangerous pulse.

NoiseRegistered is an Action<NoiseEmittedEvent> published only by an enemy accepting a sound for investigation, climb or charge. Only registered player actions can produce the rate-limited “Noise detected” caption. The HUD never displays enemy identity, position or hearing range. No sound or gameplay action is generated by this feedback.

##### Connected Survival v2
StoryDirector remains the sole beat authority. RunTracker submits ordered beat IDs for fresh authenticated New Games. Connected rooms consume read-only snapshots after masking. An approved coastguard may send text and device-specific advice, never inventory, progression, input or reward commands. The online challenge uses DeviceShowcase and the practice reward boundary. Only a fresh server start unlocks one ranked attempt. Device results remain client-reported. Disconnection never blocks campaign input or local saves. See LIGHTHOUSE_CONNECTED_SURVIVAL_PROTOCOL.md.

##### Connected Survival phases 1 and 2
Watch sessions use six-character invitations. Keeper telemetry publishes current vitals, room, weather, mission and active device progress over an authenticated socket. Only the approved operator receives live snapshots. Advice and incident replies never mutate gameplay. Ranked time includes loading, cinematics, retries and downtime. Story and device rankings use separate server records with version, assistance and UTC week filters. See LIGHTHOUSE_COMPANION_WEBSOCKET_PROTOCOL.md and LIGHTHOUSE_RANKING_AND_TIMING_RULES.md.

##### Connected Survival phases 3 and 4
Competition is a server-timed practice session. Ready, start, leave, cancellation, terminal results and replay are authorized room commands. CHALLENGE_PROGRESS carries sampled device state and never grants campaign rewards. Room snapshots recover missed revisions. A completed device is provisional until the server records it. Power Rush measures sustained charge and Beacon Survival measures time at healthy charge. See LIGHTHOUSE_CHALLENGE_PROTOCOL_AND_RULES.md.

##### Connected challenge mistake reporting
A failed pressure test, failed drive test, rejected splice, lost ball, circuit life, lost signal integrity or missed crank stroke counts once. The final sample includes the action that ended play. Challenge failure preserves mistakes and assistance even if the next periodic sample has not been sent. These counters never grant or revoke campaign rewards.

Ranked Fuel Flow caps each increment at the remaining assigned quantity. The tank delta is authoritative for the practice station. Ordinary campaign refuelling still stops on release, depletion or capacity.

##### Story gamification and watch records (campaign 2.2)

Only active campaign scenes write watch progress. SaveSystem carries additive watch/ flags in its existing committed checkpoint. Absent flags are empty. Chapter times are local elapsed session seconds including Retry. Server splits remain authoritative for boards. CheckpointRetry is raised once on accepted scene reload. Respawn remains the fallback. Neither starts a new run.

Keepsakes are optional. `watch/keepsake/0` to `watch/keepsake/5` fill the memorial page and nothing else. A missed one stays in its place in later acts. `watch/{act}/seen=` counts chases and `watch/{act}/time=` stores the act time for the log entry on the chapter card. Distinctions queue as a wax seal that waits for two quiet seconds, and never over an act title, a device, a reader or danger. Dead Reckoning unlocks per account after the ending. It removes the chart, multiplies night fuel use by 1.25 and shortens the calm between house changes. It is stored in PlayerPrefs, outside the save schema, and changes no reward.

Read-only goals use actual chart visits, illuminated tracks, completed campaign devices, hiding, alarm events and story milestones. Links require both discovered endpoints. No optional event sends a story signal, changes inventory, alters a timer or grants a device reward. The last chapter is reviewed after departure. Player notes and personal distinctions are self-reported. Online records require persisted competitive results. Companion telemetry adds counts only. Challenge 4.0 stays isolated.

Guidance reads the active stagger interval and low stamina directly. Displaying a retreat hint never extends the interval or changes the target. Chapter reports store local bests by keeper, difficulty, assistance and edition. Local times are excluded from competitive ranking.

Power Rush is continuous. Its campaign reward_committed event counts once per act for work actually delivered, including earned charge retained when leaving for cover. A following cancelled event still records the exit. All six finite jobs require completed. The journal's condition check reports a snapshot of real vitals on request. It does not advance the safe timer.

##### Night watch and dynamo presentation

During A2-B01 the existing objective strip may display current litres and the lamp's actual reserve mark. The gauge watch allows optional scouting for cover. This neither consumes fuel nor signals the cellar. During campaign Power Rush, the faceplate reads measured charge, effort, the authored hold and the generator state. Manual strokes and assisted input retain their timing, scoring and costs. Only handle presentation eases the available stroke travel. The ranked and practice boards keep the same cues.

The shoreline camera eases to the seated eyeline. The lighthouse sweep retains its authored timing. Editor evidence composites the device panel in front of the overlay arms, matching the runtime screen overlay.

After A5-B02 the dynamo reflects the intervention, dawn countdown and escape phases. No completed hold should be displayed as a new zero-percent objective.

##### Connected backend recovery
Daily rooms share one persisted UTC configuration even across concurrent requests. A timed finish closes the last charge interval at the server deadline with the same 1.25 second gap limit as a sample. The finish payload cannot provide charge. On restart, expired rooms settle outstanding attempts at the original deadline and preserve completed places before removal. Repeated exit commands with the same account and request ID return a closed receipt without restoring access. Operator approval and answered distress apply to the keeper's newest open eligible ranked campaign. Older unfinished campaigns retain their original assistance status.

##### Departure, passages and fatal contact
After the Act 1 dock signal the ferry continues offshore and retires with its wake. Checkpoint restoration omits the departed ferry, and the dock stays empty through Acts 2–4. Arrival echoes remain bound to the player. The Act 5 boarding sequence keeps its own timing. The boat shed boardwalk interrupts the right cart fence. The tower entrances have continuous masonry returns and the exterior end of the cellar stair is enclosed above the underground passage. Keep the working doors and the underground route open to their existing story triggers.

An unblocked lethal catch raises PlayerDeath once, locks controls and lowers Daniel's view under a translucent blood wash. Reduced motion suppresses the camera movement. The retry menu remains visible above the effect. PlayerRespawned clears the pose and overlay. Damage, blocking and checkpoint rules are unchanged.

##### Harrow Rock beacon and backyard

In Acts 1–5 the rotating lantern shaft follows LampStateChanged. FuelChanged and LampChargeChanged modulate brightness only while the lamp burns. The optic turns at constant speed while powered and goes dark before ignition and during outages. The keeper’s backyard banyan is scenic cover with solid trunk collision and emits no mission, inventory or audio events.

##### Dedicated torch assembly

The production FPV prefab uses a rigid hand, leather cuff and torch with a single optical origin at the lens. The equipment controller remains authoritative for draw, obstruction, toggle and inventory. Only the torch presentation replaces the right skin. Cinematic and contact cues retain Daniel’s articulated rig and authored grips. A missing assembly falls back to the independent torch and skinned hand. Presentation never emits interactions or damage.

##### Four additional hand poses

Daniel's presentation may replace each skinned arm independently with a rigid grip. The pinch and reach follow the same pickup, control and release timing as the articulated left hand. These visual substitutions never equip, interact, consume an item or cause damage. Cinematic, crank and other articulated cues retain the skinned rig. An absent pose library falls back to the rig.

##### Night Watch guidance

Guidance and Coastguard read the same active Night Watch task. Reserve, trail light,
prior sightings, lamp state, knocking and occupied cover refine instructions only.
Optional discoveries never gate progress. Only reachable player sounds accepted by Crane
count toward the first investigation. Rejected sounds never produce detection feedback.
Only the original fuel-low, cellar hum, footprints, stalker-noise, figure-advanced,
knocking and sustained hiding signals advance the chapter, in order. Never publish
AI coordinates. The shore marker is a public lookout, independent of figure positions.

##### Watch HUD and durable checkpoints
- The course follows confirmed story events and live device state. A broken cartridge, fuel transfer and physical ignition are distinct tasks. Storm diagnosis is an optional route. The original crank, darkness and healthy-charge conditions still gate progression. Companion guidance uses the same view.
- SaveSystem publishes a scene-facing persistence receipt only after a local write attempt or acknowledgement of the matching cloud revision. CheckpointReached alone is never proof of persistence.
- Schema 1 gains optional capture version, profile, slot, elapsed campaign and accumulated healthy-storm seconds. A safe manual save captures current doors, physical flags, inventory, vitals, pose and lamp together. Unsafe pursuit, scripted hiding and active finale intervals retain the last recoverable checkpoint. Entry snapshots belong to the destination. Continue initially chooses the latest valid local slot for the active profile. Explicit load and retry stay within the chosen slot. Ranked time stays server-owned.
- Gameplay high contrast increases text outline strength without adding HUD plates. Acoustic levels remain driven by NoiseHeard and NoiseRegistered.
- Safe footprint inspection commits A2-B03. Restore reconstructs Crane through his authored spawn without replaying the signal. Later knocking and hiding remain protected. Both clue pages commit independently in Act 4. A restored recorder is stopped only once its evidence is known.
- Capture v2 stores pitch, stamina, exhaustion and the server-issued run reference. A restored run still requires the authenticated server recovery check. Retry does not start a timer. Manual save blocked during a device session. Stable device exits commit physical state.
- Aiming at a hiding place during preparation identifies cover. In the storm, the chart can route a player short of breath to nearby cover. These route hints do not complete story or award challenges.
- Spring Boot checks modern mission envelopes against the authenticated profile, requested slot, chapter, cursor, inventory, evidence and flags before any write. Legacy envelopes without a versioned mission retain their prior migration path. Malformed writes cannot advance the revision.
- A4-B04 remains the story cursor when the shed key is acquired or the room lock opens. These two physical events refresh that checkpoint after dispatch. A new checkpoint must not mix an older episode with a later actor pose. The house front exit is the recommended route to the yard.
- Slot cards use the chart room at the captured feet, the actionable task, and campaign playtime at capture. Profile changes invalidate pending Continue requests. Verified destinations use matching local and cloud mission lists. Legacy emergency files without embedded mission ownership are confined to their original path.
- While the family photo exclusively owns the cinematic camera, Crane cannot initiate a catch. Cancellation releases protection immediately. Once the revelation commits, existing post-reveal behavior takes over. Saves are unavailable while that camera is leased.
- The final watch uses the live hold and dawn clocks, saved independently of player options. Until dawn, Retry uses the committed hold or intervention boundary. After dawn the pier route is available. The Act 5 approach uses the main tower exit. Optional storm service stays available between crank bursts if the player reaches the generator with a healthy beam.
- In Act 5 guide the descent to the main entrance before handing the chart off to the yard or pier. Use the actual tower door position. Save previews omit temporary pursuit instructions.
- Save writes stage both primary and emergency replacements in their destination directory. A failed write to both destinations retains the previous files. Save verification operates in a disposable namespace and must not overwrite the active profile.
- On scene entry the pocket torch is granted only if absent. Resuming an in-chapter checkpoint skips the chapter title and inventory acquisition replay.

##### Coastal presentation and recovery
- A cloud read and its conflict decision belong to the original session, profile, selected slot and local snapshot version. A superseded reply must leave live data alone.
- Crane's visual hierarchy maintains head clearance during contact. Camera recoil is collision limited. Neither can move the AI root, change hit eligibility or issue gameplay events.
- Rain gusts, surface dampness, pine sway and light colour follow existing atmosphere state. These visual changes never modify the playable ground, navigation or weather timers.
- Device result headings describe the station. The existing committed result owns the reward and next task. Camera fades, hand motion and Drowned pose offsets have no gameplay authority.

#### Phase 13 — checkpoint and interaction continuity

- Each signed-in profile has one pending cloud snapshot per slot. Coalesce writes within a slot, serialize each slot independently and discard callbacks from previous profiles. Only the committed snapshot may advance its cloud revision. Dropping an upload must never erase local progress.
- A cloud-only slot cannot inherit another slot's revision. A failed slot selection restores the previous selection and reports the failure. Preview responses belong to the session that requested them.
- Focus checks reuse scratch storage and retain line-of-sight, physical reach and hold rules. Releasing a control or losing focus still ends the interaction once.
- After Gear Factory records a flooded starter, focus provides directions to the lantern room. A repeated press on the failed starter emits no restart sound, acoustic stimulus or second reward. Restoring a failed generator stops any existing idle loop.
- Companion transmissions expand the channel for unread messages, distress, pending requests and control input. An acknowledged message may collapse without changing its delivery state.
- Stable in-act checkpoints record the held tool and torch switch independently from inventory ownership. Legacy snapshots and chapter starts default to empty hands. Only restore an owned tool, after initialization, without replaying pickup or attack events.
- Night Watch uses the existing reserve countdown to guide a descent toward cover. The fuel threshold still owns the shanty trigger. Scouting is optional.
- Cloud receipts update metadata against the committed local flags. Discoveries added while an upload is pending belong to the next save. For existing local capture-version-2 files only, a discrepancy confined to chart/ or watch/ metadata may use the committed outer list. Story, physical flags, items, pages, profile and slot must still match. Cloud payload validation remains strict.
- The optional flooded-starter hint recommends crouching on the spiral. It does not alter acoustic detection, stair patrol or the dynamo objective.
- A deliberate Use cloud decision must load the chosen valid remote checkpoint or return an unavailable result without changing local progress. Continue and the conflict picker identify the act and current task without exposing internal beat and database revision identifiers.
- After the credits fade in, EndingUI displays the last watch's recorded grade and time above Main Menu when available. The report is local, including on restored completions. Its display neither submits results nor waits for network confirmation.

##### Phase 13B | Surface and instruction ownership

- A campaign scene load may decorate existing render anchors with shared maritime materials and non-interactive visual children. Preserve roots, colliders, physics layers of gameplay objects, item identities, event order and navigation. Never persist dressing in a checkpoint. Weather remains the only owner of sky state.
- The active WatchCourse task owns objective guidance. A first hint identifies a destination and the next hint gives the action. Reset this progression when the task changes. Only a committed story event can trigger a story completion cue. Modal views and cinematics retain exclusive input.
- Hints use the active location and a scene clue for the first request and the existing task-specific procedure for a repeat. When danger interrupts, show safety guidance immediately. Failure coaching is presentation only. It cannot issue a retry, consume inventory, grant progress or submit a challenge result.
- Inventory descriptions are based on acquired IDs only. Concealed story evidence stays gated. Eye motion and figure pose variation must not feed back into perception, dialogue timing or root motion.
- Timed record labels use the server's integer milliseconds. Format long durations as minutes and seconds without changing leaderboard order, submission data or eligibility.
- Brass and iron railings keep metal shading. The cellar uses a low, cool reflected-light floor on masonry, independent of enemy vision, blackout logic and torch power. Posed foliage, breathing and hand easing are visual only.
- Hardware on a hiding spot is visual only. Hide this trim for the occupied spot on HidingEntered and restore it on HidingExited. The original pose, line of sight and interaction collider remain authoritative.
- Refreshing a reserve or progress reading does not count as another hint request. Preserve the displayed clue level until the next request or task change.
- The refrigerator shell is cosmetic. Retain its original body collider and latch. Act 2 scouting can discover the same cover entries as Act 1. Observation grants no items, progress or stealth immunity.
- A companion room without an operator shows its invite briefly. F9 recalls it without cycling a radio call. Incoming membership requests and connectivity loss take precedence, including during device use. Do not display controls for an absent operator.

#### Phase 13C • Moving surfaces and actors

- AtmosphereController's interpolated weather drives wind, surface detail, wetness, visibility and the ocean. The ferry reads the visual wave bands. Only Boatman owns the moving keel and wake. Checkpoints retain the original weather phase and voyage gates, never transient wave, foam or particle state.
- Presentation may offset the existing hull during travel and ease it to the exact mooring. The camera shares the seat, with reduced roll under reduced motion. The ferry never writes the water trigger, flooded state or boat availability.
- Rain impacts require an exposed surface and an unsheltered viewer. No impact emits an acoustic stimulus. Flash brightness uses the original storm strike and accessibility setting. Thunder and enemy masking remain owned by StormController.
- Foot, face, posture, garment and cinematic offsets are visual. No change to root navigation, observer checks, interactions, story event ownership, skip, rewards, saved flags or voice playback.

#### Act 5 • Farewell on foot

- A5-B04 authorizes one shoreline sequence. DoorwayBlock releases Crane before the shore takes over. His pursuit agent and root motion stay off. The existing opening eyelid transition masks initial staging. Only the shore stride controller may move him during the visible exit.
- Keep Daniel, the hum and the approved final line in order. Wait for the line to end before turning. Grounded footsteps use planted feet, the island surface and local wave height. Only foot contacts create step cues. Ripples are presentation only. Kneeling starts after the last wading step.
- Finishing or skipping retires Crane and publishes last-line once. A5-B05 commits a stable boarding checkpoint. Restoring it keeps Crane retired and restores BoatEnding availability without replaying the farewell or emitting another beat. A5-B04 saves still play the farewell. A5-B06 remains the completion gate.
- If the current feet are too near a pier rail for a standing capsule at A5-B05, resolve the boarding pose against the dock deck with full standing clearance. Never deliberately return Daniel to the lantern room after a successful farewell.

##### 13E / 13F · Shore and watch
Act 5 Hold starts a staggered submerged approach to the first shallow shelf on each surveyed lane. This carries no attack or objective credit. Beyond that shelf only the existing unseen, lamp-authorized advances are permitted. FigureAdvanced continues to describe a committed step. In Act 5 FigureAtDoor requires physical arrival, and diversion, recoil and dawn cancel pending contact. DawnReached supersedes pursuit, permitting a reaction, pivot and uninterrupted reverse traversal even under observation. Retire below the trough. Restored post-dawn checkpoints remain clear.

Watch guidance derives optional detours, return routes and resource advice from live local state. Directions never grant discoveries, spend supplies, submit puzzles or commit beats. Pursuit and cover take precedence over optional investigations. Persisted mission flags remain authoritative on reload.

##### Drowned appearance
The existing Shallows animator and surveyed movement remain authoritative. Salt growth, streaming wrack, facial damage and asymmetrical poses are cosmetic. No sight, hearing, advance, attack, reward or checkpoint events originate from them. Observation freezes the figures under the existing rules. Secondary motion respects reduced motion and pauses. Crane keeps his separate identity.

##### Night Watch sighting and lethal impact
- A2-B05 guides Daniel to the east edge of the tower courtyard, then gives relative camera directions. A visible upper body counts when the waist is occluded. No interaction key, exact standing position or enemy map pin is required.
- During the first Night Watch lesson a brief continuous look away can bring the first wave forward. All normal darkness, observation, freeze and movement gates still apply. Only a real advance may emit figure-advanced. Later waves keep their normal intervals.
- PlayerDeath triggers one nonverbal death.undertow cue on the SFX bus. The lethal reaction does not request Daniel's spoken catch line or a startle gasp. Surviving an attack retains the hit reaction.

##### Tidal footing
- The east pool and dock foreshore use the solid island mesh and the matching baked navigation surface. Open Sea supplies mean tide, never physical support. Submerged cellar floors and dry decking are excluded. Waves affect spray rather than locomotion.
- Depth reduces travel speed and disables knee-deep sprinting. A wet boot replaces its surface on the ordinary FootstepSystem event, with one NoiseEmitter emission per contact. Particle wakes do not emit gameplay noise.
- Follow shore navigation under the existing sight and light gates. Submerged emergence and dawn exits retain authored routes beyond navigable ground.
- A loud wet footfall may divert one nearby, unobserved, eligible Drowned after masking. Respect cooldown, darkness, freeze, first-sighting lesson, solid occluders and finale scripting. Never award a story step from a sound.

##### Storm instructions and chapter handoffs
- On A3-B02 guide the player to the lantern-room crank. Testing the generator is optional and never substitutes for the first effective stroke. After A3-B03 tell the player to leave the station, let the beam dip and turn away from the sea. Only the existing darkness advance releases A3-B04.
- Display accumulated healthy seconds separately from current charge. Use StormSettings for both the threshold and duration. Time already counted survives a dip. Danger and occupied cover retain priority. The journal, HUD and live Power Rush screen must agree, including on checkpoint recovery. Guidance never emits a story signal.
- For automatic adjacent-act handoffs, finish dialogue, ignition and any open final diary first. Fade to a single chapter card giving the last action, next chapter and destination. Do not replay a second title on entry. New Game, Continue, retries, cloud conflict handling and menu loads retain their own flow.

##### Phase 13H · Campaign guidance
- StoryDirector and committed flags own advancement. WatchCourse derives the brief, purpose and actionable destination from live equipment, threat and evidence. Hide optional work during pursuit. Never expose future beats as pending work.
- The journal opens on the current watch. Detailed help is opt-in. The Coastguard receives the same current task and place without the detailed puzzle hint. Range measures the displayed route waypoint.
- Record completed work and named device outcomes from earned story flags and committed physical device results. Chapter reports stay in the journal. Local summaries confer no leaderboard eligibility.
- Opening the journal with the Journal binding lands on the Watch log. Explicit inventory and evidence requests still open the selected tab. Refresh the open task and hint as the world changes. Completion of the finale hold is based on FinaleDirector healthy time. The separate dawn phase remains authoritative after intervention.
- Compact chart headings identify the current room or floor. Destination instructions stay in the objective strip and on the expanded chart. A route turn and the final destination can be on different floors. Keep the text readable over open sky.
- During inspection only, lift the family print’s reflected colour and settle Crane’s gaze toward the child in the remembered shot. Restore the original renderer override on cancellation, skip, normal completion and disable. No photo presentation change emits a story event or alters the dialogue.
- Power Rush accuracy is undefined until a judged stroke. Assisted charge and the number of judged strokes are independent. Only show a percentage after an attempt. Resolve the finale clock before Start as well as during operation.
- Frame the remembered portrait using the posed head once per recall, retaining the tower in view. A short-range, shadowless fill exists only for the recalled human visual. Restore removes it before gameplay resumes.
- Dynamo guidance is exclusive to the owning scene. Act 3 uses the storm gate. Act 5 uses FinaleDirector even if an inherited StormEndCondition exists in the same scene. Practice and ranked sessions use their own definitions.
- A restored hunter may still be navigating during recognition. Detach only the remembered human visual for the shot and restore its original parent, sibling, scale and local pose before returning the actor to gameplay. The AI root and path must remain untouched.
- An elevated dawn checkpoint always routes down the spiral before the pier, regardless of the entrance door’s restored swing angle.

##### Campaign equipment and evidence integrity

StoryDirector remains the authority for chapter boundaries. A3-B09 and A5-B04 may release an occupied dynamo without issuing a puzzle win. An assisted turn can supply real power. Only intentional manual input contributes to Story accuracy. Charge present at entry is never output for this turn. A voluntary exit with no work is cancellation. Partial physical output survives an exit or interruption without fabricating a completion. Only explicit, successful service publishes completed then reward_committed once. Challenge rules remain separate.

Opening reserve storage shows wheel positions. A deliberate inspection of the attached service tag reveals the combination. Wrong tests give mechanical feedback without releasing the shackle. The archived tape may produce transport noise when accessible, but the full greeting and A4-B03 require reconstruction, playback and confirmation. Concealed devices must not report activity. Campaign navigation distinguishes distance along the route from a turn marker. Preparing the cellar route on night watch may request a reserve inspection before the automatic low-level warning. This uses the lamp's existing one-shot request, with no fuel loss or new story flag.

Story device operations keep the seven existing IDs. A mounted cartridge, sealed hose, and aligned starter authorize the next physical step. The reserve wheels and shackle are the campaign lock. Story Signal Escape uses the actual receiver dial, interference and a sustained lock before committing signal-tuned. A failed or cancelled tuning attempt cannot publish the carrier. Online variants retain their own scoring and mechanics.

On a manual save between A5-B02 and A5-B03, resume Crane's intervention and wait for his real arrival before starting dawn. The courtyard remains in Flood if A5-B01 is still outstanding. Dawn after A5-B03 advances with working light and pauses during a catch. The restored light and dawn clocks use their separate existing fields.

The locked Act II cellar handle requests reserve-inspection through StorySignal before testing its lock. Only the night-draining lamp may answer this request through the existing reserve callback. Only A2-B01 unlocks this door. A1 and A4 gates are unaffected.

Campaign telemetry extension. Keep the existing eight fields and IDs. In addition to cancelled (no work), the service may end as interrupted (damage or lost control), partial (measured fuel or charge already delivered), or watch_closed (A3-B09 or A5-B04). These three outcomes are campaign-only and never competitive finishes. They supersede the earlier generic cancelled encoding for unfinished work. Earned watch milestones remain owned by StoryDirector. The starter diagnosis and archive speaker identity belong after discovery.

Stored charge is a percentage of the current battery. The dynamo work counter measures cumulative output across discharge cycles. Label gross output in battery equivalents once it reaches capacity and reserve percentage readouts for stored levels and fractional output.

##### Final player review

The campaign fuse interface uses the existing cartridge and spare state on entry and after each action. A seated cartridge requires tracing the three contacts and reaching the terminal. Once the trace succeeds, contact closure is automatic. The HUD must not ask the player to repeat completed repairs. The fuel valve remains a separate manual action after the pressure test. No change to device authority, rewards or online controls.

During A2-B05 after observation, when facing inland and safe, the existing reserve readout shows remaining fuel and the lamp's actual weakening threshold. Hide the reading under immediate threat. Floor directions may remain available on a known destination even when a route is temporarily unavailable. Only a valid route may supply a turn marker or distance.

Character presentation uses actual ground travel for stride feedback. A stationary root must not keep stepping on residual navigation velocity. A planted boot releases smoothly as movement stops. A repeated conversational cue does not restart the same seated clip. These corrections do not move the actor root or change story timing.

On the frame the room lock opens, the key control relinquishes the hand, hides the hold prompt and shows the existing unlocked confirmation. No second door action is sent. Pre-posed hands retain the shaft contact axis through near-parallel wrist orientations. A stationary flashlight keeps the authored grip and beam socket.

During the final hold, the front door prompt applies only to a player outside at entrance height. An upstairs player beside the balcony door still needs the lantern dynamo.

#### Final watch • campaign presentation

The seven device sessions keep their existing operation, cancel and reward owners. In Acts III and V the crank is turned by hand and opens no panel. Stored charge is bounded to 100 percent. Work over several discharges uses battery equivalents. Holding assist flags the timed story run separately from a manual run. Ranked practice continues to use its existing challenge rules.

The storm needs three turns of the crank and the darkness advance. Between them Daniel bars the door, fetches a spare pin from the keeper’s quarters and lashes two shutters on the gallery. Act V needs 32 healthy seconds after the courtyard, a real lure arrival and 26 seconds of lit dawn. A brief live view follows Crane during his intervention while the controls stay available. The camera cannot complete a beat. In Night Watch a reserve inspection increases consumption only above the weak-beam threshold. The figures still require observation, broken sight and weak light. Knocking ends after one escalating phrase and a quiet interval in cover still completes the encounter. Cover narrows the view and nearby breathing follows the existing noise path.

First Light recommends collecting the can on the way from Marta to the tower. The lamp still allows an earlier visit. First-watch service gives the circuit priority if Daniel already has fuel, then the hose, then ignition. All three require separate inputs. The keeper’s door is on the upper landing above the study. World lettering uses the existing lintels and never adds collision. Recognition holds the print again before lowering it. The final boarding step moves only the owned camera before the covered seat transfer.

Campaign timing edition 2.3 separates the shorter watch from previous ranked records. Only this edition uses split lower bounds of 50 and 56 seconds for Acts III and V, allowing two seconds of transport variation. Older runs retain their original checks. Online challenges use their own 4.0 edition.

The borrowed human rig in the family memory eases its leading arm back toward the torso during recognition. This affects only the memory pose. The original animation supplies the fingers, and the camera, trigger and evidence stay with their existing owners.

When the Act II locker has no serialized investigator, entry resolves the existing scene stalker once. Breathing stays on NoiseEmitter and uses the authored danger radius. The generator locker faces the approach across the tower, with the player retaining manual peek. The camera does not track or reveal hidden actors.

Catch framing keeps the impact offset through the fall. A swept camera radius constrains both the low eye point and the setback against the level. These offsets never change the player capsule, damage result or Retry checkpoint.

In Act III, direct pursuit contact now has a short shoulder anticipation before the existing catch and block checks. Breaking contact cancels it. Search, locker checks, the crank climb and the post-reveal pause keep their separate conditions.

During an unreduced catch the gaze follows the attack through most of the fall. The landing view stays above low stair trim and the sweep includes solid prop colliders. Reduced motion continues to suppress the animated fall.

The service tag beside the shackle is the source of the reserve combination. After inspection, the lock panel describes wheel order without copying the four digits into the status or header. The physical tag remains readable on return.

At full cinematic eyelid closure, hand meshes stay masked even if their overlay camera renders after the eyelids. The grip continues to update under cover and is visible again on opening.

The live courtyard angle has a short, local, shadowless fill to separate Crane’s coat from unlit ground. It exists only while the camera is active, follows the same exposure envelope and does not affect gameplay light, AI sensing or the beacon.

On the Act V breach and dawn beats a brief live shoreline inset shows the west shallows while Daniel remains free to move. It never feeds observation, aim or gameplay input. It uses a fixed shot and closes before the farewell.

The retreat shot waits for a returning figure to enter the west shallows, including after Continue. It expires without displaying a shot if no actor reaches the frame. It does not move any figure or affect the dawn clock.

##### Exterior escape and Daniel
The courtyard ladder is a reversible traversal on the tower's south gallery. E mounts from a grounded landing after the tower has opened. W and S travel up and down. Climbing owns a player control lock and suppresses the torch until release. Each rung uses existing acoustic feedback. A checkpoint records the last safe landing during traversal. No story event, reward or chapter transition is issued by the ladder. The spiral remains available. FireAxe is a retired optional inventory ID, accepted only for legacy save compatibility. Daniel's supplied rig replaces the wardrobe body while first-person hand interactions retain their separate bindings.

The ladder fits between existing gallery posts 10 and 11. Act 1 checks the committed tower-opening beat. During the Act 5 light defense, the downward prompt is withheld until the threat ends. Mounting requires grounded, standing, unlocked movement and a clear approach facing the ladder. The existing Interact and Move actions drive traversal. Landing restores the previously held light and its switch state. Death and checkpoint restore clear traversal ownership. Manual saves still follow the ordinary mission restrictions. An act-start restore in the same loaded scene uses the original entry transform.

##### Advanced encounters
Daniel can evade or shove at close range. The exterior ladder restores the torch after dismounting.
Crane owns perception, navigation and one pending strike. Hunt requires clear sight. A registered noise is an investigation lead, never proof of continuous sight. Hunt retains the last witnessed position. A witnessed locker entry or registered loud breath can justify inspecting that locker. Quiet concealment after the knocks requires a quiet breathing interval and no unresolved pursuit. Threat cues never disclose coordinates.
A single attack clock drives the visible reach and the impact check. A miss still costs recovery time. A defensive shove spends stamina. PlayerHealthState.TakeDamage is the damage authority and only zero health permits the fatal sequence. Reveal, disable, death and restore invalidate pending contact. No attack can be started during checkpoint protection. The finale darkness grace event is a bounded damage pulse subject to the same health rules. No new checkpoint schema or network message is required.

##### Survival gameplay pass
One Crane owns navigation. Committed strikes, witnessed cover inspection, recent visual pursuit and an accepted stair transit outrank repeated acoustic leads. Nearby repeats refresh a search without restarting the state. Loss of sight never updates the last witnessed point. Cabinet ejection gives a brief opportunity to move before another windup. Holding guard costs stamina, with a reduced impact cost for timing the raise. The noise band and temporary detection advice are independent of the mission destination.
Campaign reserve-lock lifecycle timing begins at the first physical wheel, service tag or test action. Testing the right combination authorizes the shackle action. Only the existing transaction grants the reward. Ranked timings remain server owned.
The campaign pause handler routes Escape to the active device first. A device that closed earlier in the same frame consumes that cancellation, even on enemy interruption. A later Escape can pause normally.

Storm machinery uses the existing masked NoiseHeard signal exactly once. A fixed crank transmits vibration up and down the tower structure. Only for that source, weight vertical distance by 0.32 when testing audibility. The destination remains the physical station, never Daniel's hidden position. Ordinary steps keep their floor and obstruction rules. The gallery threshold is the final approach to the 26.5 m deck. Stair patrols below it are not gallery arrivals.

##### Final targeted corrections
Retire FireAxe from campaign pickups, inventory and held tools. Validate old save envelopes before stripping that ID from both mirrors and clearing only the retired held tool. A close frontal shove costs stamina and staggers without granting items or damaging Crane. Maintain the same death, noise and checkpoint events.
The three replacement bodies share the existing Drowned avatar, route owner and animation controller. The fourth supplied model carries an axe and stays out of play. The exterior ladder retains its landing coordinates and receives wall shoes at the base. Post-recognition cover is presentation only and must not publish Act V events.

During the existing first-person dock recollection, only after Daniel finishes naming his father, cancel pending Crane contact and stage a defensive step and recoil. The apparition is a visual child with no simulation, reward or checkpoint authority. The photograph still commits A4-B05 through its existing completion path.

During the existing Act V live lure view, include the nearest visible shoreline actor in the framing when the courtyard sightline is clear. Camera framing cannot advance or reposition an actor.

On chapter completion, an active ladder traversal keeps its controls until dismount. Delay the chapter curtain so the hands cannot cover its text. Retry and explicit loading retain the current immediate release path.

##### Final campaign realism
- Preserve the existing Drowned manager, route ownership and observation gates. Skin seams share geometric and deformation representatives. Gait follows measured motion and depth. The beacon interrupts the reaching pose.
- Act III patrols cannot select a higher floor without evidence. A heard crank or a tracked target can still lead upstairs. The flooded starter is serviced inside the marked generator bay. Use its existing generator-restart transaction and checkpoint.
- After A4-B05 Crane cannot attack. The live actor uses a reachable guard point against an existing courtyard figure. No temporary enemy, new beat, damage, inventory or save entry is permitted. The last entry still owns A4-B06.
- During the siege, extinguished light plus the existing door threshold starts an explicit warning. The player can restore light to cancel the timed breach. This is a siege penalty, distinct from direct melee. Dawn ends pressure. Ladder contact and shore motion are visual changes only.

On Night Watch, an audible player action during visible pursuit can establish the first sound response after the last wet print. Use the same hearing radius, masking, floor and occlusion checks as investigation. Keep a live chase on its current target. A missed or inaudible action cannot establish the beat.

##### V6 presentation and contact

- On Night Watch the locker reports the live inspection, knocking and quiet-breath phases. The quiet interval and the actual story event remain authoritative. No timer in the HUD advances a beat.
- The flooded engine is an optional inspection. The gallery crank is the only storm power source. The bay sign and HUD destination describe the same south entrance.
- A committed Crane strike requires an unobstructed torso corridor at contact as well as the existing range, facing and vertical tests. A missed strike still consumes recovery.
- The gate defense uses the current scene actors. Only a nearby advancing figure reacts to the block. Bystanders flinch without being moved or changing story state.
- Beacon countdowns reflect active lamp time and DawnController progression. A courtyard view leaves Power Rush interactive. No new inventory events, story flags, save fields or server messages.

##### Focused route and performance cues
- In the storm and finale the chart can point to the existing exterior ladder at a usable landing. Reaching the ladder never commits a story event. Courtyard, dynamo, dawn and pier triggers keep their existing authority. During the siege, upper descent remains locked.
- The gate block and shore gestures affect pose only. The live courtyard shot replaces the world view above the active crank controls and never acquires input or changes the lamp clock. Credits retain the ending event and return action.

##### Final contact pass
- Ladder grip release, boot planting and wading alter presentation only. Movement, noise and progression retain their existing owners. Gate recoil and the existing impact cue follow the block contact window and fire once.

</details>

## Credits

<details>
<summary>Credits and required attributions</summary>

### The LightHouse Asset Credits

| Asset | Source | License | URL | Date added |
|---|---|---|---|---|
| Lamp beam cone, cookie/glow, fog and silhouette materials | Generated in-project by `ApplyGraphics1` | Original project asset | — | 2026-10-30 |
| Game Icons (selected HUD/menu icons) by Kenney Vleugels | Kenney | CC0 1.0 | https://kenney.nl/assets/game-icons | 2026-11-02 |
| UI pack, input prompts, interface sounds, and Kenney Future fonts by Kenney Vleugels | Kenney | CC0 1.0 | https://kenney.nl/assets | 2026-11-02 |

Credit text: UI assets and fonts by Kenney Vleugels, released under CC0 1.0.

Add every third-party art, texture, model, font, audio file, shader, and tool before it enters a playable build. Preserve the creator's requested attribution wording.

Every credited asset must also pass the import and runtime limits in `docs/performance-budget.md`; licensing approval does not override the 8 GB budget.

#### Reference visual pass — 2026-11-03

Original procedural salt plaster, timber, iron, slate and coastal scrub textures; original house, radio desk, barrels, spiral treads and lantern gallery geometry: created for The LightHouse in this repository. Source: `ReferenceSurfaceLibrary.cs` and `ReferenceVisualPass.cs` (local source; no external download URL or third-party license). The three user-provided WhatsApp screenshots are visual references only and are not distributed as game assets.

#### Interior v2 and High-Quality Look — 2026-11-08

Original modular interior kit prefabs, continuous ramp staircases, subterranean vaulted cellar corridor, secret room complex with functional rotating reel-to-reel transmitter (`ReelRotator`), packed Metallic-Smoothness PBR Lit materials, reflection probe arrays, and validation test suite: created for The LightHouse in this repository. Source: `InteriorKit.cs`, `InteriorKitBuilder.cs`, `InteriorLayoutBuilder.cs`, `InteriorSettings.cs`, `LightingAndAtmospherePass.cs`, `LevelPreviewCapture.cs`, `InteriorValidation.cs`, and `ReelRotator.cs`.

#### Voice System & Sound Architecture — 2026-11-09

Original voice data architecture (`VoiceLine`, `VoiceDatabase`, `VoiceSpeaker`), decoupled `VoiceManager`, audio ducking system, studio recording script, casting documentation, and multi-act voice validation suite: created for *The LightHouse* in this repository.
Source: `Assets/_Project/Scripts/Voice/` and `Assets/_Project/Scripts/Editor/`.

Recommended external audio references and verified production asset specifications:
- Dialogue Architecture & Subtitle Management: *Dialogue System for Unity* (Pixel Crushers) & *Master Audio - AAA Sound Solution* (Dark Tonic Inc).
- Character Reactions & Foley Breathing (Daniel Hale): *Male Voice, Breaths, and Grunts FX* & *Horror Foley & Movement*.
- Creature Vocals & Respirations (Thomas Crane & The Drowned): *Horror Voices, Screams, and Death Rattles* & *Ghostly Whispers & Spectral Ambience*.
- Vintage Radio & Tape Noise (Marta & Hidden Recorder): *Vintage Radio & Walkie-Talkie Static SFX* & *Analog Tape & Recorder Foley*.
- Maritime Lullaby & Acoustic Resonance: *Maritime Sea Shanties & Nautical Music Pack*.
- Development placeholders generated locally using macOS built-in speech synthesis system (`say` / `afconvert`).

#### Spatial sound design — 2026-11-26

The procedural SFX and ambience placeholders are original project assets synthesized locally by the audio editor tooling. Delivery filenames and cue descriptions are in [the sound list](https://github.com/ratul1918/TheLightHouse/blob/3259cf57d6dde17111afcadea3023b213e36ec66/docs/audio/sound-list.md). Add source and license information when a placeholder is replaced with third-party audio.

#### World repair geometry

The repaired cottage facade, thresholds, timber connectors, and lantern ceiling reuse project materials credited above. Unity generated the navigation meshes and QA views from the project scenes.

#### Maritime interface typography

- Cinzel by Natanael Gama and the Cinzel Project Authors, SIL Open Font License 1.1. [Upstream license](https://github.com/google/fonts/blob/main/ofl/cinzel/OFL.txt)
- Inter by the Inter Project Authors, SIL Open Font License 1.1. [Upstream license](https://github.com/google/fonts/blob/main/ofl/inter/OFL.txt)
- Cormorant Garamond by Christian Thalmann and the Cormorant Project Authors, SIL Open Font License 1.1. [Bundled license](https://github.com/ratul1918/TheLightHouse/blob/3259cf57d6dde17111afcadea3023b213e36ec66/Assets/_Project/Fonts/CormorantGaramond-OFL.txt)

#### Horror sound set, 1 January 2027

Performed and arranged for The LightHouse. The sources are in `tools/audio/horror/`.

- **Score.** Original music, and an arrangement of the traditional shanty *Leave Her, Johnny* (public domain), played from recorded instruments. [VSCO 2 Community Edition](https://github.com/sgossner/VSCO-2-CE) by Versilian Studios, CC0 1.0, for strings, organ, gongs and drums. [Versilian Community Sample Library](https://github.com/sgossner/VCSL), CC0 1.0, for wine glasses, bowed psaltery and tubular bells.
- **The Drowned, Crane and Daniel.** Acted with the open voice model [Qwen3-TTS](https://github.com/QwenLM/Qwen3-TTS) by the Qwen team, Apache License 2.0, run locally, then shaped by hand. No recording of an outside performer was copied. Daniel's cries follow his own existing voice in the game.
- **Groans.** [Zombie Moans](https://opengameart.org/content/zombie-moans) by Darsycho, CC0 1.0, layered under the Drowned and Crane.
- **The house.** Creaks, hinges, knocks, water and struck metal from [100 CC0 SFX #2](https://opengameart.org/content/100-cc0-sfx-2) and [100 CC0 metal and wood SFX](https://opengameart.org/content/100-cc0-metal-and-wood-sfx) by rubberduck and [50 RPG sound effects](https://opengameart.org/content/50-rpg-sound-effects) by Kenney, CC0 1.0.

#### Harrow Rock sound effects and field recordings

The game and comparison recordings use edits of the following works. Edits include excerpting, filtering, pitch and level changes, loop joins, layering and conversion to game formats. The [source register](https://github.com/ratul1918/TheLightHouse/blob/3259cf57d6dde17111afcadea3023b213e36ec66/tools/audio/island/SOURCES.csv) and [cue sheet](https://github.com/ratul1918/TheLightHouse/blob/3259cf57d6dde17111afcadea3023b213e36ec66/tools/audio/island/DELIVERY.csv) identify the retained material and adaptations.

Under [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/)

- [Thunder / Lightning Ambience – Field Recording](https://opengameart.org/content/thunder-lightning-ambience-field-recording) by Gregor Quendel. Three storm excerpts adapted into outdoor and interior thunder.
- [Rain on Window Loop](https://opengameart.org/content/rain-on-window-loop) by alxl. Adapted into indoor rain, glass and window contact layers.

Under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)

- [Sea and river wave sounds](https://opengameart.org/content/sea-and-river-wave-sounds) by RandomMind, used for hull wash, swell and shore movement.
- [Park ambiences](https://opengameart.org/content/park-ambiences) by Thimras, used for wind and moving foliage.
- [AMB Rain Loop 2](https://opengameart.org/content/amb-rain-loop-2) by XeonFolf (Kresiek The Furry), used for weather and receiver textures.
- [Solo Seagull Sound Effects](https://opengameart.org/content/solo-seagull-sound-effects) by Rango Mango.
- [100 CC0 metal and wood SFX](https://opengameart.org/content/100-cc0-metal-and-wood-sfx) and [100 CC0 SFX #2](https://opengameart.org/content/100-cc0-sfx-2) by rubberduck.
- [50 RPG sound effects](https://opengameart.org/content/50-rpg-sound-effects) by Kenney.
- [Fantozzi’s footsteps](https://opengameart.org/content/fantozzis-footsteps-grasssand-stone) by Fantozzi, shared by qubodup.

</details>

<details>
<summary>Asset sources and rights</summary>

### Harrow Rock · source rights

Powered by [Poly Haven](https://polyhaven.com/our-api). The [asset license](https://polyhaven.com/license) is separate from the [API terms](https://github.com/Poly-Haven/Public-API/blob/master/ToS.md). Keep the source credit with the acquisition tools. Recheck API terms before commercial or automated redistribution. [ambientCG licensing](https://docs.ambientcg.com/license/) covers Metal063. The [CC0 dedication](https://creativecommons.org/publicdomain/zero/1.0/) allows conversion, optimization and use in Unity. These entries cover only the incoming artwork. No existing character, voice, music or third-party code is relicensed.

| Source | Provider | Artwork terms |
|---|---|---|
| [coast_rocks_01](https://polyhaven.com/a/coast_rocks_01) | Poly Haven | CC0 1.0 |
| [rock_moss_set_01](https://polyhaven.com/a/rock_moss_set_01) | Poly Haven | CC0 1.0 |
| [rock_moss_set_02](https://polyhaven.com/a/rock_moss_set_02) | Poly Haven | CC0 1.0 |
| [pine_tree_01](https://polyhaven.com/a/pine_tree_01) | Poly Haven | CC0 1.0 |
| [fir_tree_01](https://polyhaven.com/a/fir_tree_01) | Poly Haven | CC0 1.0 |
| [pine_sapling_small](https://polyhaven.com/a/pine_sapling_small) | Poly Haven | CC0 1.0 |
| [pine_sapling_medium](https://polyhaven.com/a/pine_sapling_medium) | Poly Haven | CC0 1.0 |
| [grass_medium_01](https://polyhaven.com/a/grass_medium_01) | Poly Haven | CC0 1.0 |
| [fern_02](https://polyhaven.com/a/fern_02) | Poly Haven | CC0 1.0 |
| [dry_branches_medium_01](https://polyhaven.com/a/dry_branches_medium_01) | Poly Haven | CC0 1.0 |
| [tree_stump_01](https://polyhaven.com/a/tree_stump_01) | Poly Haven | CC0 1.0 |
| [dead_tree_trunk](https://polyhaven.com/a/dead_tree_trunk) | Poly Haven | CC0 1.0 |
| [rocky_trail](https://polyhaven.com/a/rocky_trail) | Poly Haven | CC0 1.0 |
| [forest_ground_04](https://polyhaven.com/a/forest_ground_04) | Poly Haven | CC0 1.0 |
| [stone_wall](https://polyhaven.com/a/stone_wall) | Poly Haven | CC0 1.0 |
| [rustic_stone_wall](https://polyhaven.com/a/rustic_stone_wall) | Poly Haven | CC0 1.0 |
| [mossy_stone_wall](https://polyhaven.com/a/mossy_stone_wall) | Poly Haven | CC0 1.0 |
| [wood_planks_grey](https://polyhaven.com/a/wood_planks_grey) | Poly Haven | CC0 1.0 |
| [old_wood_floor](https://polyhaven.com/a/old_wood_floor) | Poly Haven | CC0 1.0 |
| [weathered_brown_planks](https://polyhaven.com/a/weathered_brown_planks) | Poly Haven | CC0 1.0 |
| [wood_peeling_paint_weathered](https://polyhaven.com/a/wood_peeling_paint_weathered) | Poly Haven | CC0 1.0 |
| [grey_roof_tiles](https://polyhaven.com/a/grey_roof_tiles) | Poly Haven | CC0 1.0 |
| [painted_wooden_cabinet](https://polyhaven.com/a/painted_wooden_cabinet) | Poly Haven | CC0 1.0 |
| [painted_wooden_table](https://polyhaven.com/a/painted_wooden_table) | Poly Haven | CC0 1.0 |
| [painted_wooden_chair_02](https://polyhaven.com/a/painted_wooden_chair_02) | Poly Haven | CC0 1.0 |
| [vintage_cabinet_01](https://polyhaven.com/a/vintage_cabinet_01) | Poly Haven | CC0 1.0 |
| [wooden_crate_01](https://polyhaven.com/a/wooden_crate_01) | Poly Haven | CC0 1.0 |
| [wooden_crate_02](https://polyhaven.com/a/wooden_crate_02) | Poly Haven | CC0 1.0 |
| [Lantern_01](https://polyhaven.com/a/Lantern_01) | Poly Haven | CC0 1.0 |
| [qwantani_sunrise_puresky](https://polyhaven.com/a/qwantani_sunrise_puresky) | Poly Haven | CC0 1.0 |
| [overcast_soil_puresky](https://polyhaven.com/a/overcast_soil_puresky) | Poly Haven | CC0 1.0 |
| [kloppenheim_06_puresky](https://polyhaven.com/a/kloppenheim_06_puresky) | Poly Haven | CC0 1.0 |
| [coastal_rocks](https://polyhaven.com/a/coastal_rocks) | Metadata only | No import |
| [Metal063](https://ambientcg.com/view?id=Metal063) | ambientCG | CC0 1.0 |

</details>

<details>
<summary>Audio license manifest</summary>

### Audio license manifest

Reviewed on 2026-12-02. The [asset inventory](https://github.com/ratul1918/TheLightHouse/blob/3259cf57d6dde17111afcadea3023b213e36ec66/docs/audio/AUDIO_ASSET_INVENTORY.csv) records paths, format, channel count, levels and SHA-256 for every audio file under Unity's Assets directory. The rows below cover the identified external recordings and production tools. The production sound library was synthesized locally. No third-party game effects, music, voice recordings or paid voice services were added.

| Legacy recording | Creator and upstream source | License and attribution | Local paths |
| --- | --- | --- | --- |
| Oceanwavescrushing | Luftrum. [Wikimedia source and original recording](https://commons.wikimedia.org/wiki/File:Oceanwavescrushing.ogg) | [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/). Credit Luftrum, link the source and license, and disclose modifications when applicable. Local filename was changed. | Assets/_Project/Audio/Ambience_Ocean_Waves.ogg and Assets/_Project/Resources/Audio/Ambience_Ocean_Waves.ogg |
| Rain and thunder | Caesar. [Wikimedia source](https://commons.wikimedia.org/wiki/File:Rain_and_thunder.ogg) | Author released it into the public domain worldwide, with unrestricted permission where a dedication cannot apply. Keep credit in the project manifest. | Assets/_Project/Audio/Ambience_Rain_Storm.ogg and Assets/_Project/Resources/Audio/Ambience_Rain_Storm.ogg |
| WWS Foghorn | Torsten Nilsson / Work With Sounds. [Wikimedia source and original recording](https://commons.wikimedia.org/wiki/File:WWS_Foghorn.ogg) | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Credit the creators, link the source and license, and disclose modifications when applicable. Local filename was changed. | Assets/_Project/Audio/Sfx_Lighthouse_Foghorn.ogg and Assets/_Project/Resources/Audio/Sfx_Lighthouse_Foghorn.ogg |
| White noise | Omegatron. [Wikimedia source](https://commons.wikimedia.org/wiki/File:White_noise.ogg) | Public domain on the source page because the waveform has no original authorship. | Assets/_Project/Audio/Sfx_Radio_Static.ogg and Assets/_Project/Resources/Audio/Sfx_Radio_Static.ogg |

Retain this manifest with exported distributions that contain the two CC BY recordings. The Unity ending displays the recording titles, creators and license versions. The existing project history also mentions [Kenney UI Audio](https://kenney.nl/assets/ui-audio), released as CC0. The current named production UI effects were synthesized from the project cues. The history does not identify a shipped file with a traceable Kenney recording, so the inventory does not assign individual WAVs to that pack.

#### Voice model and presets

The locally available Kokoro-82M model is released by hexgrad under [Apache 2.0](https://www.apache.org/licenses/LICENSE-2.0). The [official model card](https://huggingface.co/hexgrad/Kokoro-82M) describes production use and records the Koniwa and SIWIS training-data credits. The [official voice list](https://huggingface.co/hexgrad/Kokoro-82M/blob/main/VOICES.md) lists the British English presets used here. The [kokoro-onnx project](https://github.com/thewh1teagle/kokoro-onnx) distributes the version 1.0 model and matching preset bundle, and publishes its wrapper under MIT. Model weights, preset weights and tooling dependencies stay outside the Unity runtime. Only rendered fictional dialogue is shipped.

| Presets | Usage | Output |
| --- | --- | --- |
| bm_fable, bm_george, bf_emma, bm_lewis | Original fictional character casting with existing project identities | Assets/_Project/Audio/Voice/ and the explicit tape treatment in Assets/_Project/Resources/Audio/ |
| bm_daniel, bf_alice, bf_isabella, and alternate combinations of the selected presets | Audition comparison only | tools/audio/reference/auditions/ |

The original cue synthesis recipes and their production paths are listed in [the production index](https://github.com/ratul1918/TheLightHouse/blob/3259cf57d6dde17111afcadea3023b213e36ec66/tools/audio/production-cues.json). Unidentified retained project WAVs are marked as retained project audio in the inventory. That classification records custody and does not ascribe third-party rights or a creator without evidence.

</details>

Historical material is preserved in the [previous documentation tree](https://github.com/ratul1918/TheLightHouse/tree/3259cf57d6dde17111afcadea3023b213e36ec66/docs) and [archived project reports](https://github.com/ratul1918/TheLightHouse/tree/3259cf57d6dde17111afcadea3023b213e36ec66).
