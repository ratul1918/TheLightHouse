# The LightHouse · agent quick start

Run `git status -sb` and `git log -3 --oneline`. Preserve local work. Start with the relevant row below. Search [README](README.md) headings with `rg -n '^#{2,5} ' README.md` for specific contracts. Skip historical reports, captures, large assets and scene YAML unless needed.

## Last verified baseline

V10 · `938ada315` · 28 Dec 2026. Check newer commits before relying on these results.

- Guest New Game → five acts → credits → menu, 34 saved beats and seven devices passed. Spring Boot 24/24. Unity reconnected and synced after server restart. Independent protocol clients tested 16 boards. Two simultaneous Unity clients and WAN conditions remain unverified in V10.
- 31 Dec 2026, after `a60d32151`, in the Editor — New Game → credits → menu offline and signed in with story signals raised by a test driver, no errors. Seven reworked mini-games solved inside the story. 300 seeded boards of each solved. Spring Boot 35/35. 40 simulated keepers. One race against a scripted rival. Start such runs from MainMenu, because a directly opened act disables chapter chaining.
- 31 Dec 2026, environment pass, in the Editor on the M3. New Game → credits → menu with story signals raised by a test driver, no errors. About 94 sprint-and-jump walks outward per act, none ends in the sea and every one can walk back. In three fixed views per act (I, III, IV) the grass costs about 0 to 4 ms a frame.
- 31 Dec 2026, tower, pines, sound and speed pass, in the Editor on the M3. New Game → credits → menu twice with simulated key presses only, no deaths, no errors. At 1080p on Medium the game's own frame work is 7 to 9 ms typical and 13 to 19 ms at P95 per act. Most remaining stutter there is the Editor's own windows. A standalone build is needed to prove the frame rate. `SteadyFrame` needs `enableFrameTimingStats`.
- 1 Jan 2027, finishing pass, in the Editor on the M3. New Game → credits → menu by a simulated player, once at normal speed (17.6 min, server stopped in Act III) and once signed in (2.5× speed, two deaths and Retry), no errors. Seven mini-games open, 100 seeded boards of each solved. No build was made.
- **Release on hold.** Owner audio and visual review pending. No standalone builds or packaging without explicit approval. Keep review media local. Follow the current request for Git publication.
- **Open blocker** — M3 8 GiB Metal, 1080p Editor, 58.50 FPS average, 26.30 FPS 1% low, P95/P99 22.18/29.45 ms, worst 139.62 ms. Target 60/50+ FPS. Act I had 26 of 40 stalls over 50 ms. Profile ferry-to-dock handoff and Act IV recognition. Separate memory faults, loading, shaders and saves. Compact saves alone were insufficient. Compare cold and repeat runs without capture, retaining all active frames, quality and actors. Start from MainMenu. An act opened directly skips the saved 60 FPS cap and VSync, so its frames bunch. A connected Unity Pipeline client allocates 5–8 MB every 5 s on a pool thread and causes its own stalls. In the Editor, `TextureWarmup` loads act textures under the chapter cover.
- Local only, if available — `LIGHTHOUSE_FINAL_V10_REVIEW/08_Final_Acceptance.md`, sibling `07_Performance_Comparison.csv` and six clips. Scratch drivers in `Logs/` are absent from clones. SearchDatabase threw before Play without interrupting the run.

## Project map

Git LFS · Unity **6000.6.6f1** URP · C# `TheLightHouse` · new Input System. Preserve asset GUIDs and `.meta` files. Open the root → **TheLightHouse → Play Game (MainMenu)** → Offline guest. Scenes live in `Assets/_Project/Scenes/`. Prefer the responsible builder or prefab. Avoid unrelated regeneration.

Start in `Assets/_Project/Scripts/`. Search these class names within the listed folders.

| Folder | Entry points |
| --- | --- |
| Core, Story, UI | GameEvents, SaveSystem, StoryDirector, ObjectiveUI, IslandChart |
| Player, Interaction, Noise | FirstPersonController, PlayerHealthState, PlayerStamina, GalleryEscape, DanielViewmodel, Interactor, NoiseEmitter |
| AI, Drowned, Story, Cinematics | StalkerAI, DrownedManager, FinaleDirector, GateInterception, ShorelineEnding |
| MiniGames, Lamp | Named game classes, MiniGameScreen, MiniGameRewards, CrankStation, LampController |
| Environment, Story, UI | HarrowDressing, HarrowKeeping, HarrowJoinery, HouseUnease, Keepsake, WaxStamp, MenuProgress, ChartTypefaces |
| Audio, Player | CampaignSoundscape, SpatialAudio, VoiceoverDirector, RadioReceiver, FootstepSystem |
| Network, UI | AuthClient, CloudSaveClient, CoastClient, RunTracker, MainThreadDispatcher, ConnectedMenu, RaceBoard |

Encounters — `DrownedGrasp` (Acts III to V, right mouse shoves it off, a lit lamp stops it), `DrownedVoice`, `StalkerAI.Encounter`, `CatchSequence`. `StrideGait` plants every foot. `ZombieCaptain` rigs Crane's night form from the owner's model (menu **Characters → Rebuild Crane's Night Form**) and `CoatTails` swings its coat. `MusicDirector` runs three danger steps, then silence. `CrankSiege` and `StormSiege` run the three turns and what interrupts them. `NishiNight` runs the voices that call his name. `RisingWater` and `HarrowFlood` own the flood. `LensShard` (hold V, left mouse flashes, numbers in `Resources/LensShard.asset`) shows the watchers only its glass can see. `KeeperChoice` runs the Act V choice (light Crane, light the door, or neither) and `ShorelineEnding.Alone` the farewell without him. `MenuSheets` keeps one menu panel open at a time over a click blocker, and `ActNames` is the only list of act names. `SaveMove` copies saves once from the folders of earlier company names (`FormerCompanies`, add the old name there before changing it again) and leaves the originals. `MenuProgress.Soften` gives the menu lamp its soft beam from `LampBeamVisual.Shaft`. The app icon comes from `tools/art/app_icon.py`. Released players accept only https and wss addresses, set in `Resources/NetworkConfig.asset`. `HarrowGrounds` places graves, wreck, nets and wall marks at run time. Mini-game boards come from `Dice` seeds, `Workbench` plays their sounds, and `MiniGameBoardValidation` solves them. `HarrowMend` (part of `HarrowDressing`) swaps the gallery door, tower window frames, cupboards, study props and yard wall lamps at run time. `HarrowTower` (part of `HarrowDressing`) dresses the climb, the cottage windows and the shed roof. `HarrowJoinery.Pine` builds the pines at run time, needles from `tools/art/needle_sprays.py`. `SteadyFrame` drops shadows of far lamps and lowers the render scale while a view is too heavy. Medium has its own renderer, `URP_Mac_Renderer`. Landscape: `HarrowMeadow` scatters the grass at run time (`HarrowGrass.shader`, wind and tread), `HarrowShore` builds the broken shore, post collision and cellar pools, `TidalFooting.Limit`/`Brink` stop the player at the cliff edge and shelf. Trees come from `tools/art/harrow_trees.py` then menu **TheLightHouse → Environment → Rebuild Keeper Banyan** (`HarrowTreeBuilder`). Races share the server's seed in edition 4.0. Regenerate sounds with `tools/audio/encounter_voices.py` and marks with `tools/art/house_traces.py`, device glass with `tools/art/instrument_glass.py`, the moving login coast with `tools/art/living_coast.py`.

Characters use `TheLightHouse/Harrow Flesh` (`Shaders/HarrowFlesh.shader`; keywords `_LIVING_ON`, `_BARE_ON`). Regenerate from the menu, never edit the outputs: `DrownedRuin` sculpts `<Id>Ruin` meshes for the five Drowned, `LivingSkin` dresses Crane, the boatman and Daniel, `BareHands` builds Daniel's posed hands. A new Drowned model needs a body entry in `DrownedCoatBake`, a row in `DrownedRuin.Faces` and an id in `ShallowsPresentation`.

## Invariants

- [Story rows](README.md#story-beat-contract) are parsed by SpatialAudioValidation. Preserve IDs, order and formatting. Keep physical ignition, flooded restart, Act IV father reveal and protection, fourteen-Drowned retreat and farewell.
- Six devices commit one reward each. Power Rush applies live charge across partial sessions. Practice, challenges and operator hints cannot grant campaign progress. Preserve atomic saves, legacy validation, account isolation and committed Retry state. FireAxe is retired. Daniel shoves.
- Keep cosmetic breathing separate from AI noise. Apply playback trims after acoustic events. Preserve approved voices and assets.

## Focused verification

- Use a disposable Unity copy with README and isolated saves. Under `TheLightHouse.Editor`, use `SpatialAudioValidation.RunBatch`, `StandaloneMiniGameBindings.Validate` or `InteriorValidation.RunRoutes`. For `.Run` fixtures, check product-name suffixes first. CraneEncounterValidation requires ` Crane QA`, CraneGuardPlayModeValidation ` Guard QA`, DesktopReleaseValidation ` Release QA`. Never run destructive tests on player data.
- [Connected setup](README.md#connected-survival) — Java 21, Maven, Spring Boot 3.4.5, PostgreSQL 16. Run `mvn -f server/pom.xml test`. macOS demo uses `./scripts/keeper-demo.sh start`, `records`, `stop`. Default HTTP port 8080, WebSocket `/ws`. Keep secrets local. `python3 tools/connected/check.py PORT` writes real records. Use a disposable loopback service. `node tools/connected/night.cjs PORT 60 20` runs simulated keepers against it.
- Java root `server/src/main/java/com/thelighthouse/server/` — ws/SessionRegistry, ws/TickLanes, ws/WorldDirector, ws/WorldClock, night/Nights, connected/RoomClock, telemetry/TelemetryService. Flyway SQL under `server/src/main/resources/db/migration/`.
- Test affected paths. Distinguish Editor measurements, standalone results and human approval. EnvironmentCampaignValidation stops at its first-light check, because it skips the lit-lamp phase that DawnController now requires. Refresh stale facts here when the baseline changes.
