# The LightHouse campaign gameplay and horror polish V2

2026-12-02 · Unity 6000.6.6f1 · Working tree on `production/phase-1b-finalization`

## Starting status

| Classification | Starting evidence |
| --- | --- |
| Implemented and verified | Five authored acts. The mini-game report had reached 11 of 12, with staged physical interaction, Act 4 through the Act 5 ending, checkpoint restore, and live enemy interruption. Earlier scripted checks recorded 34 beats, 29 objectives and 51 movement and AI checks. |
| Implemented but unverified | Uninterrupted player-controlled travel from the ferry through the credits, every Continue checkpoint in a single run, and the standalone frame rate on the target Mac. |
| Partially implemented | First-person contact polish of the can, crank, key, small controls and evidence. The generator uses the authored in-scene machine and existing sound cues. |
| Missing or blocked | No separately identified production diesel generator asset was found in the repository. Production activation of Crane’s supernatural form awaits approval of its story placement. |
| Reproducible blockers | The Act 2 cellar capsule stopped at the foot of the ramp. The Act 3 generator checkpoint failed to re-arm the accumulation owner. The Act 4 photo checkpoint restored the journal state while leaving a separate pickup gate sealed. |

The working tree already contained scene, character, art and code edits. Sources are the [handoff](LIGHTHOUSE_MASTER_HANDOFF.md), [story contract](docs/story-beats.md), [game overview](docs/game-overview.md) and [mini-game acceptance report](LIGHTHOUSE_MINIGAME_FINAL_VERIFICATION_REPORT.md). The requested `LIGHTHOUSE_MINIGAME_INTEGRATION_REPORT.md` filename is absent. The prop, completion and final verification reports record its coverage.

## Act results

| Act | This phase | Evidence and limits |
| --- | --- | --- |
| 1 · Arrival and first light | Clarified the radio prompt after arrival. Removed obsolete cellar directions from a copy of Marta’s recording so the lamp gives the correct fuel objective. The existing warm doorway lights and dock sightline guide the approach. | One Play Mode run used normal collision and movement from the ferry handoff to the tower approach with fixture steering. A separate run used actual door, meal, radio, fuel, fuse and pour inputs to complete first light and enter Act 2 from staged positions. |
| 2 · The stalker | Removed the optional axe pickup’s movement collision while keeping its ray target and optional equipment behavior. | The capsule cleared the cellar ramp, and E still collected the axe. Act 2 Play Mode covered footprints, Crane's spawn and investigation, stagger, and the fresh post-knock hide. A live enemy approached during a partial pour, and Daniel released the can and stepped away. |
| 3 · The storm | Restored healthy-light accumulation on Retry. Failed restart feedback directs Daniel back to the emergency crank. | Crane heard the held crank, navigated and caught Daniel. Retry restored control and healthy accumulation. A separate test used actual E input to clear the full 90-second gate and enter Act 4, with Crane disabled to isolate timing. |
| 4 · The truth | Unified diary access with the journal’s restored family-photo state. The private-room key contact follows the visible bow. | Actual radio, journal, tape, ledger, key and photo inputs led to the authorized reveal. Reload restored the protective Crane state and the exact authored diary text, then ordinary progression loaded Act 5. |
| 5 · The last light | Preserved both crank modes, the fourteen Drowned, the 75-second survival gate and the canonical ending. | Fourteen advances occurred in the separate weak-beacon pressure check. The Act 4-to-credits run used the existing protective intervention and reached Dawn, shoreline farewell, morning ferry, crossed-out ledger and credits through gameplay actions from staged positions. |

## Navigation, animation and horror presentation

The route diagnostic found the optional axe’s solid collider in the Act 2 ramp capsule at `(-8.00, -4.02, 1.27)`. The authored pickup prefab and its editor builder now use a trigger, and the player ray still resolves an active pickup. This change needs no terrain or navigation rebake in the working scene. The full builder uses the same prefab. The stage route suite passed 25 of 25, including complete NavMesh paths to the lantern room.

The left hand now curls further for small mechanism contacts and reaches the moving key bow. For the jerrycan it reaches for the cap while the right hand holds the can and then returns to the support grip as the pour begins. Fuel timing, inventory, camera controls and the existing overlay remain authoritative. Visual evidence and remaining contact problems are listed below.

The normal Crane, Boatman, Shallows and Daniel still use the existing production roots and runtime animation. Crane’s supernatural rig remains a presentation swap on the same agent. The production reveal setting remains off. The existing development preview covers mist, eye emission and the swap with the same agent. The recommended trigger remains A3-B04 after the first authorized Drowned advance in darkness. Approval is required before enabling it. [Supernatural form report and preview](LIGHTHOUSE_THOMAS_CRANE_BOSS_INTEGRATION_REPORT.md)

| Production character | Current evidence and remaining review |
| --- | --- |
| Thomas Crane | The normal actor navigated under live machinery noise and caught Daniel in Act 3. The photo reload restored his protective behavior and the finale reached his farewell. Extreme coat and boot poses still need a visual pass. [Normal Crane integration](LIGHTHOUSE_THOMAS_CRANE_INTEGRATION_REPORT.md) |
| Boatman | The current opening verified the production driver and normal movement handoff. The ending fixture used the morning ferry. The previously corrected cuff, bench and boots remain in the existing production rig. [Boatman integration](LIGHTHOUSE_BOATMAN_INTEGRATION_REPORT.md) |
| Shallows | Fourteen advanced in the weak-light fixture. Separate movement checks verified that direct observation freezes them and that the light pulse retreats unobserved figures. [Shallows integration](LIGHTHOUSE_SHALLOWS_INTEGRATION_REPORT.md) |
| Daniel Hale | Production hands were visible while walking. Actual E and F verified empty-hand startup, the torch grip, equipment stowing and optional axe handling. The left-hand cap reach and visible key bow have fixture coverage. Full wrist, finger and sleeve fit needs dedicated close-up verification. [Daniel integration](LIGHTHOUSE_DANIEL_HALE_FPV_INTEGRATION_REPORT.md) |

## Checkpoint behavior

The generator-failure checkpoint restores the failed generator, beacon charge and active storm objective. Healthy time starts at zero on Retry. Darkness is restored only if its flag is committed. The photo checkpoint keeps the key and protective state and restores diary access from the existing journal flag. Both fixes use the current checkpoint schema and existing committed story flags.

## Canonical results

The isolated scripted regression reported all 34 beats, 29 objectives and six transitions passed. The table records scripted results. The Act 1 and Act 4/5 input runs used real gameplay gates. The scripted coverage includes optional Act 3 beats and the ending.

| Beat | Authored milestone | Scripted result |
| --- | --- | --- |
| A1-B01 | Ferry at dusk | Pass |
| A1-B02 | Boatman's warning | Pass |
| A1-B03 | Unlocked tower | Pass |
| A1-B04 | Hot meal | Pass |
| A1-B05 | Marta knows Daniel | Pass |
| A1-B06 | First light | Pass |
| A2-B01 | Fuel runs low | Pass |
| A2-B02 | Shanty below | Pass |
| A2-B03 | Footprints with no return | Pass |
| A2-B04 | Hunted by sound | Pass |
| A2-B05 | Figures in the shallows | Pass |
| A2-B06 | Knocking | Pass |
| A2-B07 | Hide success | Pass |
| A3-B01 | Storm breaks | Pass |
| A3-B02 | Generator dies | Pass |
| A3-B03 | Hand-cranked light | Pass |
| A3-B04 | Darkness advances them | Pass |
| A3-B05 | Restart fails | Pass |
| A3-B06 | Crane on the stairs | Pass |
| A3-B07 | First pulse | Pass |
| A3-B08 | Courtyard filling | Pass |
| A3-B09 | Storm eases | Pass |
| A4-B01 | The *Marguerite* | Pass |
| A4-B02 | Lighthouse as leash | Pass |
| A4-B03 | Marta is a recording | Pass |
| A4-B04 | Daniel was chosen | Pass |
| A4-B05 | Father and son | Pass |
| A4-B06 | Crane's bargain | Pass |
| A5-B01 | Courtyard floods | Pass |
| A5-B02 | Hold the light | Pass |
| A5-B03 | Crane remembers | Pass |
| A5-B04 | First light | Pass |
| A5-B05 | Last line | Pass |
| A5-B06 | The next keeper | Pass |

## Mini-game final acceptance

**12 of 12 criteria verified.** The first-person follow-up passed the close-up contact, sleeve and pickup checks in Unity Play Mode. [Final verification and screenshots](LIGHTHOUSE_MINIGAME_FINAL_VERIFICATION_REPORT.md#hand-fit-and-pickup-follow-up)

| Criterion | Evidence |
| --- | --- |
| Fuse replacement | Physical removal, wrong-slot rejection, installation, switches and reload. Fresh Act 1 used the ordinary pickup and normal first-light transition. |
| Rhythm cranking | Steady, rushed, slow and exhausted taps, assisted hold, cancellation and recovery passed the focused retest after the broad pass exposed an input timing edge. |
| Physical pouring | Rendered can preparation and pour. Canceling during preparation transferred no fuel. Partial transfer and resume passed. |
| Padlock | Incorrect and correct combination, latch and restore passed. |
| Recorder | Existing power, play and stop sequence passed through controls. |
| Key | Actual pickup and held turn passed. The visual target now follows the bow. |
| Evidence | Canonical pages, journal, ledger, photo, diary and Act 5 ending have actual-input fixture coverage. |
| First-person alignment | Verified. Close-up Play Mode covered palm, pinch and button contact, pickup cancellation, the fuel cap and support grip, full dynamo turns in Acts 3 and 5, the key bow, and the authored evidence reach. |
| Live interruption | Live Crane heard the crank, navigated and caught Daniel. Retry restored control. Act 2 release and escape and Act 5 Drowned escalation have live fixture coverage. |
| Save and checkpoint | Fuse, padlock, partial fuel, storm Retry and the Act 4 diary gate are covered by the save and gameplay tests. |
| Canonical beats | All 34 passed the existing scripted verification. |
| Unity Play Mode | Actual input in the staged cases. The full player-controlled campaign still needs a continuous run. |

## Actual campaign verification

| Verification | Result | Local Unity log |
| --- | --- | --- |
| Compile, regenerate and scripted regression | Main Menu and Acts 1–5 rebuilt in an isolated project. 34/34 beats, 29 objectives, six transitions, 51/51 movement and AI checks, 25/25 interior routes, save hardening, production bindings and physical controls passed. | `/tmp/lh-polish-rebuild.log` lines 23259, 23530, 23694, 23837 and 23850 |
| Level and editor review | Level validation passed all five acts. The editor audit reported six of six phases and applied 25 automatic repairs in its isolated project. Those audit mutations stayed in the disposable copy. | `/tmp/lh-polish-levels.log` line 1240 and `/tmp/lh-polish-editor-playtest.log` lines 424–427 |
| Fresh opening and offline fallback | The menu began offline after the connection failed. Daniel started empty-handed. A fresh run verified the corrected voice, the lamp’s fuse and shed objectives, the actual fuel pickup and A1-B06, First Light. The normal transition loaded Act 2. | `/tmp/lh-polish-arrival-final.log` lines 717–863 |
| Walking and stealth | Real W input moved Daniel from the ferry to the tower approach with collision and fixture steering. Separate Act 2 Play Mode covered footprints, pursuit setup, stagger and post-knock hiding. | `/tmp/lh-polish-dock-walk.log` line 536 and `/tmp/lh-polish-act2-stealth.log` line 802 |
| Live threats and checkpoint recovery | A genuine Crane catch opened Retry in Act 3. Act 2 refueling stopped safely under live pursuit. A separate Act 5 check recorded 14 live Drowned advances under weak light. | `/tmp/lh-polish-lived.log` lines 1152, 5326, 5468 and 5519 |
| Focused stabilization | In Play Mode, two restart attempts emitted two noise events, with one explanation and one canonical failed-restart beat. Timing and assisted hold passed. Reload after the photo restored the diary. | `/tmp/lh-polish-stabilization-clean.log` lines 807, 916 and 1277 |
| Timed Act 3 objective | The real generator failure, Drowned darkness gate and crank inputs reached A3-B09 at 90.00 healthy seconds and loaded Act 4. Crane was disabled for this specific timing test. | `/tmp/lh-polish-storm-timer.log` lines 789–932 |
| Menu Continue and mixer | Main Menu Continue restored the Act 4 photo checkpoint and its diary. In the same Play Mode pass, changing the master level applied the expected gain through the existing mixer. | `/tmp/lh-polish-continue.log` lines 746 and 1118 |
| Act 4 to credits | The investigation used actual equipment and evidence interactions, reloaded after the photo, and reached Act 5 through the authorized diary. The finale reached Dawn under real crank input and closed the final ledger to reach the ending and credits. The sustained-light run and the weak-light Drowned test were separate. | `/tmp/lh-polish-lived.log` lines 5925, 6007 and 6072 |
| Controls and audio assets | The controls and settings suite passed. The spatial audio catalog checks passed. Voice validation confirmed the existing Act 1 radio and Act 4 tape still share the same VoiceLine asset after the trim. | `/tmp/lh-polish-controls-verified.log` line 678, `/tmp/lh-polish-audio-final.log` line 1255 and `/tmp/lh-polish-voice.log` line 1940 |

No uninterrupted menu-to-credits run was established. The fresh opening stopped at the Act 2 load because the remaining fixture advances between independently loaded scenes and stages the player beside controls. Continuous player travel through Acts 2 to 4, the full Act 3 gate with Crane active, and Main Menu Continue across every checkpoint remain open. The separately started late-campaign test reached credits. The timed objective requirements remain 90 healthy seconds in Act 3 and 75 in Act 5. The fixtures provide no measured total player campaign duration.

The broad input suite initially recorded one crank timing failure. The isolated stabilization run passed the revised timing, both crank input modes, the fresh restart and diary restore. It also removed a stale reference from the test’s live-noise listener after scene reload. Unity also emitted Editor Search and unassigned-audio-source warnings during some batch runs. The validation table records the individual tests and their outcomes.

## Rendered gameplay evidence and performance

The gameplay camera captured the dock handoff and the end of the walking test at the tower. [Dock handoff](docs/reference-previews/campaign-polish-v2/act1-dock-handoff.jpg) · [Walked tower approach](docs/reference-previews/campaign-polish-v2/act1-walked-tower-approach.jpg)

The cap image shows when the prop appears. The staged camera crops the fingers. The final ledger image shows the visible strike-through on Daniel's name and the next keeper, Elias Ward. [Cap preparation](docs/reference-previews/campaign-polish-v2/act1-cap-staged.jpg) · [Final ledger](docs/reference-previews/campaign-polish-v2/act5-final-ledger.jpg) · [Earlier gameplay screenshots](LIGHTHOUSE_MINIGAME_FINAL_VERIFICATION_REPORT.md#gameplay-screenshots)

The quality probe reported the active `URP_Mac` asset with MSAA 1×, one shadow cascade, a 40 m shadow distance and render scale 1.00. The historical M3 Editor fixture for fourteen Drowned averaged 51.16 ms, had a p95 frame interval of 73.28 ms and reported 19.5 FPS on the PC preset at 1280 × 720. Standalone CPU, GPU, memory and frame pacing remain open, as does the 30 FPS minimum. [Shallows profiling](LIGHTHOUSE_SHALLOWS_INTEGRATION_REPORT.md)

The fresh Act 5 Editor stress sample used an M3 with 8 GB, Metal, `URP_Mac`, 1280 × 720 and 240 measured frames after 45 warm-up frames. A probe camera put all fourteen production figures in frame. It measured 81.48 ms mean frame interval, 37.97 ms p95, 12.3 FPS effective and 489.3 MiB total allocated by Unity. The sample recorded 80.99 ms mean main-thread frame time and 27.15 ms mean GPU time from only seven GPU timing samples. The Editor profiler counters reported 8,548 average draw calls and 916 bytes of average GC allocation per frame. URP also cut punctual shadow map resolution to fit up to 101 maps in the live atlas. The high-variance Editor sample includes the probe and Editor workload. Standalone performance remains unmeasured. The raw local recording is `/tmp/lh-polish-performance.log`, line 867.

## Changes and scope

- `SaveSystem.cs`, `StormEndCondition.cs`, `LogbookJournal.cs` and `LogbookPickup.cs` restore existing checkpoint authority. No serialized checkpoint fields were added.
- `Interactor.cs`, `GameplayPropAssets.cs` and `FireAxePickup.prefab` fix the blocker without replacing the route or the existing scene instances.
- `DanielViewmodel.cs`, `LanternInteract.cs` and `LockedRoomDoor.cs` update first-person contact. `CrankStation.cs` stabilizes the tap and hold timing edge.
- `Radio.cs` and `Generator.cs` clarify the authored objective path. `MiniGameValidation.cs` supplies the new input and restore checks. `SettingsControlsVerificationTest.cs` verifies audio via the existing mixer. `docs/events.md` and `docs/story-beats.md` record the contracts.
- `Audio/Voice/Lines/A1_MARTA_001.asset` now references `Audio/Voice/Marta/A1_MARTA_001_Arrival.wav`, a trim of the existing synthesized take. It still uses the same shared VoiceLine ID for the radio and its tape reveal. The original WAV remains available. `VoiceDatabaseBuilder.cs` and the existing voice registry and script reflect the corrected dialogue.
- The Git working tree contains extensive pre-existing changes. This phase changed runtime and editor C#, one existing pickup prefab, the voice asset and derivative, contracts, reports and gameplay captures. The 34 story assets, original character models, Java Spring Boot, REST, WebSocket, cloud/auth and telemetry code were preserved. Offline Unity tests ran with the localhost backend unavailable. Authenticated services and Java concurrency were outside this phase’s validation.

The file list above describes the phase scope. The tracked Git diff includes changes already in the shared working tree before this phase. The full rebuild used a disposable project, so the source scene YAML was preserved. `git diff --check` passed for the touched scripts and contracts.

## Player verification

1. Start New Game and let the ferry warning finish. Walk from the dock to the tower. Inspect the meal, operate Marta’s radio and try the lamp. Service the three fuse circuits, use the lamp prompt to locate the shed fuel and light the lamp.
2. Descend the Act 2 cellar before collecting the optional axe. Open the reserve lock, recover fuel and follow the shanty and footprints. Confirm Crane hears footsteps and that the post-knock hide uses the fresh breath interval.
3. In Act 3 inspect the flooded generator. Attempt a restart and return to the dynamo. Try both crank modes, Retry after a catch, and complete the original ninety healthy seconds through the darkness gate.
4. In Act 4 follow the radio, journal, recording, ledger, key and photograph. Return from the photo checkpoint and open the diary. Continue through the full Act 5 hold, dawn and ending.
5. In an isolated project, run `TheLightHouse.Editor.MiniGameValidation.Rebuild` in batch mode with `-quit`. Run `TheLightHouse.Editor.MiniGameValidation.Run` without `-quit` and select `arrival through first light`, `dock approach`, `campaign stabilization`, `storm timed objective` or `menu continue and audio` using `LIGHTHOUSE_MINIGAME_CHECK`. The full builder regenerates Acts 1–5 and Main Menu. [Input fixture](Assets/_Project/Scripts/Editor/MiniGameValidation.cs) · [Interior route suite](Assets/_Project/Scripts/Editor/InteriorValidation.cs)

## Remaining blockers and next phase

Final campaign sign-off still needs an uninterrupted player-controlled Act 1–5 run, a separately identified production diesel generator, and approval before promoting the supernatural development reveal. Continue with the dedicated environment, lighting and audio pass after campaign traversal. Profile a representative standalone Act 3 and Act 5 workload before claiming a performance floor. Preserve the separate authenticated networking and backend validation phase.
