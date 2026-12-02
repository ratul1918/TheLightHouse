# The LightHouse — Game Overview

**Full campaign spoilers.** This overview follows Daniel from the opening ferry ride through the ending and includes the major reveals.

[Campaign](#five-act-campaign) · [Characters](#characters-and-threats) · [Survival systems](#survival-systems) · [Island layout](#harrow-rock) · [Presentation](#visuals-sound-and-player-feedback) · [Controls](#default-keyboard-and-mouse-controls) · [Runtime and saves](#runtime-saves-and-optional-backend) · [Launch](#how-to-start-the-campaign) · [Verification](#verification-and-open-playtest-work)

## Game at a glance

| | |
|---|---|
| Genre | Single-player, first-person psychological and survival horror |
| Setting | Harrow Rock, an isolated lighthouse station surrounded by cold, rough seas |
| Time span | From a dawn ferry landing through the following morning |
| Playable character | Daniel Hale, a former sailor sent to relieve the missing keeper |
| Campaign | Five acts on the same island, with changing weather, access, threats, and objectives |
| Central objective | Keep the lighthouse beacon alive until dawn and reach the morning boat |
| Core tension | The beacon holds back the Drowned. The hand-crank that keeps it alive helps the stalker find Daniel. |
| Runtime | Unity 6, Universal Render Pipeline, C#, and Unity's Input System |
| Primary hardware target | Apple Silicon macOS, with a MacBook Air M3 and 8 GB unified memory as the performance reference |
| Connectivity | The campaign runs offline. A connected backend supports cloud saves, run history, adaptive world settings, and telemetry. |

Daniel Hale left six sailors behind in a storm. He accepts a posting on Harrow Rock after its keeper, Thomas Crane, falls silent for three weeks. The boatman tells him to light the lamp before dark and to ignore any singing. The station looks recently tended. The tower door is unlocked, a meal is still hot, and the lamp housing is warm. Then a voice on the radio greets Daniel by name.

The first night on duty becomes a fight to keep the island's dead in the water. The final hours reveal why the harbor board sent Daniel, what Crane gave up to protect him, and how the station prepares for its next keeper even as Daniel escapes. [Story brief](../AGENTS.md) · [Story beat contract](story-beats.md)

## What the player does

1. **Read the station.** Learn the routes between the dock, cottage, tower, boat shed, and cellar. Use doors, stair landings, windows, and the lantern gallery to judge what is nearby and where there is room to move.
2. **Maintain the beacon.** Inspect the lamp, bring fuel, and light it before dusk. Once the generator floods, return to the crank to rebuild charge and keep the beam sweeping.
3. **Move with sound and sight in mind.** Walk or crouch to reduce noise, sprint when the route is clear, and use thunder to cover louder movement. Watch the Drowned when the beacon falters. Find cover and manage breathing if Crane searches nearby.
4. **Follow physical evidence.** Investigate a meal, a wet trail, a radio signal, logbook pages, a concealed recorder, a ledger, a key, and a photograph. Several of these interactions unlock the next part of the station.
5. **Survive the change in pressure.** Early tasks are simple maintenance and exploration. Later, leaving the lantern room risks losing the light, staying on the crank attracts Crane, and reading the station's records consumes time in a world that remains active.

The campaign revisits familiar places under different conditions. The courtyard is the approach to the tower in the morning and a flooded escape route by dawn. The stairs carry Daniel to the lamp and later carry the sound of Crane climbing toward him. The boat shed serves as a supply stop, a point of interest in the investigation, and a landmark on the escape route. [Level layout](level-layout.md) · [Movement contract](player-movement.md) · [Game events](events.md)

## Five-act campaign

### Act 1 — Arrival

**Objective:** Reach the station and light the beacon before dark.

The ferry comes into Harrow Rock through morning sea mist. Daniel can look during the opening while the boatman explains how long Crane has been silent. At the dock the boatman gives the two rules, then departs with the promise of a morning pickup if the light is on. Daniel crosses the coastal approach, opens the unlocked tower entrance, and explores the station's ground-floor rooms.

Inspecting the waiting meal brings Marta onto the radio. She knows Daniel's name and sends him up to the lamp. The lamp inspection and starter fuel trip through the boat shed sit inside this sequence. Daniel supplies the lamp and ignites it. First light makes the tower functional, shifts the story into Night, and sets up the fuel drain that drives Act 2. The Act 1 script sets an 8–12 minute target for this opening. [Act 1 script](chapter1-script.md) · [Story beat contract](story-beats.md#act-1--arrival)

### Act 2 — Cellar and Stalker

**Objective:** Deal with low fuel, investigate the cellar, and survive the first encounter.

As the lamp runs low, the cellar route and reserve fuel become relevant. A shanty carries up from below. The player follows wet footprints deeper inside and finds a trail coming in with no trail going out. A figure in a keeper's coat begins investigating qualifying sounds. The first investigation teaches that Daniel's movements and actions can draw the stalker to a location.

Pale figures wait in the shallows. The player sees a figure and then gives it time to advance while looking away under weak light. The threat moves from the shoreline to the front door, where the knocking escalates. The door is held during the sequence, and the player must survive a hiding interval. By the end of the act, Daniel has learned to manage two threats with different rules. [Act 2 playtest](act2-playtest.md) · [Story beat contract](story-beats.md#act-2--cellar-and-stalker)

### Act 3 — Storm and Crank

**Objective:** Keep the beacon charged through the generator failure.

The storm hits as the campaign returns to the lantern room. The generator flickers and floods, leaving the hand-crank as the power source. Each effective crank stroke helps restore the beam. The crank's repeated mechanical noise carries down the tower, and continuous use costs stamina. Daniel hears Crane climbing and may need to leave the crank, move, or hide before returning to rebuild charge.

The act demonstrates a Drowned advance when charge falls into failure and a light pulse when high charge is sustained. An attempted generator restart can confirm that it is flooded. The stair encounter and gathering figures in the courtyard provide additional warnings as the situation progresses. The configured exit requires the first darkness advance and 90 seconds of accumulated healthy lamp time. The storm then eases and the campaign moves into the investigation. [Act 3 playtest](act3-playtest.md) · [Storm settings](../Assets/_Project/Settings/StormSettings.asset) · [Story beat contract](story-beats.md#act-3--storm-and-crank)

### Act 4 — Truth

**Objective:** Trace Marta's signal, discover why Daniel was chosen, and read Crane's final entry.

Daniel learns from the logbook that Harrow Rock wreckers deliberately sank the *Marguerite*. The station's light is a leash holding the Drowned in the water. Two distinct logbook pages satisfy the configured cellar gate. Radio tuning gives Daniel a signal to follow into the cellar, where a false shelf conceals a room. Moving the shelf makes noise. Inside, a reel-to-reel recorder repeats Marta's greeting word for word. Stopping the recording exposes the source of the voice and opens access to the ledger.

Daniel's name was entered three weeks before his arrival. The harbor board picked him because of his guilt over the six sailors. A key in the boat shed gives access to Crane's locked quarters. Inside, a photograph shows Crane holding Daniel as a child. The stalker is Daniel's father, and his movements have been driving Daniel toward the boat shed and away from the water.

After the photograph, Crane can approach, hum, and retreat without catching Daniel. The photograph also unlocks the final diary entry. Crane offered himself to the sea in his son's place, and the sea denied him rest. Reading the entry starts the finale. Reading slows the surrounding pressure and lamp drain during this act, and a new page can grant a small one-time charge boost. [Act 4 playtest](act4-playtest.md) · [Act 4 settings](../Assets/_Project/Settings/ActFourSettings.asset) · [Story beat contract](story-beats.md#act-4--truth)

### Act 5 — Dawn

**Objective:** Hold the failing light until dawn, then escape by the dock.

The courtyard floods and fourteen Drowned figures press toward the station. The authored finale starts at 18% lamp charge, with a 75-second hold objective and rising pressure. Daniel must crank through the final stretch. With the default settings, five seconds of extinguished light while at least two figures are at the door can trigger a catch. When the hold completes, Crane draws figures away, slams doors to cover Daniel's noise, and hums the lullaby to stay himself. His intervention opens the way to the last stage of the escape.

At first light the Drowned return to the sea and catch pressure ends. Crane blocks the doorway so Daniel can reach the dock. At the shoreline he finishes the lullaby and sinks peacefully. Daniel leaves aboard the morning boat. In the epilogue, his name is crossed out in the ledger and a new keeper's name has already been written. The game proceeds to the ending and credits. [Act 5 playtest](act5-playtest.md) · [Finale settings](../Assets/_Project/Settings/FinaleSettings.asset) · [Story beat contract](story-beats.md#act-5--dawn)

### Campaign progression

| Act | Canonical beats | Exit condition |
|---|---|---|
| 1 | A1-B01 through A1-B06 | A1-B06 commits when the beacon reaches fuel-lit first light. |
| 2 | A2-B01 through A2-B07 | A2-B07 commits after a successful hiding interval. |
| 3 | A3-B01 through A3-B09 | A3-B09 commits when the storm end condition is met. The restart, stair, pulse, and courtyard beats are conditional along the way. |
| 4 | A4-B01 through A4-B06 | A4-B06 commits when Daniel reads Crane's final entry. |
| 5 | A5-B01 through A5-B06 | A5-B06 commits at the boat-ledger epilogue and advances to Ending. |

The 34 beat IDs cover the authored campaign. Intermediate actions such as supplying fuel, tuning the radio, and picking up Crane's key have their own interaction signals and objective updates. [Story beat contract](story-beats.md) · [Act flow implementation](../Assets/_Project/Scripts/Core/ActFlowController.cs)

## Characters and threats

| Character | Role in the game |
|---|---|
| **Daniel Hale** | The player character. His abandonment of six sailors gives the harbor board a reason to choose him and makes Crane's final act of protection personal. |
| **Thomas Crane** | Missing keeper, sound-hunting stalker, and Daniel's father. Early pursuit makes his attention frightening. The photograph and diary explain his earlier sacrifice. His door slams and lullaby turn that same presence into active protection in the finale. |
| **Marta** | An apparent harbor relay operator who knows Daniel's name before he introduces himself. The repeated greeting and concealed recorder reveal that the radio voice is prearranged. |
| **The boatman** | Brings Daniel to the island, passes on the station's two rules, and returns for the morning departure. |
| **The Drowned** | Pale figures that wait in the shallows, advance under failing light when unseen, and eventually fill the courtyard. Their return to the sea at dawn sets the time limit Daniel must survive. |
| **The harbor board and island wreckers** | The board's selection process is revealed through the ledger. The wreckers' deliberate sinking of the *Marguerite* is revealed through the logbook. Together the records show how the station's duty became a cycle passed from keeper to keeper. |

The story uses sounds whose meaning changes with context. Singing starts as a warning from the boatman, becomes a lure or sign of something below, and ends as Crane's way of holding onto himself. The ledger similarly changes from evidence that Daniel was expected to evidence that the station's cycle continues. [Character design guide](character-design-guide.md) · [Voice recording script](voice/recording-script.md)

## Survival systems

| System | How it plays |
|---|---|
| **Lamp fuel** | The early beacon needs fuel and manual ignition. Fuel drain prompts a supply trip and provides the first reason to enter the cellar. A missed dusk deadline can increase Drowned pressure. |
| **Generator and charge** | The storm forces the lamp into charge mode. Cranking adds charge, costs stamina, and produces repeating noise. Charge decays between uses. Sustaining high charge can pulse the light and push back unobserved figures. |
| **Crane's hearing** | The stalker investigates qualifying noise by position and effective range. Movement, surface material, hard landings, loud doors, and cranking affect the noise Daniel makes. Thunder briefly reduces how the threat responds to noise. |
| **Drowned observation** | The player's actual view matters. Directly observed figures freeze. A healthy beacon also holds the figures. When the lamp fails or goes out, unobserved figures advance along authored routes. The finale increases that pressure as the hold progresses. |
| **Movement and stamina** | First-person movement includes sprint, crouch, jump, and lean. Crouch lowers the capsule and reduces noise. Standing requires overhead clearance. Sprinting and cranking draw on the same stamina resource. |
| **Hiding** | Interact with configured hiding spots, including the dining-room table, to move into cover and enter a constrained view. Holding breath suppresses sound for a limited interval. Breathing and close searches still matter. |
| **Pocket torch** | A handheld light for navigating dark interiors. It has a draw and holster animation, a lens-aligned beam, and switch foley. The beacon's status controls the island-wide restraint on the Drowned. |
| **Doors and inventory** | Doors can be open, closed, locked, or held by the story. Pickups and stable key IDs let Daniel unlock specific routes. Moving a door or the concealed shelf can produce audible events. |
| **Defensive combat** | The axe system includes light and heavy attacks, block, and shove when equipped. Regression probes verified that light and heavy hits can put Crane into retreat. The campaign's required objectives center on the beacon, stealth, and discovery. |
| **Catch and recovery** | A catch can end the attempt and bring up the retry flow. Checkpoint recovery restores saved progression and supported world state, including doors. The pause menu also provides an Unstuck action for traversal recovery. |

[Event and noise contracts](events.md) · [Player movement](player-movement.md) · [Current movement and AI regression](final-qa/repair/current-regression.md) · [Door checkpoint probe](final-qa/repair/door-checkpoint.md)

## Harrow Rock

| Location | Purpose and connections |
|---|---|
| **Arrival cove, ferry, and dock** | Opening and departure point. The supported dock deck leads onto the shore path and coastal road. The dock stays open for arrival and the dawn escape. |
| **Courtyard and boardwalk** | Connects the cottage, tower, and boat shed. A timber ramp climbs to the raised boardwalk serving the shed. The open courtyard entrance becomes part of the final flood sequence. |
| **Keeper's cottage** | Ground-floor living space with a dining room, west sitting area and kitchen, radio desk, and an indoor aisle to the tower-base gate. The hot meal and radio set up the first mystery. |
| **Tower and spiral stair** | Central vertical route. The current four-deck layout includes the library and study at 3.35 m, Crane's quarters and watchroom at 6.55 m, and the lantern room and gallery at 26.50 m. Continuous walking colliders and flush landings support the climb. |
| **Lantern room and gallery** | Houses the beacon and manual crank. The height gives the player a view over the island and makes footsteps on the stairs an approach warning. |
| **Boat shed** | Supplies starter fuel and later provides Crane's room key. The boardwalk and double doors connect it to the main grounds. |
| **Cellar and hidden room** | The cellar holds the wet trail, reserve supply route, and false shelf. The concealed room holds the recorder and ledger. Story gates change cellar access between acts. |
| **Headland trail** | Optional gravel route around the north ridge, connecting the west cottage approach to the tower's sea-door side. The wreckers' cairn, wind-bent pines, and abandoned signal lookout give the island history beyond the objective route. |

[Level layout and room volumes](level-layout.md) · [Route measurements](final-qa/repair/interior-routes.md) · [World repair results](final-qa/repair/summary.md)

## Visuals, sound, and player feedback

- **Visual direction.** Cold slate, salt-stained masonry, wet timber, oxidized iron, and muted maritime greens define the station. Warm amber from the lamp, stove, and smaller fixtures gives the player readable pockets of shelter. The rotating beacon, fog, storm rain, courtyard flood, and dawn lighting show time and danger through changes to the same spaces. [Visual design guide](visual-design-guide.md)
- **Sound as information.** Surface-specific footsteps, the crank, door knocks, Crane's dragging steps, and the player's breathing help locate danger and judge how much noise an action makes. Thunder provides short windows of masking. The mixer handles ambience, effects, music, and voice, with room acoustics and spatial sources for important cues. [Sound list](audio/sound-list.md) · [Audio integration report](audio-completion-report.md)
- **Voice and environmental evidence.** Marta's radio filtering and tape repetition make the Act 4 reveal audible. The shanty, the Drowned's lure, and Crane's lullaby mark different sources and moments in play. Documents, the warm meal, the footprints, and the family photograph carry story information through inspection. [Voice direction](voice/casting-and-direction.md) · [Voice recording script](voice/recording-script.md)
- **Interface and accessibility.** Contextual prompts, objectives, subtitles, the nautical journal, and indicators for lamp charge, stamina, and hiding support the first-person view. Settings cover audio and display controls, look sensitivity and inversion, camera motion, objective assistance, difficulty, subtitle size and background, reduced storm effects, and supported input remapping. [Controls and settings report](controls-and-settings-report.md) · [Save and options data](../Assets/_Project/Scripts/Core/SaveSystem.cs)

## Default keyboard and mouse controls

| Input | Action |
|---|---|
| W, A, S, D or arrow keys | Move |
| Mouse | Look |
| Left Shift | Sprint |
| C | Hold to crouch |
| Space | Jump. Also skips dialogue in applicable sequences. |
| Z / X | Lean left / right |
| E | Interact, inspect, or operate. Follow the target prompt for a hold interaction. |
| R | Hold breath in hiding |
| J | Open the nautical journal |
| Q / T or mouse wheel | Tune down / up during the radio-tracking sequence |
| 1 | Equip or holster the pocket torch |
| F | Toggle the torch light. The axe controller also binds shove to F while the axe is equipped. |
| Left mouse / right mouse | Attack / block with the axe equipped. Hold and release the attack for a heavy swing. |
| Esc | Pause |
| F1 / F3 / F4 | Development tools for campaign debugging, movement diagnostics, and performance |

The Input System asset includes gamepad bindings for several actions. The table describes the default keyboard and mouse path. [Input action asset](../Assets/_Project/Resources/InputSystem_Actions.inputactions) · [Radio tracking](../Assets/_Project/Scripts/Story/RadioSignalTracker.cs) · [Torch controls](../Assets/_Project/Scripts/Player/FPVFlashlightHandsController.cs) · [Axe controls](../Assets/_Project/Scripts/Interaction/AxeCombat.cs)

## Runtime, saves, and optional backend

| Area | Implementation |
|---|---|
| **Unity scenes** | Build Settings enables `MainMenu` followed by `Act1` through `Act5`. From the main menu, `ActFlowController` observes the designated exit beats, saves, allows outstanding story dialogue to finish, and loads the next scene in single-scene mode. |
| **Story authority** | `StoryDirector` commits ordered narrative beats. `GameStateMachine` tracks Intro → Dusk → Night → Storm → Finale → Dawn → Ending. Story objects publish signals through `GameEvents`, letting the lamp, AI, UI, audio, and save systems react. |
| **Local saves** | `SaveSystem` stores JSON under Unity's persistent data directory. Save data includes the act and checkpoint, inventory IDs, collected pages, flags, options, and chapter unlock progress. Backup and fallback files provide recovery paths, and older saves are accommodated where supported. |
| **Menu and recovery** | The main menu provides New Game, Continue, chapter selection, save slots, settings, and credits. Continue loads supported saved scene state. Catch and retry use the checkpoint flow. |
| **Online services** | Java 21 and Spring Boot 3.4.5 with PostgreSQL 16 and Flyway. REST handles login, cloud saves, and run records. A WebSocket connection can carry storm, radio, pressure, and gameplay messages. Scene progression and the primary simulation live in Unity. |
| **Offline behavior** | With offline fallback enabled, absent or interrupted connectivity leaves the local campaign and local saves available. The client writes the local snapshot before cloud sync. |
| **Performance contract** | The Mac and Low presets support reduced render scale. The project targets sustained 60 FPS on MacBook Air M3 at 1280 × 720 on optimized Low and Medium, with restrained real-time lighting, limited shadow distance, streamed long audio, and lower detail for distant Drowned. |

[Build scene list](../ProjectSettings/EditorBuildSettings.asset) · [Architecture overview](architecture-overview.md) · [Save hardening](save-system-hardening-report.md) · [REST contract](rest-endpoints.md) · [WebSocket contract](websocket-messages.md) · [Performance budget](performance-budget.md)

## How to start the campaign

1. Open the repository in Unity **6000.6.6f1**.
2. Select **TheLightHouse → Play Game (MainMenu)**, or open the MainMenu scene and enter Play Mode.
3. Choose **New Game** for the ferry opening or **Continue** to resume an existing checkpoint.
4. For a macOS player build, use **TheLightHouse → Build & Run Standalone (macOS)**.

The main menu is the campaign entry point. Individual act scenes are useful for testing their authored start conditions. Backend setup and connection details are in the project README. [MainMenu scene](../Assets/_Project/Scenes/MainMenu.unity) · [Unity editor version](../ProjectSettings/ProjectVersion.txt) · [README](../README.md)

## Verification and open playtest work

| Coverage | Recorded result |
|---|---|
| Campaign sequence | Scripted campaign checks covered all 34 canonical beats, act transitions, death and retry, and the ending and epilogue. |
| World traversal | The repair report records 42 passing CharacterController routes, 57 passing hinged-door checks, and 25 passing current-layout interior checks across all acts. |
| Navigation and interaction | The reports record complete tested NavMesh routes to the key rooms, passing dock round trips to the boat shed and kitchen/pantry, and four passing under-table interaction checks. |
| Build and editor checks | An isolated Unity batch rebuild regenerated and baked the five acts with a successful exit and revalidated beat order and route checks. The audio report separately records a macOS standalone build and audio validation. |
| Player-controlled coverage | The remaining manual pass calls for a complete run from New Game to credits, restoring checkpoints through Continue and retry, and reviewing camera comfort, flashlight behavior near walls, prompts, hiding animations, and audio in play. |
| Current performance and shoreline coverage | Earlier benchmark figures are recorded in the performance budget. The world-repair issue list still calls for sustained profiling of the current storm and finale scenes and additional shoreline elevation and wave-boundary checks. |

The build and QA results above are drawn from the repository's recorded tests. [Current campaign regression](final-qa/repair/current-regression.md) · [World repair summary](final-qa/repair/summary.md) · [Isolated rebuild](final-qa/repair/follow-up/rebuild.md) · [Open issues and manual checks](final-qa/repair/open-issues.md) · [Audio completion report](audio-completion-report.md)
