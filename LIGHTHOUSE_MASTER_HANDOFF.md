# The LightHouse master handoff

## 14 December 2026 · Campaign stabilization

Read the [campaign stabilization report](LIGHTHOUSE_FULL_CAMPAIGN_STABILIZATION_REPORT.md) and [current tracker](docs/qa/BUG_TRACKER.md) before the older status below. The local working tree preserves the separate Act 1 pour and ignition. Two connected campaigns reached Main Menu through credits using Continue. Across the test set Unity emitted all 34 beat IDs and 29 objective texts. All six game-state destinations were observed. Both connected pursuit repeats and finale defenses passed. All seven standalone rewards left campaign data unchanged.

The next checks are an uninterrupted human playthrough, broader failure and save compatibility testing, and native frame-time profiling. Run 7 included two large storm stalls. Use the report for evidence boundaries. No scenes, Java services or save schemas were replaced. No release package, push or merge was made.

### Earlier handoff

> **Continuation prompt**
>
> You are continuing The LightHouse for Team_depressed. Read AGENTS.md and LIGHTHOUSE_MASTER_HANDOFF.md first. Inspect Git status and the checked-out code, scene-builder bindings and asset sources. Preserve the existing team changes, story contracts, save compatibility and Java backend. Continue the highest-priority unfinished task in this handoff after verifying it is still open. Read LIGHTHOUSE_PHASE7C_INTERACTION_ANIMATION_POLISH_REPORT.md for the latest interaction, animation and verification results. Continue from the existing project.

Updated **2026-12-03** (Asia/Dhaka) for **`main`**. This handoff covers final UI and cinematic polish, authenticated Spring Boot and PostgreSQL integration, and the task-progress and floor-rendering fixes. Separate Unity regression checks passed for all 34 canonical beats. Phase 7B verified continuous player travel. The Phase 7C report tracks the remaining visual acceptance and the handoff retains the target-device performance work. [Campaign polish V2](LIGHTHOUSE_CAMPAIGN_POLISH_REPORT_V2.md)

## Phase 8B native player acceptance

The 720p Low arm64 Metal player completed the native normal-input campaign in 782.6 seconds and the connected Act 3 pursuit in 143.1 seconds, both with zero deaths or retries. The pursuit ended 15.19 metres from Crane. The fresh campaign was foreground for all 250 macOS samples. Its per-act P95 range was 17.49–17.82 ms, and its per-act 1% lows stayed below 50 FPS. The developer kept the 20-minute foreground acceptance gate open. Keep Windows DX11 and designated human review open before packaging. [Phase 8B report](LIGHTHOUSE_PHASE8B_FINAL_PERFORMANCE_ACCEPTANCE_REPORT.md) · [Native evidence](docs/reference-previews/phase8b-final-performance/README.md)

The isolated cold Metal build took 21 minutes 36 seconds, compiled all 704 retained Lit ForwardLit fragment variants and launched on the M3. The comparable warm Phase 8B build took 52 seconds. Medium isolation confirmed an SSAO draw-submission cost, while longer timing tails and native first-use hitches still need attribution. [Cold compiler evidence](docs/reference-previews/phase8b-final-performance/cold-metal-build.txt) · [Medium comparison](docs/reference-previews/phase8b-final-performance/medium-half-repeat/summary.csv)

The Phase 8B reruns passed the focused atmosphere, Crane, combat, interaction, UI and backend suites. The nine desktop release groups passed again after isolated scene regeneration, including 34 canonical beats and 29 objectives. Native Audio DSP and authenticated online timing remain open. [Regression evidence](docs/reference-previews/phase8b-final-performance/regression/)

## Phase 8 performance optimization

Phase 8 adds four graphics tiers, a dedicated Low URP renderer, a checkpoint-safe render-scale cap, shared Drowned visibility calculations and lower HUD allocation churn. On the 8 GB M3 MacBook Air, native 720p Low reduced storm P95 from 12.34 to 6.34 ms and finale P95 from 10.30 to 6.95 ms in uncapped stages. Medium retained larger tails. The final candidate retained 704 Metal Lit fragment variants, down from 1,408 in the first multi-tier trial, and built in 17.3 seconds from a fully populated cache. [Phase 8 report](LIGHTHOUSE_PHASE8_PERFORMANCE_OPTIMIZATION_REPORT.md) · [Measurements and traces](docs/reference-previews/phase8-performance/README.md) · [Supported presets](docs/performance/QUALITY_PRESETS.md)

The fresh post-optimization Unity campaign finished in 785.1 seconds with zero deaths and retries. The Act 3 Continue pursuit finished 15.10 metres from Crane with zero deaths and retries. The 34 canonical beats, 29 objectives and six transitions passed scripted coverage. All nine desktop groups also passed after isolated scene regeneration. The Spring Boot stop and restart fixture passed with a writable local checkpoint and authenticated reconnection. The long native diagnostic completed, but a locked macOS console interfered with frame pacing. Foreground endurance qualification remains open. [Campaign and QA traces](docs/reference-previews/phase8-performance/campaign-regression/) · [Locked-console diagnostic](docs/reference-previews/phase8-performance/optimized/native720-lock-diagnostic/diagnosis.txt) · [Human acceptance](docs/qa/HUMAN_VISUAL_AUDIO_ACCEPTANCE.md)

## Final human visual and audio review

The local gallery collects rendered evidence, Unity listener excerpts, measurements and reviewer decisions. It includes the interim family image, an offline review export and a disposable checkpoint workflow. The fresh Unity normal-input run finished in 802.8 seconds with zero deaths or retries and reached Main Menu. All nine release groups, 44 atmosphere assertions, 47 cinematic/UI assertions and 13 physical scenarios passed in the review pass. Final visual and audio decisions remain open for a designated reviewer. [Final human acceptance report](LIGHTHOUSE_FINAL_HUMAN_VISUAL_AUDIO_ACCEPTANCE_REPORT.md) · [Local gallery](docs/reference-previews/final-human-acceptance/index.html) · [Approval checklist](docs/qa/HUMAN_VISUAL_AUDIO_ACCEPTANCE.md)

## Phase 7C interaction and animation polish

The axe pickup now transfers the world prop into Daniel’s left-hand return motion at the existing inventory commitment. Cancelled grabs leave the axe in place, and the previous torch state resumes after recovery. In-world controls pocket incompatible presentation while the existing equipment owner retains the equipped item. The Act 5 shoreline now waits for the dawn doorway handoff, uses the dock surface for the kneel and masks Crane’s submerged geometry locally. The connected pursuit passed again after the interaction changes, with zero deaths, zero retries and 15.15 metres of separation. [Phase 7C report](LIGHTHOUSE_PHASE7C_INTERACTION_ANIMATION_POLISH_REPORT.md) · [Physical interaction matrix](docs/qa/PHYSICAL_INTERACTION_MATRIX.md)

A fresh offline campaign completed in 892.4 seconds without deaths or retries. A separate normal dawn Continue verified the final dock-entry polish through the ledger and Main Menu. The clean physical suite passed all 13 scenarios, and desktop release validation passed all nine groups.

The final visual pass reduced nearby foot sliding on both Crane rigs and corrected knee penetration on the dock. An ordinary dawn Continue reached Main Menu in 64.2 seconds with zero deaths or retries. The focused retest passed 77 Crane assertions, 46 raw defense assertions and 13 physical scenarios in each matched capture run. Scoped motion evidence covers both Crane forms, the Boatman, the Drowned, prop interactions and the live farewell. Full coat and skin judgement, Boatman sole and control contact, obscured fine hand detail and part of the farewell waterline view remain open. [Final visual evidence](docs/reference-previews/phase7c-interaction-polish/final-visual-acceptance/README.md) · [Phase 7C report](LIGHTHOUSE_PHASE7C_INTERACTION_ANIMATION_POLISH_REPORT.md#final-visual-acceptance-pass)

The follow-up adjusted only the supernatural rig’s rear-coat weights, fitted Crane’s palm to the farewell pose and moved the descent west around the dock rail. Two normal dawn Continue runs reached Main Menu in 66.4 and 64.0 seconds with both ending beats, zero deaths and zero retries. All 77 Crane encounter assertions passed after the changes. Fine fingertip and full hem clearance remain subject to direct visual review. [Coat, hand and waterline evidence](docs/reference-previews/phase7c-interaction-polish/contact-and-waterline/README.md)

The developer’s December 3 image is the temporary family photograph in the physical frame, Act 4 inspection and evidence journal. The committed A4-B05 checkpoint restores the journal entry. Daniel’s approved likeness is still required for the final photograph. [Character provenance](docs/qa/CHARACTER_IMAGE_PROVENANCE.md)

## Phase 7B gameplay QA

A clean offline New Game completed all five acts, final ledger, credits and return to Main Menu at 789.4 seconds, with zero deaths and zero retries. It committed 32 beats. The canonical regression retained all 34. Both Crane forms accepted actual light, heavy, shove and guard input during separate pursuit checks. [Complete fresh trace](docs/reference-previews/phase7b-closure/complete-fresh-campaign-input.txt) · [Combat trace](docs/reference-previews/phase7b-closure/raw-axe-input.txt)

LH7-004 is closed. The act builders and five checked-in scenes disable inappropriate autoplay on 43 triggered sources. Full regeneration produced zero audited candidates. Rendered audio checks verified the ferry, generator and tape listener output and the existing routing. The fresh keyboard and mouse run completed all of Act 2, held the generator locker through the knock and committed A2-B07 at 293.0 seconds. It reached Act 3 and ended with one real catch on the generator approach at 322.1 seconds. A later fresh run completed A3-B09 and reached A4-B02 with zero deaths and retries. It ended at the Act 4 cellar-door approach. Separate Continue runs verified the cellar, photograph, diary, 75 healthy-beacon seconds, authorized sunrise, farewell, final ledger and credits return. Crane's hostile catch now checks the equipped frontal axe guard. The Act 3 climb also requires physical contact. A before-and-after Continue traced the remote catch from a lower landing, then a successful climb to an in-range catch on the lantern deck. The grounded kneel framing was corrected and verified through one normal dawn Continue to Main Menu. [Phase 7B report](LIGHTHOUSE_PHASE7B_QA_CLOSURE_REPORT.md) · [Phase 7B evidence](docs/reference-previews/phase7b-closure/) · [Manual playtest](docs/qa/MANUAL_PLAYTEST_CHECKLIST.md)

## Phase 7 gameplay QA

A fresh offline keyboard and mouse run completed Act 1 and entered Act 2 in 133.1 seconds with no deaths or retries. An extended run reached the natural Act 2 low-fuel milestone. A separate normal Continue confirmed the cellar route, shanty, footprints and reserve can through input. Later staged fixtures reached credits. Phase 7B subsequently completed the uninterrupted New Game to credits run. [Phase 7 report](LIGHTHOUSE_PHASE7_COMPLETE_GAMEPLAY_QA_REPORT.md) · [Campaign test matrix](docs/qa/FULL_CAMPAIGN_TEST_MATRIX.md)

On regenerated scenes, a real Spring Boot shutdown during Act 4 tape playback left the recorder and ledger usable. The A4-B03 checkpoint and five unique pages persisted locally. Restart reconciled the exact checkpoint revision and preserved one run. Phase 7 also fixed concealed tape noise, rebound interaction hints and long subtitle layout. All nine Unity release checks and all ten Maven tests on each database passed. [Bug tracker](docs/qa/BUG_TRACKER.md) · [Outage evidence](docs/reference-previews/phase7-qa/act4-outage.txt)

The approved Crane transformation is enabled in the campaign at A3-B04. The activation report tracks checkpoint behavior, visual captures and encounter acceptance. [Campaign activation report](LIGHTHOUSE_SUPERNATURAL_CAMPAIGN_ACTIVATION_REPORT.md)

## Final UI and cinematic polish

The shared title and Pause settings stage resolution and mode changes for a 15-second confirmation. Display preferences are local to the device. Inventory uses six renders of production geometry. The existing torch and axe controllers accept inventory equip and holster actions. Physical controls retain their in-world interaction authority and show their device context in the prompt. Loading, HUD, subtitles and physical prompts were captured with live Unity cameras. [Final UI and cinematic report](LIGHTHOUSE_FINAL_UI_CINEMATIC_POLISH_REPORT.md) · [UI design system](docs/UI_DESIGN_SYSTEM.md)

The native studio card is shown once per session. The dawn arrival frames the same Boatman and returns to the dock view. The five cards, first beacon, family photograph, authorized sunrise, Crane farewell, ferry, final ledger and credits have dedicated polish and verification in the new report. Ship acceptance still includes native monitor switching and a continuous unstaged player run. Authentication, cloud saves and networking are covered by the backend phase below. [Final UI and cinematic report](LIGHTHOUSE_FINAL_UI_CINEMATIC_POLISH_REPORT.md)

## Contents

- [Phase 7C interaction and animation polish](#phase-7c-interaction-and-animation-polish)
- [Phase 7B gameplay QA](#phase-7b-gameplay-qa)
- [Phase 7 gameplay QA](#phase-7-gameplay-qa)
- [Project and academic deliverables](#project-and-academic-deliverables)
- [Story and canonical campaign](#story-and-canonical-campaign)
- [Dynamic campaign environment](#dynamic-campaign-environment)
- [Final environment geometry and level art](#final-environment-geometry-and-level-art)
- [Cinematic audio and voice](#cinematic-audio-and-voice)
- [Unity architecture and authority](#unity-architecture-and-authority)
- [Development history](#development-history)
- [Character inventory](#character-inventory)
- [Thomas Crane campaign activation](#thomas-crane-campaign-activation)
- [Gameplay prop production](#gameplay-prop-production)
- [Mission interactions and mini-games](#mission-interactions-and-mini-games)
- [Spring Boot backend](#spring-boot-backend)
- [Desktop release requirements](#desktop-release-requirements)
- [Art workflow and performance](#art-workflow-and-performance)
- [Validation and open issues](#validation-and-open-issues)
- [Directory map and development commands](#directory-map-and-development-commands)
- [Agent operating rules](#agent-operating-rules)
- [Prioritized roadmap](#prioritized-roadmap)
- [Next implementation task](#next-implementation-task)

## Project and academic deliverables

The LightHouse is a first-person psychological survival horror game by **Team_depressed**. Harrow Rock is an isolated maritime lighthouse island. The intended experience is an isolated keeper’s shift that progresses from practical tasks and environmental clues to sound-driven stalking, light management and a difficult escape. Interacting with the equipment should sustain tension through the player’s physical position, time and noise. There is a five-act authored single-player campaign, plus an optional networked world director and cloud services.

| Item | Local baseline |
| --- | --- |
| Target | Windows x86-64 DX11 and native Apple Silicon Metal, with a Universal Mac build where supported. The primary performance target is sustained 60 FPS at 1280 × 720 on optimized Low and Medium on a MacBook Air M3 with 8 GB. |
| Unity | Unity 6000.6.6f1 (`d20c9ac777da`), URP 17.6.0, Input System 1.20.0, AI Navigation 2.0.16, macOS Metal. |
| Languages and tools | C# and ShaderLab/HLSL in Unity, Java 21 and SQL on the server, Python for Blender automation, Maven, Docker Compose, PostgreSQL 16, Git. Blender 5.2.2 LTS was used for prop inspection, export and reimport. |
| Git | The active branch is `main`. The team remote is [The LightHouse on GitHub](https://github.com/ratul1918/TheLightHouse). |
| Release scope | The UI, backend, and floor fixes were validated in disposable Unity projects. Earlier standalone artifacts predate these changes. |
| Player artifacts | macOS and Windows target paths, prior results, and remaining acceptance checks are recorded in the [desktop release guide](LIGHTHOUSE_CROSS_PLATFORM_60FPS_REQUIREMENTS.md). |

**Evidence labels.** “Verified” means a named test, recorded execution or directly inspected asset supports the particular claim. “Implemented, unverified” means the implementation or binding exists and the described runtime result lacks matching evidence. “Partial” means part of an intended feature exists. “Supplied” means a source asset is on disk and the production or runtime integration remains open. “Planned” means a proposal, including new mechanics pending approval. A blocked item names its missing prerequisite.

| Mandatory requirement | Implemented and observed | Remaining deliverable |
| --- | --- | --- |
| Spring Boot for genuine functionality | Auth, persistent saves, runs and telemetry, plus an adaptive WebSocket director. Ten tests passed on H2 and PostgreSQL 16.15. | PostgreSQL and the authenticated Unity cloud path passed the backend-phase demonstration. |
| Meaningful Java multithreading | Scheduled world ticks, isolated virtual session workers and asynchronous bounded telemetry persistence have practical roles. The recorded bot run reached 500 clients. | Two named application workers overlapped in a deterministic queue and shutdown test. A two-client PostgreSQL integration verified persistence and session isolation. |
| Real client/server networking | Unity has auth, reconnect, save sync, run and telemetry clients. Server integration tests covered auth and WebSocket state delivery. | Unity Play Mode verified login, cloud Continue, matching live storm data, disconnection and recovery. |
| Progress, code quality, functionality and applied concepts | Reproducible builders, source contracts, instrumentation, test harnesses and a requirements trace. | Tie final evidence to a single revision and playable artifact. |
| Final academic report and demo video | Demo script, requirements traceability, historical UML and reports exist. | Assemble the final academic report and record the demonstration video. No finished submission was verified. |

Keep the backend as part of the academic and product scope. The offline campaign remains playable when the backend is unavailable. [Requirements traceability](docs/requirements-traceability.md) · [Demo script](docs/demo-script.md)

## Story and canonical campaign

Daniel Hale is a guilt-ridden former sailor who abandoned six sailors in a storm. The harbor board selects him to replace Thomas Crane, silent on the radio for three weeks. At dawn the Boatman ferries Daniel to Harrow Rock, tells him to light the lamp before dark and warns him never to answer singing. The tower is unlocked, the lamp is still warm, a hot meal waits and the radio voice Marta knows his name.

When fuel runs low, a sea shanty rises from the cellar and wet tracks lead in with no tracks out. A drowned keeper hunts by sound. Pale Drowned in the shallows advance when Daniel looks away and the beacon is weak. The storm floods the generator, so Daniel must trade stamina and loud hand-crank strokes for light. The logbook reveals that the island wreckers deliberately sank the *Marguerite* and that the lighthouse is a leash holding the Drowned in the water. A hidden cellar room reveals Marta's voice is a recording and Daniel's name was entered in the ledger weeks early. Crane's locked quarters hold a photo of Thomas holding Daniel as a child. Crane is Daniel's father. He has been herding Daniel away from the water and toward the boat shed. His final entry explains he gave himself to the sea in Daniel's place and the sea refused to let him rest.

In the finale the courtyard fills with Drowned. Daniel holds the light while Crane hums his lullaby to remain himself, lures the Drowned and slams doors to mask Daniel's movement. The Drowned must return to the sea at first light. Crane blocks the doorway, Daniel reaches the dock, and Crane sings the last line and sinks at rest. Daniel leaves on the morning ferry. The ledger shows Daniel crossed out and the next keeper already entered by Marta. The keeper, the stalker and both visual forms are the same Crane. Preserve the recording reveal before the ledger, the ledger before the photograph and the photo before the final entry. Preserve observed Drowned freezing under pre-dawn rules, the fresh Act 2 hide interval after the knock, and committed dawn as the retreat authority. The warning, protective turn, shoreline farewell and ledger epilogue are canonical. Any added physical interaction must resolve through existing beats.

The rows below combine the exact contract titles with the existing activation and completion gates. Each beat has a matching asset under [StoryBeats](Assets/_Project/StoryBeats). Asset notes include existing visuals or fixtures needed by the event. The last column identifies follow-up work and validation, including proposed enhancements. [Story contract](docs/story-beats.md) · [Events contract](docs/events.md) · [Game overview](docs/game-overview.md) · [Character design guide](docs/character-design-guide.md)

### Act 1 — Arrival and first light

| Beat | Title | Narrative purpose | Activation | Implementation and completion | Required assets | Remaining work |
| --- | --- | --- | --- | --- | --- | --- |
| A1-B01 | Ferry at dawn | Isolate Daniel and establish Harrow Rock. | New game starts Intro. | Boatman and the arrival sequence allow look during the ferry passage. Intro completion commits the beat. | Arrival ferry, morning sea mist, Boatman, harbor silhouette. | Check arrival camera, VO and updated rig during uninterrupted play. |
| A1-B02 | Boatman's warning | Pass on the deadline and warning about singing. | Ferry disembarkation and dock marker. | Boatman dialogue and dock route commit on arrival at the marker. | Dock trigger, path, warning VO/subtitles. | Review subtitle timing and playable disembarkation. |
| A1-B03 | Unlocked tower | Make the seemingly occupied tower feel wrong. | Daniel reaches and opens the front door. | Door interaction fires on opening and enables ground-floor clues. | Tower door, warm interior, interaction prompt. | Validate door swing, navigation and checkpoint restoration. |
| A1-B04 | Hot meal | Show that someone expected a guest. | After entering, inspect the hot meal. | MealTable reports the completed inspection and enables the radio. | Warm meal, table, inspection prompt. | Review lighting and scene approach in the standalone. |
| A1-B05 | Marta knows Daniel | Establish Marta's foreknowledge. | Operate the radio after A1-B04. | Radio dialogue interaction commits and sends Daniel toward the lamp. | Radio, Marta audio/subtitles. | Replace radio visual and validate dialogue interruption/retry. |
| A1-B06 | First light | Make light the first survival threshold. | Gain lamp access after the call and light within the DuskTimer. | LampController reaching FuelLit before dusk commits and enables the Act 2 handoff. | Beacon, fuel can, fuel/power controls, dusk cue. | Swap prop visuals and test the deadline, any optional readiness steps and failure retry. |

### Act 2 — The stalker and the shallows

| Beat | Title | Narrative purpose | Activation | Implementation and completion | Required assets | Remaining work |
| --- | --- | --- | --- | --- | --- | --- |
| A2-B01 | Fuel runs low | Send Daniel into the cellar. | Night with fuel falling below the configured low threshold (default 30). | LampController reports low fuel, unlocking the fuel objective and cellar route. | Fuel display, cellar door, reserve fuel props. | Verify low fuel and checkpoint behavior with production jerrycan. |
| A2-B02 | Shanty below | Introduce the forbidden song. | Enter the cellar audio zone. | CellarHum activation commits and enables the deeper clue path. | Spatial shanty, cellar trigger. | Check sound localization and warning readability. |
| A2-B03 | Footprints with no return | Introduce the stalker through impossible tracks. | After A2-B02, focus and inspect the final footprint. | WetFootprints reports inspection and StalkerSpawner activates normal Crane at a baked spawn. | Wet decals, focus target, Crane rig and NavMesh. | Review wet decal clarity and rerun on generated Act 2. |
| A2-B04 | Hunted by sound | Teach the player that sound betrays them. | An actual player-generated noise after A2-B03. | StalkerAI accepts the source on a complete NavMesh path and commits the hunt. | Noise emitters, patrol/bake, Crane locomotion. | Retest sustained pursuit across Act 3 stairs separately from route probes. |
| A2-B05 | Figures in the shallows | Expose the Drowned's observation rule. | Observe a Drowned after A2-B04, then look away while eligible to move. | DrownedManager confirms a real advance after observation. | Shallows figures, camera sightline, weak beacon state. | Check dawn-independent sightline and partial occlusion behavior. |
| A2-B06 | Knocking | Bring the outside threat to the tower. | Figure reaches front door after A2-B05. | DoorKnocker commits arrival. The knock interval ends on its configured timeout or lamp restoration. | Door, knock audio, Drowned approach path. | Validate true arrival and both ways to end the interval. |
| A2-B07 | Hide success | Teach deliberate hiding under stress. | After the committed knock sequence has ended, enter or remain in a valid hide. | HidingSpot reports a fresh full breathing interval while hidden and uncaught, enabling Act 3. | Hide volume, breath HUD/audio, Death Retry. | Retest premature entry, release, detection and retry. |

### Act 3 — The storm and generator failure

| Beat | Title | Narrative purpose | Activation | Implementation and completion | Required assets | Remaining work |
| --- | --- | --- | --- | --- | --- | --- |
| A3-B01 | Storm breaks | Trade dusk tension for a storm emergency. | Integrated route returns to the lamp room after A2-B05, with Act 2 handoff gated by A2-B07. Direct Act 3 starts in Storm. | StormController and StormBeats establish the authored storm and commit the trigger. | Storm and lightning cues, lamp room volume. | Confirm timing through the full Act 2 to Act 3 transition. |
| A3-B02 | Generator dies | Remove ordinary power. | Storm timer or authored lightning strike triggers failure. | Generator failure commits, starts lamp decay and makes the crank necessary. | Generator, lightning/failure cues, crank station. | Retest flooded-generator state across retry. |
| A3-B03 | Hand-cranked light | Make survival effort noisy. | Use the crank after generator failure. | CrankStation applies the first effective stroke to LampController and emits noise. | Handle, charge feedback, mechanics audio, hand reach. | Align two hands with rotation and verify no free or duplicate stroke. |
| A3-B04 | Darkness advances them | Demonstrate what darkness releases. | After hand-crank setup, beacon is Failing or Extinguished. | StormBeats records an actual Drowned advance through DrownedManager. | Weak beam, courtyard figures, sightline. | Keep edge-trigger behavior. Test optional Crane form only under the authorized setting. |
| A3-B05 | Restart fails | Confirm the generator cannot be restored this act. | Attempt restart after A3-B02. Conditional beat. | Generator rejects a flooded restart and records the attempt. | Generator lever/control, failure feedback. | Add readable diagnosis cues and verify no restored power on repeat. |
| A3-B06 | Crane on the stairs | Bring the sound hunter to the stair as a warning. | Crane pauses on the climb after A3-B03. Conditional beat. | StormBeats consumes the authored Crane stair cue. | Stair NavMesh, Crane, footsteps, upper hide. | Observe an uninterrupted chase through the upper landing. |
| A3-B07 | First pulse | Show the lamp can push back the tide. | Sustain high charge following A3-B03. Conditional beat. | StormBeats and DrownedManager record a pulse. Only eligible unobserved figures are pushed. | Fresnel sweep, charge display, Drowned. | Review pulse feedback and observed-figure immunity. |
| A3-B08 | Courtyard filling | Make the population increase legible. | After A3-B04, the configured number reaches courtyard path ends. Conditional beat. | StormBeats commits the count threshold and reports escalation. | Courtyard path markers, figures, warning cue. | Verify count and spatial crowding in a realistic run. |
| A3-B09 | Storm eases | End the storm pressure and open the investigation. | A3-B04 complete and cumulative healthy-lamp time reaches the configured target (default 90 seconds). | StormEndCondition requests the committed transition into Act 4. | Charge states, storm easing cue, transition. | Verify interrupted accumulation and reload behavior. |

### Act 4 — The truth and the family revelation

| Beat | Title | Narrative purpose | Activation | Implementation and completion | Required assets | Remaining work |
| --- | --- | --- | --- | --- | --- | --- |
| A4-B01 | The *Marguerite* | Expose the deliberate wreck of the Marguerite. | After A3-B04, read the designated logbook entry. | LogbookJournal and ActFourBeats register the page. | Wreck logbook page, legible reader UI. | Check reader clarity and trigger order in a continuous run. |
| A4-B02 | Lighthouse as leash | Reveal the light's binding purpose. | Read the second distinct page or its linked inspection. | ActFourGate recognizes two unique pages and enables the hidden-room mechanism. | Second logbook page, hidden panel/rack. | Retest repeated pages and restore after a partial discovery. |
| A4-B03 | Marta is a recording | Reveal why Marta always sounds prepared. | Open the hidden cellar room and operate its recorder. | RecordedTransmitter and the recorder path expose Marta's recording, then permit ledger access. | Hidden rack, radio cue, reel-to-reel, recorded voice. | Add physical controls without bypassing the gate. |
| A4-B04 | Daniel was chosen | Prove the harbor board chose Daniel. | Inspect the pre-written ledger after the recording reveal. | Ledger records the inspected entry and allows progress toward Crane's room. | Ledger page, old key and locked door. | Improve key/lock presentation and verify no premature access. |
| A4-B05 | Father and son | Identify Crane as Daniel's father. | After ledger and room access, inspect the family photo. | FamilyPhoto commits the reveal. Crane switches to protective, nonlethal behavior and unlocks final diary investigation. | Photo, room/key gate, reinterpreted Crane. | Verify protective state after checkpoint restore. |
| A4-B06 | Crane's bargain | Reveal Crane's sacrifice and begin the escape. | Read the designated final entry after the photo. | ActFourBeats / ActFourEndCondition commit the entry and start the finale. | Sealed diary text, route to finale. | Review reveal pacing and continuity into Act 5. |

### Act 5 — The last light and departure

| Beat | Title | Narrative purpose | Activation | Implementation and completion | Required assets | Remaining work |
| --- | --- | --- | --- | --- | --- | --- |
| A5-B01 | Courtyard floods | Turn the courtyard into an immediate threat. | Enter the authored Act 5 courtyard volume. | FinaleDirector commits entry and activates the finale formation and hold objective. | Flooded courtyard, trigger, Shallows routes. | Profile the live 14-figure phase during handheld operation. |
| A5-B02 | Hold the light | Make Daniel buy time until daybreak. | After B01, accumulate 75 healthy-lamp seconds. | FinaleDirector commits accumulated hold and enables Crane's protection. | Lamp/crank and charge feedback, audible pressure. | Verify interrupted hold and retry through a full segment. |
| A5-B03 | Crane remembers | Show Crane protecting his son. | B02 complete and Crane reaches a valid protective lure point. | CraneFinale issues the lure. FinaleDirector commits protective behavior and starts the dawn countdown. | Lure point, lullaby, door slam cues and animations. | Validate path, cue timing and restored protective state. |
| A5-B04 | First light | Let daylight break the threat. | Finale objective and DawnThresholdReached. | StoryDirector publishes DawnReached on commit. Drowned retreat and Crane blocks the doorway. | Dawn profile, retreat/sink, doorway block. | Verify no early retreat and no re-population after reload. |
| A5-B05 | Last line | Give Crane his farewell and rest. | Daniel reaches the dock and Crane completes the last line. | ShorelineEnding resolves lullaby and kneel/sink, allowing the morning boat sequence. | Dock trigger, shoreline Crane, recorded finale, morning ferry. | Verify full audible line, pose/foot contact and dock timing. |
| A5-B06 | The next keeper | Close Daniel's story and imply the cycle continues. | Morning ferry departs and the player closes the ledger epilogue. | BoatEnding and ending UI commit the final beat and credits. | Ferry, Boatman, final ledger, ending UI. | Verify credits and completion checkpoint in standalone. |

## Dynamic campaign environment

New Game starts at 06:00 during the ferry arrival. The existing environmental controller blends the weather, sky, fog, directional light, sea state and URP grade from the act and its committed beats. Act 2 carries the campaign through sunset and drizzle. The generator failure authorizes the strongest storm in Act 3, Act 4 opens in eased fog, and A5-B04 authorizes the final sunrise after the existing healthy-beacon and dawn requirements.

The shared atmosphere asset is bound in all five production scenes and in the graphics builder. Continue and Retry restore the environmental milestone from the existing checkpoint flags. Unity Play Mode verified the weather sequence, sheltered rain, reduced flashes, thunder masking, restored storm and sunrise, and the morning ferry departure. A full regeneration in the disposable project retained the five atmosphere bindings. See the captures, run details and remaining visual and performance work in the [dynamic environment polish report](LIGHTHOUSE_DYNAMIC_ENVIRONMENT_POLISH_REPORT.md).

## Final environment geometry and level art

Acts 1–5 use the final environment authoring pass. Shared coastal shelf meshes and courtyard masonry, beveled dock and stair surfaces, the reconstructed Act 3 diesel plant, an oil-lit reserve cabinet, storm glazing and the Act 5 flood surface are present in the production scenes. The diesel uses the original interaction, failure and checkpoint system. Its open lean-to shelter uses the existing roof check, and the original electrical light still goes out during the failure. The crank and Fresnel remain independent production assemblies.

Final scenes passed 25 interior route checks, 34 scripted story beats, 29 objectives, six transition checks, 51 movement and enemy assertions, and save hardening. Forty-four environment checks cover the weather and the new art bindings. Paired Unity camera captures cover 20 locations. The M3 Editor timing sample exceeded the 33.33 ms p95 target in both test scenes. [Final environment report](LIGHTHOUSE_FINAL_ENVIRONMENT_GEOMETRY_POLISH_REPORT.md) · [Unity camera comparison](docs/reference-previews/final-environment/README.md)

The full interaction fixture passed 13 cases through the ending. The rebuilt campaign's diary placement initially blocked the Act 4 route. The room builder now authors the diary on Crane's nightstand, and older scenes migrate either of the former landing positions. The input-driven retest read the diary from the normal Continue stance and reached the credits on the same save. The two input-driven segments observed 32 canonical beats. The scripted regression covered all 34.

## Cinematic audio and voice

The existing spatial audio pool, mixer and subtitle queue now play a 180-cue offline catalog. The production pass replaced 137 checksum-confirmed placeholders, added 25 cues and completed the two unmatched spoken runtime variants. Marta's first greeting and her Act 4 tape share a dry take, with separate transmission and playback treatment. The environment milestones drive the adaptive soundscape, while actual prop state drives mechanical audio. Night listening and subtitles are saved options.

Unity Play Mode verified the ferry, fuse cues, generator and audible restart, tape controls and pause. The scripted regression passed all 34 beats, and the input-driven crank, investigation and live Crane Retry checks passed. The report includes the licensing record, playback captures, validation and the remaining listening and DSP profiling work. [Audio production report](LIGHTHOUSE_AUDIO_VOICE_PRODUCTION_REPORT.md)

## Unity architecture and authority

All C# paths in this section are relative to [Assets/_Project/Scripts](Assets/_Project/Scripts). The C# namespace starts with `TheLightHouse`. Events carry facts between systems. Each subsystem owns its state and uses presentation to visualize it. See [architecture](docs/architecture.md), [client/server overview](docs/architecture-overview.md) and [event payloads](docs/events.md).

| System | Classes and source files | Responsibility, dependencies and authority |
| --- | --- | --- |
| Main menu and scene loading | `UI/MainMenu.cs`, `UI/SaveLoadUI.cs`, `UI/ChapterSelectUI.cs`, `UI/LoadingScreenUI.cs`, `Core/ActFlowController.cs` | Menu handles start, continue, save slots, chapters and settings. ActFlowController prepares entry/transition state and loads the next enabled scene. Scene order lives in `ProjectSettings/EditorBuildSettings.asset`. Chapter selection can seed a direct-act state and serves as separate coverage from continuous play. |
| Input and camera | `Player/FirstPersonController.cs`, `Player/ControllerGrounding.cs`, `Player/PlayerControlLocks.cs`, `Player/{CameraEffects,HeadBob,Lean}.cs`, `Settings/InputRebindManager.cs` | The first-person controller owns locomotion and camera look over CharacterController grounding. Presentation adds lean, bob and effects. Control locks coordinate cutscenes, reading and hiding. New Input System bindings and rebinding belong to the existing action setup. |
| Survival | `Player/{PlayerStamina,PlayerHealthState}.cs`, `Interaction/HidingSpot.cs`, `UI/{DeathScreenUI,HideBreathBar}.cs` | Stamina supplies sprint/exertion state. Health owns catch/death. HidingSpot owns occupancy and breath interval. Retry uses actual checkpoint restoration. |
| Story and act progression | `Story/{StoryDirector,StoryBeat,StormBeats,StormEndCondition,ActFourBeats,ActFourGate,ActFourEndCondition,FinaleDirector}.cs`, `Core/{GameEvents,GameStateMachine,ActFlowController,DuskTimer}.cs` | GameEvents is the typed transport. StoryDirector evaluates authored requirements, commits each beat once and emits completion and objective signals. GameStateMachine owns the gameplay state, ActFlowController owns scene handoff, and DuskTimer owns the Act 1 time pressure. |
| Interaction and inventory | `Interaction/{IInteractable,Interactor,Inventory,Pickup,KeyItem,LockedRoomDoor,LogbookPickup}.cs`, `Interaction/Doors/Door.cs`, `Story/{ReserveFuel,LogbookJournal,FamilyPhoto,Ledger}.cs` | Interactor resolves the focused target from the player camera and dispatches the existing interact action. Individual components own pickup, consumption and lock behavior. Inventory stores held items; LogbookJournal stores read page IDs. Doors supply persistent door state and existing physics/collision. |
| Torch, hands and optional axe | `Player/{FlashlightController,TorchViewmodel,FPVFlashlightHandsController,DanielViewmodel}.cs`, `Interaction/{AxeCombat,WeaponDurability,IDamageable}.cs` | FPVFlashlightHandsController owns draw and light state. F or gamepad D-pad Up draws and lights the torch, then switches it off and pockets it on the next press. Daniel starts with empty hands. The torch, axe and jerrycan use the shared palm attachment with each prop’s grip marker. AxeCombat owns combat timing, contact and durability. |
| Generator, lamp and crank | `Lamp/{Generator,LampController,CrankStation,BeaconKnifeSwitch,LanternInteract,FuelCan,LampBeamVisual}.cs` | Generator owns normal supply and flooded restart failure. LampController owns fuel, charge and healthy/failing/extinguished states. CrankStation applies charge strokes and emits real noise. BeaconKnifeSwitch/LanternInteract forward authored switch/light interactions. Beam rendering is presentation. |
| Noise and Crane | `Noise/{NoiseEmitter,NoiseManager,NoiseMasking}.cs`, `AI/{StalkerAI,StalkerSpawner,CraneAnimation,CraneForms,CraneHerding,CraneFinale,CatchSequence}.cs` | Noise is emitted by authorized sources and optionally masked. StalkerAI owns navigation, acceptance of investigable stimuli, catch and stagger windows. StalkerSpawner handles the canonical activation. CraneAnimation and CraneForms adapt visuals on the same actor. CraneHerding and CraneFinale direct protective movement and finale cues. |
| Drowned and weather | `Drowned/{DrownedManager,DrownedFigure,ShallowsPresentation,DoorKnocker}.cs`, `Environment/{AtmosphereController,DawnController,StormController}.cs`, `Story/{DoorwayBlock,ShorelineEnding}.cs` | DrownedManager/Figure enforce observation, sightline and lamp gates, counts, approach routes and dawn behavior. ShallowsPresentation owns clips and LOD. AtmosphereController owns weather presentation, StormController times lightning and thunder, and DawnController reports the threshold to the story. The committed dawn event starts the retreat. ShorelineEnding owns the dock and lullaby sequence. |
| Sound, dialogue and radio | `Audio/{SpatialAudio,CampaignSoundscape,VoiceoverDirector,AmbientAudioDirector,AudioOcclusion}.cs`, `Voice/VoiceManager.cs`, `Story/{Radio,RadioSignalTracker,RecordedTransmitter,ReelToReelRecording}.cs` | Mixer and spatial/room layers supply atmosphere and readable hazards. Existing voice/line catalogs and subtitles keep timing coherent. Radio, tracker and recorder own their interactable progression. Use event contracts for hearing gameplay and keep mix changes within the audio layer. |
| Checkpoints and cloud | `Core/SaveSystem.cs`, `Network/{NetworkBootstrap,CloudSaveClient,NetworkRuntimeState}.cs` | SaveSystem owns slot serialization/restoration and source-of-truth local progression. Atomic writes keep a temporary file and backup. Legacy slot 1 and older checkpoint coordinates have compatibility paths. Network code queues authenticated cloud sync and handles reconciliation. |
| Build generation | `Editor/{BuildFullGameScenes,MainMenuSceneBuilder,BuildAct1Scene,BuildAct2Scene,BuildAct3Scene,BuildAct4Scene,BuildAct5Scene,ArrivalFerryBuilder,HarrowRockEnvironmentMasterPass,BakeActsData}.cs` | Canonical builders recreate playable scenes, shared geometry and navigation. Character asset/binding tools generate prefab/animation data and attach visual layers to the existing scene roots. Manual changes to a generated scene can be lost on rebuild. |
| Network and offline | `Network/{AuthClient,NetworkClient,NetworkConfig,MainThreadDispatcher,ServerEventBridge,ServerDirectorApplier,TelemetryReporter,RunTracker}.cs` | The WebSocket hands adaptive values to Unity on the main thread. Local directors continue when session state is unavailable. Local StoryDirector owns canonical beat gates in either mode. |

```mermaid
flowchart LR
    Menu[Main Menu and slots] --> Flow[ActFlowController]
    Flow --> Scene[Act scene and authored spawn]
    Scene --> Player[Player and Interactor]
    Player --> Equipment[Inventory, doors, lamp and crank]
    Player --> Noise[NoiseManager]
    Equipment --> Noise
    Noise --> Crane[StalkerAI on a single Crane root]
    Equipment --> Drowned[DrownedManager and DrownedFigure]
    Equipment --> Events[GameEvents]
    Crane --> Events
    Drowned --> Events
    Events --> Story[StoryDirector]
    Story --> Flow
    Story --> Save[SaveSystem]
    Save --> Local[Local slots and backup]
    Save <--> Cloud[CloudSaveClient]
    Cloud <--> API[Spring Boot and PostgreSQL]
    API <--> Socket[NetworkClient and dispatcher]
    Socket --> Tuning[Local adaptive settings and fallback]
```

```mermaid
flowchart LR
    Arrival[Act 1 ferry, warning and first light] -->|A1-B06| Hunt[Act 2 stalker, Drowned and post-knock hide]
    Hunt -->|A2-B07| Storm[Act 3 storm, blackout and crank]
    Storm -->|A3-B09| Truth[Act 4 logbook, recording, ledger, photo and diary]
    Truth -->|A4-B06| Finale[Act 5 hold, protection, dawn and farewell]
    Finale -->|A5-B06| Ending[Ledger epilogue and credits]
```

**Stable checkpoints.** Scene-entry `start` plus Act 1 B02/B03/B05, Act 2 B01/B02, Act 3 B02, Act 4 B03/B05 and Act 5 B01/B03/B04/B06. `SaveSystem` stores slot files in `Application.persistentDataPath`; menu/Retry restores via the scene-load path. The restore code handles story flags, spawn, inventory, journals, doors, world phase, lamp/generator state and post-dawn retreat. Act 3 B02 can restore before uncommitted first darkness even if it had occurred in the failed attempt. Mid-stroke, mid-gesture or other transient presentation should be reconstructed from durable state. Cloud reconciliation tracks a separate server revision per slot. Divergent copies require an explicit choice and local continuation stays available. [Save implementation](Assets/_Project/Scripts/Core/SaveSystem.cs) · [Save hardening evidence](docs/save-system-hardening-report.md)

## Development history

| Stage | Evidence and decisions |
| --- | --- |
| Early repository | Initial Spring Boot scaffold (`3b5a1955c`) and Unity prototypes. Ember Blade and early generic combat/barricade branches (`469862792`, `8ab42382e`, `fcca42334`) are historical. Harrow Rock and the lighthouse game replaced that prototype direction (`ea0e7fb03`, `2cd4f1861`; project rename `aa7e1e351`). |
| Playable campaign and backend | Thin slice `84433bef7` established local campaign + networking. Act commits `7c499d1d0`, `ac04c20ce`, `f15ef5d3a`, `8b11c100d`, `f8b8f087a` extended the canonical campaign. Backend work in `c0ae83816`, `fbb2db619`, `bcea8bda9` added concurrency, persistence and proofs. |
| Environment, layout and sound | Graphics passes `972fc5bad`/`40d64dd0d`, headland and inland/room work `4467e677e`/`2067a6a18`/`dbbbea3c8`, ferry `683b3ce7c` and voice `6a918d416` supplied current subsystems. Builder-owned collision/Navigable stairs, checkpoint positions, and the hidden-room gate were repaired together. |
| Phase 0 | Retained unique source assets, captures, and active tools while recording the initial backend checks. The original cleanup and audit reports remain in the Git history. |
| Phase 1 | Locked the Act 2 investigation and post-knock hide gates. Validated story and movement with the real scene actors. |
| Phase 1B | Stabilized scene regeneration, room and route collisions, startup, and save compatibility. Removed unused Unity packages. [Repair summary](docs/final-qa/repair/summary.md) |
| Character production | Normal Crane, Boatman with follow-up fit corrections, Shallows, supernatural Crane and Daniel FPV were integrated as presentation layers on existing gameplay roots. The five linked reports below are stronger evidence for those assets than older roadmap prose. |
| Prop production now | The recovered atlas and six separated derivatives remain the intact authoring baseline. A later production pass added meter-scale articulated assets and Unity bindings. [Gameplay props report](LIGHTHOUSE_GAMEPLAY_PROPS_INTEGRATION_REPORT.md) No current standalone Phase 2 completion report was found. The dated [roadmap](docs/roadmap.md) and [implementation plan](docs/implementation-plan.md) serve as historical context. |

Keep guarded transitions for noise, Drowned observation, the knock interval, hidden-room clues and dawn. Preserve the prefab fallbacks, existing checkpoints and chapter selection. When a scene update is assigned, change its builder or the reusable prefab and validate regeneration. Existing scene roots carry actor IDs, triggers, save bindings, collider dimensions and authored references. Keeping these roots preserves those contracts even as their meshes and animations change.

## Character inventory

Paths in the following tables are relative to the repository. Mesh totals describe the respective Unity imported mesh unless the text labels another source or tool. Source color maps carry many of the surface details; unavailable channels are listed rather than inferred from the look.

### Thomas Crane — normal form

- **Files and rig.** `Assets/_Project/Art/Characters/ThomasCrane_Stalker/Models/Idle.fbx` is the usable Tripo character after Mixamo skinning. A separate pre-Mixamo unrigged source was not found in that directory. The humanoid body is 15,255 vertices / 14,281 triangles at about 1.90 m. One shared URP/Lit material uses extracted 4096² color, imported at 1024² DXT1 with mips on Mac. Runtime prefabs `Assets/_Project/Prefabs/Characters/ThomasCrane.prefab` and `ThomasCraneVisual.prefab` bind `Animations/ThomasCrane.controller` in the character folder.
- **Animation.** The source actions are Catwalk Idle To Walk Forward, Looking Around, Running, Zombie Attack, Zombie Dying, Zombie Idle, Zombie Reaction Hit-2, Zombie Reaction Hit, Zombie Run, Zombie Turn and Zombie Walk, each from an animation FBX. The binding uses the embedded idle, walk start, continuous walk/run and search, horror locomotion, light/heavy hit and catch cues. Turn and collapse have preview uses, and a kneel excerpt supplies farewell. Controller speed follows measured planar agent velocity. Root motion is off.
- **Usage and validation.** Acts 2–5 use the original StalkerAI root and its roughly 2.0 m × 0.5 m NavMeshAgent (height × radius). Footprints activate normal Crane. Staggers and catch are gameplay-owned. Act 4 photo enables protective herding and Act 5 uses lure/door slams and the shoreline kneel. Prior asset, animation, Act 2, late-act and regeneration fixtures exercised those bindings.
- **Open.** Extreme coat folds, boot floor contact and finger/grip quality need pose review. Complete route probes through the upper lantern landing passed in newer layout checks, while a continuous independent Act 3 chase remains unverified. [Normal Crane report](LIGHTHOUSE_THOMAS_CRANE_INTEGRATION_REPORT.md)

### Thomas Crane — supernatural form

- **Files and rig.** Raw files `Assets/_Project/Art/Characters/ThomasCrane_Boss/Models/ThomasCrane_Boss.fbx` and `ThomasCrane_Boss 2.fbx` (untextured alternative in the same folder); derived `ThomasCrane_Boss_Rigged.fbx`. Editable `tools/crane-boss/ThomasCraneBoss.blend`, generator `tools/crane-boss/build.py`. Humanoid 52-bone skeleton including Root (51 mapped), 1.90 m. LOD0 21,842 vertices / 17,450 triangles, LOD1 12,987 / 8,799. One shared Lit body material, source 4096² packed base color to 2048² DXT1, and 1024² emission mask for restrained blue eyes. A separate transparent particle material supplies mist.
- **Prefabs and behavior.** `Assets/_Project/Prefabs/Characters/ThomasCraneBossVisual.prefab` and `ThomasCraneTransformationMist.prefab`. `CraneForms` switches the renderer, Avatar and cue state on the existing gameplay actor. Uses normal Crane’s locomotion, reactions, catch and farewell assets through Humanoid retargeting. No second AI, NavMeshAgent, health system or independent animation rule.
- **Actual activation.** Acts 2–5 bind both visual slots. The shared production profile enables A3-B04 after generator failure and a Drowned advance in darkness. Act 2 and the Act 3 generator-failure checkpoint use normal Crane. The darkness checkpoint and subsequent acts restore supernatural Crane from the committed flag. [Campaign activation report](LIGHTHOUSE_SUPERNATURAL_CAMPAIGN_ACTIVATION_REPORT.md)
- **Open.** Review footwear, coat extremes and reveal pacing before enabling. Boss arena, attacks, phase mechanics or a combat win condition are proposals that need approval. The father reveal and protective turn remain canonical. [Boss form report](LIGHTHOUSE_THOMAS_CRANE_BOSS_INTEGRATION_REPORT.md)

### Boatman

- **Files and rig.** `Assets/_Project/Art/Characters/Boatman/Models/Boatman_Base.fbx` → `Models/Boatman_Rigged.fbx`, with rigid right-hand `Props/Boatman_Lantern.fbx`; `Assets/_Project/Prefabs/Characters/Boatman.prefab`. Editable `tools/boatman/Boatman.blend` with `build.py`, `check_fit.py` and `preview.py`. Valid Humanoid avatar with 23 bones including Root and LanternSocket. Source measured 5,301 vertices / 9,764 triangulated faces. Skin 9,368 vertices / 7,783 triangles. Lantern is 1,085 Blender vertices / 1,995 triangles. Three shared URP/Lit materials (body, cage, emissive globe) share 4096² source color imported at 1024² DXT1.
- **Animation and use.** Idle, Walk, LookAround, Talking, Pointing, SittingIdle, SittingTalking, LanternHold, LanternWalk, Waving. BoatmanPresentation plays actor-scoped dialogue and gesture cues. The existing Boatman and BoatEnding ferry flows retain the NPC and player transport. Act 1 warning, pointing, disembark/Retry and Act 5 waiting, boarding, morning dialogue and ledger used the same prefab.
- **Fit evidence.** The derived left cuff has five UV-mapped caps and 20 inward lining panels covering all 81 edges exposed by the sleeve separation. The re-keyed soles have a flat plant/swing, and the seated `FerrySeat` shape pulls the coat clear. All-frame Blender check found zero seated bench intersections and 0.4–1.4 mm planted clearance. Staged Unity in Acts 1 and 5 found zero corrected intersections in five sampled poses per scene (65–67 with shape disabled) and 0.2–0.9 mm sole clearance. Regeneration and procedural fallback had separate coverage. Partly fused fingers, upper-sleeve fold and lip articulation are open. [Boatman report](LIGHTHOUSE_BOATMAN_INTEGRATION_REPORT.md)

### The Shallows — Drowned

- **Files and rig.** `Assets/_Project/Art/Characters/Drowned_Shallows/Models/Drowned_Shallows.fbx` → `Models/Shallows_Rigged.fbx` and `Animations/Shallows_Submerge.fbx` with `Animations/Shallows.controller`. `tools/shallows/Shallows.blend` and `build.py`; `Assets/_Project/Prefabs/Characters/DrownedShallows.prefab` and `DrownedShallowsVisual.prefab`. Humanoid with 34 bones, 33 mapped, height about 1.85 m. LOD0 6,956 vertices / 4,888 triangles and LOD1 3,761 / 2,219. One shared URP/Lit body material, embedded 4096² color to 1024² DXT1.
- **Behavior and motion.** Act 1 through Act 5 scripted hostile counts are 0/4/8/8/14, in addition to atmospheric silhouettes. Uses Crane’s Horror Idle and Horror Walk (also retreat) plus a local submerge. Existing DrownedManager and DrownedFigure supply observation with frustum and occlusion checks (0.15 s sampling), beacon-dependent advance and authored routes. Observed freezes the current pose. Committed dawn enables retreat and submerge and save restore avoids respawning retreated actors. Four nearest active figures use detail LOD0, one skinned renderer per actor, LOD1 shadows off and offscreen transforms culled.
- **Evidence and limitations.** Staged tests sampled observations, visibility, weak and strong light, pulse, dawn and retry, including an Act 5 14-figure run and scene regeneration. That editor sample was 19.5 FPS average (see performance). Fused fingers limit articulation and loose fabric has imperfect deformation/bounds at extremes. Continuous play and standalone M3 performance need independent evidence. [Shallows report](LIGHTHOUSE_SHALLOWS_INTEGRATION_REPORT.md)

### Daniel Hale — first-person

- **Files and rig.** Original `Assets/_Project/Art/Characters/ DanielHale_FPV/Models/DanielHale_FPV.fbx` has a literal leading space in its legacy folder. Runtime `Assets/_Project/Art/Characters/DanielHale_FPV/Models/DanielHale_FPV_Rigged.fbx`, `Animations/DanielHale_FPV.controller`, `Assets/_Project/Prefabs/Characters/DanielHale_FPV.prefab` and `tools/daniel-fpv/{DanielHale_FPV.blend,build.py}`. Generic custom 41-bone skeleton including 30 digit bones. One bandaged hands/sleeves mesh, 7,905 vertices / 8,000 triangles, one Lit material. Matching 4096² color sidecar to 2048² DXT1.
- **Animation inventory and use.** Twenty-six reusable assets provide idle/locomotion, crouch, jump/land and hide roles. Torch uses equip, idle, walk and unequip, with aiming/switch presentation. Interaction cues include reach, pickup, door open, button press, switch toggle, inspection, HandCrank, RadioTune, JournalInspect and TapeRecorderInteract, with generic FuelPour and GeneratorRepair reaches. Axe roles include equip, idle, light/heavy attack, block, shove and unequip. The optional fixture also exercises throw and recovery. Existing first-person torch overlay/camera and two hand sockets remain the attachment path. `DanielViewmodel` consumes existing state and targets through its interaction-pose interface. Generic clips use no root motion. Player gameplay and camera authority remain with the existing systems.
- **Evidence and open.** Acts 1–5 bound in regeneration. Act 2 exercised flashlight, movement, crouch/jump/hide, hand clearance and actual pickup. Optional axe fixture exercised equip/attack/throw/shove. Act 3 crank cue and retry exercised. The prop integration passed Unity prefab/scene checks, full scene regeneration, the 34-beat scripted verifier, save hardening and staged Play Mode axle/gauge/blackout and axe inventory/equip/block checks. It adds optional Act 2 AxeCombat with G for shove and 2 to equip or stow. The dynamo has two moving grip targets. Fine grip contact, keys, padlock, fuses, switches and full jerrycan pouring still need prop-specific pose work. [Daniel report](LIGHTHOUSE_DANIEL_HALE_FPV_INTEGRATION_REPORT.md)

## Thomas Crane campaign activation

The production profile authorizes the existing A3-B04 cue. The one-actor presentation retains the existing Humanoid rigs, localized mist, routed breaths and reduced-flashing behavior. The A3-B04 checkpoint restores the supernatural form silently and the Act 4 photograph remains the authority for protection. A New Game input run reached the credits with one reveal hum, using the normal Retry and Continue controls. The regenerated scenes passed 72 focused Crane checks and the corrected broad suite passed all 13 input cases. Act 3 keeps the carried axe usable, and Continue from the completed ending keeps Crane retired. The activation report records evidence and the remaining visual and live pursuit checks. [Campaign activation report](LIGHTHOUSE_SUPERNATURAL_CAMPAIGN_ACTIVATION_REPORT.md) · [Original encounter report](LIGHTHOUSE_CRANE_SUPERNATURAL_ENCOUNTER_REPORT.md)

## Gameplay prop production

**Atlas recovery and six-way separation verified in Blender.** The historical separation counts below describe the untouched authoring derivatives. The later production pass includes optimized FBXs, labeled controls, reusable prefabs and existing owner bindings. [Production counts, validation and remaining work](LIGHTHOUSE_GAMEPLAY_PROPS_INTEGRATION_REPORT.md) The actual untracked raw FBX is [Assets/_Project/Art/Characters/Props/Combined/Models/Lighthouse_Props_Collection.fbx](Assets/_Project/Art/Characters/Props/Combined/Models/Lighthouse_Props_Collection.fbx). The brief’s `Assets/_Project/Art/Props/Combined/Models/` destination had no matching FBX. Keep the actual original in place pending any deliberate GUID-aware move. SHA-256 `e9fdc4c49b6ea2060377702e267913d6810a4a8d99f3543c1de0cd75d040ac50`.

Read-only Blender inspection imported FBX 7400 as one mesh named `tripo_125dfcf5_b7a4_4015_98ec_a3985972623f`, with 27,527 vertices, 28,516 polygons and 50,893 triangulated faces. It has one UV layer/material, no armature, and 321 mesh connectivity islands. The combined bounds are approximately (1.000, 0.640, 0.388) in normalized Blender proportions. Smart Mesh, quad topology, ~25,000 requested polygons, 4K and an unrigged Blender-compatible export describe the requested generation settings. The triangulated count and mixed real output govern downstream work.

The 4096 × 4096 source base-color JPEG was recovered from the download alongside a byte-identical companion FBX. The [shared atlas](tools/lighthouse-props/Textures/Lighthouse_Props_Collection_basecolor.jpg) has SHA-256 `da23cb0695b14140080814ef84d7fba8559eecea4d596d8a3041ef1c50bfb1fc`. The [editable blend](tools/lighthouse-props/LighthouseProps.blend) packs the atlas and keeps the six props in their source arrangement. [Six FBXs](tools/lighthouse-props/Models) share one relative atlas path. Each FBX uses a provisional bottom-center origin and keeps its source orientation and relative proportions. The outputs live under `tools/lighthouse-props/` as authoring assets until real dimensions, pivots, runtime budget and import strategy are set.

### Separation results and mechanical feasibility

| FBX basename | Vertices / polygons / triangles | Islands | Blender XYZ bounds in normalized source units | Parts audit |
| --- | ---: | ---: | --- | --- |
| WeatheredFireAxe | 1,041 / 1,114 / 2,024 | 4 | 0.22473 × 0.14966 × 0.46173 | Head and shaft are connected. Keep rigid and add grip and pickup anchors later. |
| VintageMaritimeRadio | 1,599 / 1,563 / 2,773 | 32 | 0.42444 × 0.28754 × 0.19971 | Sampled large and small knobs are distinct islands with 16 open edges apiece. The dial is part of the casing and the red indicator is painted. Close knob backs as needed, clean the dial and create a separate pointer. |
| ReserveFuelJerrycan | 1,484 / 1,528 / 2,815 | 11 | 0.27233 × 0.12758 × 0.31109 | Sampled cap and neck are separate, each with a 16-edge open boundary. Test the tether and add a sealed neck and functional pouring attachment if needed. |
| FresnelLighthouseLens | 13,763 / 14,013 / 25,559 | 127 | 0.27478 × 0.24043 × 0.42444 | Major lens island has 250 boundary edges and 99 edges shared by more than two faces. A sampled rib joins part of the lens surface. Build and verify a clean rotating drum and simplify the mesh before runtime use. |
| EmergencyHandCrankDynamo | 6,104 / 6,459 / 11,282 | 87 | 0.33170 × 0.32924 × 0.36408 | Shaft, arm and grip resolve to distinct islands. The shaft and grip have 16 open edges each. Gauge face and rim share an island with a painted needle. Build the moving needle and verify clearance over a full turn. |
| ElectricalFuseBox | 3,536 / 3,839 / 6,440 | 60 | 0.32188 × 0.19333 × 0.32581 | Door panel, sampled hinge, three fuses and three switch caps resolve to distinct islands. Door panel is closed. Hinge, one sampled fuse and switch caps have open edges. Audit hardware and interior clearances before setting pivots. |

Blender 5.2.2 LTS passed lossless per-face checks against the original for every prop and every reimport. The combined totals remain 27,527 vertices, 28,516 polygons, 50,893 triangulated faces and 321 islands. UV tolerance was 1e-7 and restored-position tolerance was 2e-6 source units. Every export has one material, one UV layer, zero object translation and a floor at local Z=0. The packed blend and all six relative-path textures loaded again after relocating the entire folder with image search disabled. Front and rear textured reimport views were visually reviewed. Atlas lettering is visibly garbled on several labels and needs localized artwork where the player has to read it. [Reimport views](docs/reference-previews/lighthouse-props-reimport.jpg) · [Blender automation](tools/lighthouse-props/build.py)

The table below retains the original triangle targets. The production integration report supersedes this section for actual runtime sizes, budgets, bindings and readiness.

| Piece | Target triangles | Independent parts required | Integration destination |
| --- | ---: | --- | --- |
| Weathered Fire Axe | 1,500 | Rigid head/handle assembly, correctly oriented hand and pickup pivots. | Shared world pickup and Daniel grip. Decide campaign availability before binding combat. |
| Vintage Maritime Radio | 3,000 | Tuning knob, volume knob and frequency indicator. | Existing Radio and RadioSignalTracker. |
| Reserve Fuel Jerrycan | 1,000 | Removable cap and pouring attachment or spout. | Existing Pickup/FuelCan/ReserveFuel and beacon refill point. |
| Fresnel Lighthouse Lens | 8,000 | Rotating lens/drum around the correct axis. | Existing lamp pedestal, beam and lamp states. |
| Emergency Hand-Crank Dynamo | 5,000 | Handle, rotating shaft and gauge needle. | Existing CrankStation, charge and noise. |
| Electrical Fuse Box | 3,000 | Hinged door, loose/removable fuses, separately pivoted switches. | New physical equipment only after act gates and behavior are approved. |

These budgets are targets. Validate atlas bleed, material reuse, colliders, scale against the player/hands/lamp pedestal, normals, center of gravity/hinges and close-up quality before decimation. Geometry islands can include disconnected chips or detail shells. Use the inspected island boundaries as starting points for independent mechanical parts. An apparently separate knob or fuse may need local Blender reconstruction if fused or missing rear geometry. Keep original and editable files, export derived FBXs by asset and use existing mechanic-owning roots for the Unity prefabs.

### Existing asset readiness

| Asset | Verified inventory and readiness |
| --- | --- |
| Pocket flashlight | The visible mesh and finish come from the supplied mini-game collection. The imported lens guides the existing practical beam. The legacy casing is hidden, and the existing camera overlay, sound and flashlight event remain in use. |
| Fire axe | Runtime art and Act 2 optional pickup/equip use the existing AxeCombat, inventory and Daniel rig. See the production report for live coverage. |
| Fuel jerrycan | Separated authoring mesh available. Existing fuel pickups/refill mechanics and primitive/proxy can remain until the production visual, cap, spout and animation are ready. |
| Fresnel beacon | Existing LampController, renderer and builder-generated rotating lens/pedestal. Replace the visible geometry with separated production assembly while retaining beam/collision/state. |
| Diesel generator | `Lamp/Generator.cs` and existing lever and flood/restart interaction. Existing model/fixture needs visual review. The six-prop dynamo is a different device. |
| Hand-crank dynamo | CrankStation and authored rotating placeholder handle. Separated model requires shell/shaft/handle/gauge articulation and two-hand alignment. |
| Fuse box, fuses and switches | Separated box has distinct door, fuse and switch islands. See the mechanical audit above. Standalone fuses, independent switch meshes, socket logic and fuse replacement require work. The existing BeaconKnifeSwitch covers the authored beacon switch interaction. |
| Maritime radio | Authored radio and tuning tracker exist. Separated model has knob islands and needs a readable dial and independent pointer. Keep dialogue, audio and clue gates. |
| Reel-to-reel tape recorder | Existing authored hidden-room machine with `RecordedTransmitter`, `ReelToReelRecording` and `Environment/ReelRotator.cs`. Audit current reels/controls before replacement. Physical reel, play and stop action refinements are open. |
| Combination padlock | Act 2 uses four numbered wheels, a service tag and a physical shackle on the reserve cabinet. The existing low-fuel gate still controls the pickup. [Mini-game completion report](LIGHTHOUSE_MINIGAME_COMPLETION_REPORT.md) |
| Old metal keys | Act 4 builder uses a primitive Crane Room Key with `KeyItem` and lock gating. Requires close-up key/lock visuals and hand alignment. |
| Keeper’s ledger and family photograph | Existing narrative-ready interactions and textures `Assets/_Project/Art/Textures/Props/{HarborBoardLedger_page,Crane_Daniel_Photo}.png`. Preserve book/reader reveal. Improve handling if needed. |
| Keeper’s diary and logbook | Existing final entry sequence and [LogbookPages](Assets/_Project/LogbookPages) assets, reader and journal. Test readability and evidence restore before adding independent diary art. |
| Lanterns | The production Boatman lantern is already rig-attached and integrated. Ferry mounted fixture, pocket flashlight and lighthouse beacon are separate assets. |
| Other mission props | Arrival/morning ferry, meal, key and door, hidden cellar rack, evidence UI, flood route markers and wet footprints already exist. Audit fixture geometry and materials before ordering duplicates. |

## Mission interactions and mini-games

| Act | Current interaction | Authority and follow-up |
| --- | --- | --- |
| 1 | Physical fuse door, three circuit positions, spare C cartridge, switches and held jerrycan refueling | LampController checks the fitted fuse and three switches before ignition. The existing dusk deadline and A1-B06 still apply. Inspect first-person alignment on the final approach. |
| 2 | Four-wheel reserve cabinet lock with service tag, gated fuel pickup, held refuel, existing stealth and breathing | ReserveFuel requires the low-fuel beat and an unlocked cabinet. The optional axe is acquired with E and immediately saved to the current checkpoint inventory. The Knock→Hide ordering and Drowned observation remain canonical. |
| 3 | Flooded generator, timed E taps or assisted E hold, physical crank grips and charge gauge | Retry after an actual Crane catch re-arms healthy-light accumulation. A checkpoint playthrough reached 90 healthy seconds with Crane active, using short crank bursts and hiding as he approached. The campaign loaded Act 4. |
| 4 | Existing radio tuning, physical POWER/PLAY/STOP, authored evidence and held room-key turn | The canonical tape path gates the ledger. The committed family photo restores both Crane's protection and access to the final diary on reload. Release or look away during key insertion to cancel. |
| 5 | Both crank modes, existing beacon maintenance, escape and final ledger | The New Game save reached and climbed from the courtyard, completed the 75-second hold, kept the beacon lit until dawn, walked onto the dock and boarded the ferry. Closing the final ledger displayed the credits. |

The campaign pass regenerates the mini-game controls after the production prop pass. Physical flags reuse the existing checkpoint format. A released pour saves the remaining can and tank fuel together. The dedicated report records the controls, observable puzzle rules and the difference between staged and player-driven evidence. [Mini-game completion report](LIGHTHOUSE_MINIGAME_COMPLETION_REPORT.md) · [Events contract](docs/events.md)

The torch and grip follow-up verified empty-hand startup, the F toggle, hand-to-axe swaps, and torch stow before using the jerrycan and emergency dynamo in staged Unity Play Mode. The imported torch was checked at player scale with its beam at the lens. [Act 2 torch capture](docs/reference-previews/daniel-fpv/act2-production-torch.jpg)

Final acceptance QA verified all 12 criteria. An Act 2 partial pour released safely under live pursuit and Daniel moved away. Act 3 verified a real Crane catch and Retry. Act 5 verified 14 Drowned advances under weak light and beacon recovery. An input-driven Act 4 sequence continued through the diary, Act 5 dawn, farewell, ferry, final ledger and credits with staged player positions. The final follow-up verified hand and sleeve alignment at the close-up props, full dynamo turns in Acts 3 and 5, and cancelable world pickups. [Final verification report](LIGHTHOUSE_MINIGAME_FINAL_VERIFICATION_REPORT.md)

Campaign polish V2 retested the Act 4 photo checkpoint through Main Menu Continue. It also verified walking from the original dock handoff with normal player collision and advancing a fresh game into Act 2 with physical fuel and fuse interactions. Empty hands now stay hidden until equipment or an accepted physical interaction needs them. [Campaign polish V2](LIGHTHOUSE_CAMPAIGN_POLISH_REPORT_V2.md)

## Spring Boot backend

December 3 backend verification used PostgreSQL 16.15, Java 21 and Unity 6000.6.6f1. Unity authenticated through the Account buttons, uploaded the real Act 1 dock checkpoint, restored a cloud-only slot and recovered both branches of a deliberate conflict. Act 3 applied the matching Spring Boot storm sequence. During server shutdown the held dynamo kept turning, weather returned to the authored state and the local checkpoint stayed writable. The socket reconnected after restart. A separate service restart preserved a checkpoint, run, telemetry row and token revocation. All 10 Maven tests passed against both H2 and PostgreSQL. [Backend report](LIGHTHOUSE_BACKEND_NETWORKING_MULTITHREADING_REPORT.md) · [Demo runbook](docs/backend/ACADEMIC_DEMO_RUNBOOK.md)


`server/pom.xml` pins Java 21, Spring Boot 3.4.5 and JJWT 0.12.6. Spring Web, WebSocket, Security, Data JPA, validation, Flyway, Actuator and Micrometer supply HTTP, persistence and observability. Local Docker Compose runs PostgreSQL 16 Alpine on host port 5433 (container 5432). H2 is the isolated test profile. The Java source root is `server/src/main/java/com/thelighthouse/server/`. Flyway under `server/src/main/resources/db/migration/` creates players (V1), saves and runs (V2), telemetry events (V3), slot-scoped saves and indexes (V4), and token revocation (V5). The authenticated principal identifies the persistent player and scopes all save/run reads and writes.

| Surface | Actual contract and authority |
| --- | --- |
| Register / login | `auth/AuthController.java` implements POST `/auth/register` (201 on creation) and POST `/auth/login`. BCrypt hashes passwords. `security/{SecurityConfig,JwtAuthenticationFilter,JwtService}.java` owns stateless JWT auth, validation and expiration. |
| Cloud save | `save/{SaveController,SaveService,SaveRepository}.java` implements GET and PUT `/save` with bearer auth. Upsert is scoped by the authenticated user, uses optimistic versioning and rejects conflicting writes with 409. Unity reconciles/retries while preserving local progress. Review conflict and new-account/no-save handling before changing the payload. |
| Run history | `run/{RunController,RunService,RunRepository}.java` persist run start and finish via POST `/runs/start` and POST `/runs/{id}/end`. IDs are checked against the owner. Authenticated GET `/runs?page=0` returns up to 25 records for that account. |
| WebSocket | `ws/{WebSocketConfig,GameWebSocketHandler,SocketEnvelope}.java` expose `/ws`. Unity sends the JWT in the upgrade Authorization header. The query field remains compatible with legacy bots. The envelope is JSON `type`, `seq`, `payload`. The handler validates/rate-limits inbound requests and rejects or ignores malformed/unsupported messages per contract. Client events include noise, hide, lamp, beats, checkpoints, death, telemetry and ping. Server sequences outbound storm, pressure, radio, acknowledgments and pong per session. Beat/checkpoint acknowledgments carry existing client events. |
| Health and admin | GET `/actuator/health` is public. `/actuator/prometheus` requires authentication. The static dashboard shell is public. `/admin/stats` requires the separately configured operations credential and is disabled by default. |
| Errors and config | `web/ApiExceptionHandler.java` centralizes REST error handling. Invalid or absent bearer credentials fail protected requests. Configure `DATABASE_URL`, `DATABASE_USER`, `DATABASE_PASSWORD`, `JWT_SECRET`, `ADMIN_DEV_TOKEN` and other documented environment settings outside source. Use HTTPS/WSS beyond loopback and redact the WebSocket query and authorization headers before capturing logs or demonstrating the service. |

[API reference](docs/backend/API_REFERENCE.md) · [Networking](docs/backend/NETWORKING_IMPLEMENTATION.md) · [Architecture](docs/backend/BACKEND_ARCHITECTURE.md)

**Concurrency and adaptive policy.** A single platform-thread `ws/WorldClock.java` schedules one tick per second, traverses the concurrent `ws/SessionRegistry.java` and advances thread-confined `ws/WorldDirector.java` state. WebSocket callbacks feed bounded per-session inboxes; `ws/GameSession.java` maintains atomic running/sequence state and isolates writes via a virtual worker per session. Outbound queue overflow drops the oldest message and increments a counter. Default capacities are 32 inbound and 64 outbound. The inbound handler validates values, enforces the 8,192-character limit and rate bounds and accepts only meaningful event data. WorldDirector smooths storm/pressure and schedules radio updates using act, hiding, beacon and death data. It performs no DB I/O in the tick. `telemetry/TelemetryService.java` uses two named platform workers, a bounded queue of 4,096 events and batches of up to 128. Each batch commits through a Spring transaction and publishes separate admitted, committed, dropped and failed counts. The writer links events only to a run owned by the authenticated player. The worker barrier and PostgreSQL checks are recorded in the backend report. [Thread safety analysis](docs/thread-safety.md)

```mermaid
sequenceDiagram
    participant U as Unity
    participant H as REST and WebSocket handler
    participant D as Postgres
    participant W as Clock and WorldDirector
    participant S as Virtual session sender
    participant T as Telemetry writer
    U->>H: Register or login
    H->>D: Create or find player
    H-->>U: JWT
    U->>H: Open socket with JWT
    U->>H: Send bounded gameplay event
    H->>W: Enqueue session input
    W->>S: Tick and enqueue adaptive state
    S-->>U: Storm, pressure and radio envelopes
    W->>T: Queue telemetry
    T->>D: Batch write
    U->>H: Authenticated save version
    H->>D: Owner-scoped optimistic write
    H-->>U: New version or conflict
```

Unity’s `NetworkBootstrap`/AuthClient establish credentials, NetworkClient reconnects with backoff, MainThreadDispatcher delivers changes, and ServerDirectorApplier applies bounded Act 3 weather variation and reverts on disconnect or stale state. NetworkRuntimeState and the default [NetworkConfig](Assets/_Project/Resources/NetworkConfig.asset) support localhost and offline fallback. SaveSystem continues local slots without auth. TelemetryReporter, ServerEventBridge and RunTracker use existing event sources. Running without a session or losing one preserves local playable authority. The authenticated cloud-only restore and protocol-level save contention passed. See the current backend report for the Unity conflict-choice and full campaign coverage.

**Evidence for evaluation.** The current Java suite verified real socket isolation, optimistic version races, logout, input validation and worker overlap. A synchronized probe opened 10 independent WebSockets and committed 10 slot writes, 10 runs and 10 owned telemetry rows. The previous 500-bot result is historical. Slow-sender saturation and sustained latency remain open. [Current backend evidence](docs/reference-previews/backend-production/) · [Historical load report](docs/load-test.md)

## Desktop release requirements

Windows x86-64 ships as TheLightHouse.exe with its complete player directory. The DirectX 11 package built successfully and Windows runtime testing remains open. macOS ships as TheLightHouse.app using Metal. The Apple Silicon player built and launched outside the Editor on an M3, and the Universal package includes arm64 and x86_64. Both platforms require native input, New Game, Continue, audio, saves and full-campaign verification. DX12 qualification is separate. The 1280 × 720 M3 Editor sample recorded 37.20 ms P95 in Act 3 and 20.97 ms in Act 5. Record sustained 60 FPS at 16.67 ms on the target M3 at 1280 × 720 using optimized Low and Medium, and on documented representative Windows hardware. [Desktop release and profiling requirements](LIGHTHOUSE_CROSS_PLATFORM_60FPS_REQUIREMENTS.md) · [Roadmap](docs/roadmap.md#desktop-release-acceptance)

## Art workflow and performance

Realistic maritime psychological horror. Use salt-worn timber, rusted industrial machinery, tarnished antique brass, wet fabric and salt deposits. Maintain cold blue-gray storm and coastline light against the amber lens, lantern and inhabited interior. Use restrained supernatural details such as darkened wet clothing, distant figures and faint blue emission, with environmental cues doing most of the storytelling. [Visual design](docs/visual-design-guide.md) · [Graphics style](docs/graphics-style.md) · [Asset sources and licenses](docs/assets-policy.md)

The workflow is reference → Tripo source model → texture creation/recovery → FBX export → Blender scale, UV, rig, mechanical pivots and animation → separate Unity runtime imports and reusable prefabs → bind to existing gameplay → staged validation → authored-scene and player validation. Preserve raw FBXs and textures, log derivation, keep editable Blender assets/automation under `tools/`, and put runtime FBXs under `Assets/_Project/Art/`. Prefer local Blender and Codex for new mechanical animation and correction. Existing Mixamo animations can be reused on compatible humanoid rigs using the existing Avatar/retarget path. Obtain approval before paid generation. Current character sources primarily supply color; add separate PBR channels through deliberate authoring only when they materially improve the art, and retain the source pixels. Review how wetness and smoothness already work before adding maps.

### Actual graphics settings and target

| Profile / asset | Render scale | Main shadow map / distance / cascades | Additional lights per object | Soft shadows |
| --- | ---: | --- | ---: | --- |
| Mac `Assets/_Project/Settings/URP_Mac.asset` | 1.0 | 2048 / 40 m / 1 | 8 | on |
| Low `Assets/_Project/Settings/URP_Low.asset` | 0.75 | 2048 / 30 m / 1 | 4 | on |
| PC `Assets/Settings/PC_RPAsset.asset` | 1.0 | 2048 / 50 m / 4 | 4 | on |
| Mobile `Assets/Settings/Mobile_RPAsset.asset` | 0.8 | 1024 / 50 m / 1 | 4 | off |

All four use MSAA 1 (disabled). `ProjectSettings/QualitySettings.asset` currently selects index 2/Mac, and the serialized Standalone platform default is index 1/PC. Verify the active preset in the actual player. Post-processing uses camera effects such as SMAA and authored volumes; profile shadow, particles, reflections, wet surfaces, fog and post-processing as separate costs. Prefer short shadow distances on Mac, small numbers of practical realtime lights and local volumes, and lean instanced/shared materials where compatible. The light budget is roughly sun/moon, beacon and one or two practicals. Per-object limits are profile caps and do not prove scene light counts.

The target is sustained 30–60 FPS on the passively cooled M3/8 GB machine. The budget calls for ≤1K runtime textures, smaller props ≤512, skyboxes/HDRIs ≤2K, one approximately 1K lightmap atlas per act, and no 4K shipping runtime textures. Crane boss and Daniel currently import at 2K and deserve explicit performance review. Keep DXT1/mips on color-only textures where suitable and share materials. Long audio should stream; short effects should use compressed-in-memory where appropriate. Actor LOD and culling are described in the character section. Preserve offscreen update disabling and suitable bounds, test animation memory, and measure skinning versus environmental GPU cost. ActFlowController actually calls async Single scene load. Some older docs describe an additive transition. Confirm real peak memory during entry/unload and subsequent checkpoints. There is no current measured campaign memory ceiling. [Performance budget](docs/performance-budget.md) · [Profiling setup](docs/performance-profiling-report.md)

### Measured performance

The Shallows 14-actor staged Act 5 editor run used Unity 6000.6.6f1, M3/8 GB, Metal, PC profile and 1280×720. After 45 warm-up frames, 240 timed intervals averaged 51.16 ms, median 49.80 ms, p95 73.28 ms and effective 19.5 FPS. Four LOD0 and ten LOD1 Drowned contributed 41,742 triangles. Unity reported 399.0 MiB allocated in the fixture. The reported Editor process working set was 175.5 MiB. The scripted camera deliberately kept the figures in frame and animating to stress the path. Actual standalone frame pacing, memory pressure, thermals and the figures’ isolated rendering cost remain open. The [older performance report](docs/performance-report.md) includes broader 60 FPS figures that do not describe this workload. Capture standalone Act 3 and Act 5 under real input, compare Mac/Low with logged render scale and lights, and include a sustained run. [Shallows profiling evidence](LIGHTHOUSE_SHALLOWS_INTEGRATION_REPORT.md)

## Validation and open issues

| Check | Evidence and limits |
| --- | --- |
| Compile and scene regeneration | Unity compiled with zero errors. The full builder regenerated Main Menu and Acts 1–5 in isolated QA, where props, puzzles, scene transitions, local saves and routes passed. [Campaign polish V2](LIGHTHOUSE_CAMPAIGN_POLISH_REPORT_V2.md) |
| Canonical beats and objectives | 34/34 canonical beats, 29 objectives and six scripted transitions including death/Retry and the ending. CampaignPlaythroughVerifier uses synthetic event inputs where appropriate. [Campaign report](docs/campaign-playthrough-report.md) |
| Movement and AI | 51/51 checks and real Act 2 Play Mode regression for grounding, spawn, investigation, stagger and fresh post-knock hiding. [Movement and AI report](docs/movement-and-enemy-behaviour-report.md) |
| Interior and Act 3 upper landing | Regenerated routes passed 25/25. The Act 2 standing capsule now clears the ramp with the axe still in place. Act 3 had a complete baked route and a live Crane chase and catch at the crank. A continuous player-run chase through every stair and landing remains open. [Campaign polish V2](LIGHTHOUSE_CAMPAIGN_POLISH_REPORT_V2.md) |
| Saves and checkpoints | Save hardening passed for local restore and older/corrupt saves. Act 2 Continue retained the axe and kept its world pickup gone. Act 3 Retry restored control after a live Crane catch. Act 4 Continue restored the recorder and photo checkpoints with their safe positions, access, and appropriate Crane behavior. [Campaign polish V2](LIGHTHOUSE_CAMPAIGN_POLISH_REPORT_V2.md) |
| Characters and animation | Five integration reports cover pose sampling, Avatar/import, role/act bindings and staged test limitations. Boatman’s cuff, bench and floor issues were corrected and verified. Crane extreme coat poses and boots remain open. Boss transformation was staged and production activation is off. Shallows and Daniel bindings have staged coverage. |
| Equipment and materials | The six production prop exports remain in use. Act 1 has working fuse service and a procedural jerrycan pour, Act 2 has a functional reserve lock, and Acts 3/5 have an emergency rhythm input with assisted hold. Close-up hand and machine fit remain open. [Mini-game completion report](LIGHTHOUSE_MINIGAME_COMPLETION_REPORT.md) |
| Backend/networking | Ten tests passed on H2 and PostgreSQL. Unity cloud storage, restoration and reconnect passed in Play Mode. Production TLS deployment and sustained load certification remain open. |
| Performance | The fresh Act 5 Mac-preset Editor stress sample measured a 37.97 ms p95 with fourteen figures in frame. URP reduced punctual shadow resolution in the live atlas. Sustained Act 3/5 and standalone FPS remain unverified. [Campaign polish V2](LIGHTHOUSE_CAMPAIGN_POLISH_REPORT_V2.md) |
| Full continuum / standalone | One New Game save progressed through all five acts and reached visible credits in Unity Play Mode. The test used Retry after a live Crane catch and Continue across editor relaunches while applying fixes. Every act loaded through its ordinary story transition. A standalone macOS build and target performance sample remain open. [Campaign polish V2](LIGHTHOUSE_CAMPAIGN_POLISH_REPORT_V2.md) |
| Environmental edges | Coastal water and edge probes, approach elevation, prompts, camera comfort and some hiding/rail/door combinations remain open. [Open world issues](docs/final-qa/repair/open-issues.md) |

Character reports include screenshots and evidence provenance. Some raw logs live in local disposable QA projects and may not be available on another host. Document new runs with revision, dirty state, scene, Unity preset, test method and raw output location. Treat fixture, player-driven and standalone coverage as separate evidence.

### December 2, 2026 campaign Play Mode run

Unity 6000.6.6f1 ran the production scenes from the dirty working tree at `6529ca5b69628b2c9b92293b8f54827767d366f1` in an isolated save profile. The headless Play Mode driver used the real New Game, Continue and Retry buttons and standard Input System events for movement, camera and interactions. The same New Game save continued across editor relaunches while fixes were applied. Acts advanced through their normal story gates and authored timers with live enemies. The network client used offline fallback.

| Segment | Observed result |
| --- | --- |
| Act 1 | New Game began at the ferry. Daniel walked from the dock, checked the meal and radio, climbed the tower, repaired the fuse panel, opened the paired shed doors from shore, collected and poured the starter can, and lit the beacon. `A1-B06` committed at 153.3 seconds and the game loaded Act 2. |
| Act 2 | The 70-second low-fuel trigger fired during play. Daniel walked the cellar ramp and acquired, equipped and holstered the axe. Main Menu Continue retained the item and kept the world pickup despawned. An incorrect reserve code was rejected, and `1746` unlocked the reserve can. Daniel investigated the footprints, drew Crane with footsteps, saw a Drowned figure and used a locker through the knocking and hiding gates. `A2-B07` committed at 358.3 seconds and the game loaded Act 3. |
| Act 3 | Live Crane catches displayed Retry and the button restored the generator-failure checkpoint. The original New Game save resumed via Continue, then verified the first crank, stair warning, darkness advance and beacon pulse. Rhythm strokes, the lantern cabinet and lamp-base screen sustained 90 healthy seconds with Crane active. `A3-B09` committed at 118.7 seconds after the second editor relaunch and the game loaded Act 4. |
| Act 4 clue placement | The original *Marguerite* page was still at its greybox location with no reachable interaction stance in the rebuilt tower. Act 4 now migrates the two legacy clue placements to the keeper-room bench and storeroom floor in Play Mode. The existing page and beat IDs are used. |
| Act 4 investigation opening | Repeated live catches stopped the initial tower descent before the first clue. The Act 3 lull now carries to the first page. Crane resumes his patrol when `A4-B01` commits and on Continue from a later investigation checkpoint. |
| Act 4 recorder | The switch bank was mounted toward the wall. The recorder now rotates and remounts that bank toward the entrance. A walking retest read both clues, tuned the radio, opened the cellar door and rack, ran STOP, PLAY and POWER, and read the ledger through `A4-B04`. |
| Act 4 recorder checkpoint | Main Menu Continue originally restored the open rack and stopped tape but placed Daniel in the lantern room. Continue now resumes from a safe standing spot in the secret room. The retest loaded an older `A4-B03` save, placed Daniel at `(-8.00, -4.31, 9.35)` and verified the rack and tape state. |
| Act 4 key and photograph | The key and the selection page moved out from under the boat cradle into the entrance aisle. Daniel collected the key and read the nearby page, released the key turn early, then held the turn to unlock the door. The photograph committed `A4-B05` at 62.8 seconds after resuming the recorder checkpoint. The normal pause-menu exit and Main Menu Continue restored diary access. |
| Act 4 diary | The diary had moved into the lantern gallery with an obsolete desk. The diary now sits beside the photograph in Crane’s quarters. Continue from the photograph checkpoint restored Daniel to `(0.00, 6.62, 0.00)` in the quarters, unlocked the diary and retained Crane’s protection. Reading the diary committed `A4-B06` and loaded Act 5. |
| Act 5 | The original route reproduced a Drowned catch before Daniel could climb back from the courtyard. A 55-second window now covers the approach and ends with the first effective stroke. In the New Game save, `A5-B01` committed at 45.2 seconds of the final session, the hold completed at 162.0, and dawn arrived at 214.5. Daniel took the dock-side path into the farewell, boarded the ferry, verified Daniel Hale and Elias Ward in the final ledger, and closed it. `A5-B06` fired at 277.2 seconds, the credits reached full opacity, and the save recorded the ending checkpoint. An independent Act 5 walking retest also reached credits. |

The combined New Game trace observed 32 of 34 canonical beats, including every required gate. The conditional Act 3 generator-restart and courtyard-fill beats (`A3-B05` and `A3-B08`) remain covered by the earlier scripted regression. The axe fix uses the existing physical checkpoint writer after `ItemCollected`, and each fuel can retains its individual pickup ID.

Raw local logs are `/tmp/lh-continuous-full-03.log` for Acts 1–2, `/tmp/lh-continuous-full-03-resume-02.log` for the live storm clear, `/tmp/lh-continuous-full-03-resume-15.log` and `/tmp/lh-continuous-full-03-resume-19.log` for the investigation, and `/tmp/lh-continuous-full-03-resume-21.log` for the diary through credits. The Act 5 failure reproduction and independent retest are `/tmp/lh-continuous-act5-route-01.log` and `/tmp/lh-continuous-act5-route-04.log`.

## Directory map and development commands

```text
Assets/
  _Project/
    Animations/                     shared animation data
    Art/
      Characters/
        Boatman/                    Models, Textures, Animations, Props
        ThomasCrane_Stalker/        Models, Textures, Animations
        ThomasCrane_Boss/           Models, Textures, Animations
        Drowned_Shallows/           Models, Textures, Animations
        DanielHale_FPV/             production Models, Textures, Animations
        [ DanielHale_FPV]/          legacy source folder with a leading space
        Props/Combined/Models/      actual combined collection source
      Props/                        shared prop art
      Textures/Props/               ledger/photo and prop textures
    Audio/                         music, ambience, voice, SFX
    Editor/                        project Editor resources
    LogbookPages/                  authored pages
    Materials/                     shared materials
    Prefabs/Characters/            gameplay roots and reusable visuals
    Resources/                     inputs and runtime network config
    Scenes/                        MainMenu.unity plus Act1.unity–Act5.unity
    Scripts/
      AI/ Audio/ Core/ Drowned/ Environment/ Interaction/ Lamp/ Network/
      Noise/ Player/ Settings/ Story/ UI/ Voice/
      Editor/                      builders and validation harnesses
    Settings/                      Mac/Low URP and project ScriptableObjects
    Shaders/
    Story/
    StoryBeats/                    34 named canonical beat assets
  Settings/                        PC/Mobile URP assets
Packages/                          Unity dependency manifests
ProjectSettings/                   Unity version, build order, quality, graphics
Builds/macOS/                      local ignored player output
tools/                             editable Blender files and Python automation
  lighthouse-props/                packed blend, split FBXs, shared atlas, rebuild script
server/
  pom.xml
  src/main/java/com/thelighthouse/server/
  src/main/resources/db/migration/
  src/test/java/com/thelighthouse/server/
bot-client/                        WebSocket load CLI
scripts/                           load-test orchestration
docs/                              design, architecture, tests, UML and reports
docker-compose.yml                 local PostgreSQL
AGENTS.md and LIGHTHOUSE_*_REPORT.md
```

New C# goes in `Assets/_Project/Scripts/<System>/` under `TheLightHouse`. Builders and editor-only tests go in `Scripts/Editor/`. Preserve raw source and distinct runtime Model/Material/Texture/Animation files and .meta GUIDs. A derivative directory under `Assets/_Project/Art/Props/` is a placement proposal for separated props. Keep durable behavior contracts and verification evidence in `docs/`.

### Unity

Open the repository through Unity Hub using [ProjectVersion](ProjectSettings/ProjectVersion.txt) and let the import complete. Open the main menu scene or use **TheLightHouse → Play Game (MainMenu)**. Use **TheLightHouse → QA & Validation → Run Full Automated QA Playtest** for scripted tests, **TheLightHouse → QA → Check Interior Routes** for layout and **TheLightHouse → QA → Phase 1 Act 2 Play Mode Regression** for live Act 2. **The LightHouse → Verification → Run Movement and AI Behaviour Tests** is the movement menu. `CampaignPlaythroughVerifier.RunCampaignPlaythrough`, `MovementAndAIBehaviourTest.RunAllTests` and `SaveSystemHardeningTest.RunAllTests` return detailed result objects. An isolated runner can inspect those reports and translate failures to process exit status.

**TheLightHouse → Rebuild Campaign Scenes** rewrites campaign scene assets and NavMeshes. **TheLightHouse → Build & Run Standalone (macOS)** creates the separate macOS app including the menu and five acts. Run those only on assigned scope, initially in a disposable copy containing the current assets and .meta files. Commands below target the actual methods. Omit `-quit` for the asynchronous Act 2 Play Mode regression, which exits when it reports assertions.

```sh
unity_exec="/Applications/Unity/Hub/Editor/6000.6.6f1/Unity.app/Contents/MacOS/Unity"
qa_project="/absolute/path/to/isolated/project"

"$unity_exec" -batchmode -nographics -projectPath "$qa_project" \
  -executeMethod TheLightHouse.Editor.PhaseOneActTwoRegression.Run \
  -logFile /tmp/lighthouse-act2-regression.log

"$unity_exec" -batchmode -nographics -quit -projectPath "$qa_project" \
  -executeMethod TheLightHouse.Editor.BuildFullGameScenes.Build \
  -logFile /tmp/lighthouse-rebuild.log

"$unity_exec" -batchmode -quit -projectPath "$qa_project" \
  -executeMethod TheLightHouse.Editor.BuildFullGameScenes.BuildStandalonePlayer \
  -logFile /tmp/lighthouse-build.log
```

### Blender and production import

Open the editable blend for the family and preserve the source FBX. Build scripts write runtime outputs, so use an authorized copy/destination. Check FBX scale, axes, UVs, texture and .meta identity. Verify Avatar/clip links for skinned imports and disable root motion as specified by the animation binding. Check mechanical pivots, sockets and collisions for props. Attach the visual to the existing owning prefab/root, sample representative poses and handles, and validate the relevant authored scenes.

```sh
blender_exec="/Applications/Blender.app/Contents/MacOS/Blender"
"$blender_exec" --background --factory-startup --python-exit-code 1 --python tools/boatman/check_fit.py
# Authorized derivative rebuild, from the repository root.
"$blender_exec" --background --factory-startup --python-exit-code 1 --python tools/boatman/build.py
# Rebuild the six authoring props and verify Blender FBX round trips.
"$blender_exec" --background --factory-startup --python-exit-code 1 --python tools/lighthouse-props/build.py
# Also supported with tools/crane-boss/build.py, tools/shallows/build.py
# and tools/daniel-fpv/build.py.
```

### Server, database and networking

Requires Java 21, Maven 3.9+ and PostgreSQL 16. Set and export the database password and signing key before starting Compose and Maven. The runbook includes a native PostgreSQL path. [Backend demo runbook](docs/backend/ACADEMIC_DEMO_RUNBOOK.md)

```sh
docker compose up -d --wait postgres
(cd server && mvn test)
(cd server && mvn spring-boot:run)
```

```sh
curl -fsS http://localhost:8080/actuator/health
mvn -f bot-client/pom.xml package
java -cp bot-client/target/lighthouse-bot-client-0.1.0.jar com.thelighthouse.bot.BotClient \
  --url http://localhost:8080 --bots 10 --duration 30 --ramp-up 5
```

For the repository benchmark, free port 8080 first. The script starts its own backend and writes results under `docs/load-test/`.

```sh
DURATION_SECONDS=10 RAMP_SECONDS=2 scripts/load-test.sh
```

Use the Unity player for final auth, save and reconnect proof. Inspect persisted rows as well as acknowledgments. Record redacted logs. [README](README.md) · [Load evidence](docs/load-test.md)

### Git

```sh
git status --short
git status --porcelain=v1
git branch --show-current
git rev-parse HEAD
git diff --stat
git diff --cached --stat
```

Check relevant paths and metadata before edits. Preserve untracked sources when making a QA copy.

## Agent operating rules

- [ ] Read [AGENTS.md](AGENTS.md), this handoff and the relevant source contracts. Inspect Git status, existing edits and the real implementation before editing.
- [ ] Keep a playable build and fix a broken baseline before features. Deliver vertical slices, greybox first and cut scope when a weekly slice is at risk.
- [ ] Preserve all 34 canonical IDs, gates and saved games. Update the authoritative contract before a behavior change. Use existing owner systems, typed GameEvents, the Input System and serialized tunables.
- [ ] Preserve builder ownership and current character/gameplay roots. Edit scenes only when scene work is assigned. Validate regeneration first in an isolated project.
- [ ] Keep Spring Boot, multithreading, networking and offline fallback. Preserve original FBX files and reuse Blender automation for reliable derivatives.
- [ ] Avoid unnecessary packages, paid generation, standalone builds and destructive cleanup. Preserve dirty work. Do not automatically push, merge or discard changes.
- [ ] Document failed, blocked and unverified work and record proof for completed changes. Validate the actual entry point and regression scope.

## Prioritized roadmap

Phase B includes the production prop meshes, moving parts, shared textures, prefabs and scene bindings. The dedicated mini-game pass adds the gameplay sequences in Phase E. Remaining character tasks that depend on grips, continuous play or performance carry into phases D and J. Academic network verification can proceed alongside a working offline baseline.

| Phase and status | Dependencies | Next tasks and acceptance | Risks and paths |
| --- | --- | --- | --- |
| A — Character integration. Mostly implemented, staged checks. | Five reports and regenerated QA baseline. | Audit prefabs, solve verified coat/boot extremes, check both Crane forms on the same actor, Drowned gating, Daniel grips and Boatman in Acts 1/5. Accept regenerated bindings and playable pursuit, Retry and farewell. | Retargeting, coat weights and stair chase. `tools/`, `Prefabs/Characters/`, `Scripts/{AI,Drowned,Player,Story,Editor}/`. |
| B — Six props. Production assemblies and Unity bindings delivered. | Existing gameplay owners and stable scene-builder roots. | Continue live contact/clearance polish and the remaining checks in the prop report. Keep prop pose motion presentation-only and retain the source assets. | Arm reach, mounted fit, readable controls and performance. `tools/lighthouse-props/`, `Assets/_Project/Art/Props/`, `Assets/_Project/Prefabs/Props/`. |
| C — Missing asset parts. Partial. | B results and approved list. | Create necessary switches/fuses/lock/key parts and refine recorder/lever only where audit identifies gaps. Accept closed back faces and functional pivots. | Duplicate assets and speculative scope. `Art/Props/`, `Art/Textures/Props/`, `tools/`. |
| D — First-person animation. Partial. | B/C parts and anchors. | Align pour, switch, key, tuning and crank with real equipment. Accept hands following targets through use/release/Retry and no camera clipping. | F conflict, fused fingers, pose/authority coupling. `DanielHale_FPV/`, `Player/DanielViewmodel.cs` and interaction owners. |
| E — Physical mini-games. 12 of 12 verified in Play Mode. | B–D and approved contracts. | Exercise the finished controls during uninterrupted player travel. Live cancellation, Retry and Drowned pressure have staged Play Mode coverage. | Dusk balance and crank stamina during continuous survival. [Final verification report](LIGHTHOUSE_MINIGAME_FINAL_VERIFICATION_REPORT.md) |
| F — Five missions. New Game to credits passed in Play Mode. | E and production content. | Carry the verified route into the target standalone build. | Conditional Act 3 variants and target-device presentation. `Scripts/Editor/BuildAct*Scene.cs`, `StoryBeats/`, `Core/{ActFlowController,SaveSystem}.cs`. |
| G — Environment and horror. Story-driven weather and lighting verified in Play Mode. | Production atmosphere settings and existing campaign gates. | Refine visible coastal edges and profile sustained storm rendering. | Static shoreline geometry and thermal overhead. [Environment report](LIGHTHOUSE_DYNAMIC_ENVIRONMENT_POLISH_REPORT.md) |
| H — Backend proof. Integrated and verified in Unity Play Mode and PostgreSQL. | Java 21, PostgreSQL 16 and the Unity backend QA fixture. | Keep the real account, checkpoint, live storm, reconnect, and two-worker evidence together. Verify release TLS, slow-client behavior and interruptions during continuous player travel before public deployment. | See the scope and open checks in the [backend report](LIGHTHOUSE_BACKEND_NETWORKING_MULTITHREADING_REPORT.md). |
| I — Bugs and performance. Partial. | F/G real workload and M3 access. | Profile Mac/Low, skin/animation, fog/light, texture and memory. Accept sustained 60 FPS (16.67 ms) with measured frame pacing, memory and thermal behavior. | Passive cooling and standalone quality default. `Settings/`, `ProjectSettings/QualitySettings.asset`, `docs/performance-budget.md`. |
| J — Full play verified in Play Mode. Standalone open. | F–I and target build. | Run the verified route in Windows and macOS standalone builds, exercise offline and authenticated saves, and capture target-device performance on both platforms. | Standalone input, frame pacing and networking. `Builds/macOS/`, `docs/final-qa/`, `BuildFullGameScenes.cs`. |
| K — Report and video. Open. | H/J proof from same revision. | Produce academic report and video showing the five-act loop, actual backend integration, concurrent clients and fallback. | Stale evidence and private values on screen. `docs/{demo-script,requirements-traceability}.md`. |

## Next implementation task

**Close desktop performance and release acceptance.** Carry the verified five-act route to native Windows DX11. On the reference M3, measure a 20-minute foreground route when the developer can leave the game visible and review the main-thread stalls logged in the passing native campaign. Keep native online and offline comparisons and the designated human review in the release checklist. [Desktop requirements](LIGHTHOUSE_CROSS_PLATFORM_60FPS_REQUIREMENTS.md) · [Phase 8B benchmark evidence](docs/reference-previews/phase8b-final-performance/README.md) · [Manual checklist](docs/qa/MANUAL_PLAYTEST_CHECKLIST.md)

## Navigation chart verification

The eight-sheet chart is integrated into the campaign HUD. The integration report records the isolated Mac QA configuration, rendered evidence, tested routes and outstanding acceptance. The existing desktop release gates still apply. [Mini-map integration](LIGHTHOUSE_MINIMAP_INTEGRATION_REPORT.md)

The map-enabled New Game and its saved continuation reached A5-B06, the credits and Main Menu. The QA driver needed one relaunch at Crane’s room in Act 4. The original gameplay saves were isolated from these runs.

## Keeper goods and living spaces

The five production acts now share the served meal, keeper’s bed and personal supplies, stove cookware, storage and maintenance dressing, shed crate and dock line. A1-B04 keeps its existing inspection authority. The full scene builder reapplies the dressing after the geometry pass. The editable Blender collection and the 36-model asset manifest record which alternatives were held back to protect evidence and functional pickups. [Integration and verification](LIGHTHOUSE_LIVING_ENVIRONMENT_PROPS_INTEGRATION_REPORT.md) · [Asset manifest](docs/art/LIVING_ENVIRONMENT_ASSET_MANIFEST.md)

The isolated M3 run completed New Game through A5-B03, then used that earned checkpoint through the normal Continue menu to reach the credits and Main Menu. The two sessions recorded zero deaths and zero Retry actions. The full rebuild passed all nine release groups and the staged interaction run passed 13 scenarios. The optional connected pursuit retry caught Daniel on the approach to the lower route. The matched Metal camera probe measured 59.51–59.67 mean FPS after dressing. [Campaign and comparison evidence](LIGHTHOUSE_LIVING_ENVIRONMENT_PROPS_INTEGRATION_REPORT.md#fresh-normal-input-campaign-and-remaining-checks)

## Interactive device panels and academic showcase

The Main Menu opens eight playable device demonstrations from production assets. The campaign uses the same panels over its existing devices and retains the authored puzzle, save and story owners. Showcase replay disposes the demonstration scene and local resources. All eight devices passed Unity input tests. The fixtures verified that the local campaign save and story and checkpoint event counts stayed unchanged during demonstrations. [Implementation and results](LIGHTHOUSE_INTERACTIVE_MINIGAMES_SHOWCASE_REPORT.md) · [Academic runbook](docs/demo/MINIGAME_ACADEMIC_DEMO_RUNBOOK.md)

The fresh native campaign then finished in 812.7 seconds with zero deaths and retries. The full rebuild and existing physical interaction regression passed. The native M3 samples are recorded with their workload and remaining frame-pacing limits. [Campaign and performance](LIGHTHOUSE_INTERACTIVE_MINIGAMES_SHOWCASE_REPORT.md#fresh-campaign)

## Standalone mini-games

Seven dedicated boards now run through the existing device owners and Main Menu Showcase. Campaign rewards use the original fuse, fuel, generator, crank, radio, reserve lock and tape authorities. The original target story beats and checkpoint model remain the campaign contract. See the [standalone integration report](LIGHTHOUSE_STANDALONE_MINIGAMES_INTEGRATION_REPORT.md) and [faculty runbook](docs/demo/MINIGAME_ACADEMIC_DEMO_RUNBOOK.md).
