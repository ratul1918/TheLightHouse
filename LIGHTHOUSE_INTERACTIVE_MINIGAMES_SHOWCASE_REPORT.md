# Interactive mini-games and academic showcase

The campaign opens device panels from the existing interaction ray. Eight playable demonstrations launch directly from the cinematic Main Menu. The card and panel previews derive from the production prop meshes and scene assemblies. [Popup design](docs/ui/MINIGAME_POPUP_DESIGN_GUIDE.md) · [Academic runbook](docs/demo/MINIGAME_ACADEMIC_DEMO_RUNBOOK.md)

## Rules and presentation

Previously, the player found individual small controls in the world and followed prompts at each hit point. The panel presents related controls together while keeping the world in view. It calls the same owners and attaches their existing hand cues to the selected world controls.

| Device | Authority and outcome |
|---|---|
| Fuse circuit | `FusePanel` checks slot C and three switches and consumes the spare through `Inventory`. The lamp service still owns its next objective. |
| Fuel | `LanternInteract` transfers actual fuel to `LampController` within tank capacity. Releasing commits the partial amount. |
| Padlock | `FuelStorageLock` compares four wheels with the authored tag. The reserve owner keeps the fuel access gate. |
| Generator | `Generator` runs the starter cue and canonical failed-restart signal. The procedure reports that the flooded machine remains offline. |
| Dynamo | `CrankStation` owns charge, rhythm, hold, fatigue and noise. The dial reads the handle angle. The demonstration has a short charge objective. |
| Radio | `RadioSignalTracker` owns the dial, tuning tolerance, signal strength and cellar signal. |
| Tape | `RecordedTransmitter` controls transport, concealment, playback and the authorized discovery on Stop. |
| Key | `LockedRoomDoor` checks the room key and accumulates the turn. `Door` owns unlocking and opening. |

## Input, state and isolation

A single session owns the modal. Interact begins opening. Ready and playing accept pointer, keyboard or rebound hold input. A rejected action explains the condition and allows another attempt. Success shows the owner's result. Cancellation stops a hold without submitting a crank stroke. Death uses the same cleanup path. The player control lease prevents camera rotation, movement and accidental attacks while game time continues. The chart fades out while the panel is visible. Campaign captions use the visible left side and restore their authored placement on close.

The showcase stages an authored device in a disposable scene and reuses the menu camera. Each launch receives the minimum local resources it needs. The campaign save subscriber is suspended during staging. Physical state reads and writes and campaign-facing story, objective, lamp and noise signals are gated. Replay creates fresh device state. **How it works** identifies the production rules for the selected station.

## Modified implementation

- [Session and catalog](Assets/_Project/Scripts/UI/Devices/DeviceSession.cs), [shared panel](Assets/_Project/Scripts/UI/Devices/DevicePopup.cs), [showcase](Assets/_Project/Scripts/UI/Devices/DeviceShowcase.cs) and [asset baker](Assets/_Project/Scripts/Editor/DeviceShowcaseBaker.cs).
- [Device prefabs and baked previews](Assets/_Project/Resources/DeviceShowcase/) and [normal-input QA adapter](tools/minigame-showcase/qa/stage_campaign.py).
- [Interaction contract](docs/events.md), [test matrix](docs/qa/MINIGAME_SHOWCASE_TEST_MATRIX.md), [physical interaction matrix](docs/qa/PHYSICAL_INTERACTION_MATRIX.md) and [campaign matrix](docs/qa/FULL_CAMPAIGN_TEST_MATRIX.md).

## Reproduction

Open Main Menu in Unity 6000.6.6f1. To rebuild the device derivatives, run **TheLightHouse → Art → Bake Academic Showcase Devices**. The baker reads Acts 1–4 and writes device prefabs and previews under Resources. The authoring scenes retain their device owners and triggers.

Use the [normal-input adapter](tools/minigame-showcase/qa/stage_campaign.py) in the disposable Apple Silicon campaign project and launch from an empty QA profile. For the short campaign recording set `LIGHTHOUSE_SHOWCASE_CAMPAIGN_VIDEO` to an output directory and use `LIGHTHOUSE_SHOWCASE_STOP_AFTER_FUSE=1` to exit after the successful repair. The [recording adapter](tools/minigame-showcase/qa/stage_recording.py) stages the showcase input script with the same UI actions to capture the eight-device tour. Run the [profiling build](tools/minigame-showcase/qa/DeviceProfilerBuild.cs) in the disposable QA project and set `LIGHTHOUSE_SHOWCASE_PROFILE` to a frame CSV path for the native development measurements.

## Showcase verification and captures

Unity drove all eight stations through the actual UI and production device owners. The reserve lock and fuse suite exercised incorrect actions. The fuel test committed a partial transfer and retained the can. Dynamo input spent real stamina. The key completed with keyboard input. Replay, previous and next, technical explanation and return to Main Menu passed. The fixture compared the serialized campaign state and hashes of all local slot files before and after the tour. Both matched, with zero campaign beat and checkpoint events. The same eight-device flow passed in the native recording player. The authenticated production backend was outside the demonstration recording. Ten existing Spring Boot tests passed on isolated H2, including concurrent slot writes and authenticated WebSockets. [Showcase input trace](docs/reference-previews/minigame-showcase/showcase-input.txt) · [Native recording trace](docs/reference-previews/minigame-showcase/native-showcase-recording.txt) · [Backend regression](docs/reference-previews/minigame-showcase/backend-h2.txt)

| Capture | Rendered evidence |
|---|---|
| Main Menu | [Showcase entry](docs/reference-previews/minigame-showcase/showcase/00-main-menu.jpg) |
| Showcase selection | [720p](docs/reference-previews/minigame-showcase/showcase/01-selection.jpg) · [1080p](docs/reference-previews/minigame-showcase/showcase/01-selection-1080p.jpg) · [1440p](docs/reference-previews/minigame-showcase/showcase/01-selection-1440p.jpg) · [Ultrawide](docs/reference-previews/minigame-showcase/showcase/01-selection-ultrawide.jpg) |
| Fuse | [Repair](docs/reference-previews/minigame-showcase/showcase/02-fuse.jpg) · [Rejected switch](docs/reference-previews/minigame-showcase/showcase/03-fuse-rejected.jpg) |
| Fuel | [Partial transfer](docs/reference-previews/minigame-showcase/showcase/07-fuel-partial.jpg) |
| Padlock | [Clue and wheels](docs/reference-previews/minigame-showcase/showcase/08-padlock.jpg) |
| Generator | [Restart panel](docs/reference-previews/minigame-showcase/showcase/09-generator.jpg) |
| Dynamo | [720p](docs/reference-previews/minigame-showcase/showcase/10-dynamo.jpg) · [1080p](docs/reference-previews/minigame-showcase/showcase/10-dynamo-1080p.jpg) · [1440p](docs/reference-previews/minigame-showcase/showcase/10-dynamo-1440p.jpg) · [Ultrawide](docs/reference-previews/minigame-showcase/showcase/10-dynamo-ultrawide.jpg) |
| Radio | [Tuning](docs/reference-previews/minigame-showcase/showcase/11-radio.jpg) |
| Tape | [Transport and caption](docs/reference-previews/minigame-showcase/showcase/12-tape.jpg) |
| Key | [Unlocking](docs/reference-previews/minigame-showcase/showcase/13-key.jpg) |
| Showcase flow | [How it works](docs/reference-previews/minigame-showcase/showcase/04-technical.jpg) · [Completion](docs/reference-previews/minigame-showcase/showcase/05-result.jpg) · [Restart](docs/reference-previews/minigame-showcase/showcase/06-restart.jpg) · [34-second native input recording](docs/reference-previews/minigame-showcase/showcase-native-playthrough.mp4) |

The layout images are live Unity camera renders at the listed dimensions. The clip is a silent native capture of the actual input-driven demonstrations.

## Existing Unity regression

The complete scene rebuild reproduced the five authored layouts and passed all nine desktop release checks. The scripted campaign verified **34/34 canonical beats, 29 objectives and six transitions**. All **25 interior routes** passed. The existing direct physical regression completed **13/13 scenarios** on the saved acts, including the axe grips, Act 3 catch and Retry, Act 2 fuel release, fourteen Drowned advances, photograph and ending. [Rebuild and release trace](docs/reference-previews/minigame-showcase/regeneration.txt) · [Physical regression trace](docs/reference-previews/minigame-showcase/physical-regression.txt)

## Native development-player profiling

On the MacBook Air M3 with 8 GiB of unified memory, the isolated development player used Metal, 1280 × 720 at Low, 100% scale, VSync off and a 60 FPS cap. Across 1,556 foreground frames with a device panel active it averaged **51.68 FPS**, P95 **34.95 ms** and P99 **71.20 ms**. Mean main-thread and GPU times were **1.46** and **1.95 ms**. The total measured managed rate averaged **7,042 bytes per frame**, including the fixture, logging and the loaded game systems. Peak resident memory was **275.16 MiB** across the session. The five-frame opening window reached **48.85 ms**. The closing window captured four foreground frames and reached **101.62 ms**.

The 52 panel-closed samples include menu startup and scene handoffs. Their 27.44 FPS mean, 65.48 ms P95 and 855.59 ms P99 are unsuitable as a steady-play baseline. These measurements leave sustained 60 FPS acceptance open. [Native profiler statistics](docs/reference-previews/minigame-showcase/native-showcase-profile.csv) · [Frame samples](docs/reference-previews/minigame-showcase/native-showcase-frames.csv.gz) · [Resident memory samples](docs/reference-previews/minigame-showcase/native-showcase-rss-kib.txt)

## Fresh campaign

The second native run began at New Game with an empty disposable profile and finished at Main Menu after the credits in **812.7 seconds**, with **zero deaths and zero gameplay retries**. It used the normal Interact input from the world and the actual popup controls. Daniel repaired the fuse, transferred fuel, set the reserve combination, worked the dynamo under the live storm, left the device to hide from Crane, tuned the radio, stopped the tape, turned the room key and completed the finale with all fourteen Drowned active. It committed 32 beats. The separate scripted regression covered all 34, including the optional failed restart and courtyard pressure beats. [Native campaign trace](docs/reference-previews/minigame-showcase/native-campaign.txt) · [Campaign fuse clip](docs/reference-previews/minigame-showcase/campaign-fuse-repair.mp4) · [Live storm panel](docs/reference-previews/minigame-showcase/campaign/campaign-active-dynamo.jpg) · [Campaign radio](docs/reference-previews/minigame-showcase/campaign/real-act4-radio.jpg) · [Final ledger](docs/reference-previews/minigame-showcase/campaign/real-act5-ledger.jpg)

On the first attempt the driver queued a pointer move to the next padlock wheel before Unity handled the previous release. The stored digits showed one missed click per wheel. The driver now waits for the visible wheel digit before advancing. The corrected run opened the lock and recovered movement. [Initial trace](docs/reference-previews/minigame-showcase/initial-native-attempt.txt)

### Live performance trace

The complete native run shared the machine with the verification workload. In its Act 3 foreground samples, the panel-open section averaged **18.46 FPS**, P95 **85.75 ms**, P99 **169.85 ms**, and main-thread/GPU means of **47.90/3.39 ms**. The panel-closed samples from other parts of Act 3 averaged **19.13 FPS**, P95 **84.55 ms**, P99 **180.45 ms**, and main-thread/GPU means of **45.64/3.39 ms**. These are different parts of the route, so the comparison includes gameplay and workload differences. The complete run reached **324.55 MiB** of sampled process resident memory. Its production Mono configuration did not expose a managed allocation count. [Campaign profiling summary](docs/reference-previews/minigame-showcase/native-campaign-profile.csv) · [Frame samples](docs/reference-previews/minigame-showcase/native-campaign-frames.csv.gz) · [Process memory samples](docs/reference-previews/minigame-showcase/native-campaign-rss-kib.txt)

A second, quiet profiling pass used normal Continue on an earned Act 3 generator checkpoint with screenshots disabled. The beacon objective reached Act 4. Act 3 averaged **30.44 FPS** with the panel open and **33.12 FPS** with it closed. Open P95/P99 were **71.64/82.59 ms**, compared with **67.03/74.42 ms** closed. The main-thread means were **29.58/28.48 ms**, and GPU means were **3.86/4.15 ms**. The five-frame transition windows peaked at **26.57 ms** opening and **43.50 ms** closing. This replay still fell short of sustained 60 FPS. [Focused storm timings](docs/reference-previews/minigame-showcase/native-storm-profile.csv) · [Focus and input trace](docs/reference-previews/minigame-showcase/native-storm-input.txt) · [Raw samples](docs/reference-previews/minigame-showcase/native-storm-frames.csv.gz)

## Catch, Retry and input recovery

A focused Play Mode pass opened the campaign crank through the actual Interact binding and held it while the original noise and Crane pathfinding continued. After live pursuit, the fixture dispatched the existing catch request to isolate panel cleanup. CatchSequence closed the popup. Retry loaded the committed Act 3 checkpoint, a fresh panel reopened, and ordinary Escape released it and restored movement. The unchanged physical scenario separately verified contact from the real Crane actor. [Focused popup recovery](docs/reference-previews/minigame-showcase/popup-recovery.txt)

## Remaining acceptance

Desktop release acceptance still needs sustained performance on the reference Mac and a Windows DX11 run. The showcase save isolation checks cover real local bytes and campaign event routing. The native test campaign ran offline and the backend suite used isolated H2. Fine hand contact, controller operation and every device-specific interruption permutation remain separate human or focused review work.
