# The LightHouse mini-game completion

2026-12-02 · The LightHouse working tree · Unity 6000.6.6f1

## Verified starting point

The previous prop pass delivered six production models, mechanical pivots, the Daniel viewmodel, the existing radio dial, the hold-to-crank loop and the original instant inventory refuel. The fuse panel and reserve combination lock had no gameplay sequence. The recorder supported the canonical stop/reveal, the existing door checked inventory for Crane’s key, and authored ledger, photo, diary and journal interactions already existed. No `LIGHTHOUSE_MINIGAME_INTEGRATION_REPORT.md` was present. The starting evidence is the [prop report](LIGHTHOUSE_GAMEPLAY_PROPS_INTEGRATION_REPORT.md), [master handoff](LIGHTHOUSE_MASTER_HANDOFF.md) and [canonical story beats](docs/story-beats.md).

## Controls and rules

| Act and interaction | Playable sequence | Existing authority |
| --- | --- | --- |
| 1 · Fuse panel | Aim at the latch and press E. The existing A Lantern, B Rotation and C Auxiliary labels identify the circuits. The cover’s service diagram prompts removal of the scorched C cartridge and fitting the spare from inside the cover. Press E at the individual cartridge positions and switches. Wrong-slot and unsafe-switch attempts give feedback. Switch A, B and C on after C is fitted. | The panel supplies ignition eligibility to LampController. The knife switch and lamp use the same gate. A1-B06 still depends on FuelLit and the established story order. |
| 1–2 · Refueling | With a FuelCan in inventory and room in the tank, aim at the existing lamp and hold E. The viewmodel equips the jerrycan, opens the cap, tilts toward the inlet and progressively transfers fuel. Release to stop. The can returns upright and closes before stowing. | Inventory owns the one can, and LampController caps fuel. Only an emptied can is consumed. The remaining can and transferred fuel persist together. No fuel moves during the initial alignment. |
| 2 · Reserve lock | Read the service tag beside the physical lock. Press E at each wheel to cycle its digit, then at the shackle to test. The default solution is **1746**. The shackle and cover open on success, and the fuel still waits for the established low-fuel request. | ReserveFuel and the existing pickup are used. Invalid combinations leave the cover closed. The in-world hint remains available before fuel is needed. |
| 3 and 5 · Emergency dynamo | Tap E steadily, about once every .85 seconds. Normal timing tolerance is .20 s, with .35 s through the reduced storm or motion setting. Fast taps yield less energy and cost more stamina and noise. Slow or mistimed taps still advance. Hold E for the original continuous assisted crank. Release or look away at any time. | CrankStation owns rotation, stamina, noise and charge delivery. LampController and existing Act 3/5 accumulation own beacon and survival. Grip and gauge observe the same state. The campaign emergency crank supplies charge after generator failure. |
| 4 · Radio | E enters or ends tuning. Q/T or the mouse wheel changes the frequency. The physical needle follows the existing tracker value and its static remains authoritative. Walk out of reach, interact elsewhere or get caught to exit tuning. | Existing RadioSignalTracker, radio signal, voice and clues. |
| 4 · Tape deck | Open the hidden room as before. Aim and press E on POWER, PLAY or STOP. The deck starts with the existing repeating Marta recording. Stopping the audible tape or powering off that playback makes the canonical discovery. Replay restarts the same recording without another discovery. | RecordedTransmitter owns access, playback, reels, feedback and the existing discovery signal. The ledger is gated on discovery. |
| 4 · Key | Take Crane's key after reading the ledger. Hold E on the locked door to insert and turn the key. Releasing early withdraws the key and leaves the door locked. | KeyItem and Inventory supply the key. The existing Door owner performs unlocking, normal swing checks and the existing unlock event. |
| 4–5 · Evidence | E opens the existing authored ledger, logbook or diary reader or inspects the family photo. Escape cancels an ongoing photo camera move. Retry also releases the inspection. Journal and final ledger retain their original controls. | Existing unique evidence IDs, journal and story gates. The father-and-son and protective transition and the final crossed-out entry stay on the existing paths. |

The fuse and lock are physical, non-modal interactions. The player can disengage by looking away. Continuous interactions stop on input release, focus loss, player control lock, catch or scene exit. A forced exit never submits a crank tap. Neither mode pauses threats.

## First-person presentation and art

- Fuse extraction and insertion translate the original C cartridge along its removal axis. The door opens through an interpolated hinge. The existing Daniel fuse removal/insertion and switch cues aim at the authored world contacts. The worn cartridge, spare and restoration indicator use lightweight geometry and material changes.
- The can uses the existing CarryGrip, CarrySupportGrip and PourAnchor, a separate beacon inlet and procedural cap, tilt and stow motion. A short trickle renders only when the outlet is near the inlet. Hands aim through Daniel’s existing rig and viewmodel layer.
- Crank strokes animate the imported shaft and keep the grip pose briefly after a tap. The assisted hold keeps both grip targets active. Knob tuning holds the existing RadioTune pose near the tuner.
- Padlock wheels and readouts are independent. Padlock/recorder/key interactions trigger existing pose cues, with key insertion and rotation driven by the visible key mesh. Authored evidence uses its reader or camera inspection. No story text was replaced.
- The pose cues reuse the production Generic controller. Close-up anatomical contact, sleeve clearance at extreme reach and alignment across every interaction angle remain visual QA tasks.

## Save and restore

The existing checkpoint list and schema remain in use. The save stores scene-scoped physical flags inside its existing flag list. Replacing the fuse, closing individual switches, storing the four digits and opening the lock preserve the existing checkpoint spawn. The can’s residual volume, current beacon fuel and inventory are written together at release or transfer completion. Actual fuel pickups carry separate storage identities so a held can cannot erase an untouched reserve can. Older slots recover from absent physical flags using normal defaults and the established inventory path.

Restoration reconstructs the panel, spare, switches, lock, gate and can contents. Older Act 1 checkpoints that already committed first light restore the circuit as repaired. Active gestures and camera presentation are transient. The original checkpoints control generator, beacon, door and evidence restore and no puzzle advances a story beat directly.

## Validation

### Unity Play Mode with gameplay input

The [Play Mode fixture](Assets/_Project/Scripts/Editor/MiniGameValidation.cs) started New Game from Main Menu in an isolated Unity 6000.6.6f1 project with its own save directory. It staged camera position and selected preconditions to isolate specific branches. Interactions ran through the shipped physics focus, Unity Input System actions, runtime owners and persistent save host. The movement controller was disabled in staged positions to keep the camera steady. These checks cover the individual interactions. A continuous player-driven campaign run is still open.

| Interaction | Verified behavior |
| --- | --- |
| Act 1 fuse and fuel | Rejected a switch before repair, required an inventory spare, rejected the wrong slot, fitted C, and reloaded with the fitted fuse and switch A preserved. Switches B and C completed the circuit. Verified that the live pour equipped the production jerrycan, released E mid-pour, reloaded the partial amount and the can, and finished the same can without exceeding tank capacity. |
| Act 2 combination | Rejected the wrong code, opened at 1746, restored the unlocked shackle on reload and retained the original low-fuel availability gate. |
| Act 3 dynamo | Steady inputs produced more charge than rapid inputs. A slow stroke retained partial progress and staged stamina exhaustion lowered efficiency. The continuous hold refilled the same charge pool. A staged catch canceled a pending tap without applying charge, and the existing respawn restored the interaction. |
| Act 4 recorder, ledger, key and photograph | The sealed room blocked discovery. STOP discovered the authorized tape, PLAY replayed it and POWER stopped it. Ledger input opened the reader and permitted the original key to be taken. An early key release kept the door locked and a sustained turn unlocked it. Photo inspection committed A4-B05 and returned control to the player. |
| Act 4 radio | Idle input held a steady frequency, Q/T input moved the tuning value to the authored target and emitted the original recognition event, and leaving range exited tuning. This caught and corrected upward drift caused by treating a zero scroll value as a positive wheel step. |
| Act 5 dynamo | A tap and a continuous hold both increased the actual finale lamp charge. The full survival interval and human difficulty still need a campaign playthrough. |

### Scripted campaign and regression

- The scene pass and full `BuildFullGameScenes.Build` pipeline ran in the disposable project with zero compilation errors. The post-build check found the fuse latch, padlock shackle, recorder controls and both rhythm crank bindings. [CampaignPlaythroughVerifier](Assets/_Project/Scripts/Editor/CampaignPlaythroughVerifier.cs) verified 34/34 canonical beats, 29 objectives, six scripted transitions, the death and Retry probe, and the ending and epilogue.
- The existing movement and enemy behavior suite passed 51/51. The gameplay prop verifier checked the production prop bindings and the existing save hardening suite passed. The scripted probes supply events and state where needed.
- The local logs for the scene pass, full rebuild and final staged input are `/tmp/lh-minigame-regression7.log`, `/tmp/lh-minigame-rebuild.log` and `/tmp/lh-minigame-delivered-play.log`. The Play Mode run exercised local save behavior while the backend was offline.

### Gameplay captures

The screenshots came from the existing player camera during staged Play Mode. The fixture positioned the camera and temporarily disabled camera shadows for the still capture. [Act 1 fuse panel during service](docs/reference-previews/lighthouse-mini-games-fuse.jpg) · [Act 2 unlocked reserve cabinet and service tag](docs/reference-previews/lighthouse-mini-games-reserve.jpg)

### Remaining verification

The final verification pass added live Act 2 refueling and escape, an AI-driven Act 3 catch and Retry, and a single input-driven Act 4 investigation through the Act 5 credits. It also fixed evidence close input, stale evidence placement, photo framing and a disconnected sleeve end in the padlock frame. The follow-up report records current coverage and remaining visual work. [Final verification report](LIGHTHOUSE_MINIGAME_FINAL_VERIFICATION_REPORT.md)

- Run the survival objectives from normal player approaches in a continuous campaign. The staged run verified Act 3 catch and Retry and Act 5 completion using the authored timers.
- Check first-person contact at ordinary movement speeds and camera angles, especially the jerrycan spout against the inlet, finger and wrist placement on the crank and key, sleeve clearance, and the evidence poses. The scripted camera positioning and existing shared poses leave this open.
- Play the investigation and ending without staging Daniel at each station. Consecutive diary, dawn, dock, final ledger and credits passed through actual inputs with staged approach positions.
- Standalone Apple Silicon performance and memory remain unmeasured in this phase.

## Manual pass

1. In Act 1 complete the radio path and reach the lantern room. Try the knife switch before the circuit repair. Open the panel, test a wrong slot, remove and replace C, toggle the three switches, then cancel and resume a pour before lighting the lamp. Use Retry after a partial transfer.
2. In Act 2 read the code before entering it, try the wrong shackle, enter the four digits and Retry. Confirm the reserve fuel appears only once the low-fuel requirement is met and that a second can is still available after emptying the first.
3. In Act 3 test slow, steady, hurried and continuous hold inputs after generator failure. Break focus and retry during a chase. Note how the gauge, noise and stamina react. Repeat pressure verification across the Act 5 hold and dawn.
4. In Act 4 tune using Q/T and the wheel, cancel by walking away, hear the canonical tape, stop it, replay it and turn its power off. Cancel a key turn before completing it, then check each evidence reader and Continue to Act 5.
5. Use the [scene pass](Assets/_Project/Scripts/Editor/MiniGameScenePass.cs) when applying to a working copy. The campaign builder invokes it after the production prop pass. Run **TheLightHouse → QA → Physical Mini-games Play Mode** in a disposable project with its own product name and save directory.

## Change inventory

- New puzzle controls, fuse panel and reserve combination owner under `Assets/_Project/Scripts/Puzzles/`, with [scene](Assets/_Project/Scripts/Editor/MiniGameScenePass.cs) and [test](Assets/_Project/Scripts/Editor/MiniGameValidation.cs) integration.
- Targeted updates to the Interactor, pickup, door, lamp, crank, reserve fuel, recorder, radio, photo, ledger, Daniel presentation and existing save logic. Builder-owned scene bindings use the existing production props, hosts and viewmodel.
- The [event contract](docs/events.md) and [handoff](LIGHTHOUSE_MASTER_HANDOFF.md) record the interaction behavior. The 34 canonical beat assets, AI ownership and Spring Boot code remain intact.

## Completion checklist

- [x] Physical fuse replacement, reserve combination, crank rhythm and assisted hold, procedural refuel, recorder and key interactions.
- [x] Existing radio controls and recognition verified with the idle drift fixed.
- [x] Fuse, lock and partial fuel checkpoint state verified using the real save host.
- [x] Canonical campaign, movement, enemy behavior and existing save regression executed.
- [x] Full campaign scene regeneration and mini-game bindings checked.
- [x] Input-driven Act 4 evidence through the Act 5 credits with staged approach positions.
- [x] Live Act 2 refuel release and escape, and Act 3 Crane catch and Retry.
- [ ] Continuous player-driven campaign from normal movement and approach.
- [ ] Close-up first-person contact review and standalone performance measurement.
