# The LightHouse

The LightHouse is a first-person maritime horror game by **Team_depressed**. You play Daniel Hale, a former sailor sent to replace a keeper who has stopped answering the radio. Keep the beacon lit, investigate Harrow Rock, and listen before you move. Crane follows noise, and the figures in the shallows advance when the light fails.

## Screenshots

| Harrow Rock in daylight | The Boatman’s warning |
| --- | --- |
| ![Daylight view of the lighthouse and cottages from the boardwalk](docs/reference-previews/dynamic-environment/02-daylight.jpg) | ![The Boatman beside the dock at dawn](docs/reference-previews/final-ui-cinematic/opening-warning.jpg) |
| **Harrow Rock after dark** | **First beacon activation** |
| ![Harrow Rock from the dock](docs/level-previews/dock-approach.png) | ![The first beacon activation](docs/reference-previews/final-ui-cinematic/first-beacon.jpg) |
| **Hidden radio room** | **Flooded courtyard** |
| ![An illuminated radio desk in the stone cellar](docs/level-previews/hidden-radio-room.png) | ![The flooded courtyard under storm light](docs/reference-previews/final-environment/after/17-flooded-courtyard.jpg) |

## Character screenshots

| Thomas Crane | The Boatman | The Drowned |
| --- | --- | --- |
| ![Thomas Crane in his keeper’s coat and cap](docs/reference-previews/thomas-crane/idle.png) | ![The Boatman holding an oil lantern](docs/reference-previews/boatman/lantern-hold.png) | ![A Drowned figure in tattered clothes](docs/reference-previews/shallows/studio-idle.png) |

**Daniel Hale · first-person view**

<img src="docs/reference-previews/daniel-fpv/act2-production-torch.jpg" alt="Daniel Hale holding his pocket torch in the lantern room in first person" width="600">

## Play

1. Clone the repository and open its root in **Unity 6000.6.6f1**. Let the initial import finish.
2. Select **TheLightHouse → Play Game (MainMenu)** in the Unity editor.
3. Choose **New Game** for the ferry arrival or **Continue** to resume a checkpoint.

The five-act campaign and local saves work offline. The **Account** menu connects to the optional backend for cloud checkpoints, run history, and live storm variation. In Act 1, use the fuse box beside the lamp. Its progress bar shows the next repair step. The lamp and dynamo show fuel and beacon charge as you use them.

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

Keep the full Windows output folder or macOS application bundle. **Rebuild Campaign Scenes** is a separate command for regenerating the authored scenes and navigation data. The repository excludes generated builds and Unity's `Library/` cache.

Phase 8 profiled a native arm64 Metal player on an 8 GB MacBook Air M3. At 720p, Low improved storm and finale frame times, and short capped Low and Medium tests averaged close to 60 FPS. Foreground endurance and current Windows DX11 runtime qualification remain open. The runtime display choices include HD and higher resolutions. [Phase 8 performance report](LIGHTHOUSE_PHASE8_PERFORMANCE_OPTIMIZATION_REPORT.md) · [Benchmarks and screenshots](docs/reference-previews/phase8-performance/README.md) · [Desktop build and acceptance guide](LIGHTHOUSE_CROSS_PLATFORM_60FPS_REQUIREMENTS.md)

## Run the optional backend

The server uses **Java 21**, **Maven 3.9+**, **Spring Boot 3.4.5**, and **PostgreSQL 16**. Copy `.env.example` to `.env`, choose a local database password, and set `JWT_SECRET` to the output of `openssl rand -hex 32`. Export the settings before launching Maven.

```sh
set -a
. ./.env
set +a
docker compose up -d --wait postgres
mvn -f server/pom.xml spring-boot:run
```

With the editor open, use **Account** to register or sign in. The default development endpoints are `http://localhost:8080` and `ws://localhost:8080/ws`. Set `LIGHTHOUSE_API_URL` and `LIGHTHOUSE_WS_URL` before launch to use another backend. Release players require HTTPS and WSS. If Docker is unavailable, the runbook includes a native PostgreSQL setup. [Demo runbook](docs/backend/ACADEMIC_DEMO_RUNBOOK.md)

The service uses authenticated REST for three cloud save slots, run history, and telemetry. Save conflicts present a choice between the local and cloud copies. A scheduled WebSocket director supplies bounded storm variation during Act 3. Unity owns story progression and switches back to authored weather if the connection drops. [API reference](docs/backend/API_REFERENCE.md) · [Backend architecture](docs/backend/BACKEND_ARCHITECTURE.md)

## Verify changes

- Run `mvn -f server/pom.xml test` on Java 21. The suite covers authentication, ownership, save conflicts, WebSockets, and bounded concurrent telemetry. The demo runbook explains how to repeat it against PostgreSQL.
- Run `TheLightHouse.Editor.DesktopReleaseValidation.Run` as a Unity batch execute method in a disposable copy with a product name ending in `Release QA`. The suite checks scenes, campaign beats, navigation, movement, AI, saves, audio, and controls.
- Run **TheLightHouse → QA → Physical Mini-games Play Mode** in a disposable profile to check the interactive puzzles. The focused `LIGHTHOUSE_MINIGAME_CHECK='task progress'` selection runs the fuse, fuel, and dynamo checks.

## Project documentation

- [Master handoff](LIGHTHOUSE_MASTER_HANDOFF.md) and [repository rules](AGENTS.md)
- [Game overview](docs/game-overview.md) and [event contracts](docs/events.md)
- [Final UI and cinematic report](LIGHTHOUSE_FINAL_UI_CINEMATIC_POLISH_REPORT.md)
- [Backend and networking report](LIGHTHOUSE_BACKEND_NETWORKING_MULTITHREADING_REPORT.md)
- [Credits and asset attribution](CREDITS.md)
