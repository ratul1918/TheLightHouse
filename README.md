# The LightHouse

The LightHouse is a first-person maritime horror game by **Team_depressed**. You play Daniel Hale, a former sailor sent to replace a keeper who has stopped answering the radio. Keep the beacon lit, investigate Harrow Rock, and listen before you move. Crane follows noise, and the figures in the shallows advance when the light fails.

## Keeper setup and the first night

[Start in Unity](#play) · [Faculty demo](docs/reference-previews/keeper-setup/README.md) · [Backend setup](#run-the-optional-backend)

Inspect the warm meal and operate the radio. Repair the circuit, collect fuel from the boat shed and solve Fuel Flow at the lamp. After the pour, select **Continue**, aim at the lamp and press **E** when **Light lamp** appears. If you light it early, the flame holds while you finish the meal and radio tasks. Once the first watch begins, daylight fades over roughly 54 seconds of game time, even if you stay upstairs.

At **30 fuel units**, follow the chart marker through the keeper’s house and down the cellar stairs. Open the storage lock for reserve fuel. If the lamp goes out, you can still follow the wet footprints and press **E** to inspect the last print.

[First-night Play Mode results](docs/reference-previews/first-night/play-mode.txt) · [Act 2 test route](docs/act2-playtest.md)

## Seven standalone mini-games

Choose **Mini-game Showcase** from the Main Menu to play any of the seven challenges. Showcase runs use isolated resources and leave campaign saves untouched. **How it works** explains each game's rules and implementation. **Restart** resets the challenge.

| Game | What you do | Campaign result |
| --- | --- | --- |
| Circuit Runner | Dodge moving shorts and energize three nodes. | Repair the auxiliary circuit with the spare fuse. |
| Fuel Flow | Place and rotate a limited set of pipes, then pressure-test the route. | Transfer fuel from the can into the lamp. |
| Gear Factory | Mesh gears to drive the output shaft. | Run the restart procedure on the flooded generator. |
| Power Rush | Match four directional notes or hold assisted crank. | Generate beacon charge while stamina, noise, and threats stay active. |
| Signal Escape | Steer through radio interference and recover signal fragments. | Locate the authored cellar signal. |
| Mechanical Labyrinth | Enter the service combination and roll the ball through three catches. | Unlock the reserve cabinet so its supplies can be collected. |
| Lost Memories | Splice the original recording, play it, and confirm with Stop. | Recover Marta’s recording and add it to the evidence journal. |

[Gameplay evidence and validation](docs/reference-previews/standalone-minigames/README.md) · [Academic demo runbook](docs/demo/MINIGAME_ACADEMIC_DEMO_RUNBOOK.md)

## Mini-map and navigation

Press **M** to open the full Harrow Rock chart. Use **← / →** to browse discovered floors and **M** or **Escape** to close it. **Settings → Gameplay** controls mini-map visibility, size, and opacity. **Settings → Controls** lets you rebind the map key.

[Read the mini-map integration report](LIGHTHOUSE_MINIMAP_INTEGRATION_REPORT.md)

## Play

The shallow clone below skips older commits containing screenshots and recordings. Unity assets are included. Historical QA reports may describe captures that are no longer bundled.

Use the `codex/harrow-rock-survival` branch for the latest [Night Watch improvements](LIGHTHOUSE_ACT2_REFINEMENT_REPORT.md) and [first-person hand assets](LIGHTHOUSE_PREPOSED_HAND_INTEGRATION_REPORT.md). Install Git LFS before cloning so Unity gets the full game assets.

```sh
git lfs install
git clone --depth 1 --single-branch --branch codex/harrow-rock-survival https://github.com/ratul1918/TheLightHouse.git
cd TheLightHouse
git lfs pull
```

If you already cloned an older branch such as `phase-1`, save your local work first. Run these commands from the project root with Unity closed.

```sh
git fetch origin
git switch codex/harrow-rock-survival
git pull --ff-only origin codex/harrow-rock-survival
git lfs pull
```

[Campaign stabilization report and test evidence](LIGHTHOUSE_FULL_CAMPAIGN_STABILIZATION_REPORT.md)

1. Open the project root in **Unity 6000.6.6f1**. Let the initial import finish.
2. Select **TheLightHouse → Play Game (MainMenu)** in the Unity editor.
3. After the studio introduction, sign in at **Keeper’s Log**, choose **Create account** to register and confirm your password, or use **Offline guest**.
4. Choose **New Game** to dress Daniel, select Story, Survival or Nightmare and board the ferry. **Continue** resumes a checkpoint.

Drag Daniel to rotate him, select **Close-up** to inspect the fabrics, and pick a colour for each item. The jacket tint carries into first-person sleeves. Difficulty changes sprint drain and recovery. **Board the ferry** saves the choices to the signed-in profile or locally for guests.

[Faculty walkthrough](docs/reference-previews/keeper-setup/README.md)

The five-act campaign and local saves work offline. The **Account** menu connects to the optional backend for cloud checkpoints, run history, and live storm variation.

During the storm and finale, [the Drowned](docs/reference-previews/shallows/updated.md) approach from the east, west, and south in staggered steps. Keep them in sight to stop their advance. A Drowned reaching the door makes a grab. When Crane draws one away, it stops counting toward the breach until it returns. Manual saves copy the latest committed checkpoint and are unavailable during Crane’s pursuit or the active finale threat. Restoring a checkpoint gives Daniel a brief window before attacks can land.

In Act 1, use **Interact** at the fuse box beside the lamp to open Circuit Runner. During Power Rush, press a direction as its note crosses the timing line or hold **Interact** for assisted cranking. **Escape** returns control to Daniel. The pocket torch lights when he finishes drawing it.

| Default input | Action |
| --- | --- |
| W, A, S, D and mouse | Move and look |
| Left Shift, C, Space | Sprint, crouch, jump |
| Z and X | Lean left and right |
| E | Interact. Hold when the prompt calls for it. |
| F | Draw and light the pocket torch, or switch it off and pocket it |
| J | Open the inventory and journal |
| Esc | Pause and open settings |
| F3 / F4 | Movement and network diagnostics / performance overlay |

### Graphics and display

Open **Settings → Display** to choose **Auto, Low, Medium, High, or Ultra**. New profiles use Auto to select a graphics preset based on the hardware and a starting resolution that fits the monitor. High and Ultra can use 100% render scale on Windows and macOS. Choose **1920 × 1080**, your desktop resolution, or another supported mode independently of the preset.

Select **Keep settings** within 15 seconds to save a resolution or display mode change. The game restores the previous settings if the preview expires. Existing manual selections carry over. [Graphics presets and supported modes](docs/performance/QUALITY_PRESETS.md)

## Build desktop players

Install the Unity Hub build support for the target platform. With Play Mode stopped, use the relevant **TheLightHouse** menu command.

| Editor command | Output |
| --- | --- |
| Build & Run Standalone (macOS) | `Builds/macOS/TheLightHouse.app` |
| Build macOS Universal (Metal) | `Builds/macOS-universal/TheLightHouse.app` |
| Build Windows x64 (DirectX 11) | `Builds/windows/TheLightHouse.exe` and its companion files |

Keep the full Windows output folder or macOS application bundle. **Rebuild Campaign Scenes** is a separate command for regenerating the authored scenes and navigation data. The repository excludes local `Builds/` output and Unity's `Library/` cache. The Windows download is tracked with Git LFS.

Phase 8B verified the full native arm64 Metal campaign and the connected Act 3 pursuit on an 8 GB MacBook Air M3 at 720p Low. The campaign reached the ledger, credits, and Main Menu in **13 minutes 3 seconds** with zero deaths or retries. Per-act P95 ranged from **17.49 to 17.82 ms**. The 1% lows stayed below 50 FPS. The 20-minute foreground test and Windows DX11 runtime qualification remain open. [Phase 8B acceptance report](LIGHTHOUSE_PHASE8B_FINAL_PERFORMANCE_ACCEPTANCE_REPORT.md) · [Native evidence](docs/reference-previews/phase8b-final-performance/README.md) · [Desktop build and acceptance guide](LIGHTHOUSE_CROSS_PLATFORM_60FPS_REQUIREMENTS.md)

## Run the optional backend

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

With the editor open, use **Account** to register or sign in. The default development endpoints are `http://localhost:8080` and `ws://localhost:8080/ws`. Set `LIGHTHOUSE_API_URL` and `LIGHTHOUSE_WS_URL` before launch to use another backend. Release players require HTTPS and WSS. If Docker is unavailable, the runbook includes a native PostgreSQL setup. [Demo runbook](docs/backend/ACADEMIC_DEMO_RUNBOOK.md)

The service uses authenticated REST for profile preferences, three cloud save slots, run history, and telemetry. A persistent WebSocket supplies bounded storm variation during Act 3 and carries mini-game lifecycle events. Two Java workers persist those events in PostgreSQL and suppress duplicate submissions per account. Unity owns story progression and rewards, and gameplay continues offline. [API reference](docs/backend/API_REFERENCE.md) · [Backend architecture](docs/backend/BACKEND_ARCHITECTURE.md)

## Verify changes

- Run `mvn -f server/pom.xml test` on Java 21. The suite covers authentication, ownership, save conflicts, WebSockets, and bounded concurrent telemetry. The demo runbook explains how to repeat it against PostgreSQL.
- Run `TheLightHouse.Editor.DesktopReleaseValidation.Run` as a Unity batch execute method in a disposable copy with a product name ending in `Release QA`. The suite checks scenes, campaign beats, navigation, movement, AI, saves, audio, and controls.
- Run `TheLightHouse.Editor.StandaloneMiniGameBindings.Validate` to check the seven campaign device bindings and Unity’s parsing of the server queue receipt. [Standalone mini-game test matrix](docs/qa/STANDALONE_MINIGAME_TEST_MATRIX.md)
- Native Unity input completed all seven Showcase games with unchanged campaign saves. The native campaign reached the ledger, credits, and Main Menu using an earned Act 2 Continue. The scripted regression covered all 34 canonical beats. Sustained 60 FPS and human visual, audio, and pacing review remain open. [Integration report](LIGHTHOUSE_STANDALONE_MINIGAMES_INTEGRATION_REPORT.md)

## Project documentation

- [Master handoff](LIGHTHOUSE_MASTER_HANDOFF.md) and [repository rules](AGENTS.md)
- [Game overview](docs/game-overview.md) and [event contracts](docs/events.md)
- [Final UI and cinematic report](LIGHTHOUSE_FINAL_UI_CINEMATIC_POLISH_REPORT.md)
- [Standalone mini-game integration report](LIGHTHOUSE_STANDALONE_MINIGAMES_INTEGRATION_REPORT.md) and [reward contract](docs/minigames/MINIGAME_REWARD_CONTRACT.md)
- [Backend and networking report](LIGHTHOUSE_BACKEND_NETWORKING_MULTITHREADING_REPORT.md)
- [Credits and asset attribution](CREDITS.md)
