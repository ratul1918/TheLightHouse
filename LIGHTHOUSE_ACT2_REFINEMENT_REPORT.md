# The Lighthouse — Act 2 Night Watch

Daniel starts beside the beacon. Wait for reserve, descend the spiral, take the west gate into the keeper’s house and open the cellar stairs. Below, aim down at the **last** footprint and use the displayed interaction key. Walk back up. Listen for answering steps while crossing between the east view and the generator locker. Face the water through the opening beside the stone wall, then turn inland. Take cover and stay inside after the knocks stop.

## Objective and trigger audit

The HUD names the **pending** beat. Each StoryBeat asset publishes the **next** instruction on completion. The scene builder and all seven assets use the same post-completion text. The middle column below gives representative live HUD wording. Variants respond to location, lighting, pursuit and hiding.

| Beat and previous HUD | New HUD | Canonical trigger and consequence |
|---|---|---|
| A2-B01 · Keep watch as the fuel falls / Keep watch over the shallows | Wait for low fuel reserve | LampController emits fuel-low once at or below reserve during Night. The observed start was 65 L. At 0.5 L/s, reaching 30 L takes 70 game seconds without refilling. No button press required. The gauge reads actual litres. Optional scouting remains possible. |
| A2-B02 · Follow the sound downstairs | Enter the keeper’s house → Open the cellar door → Follow the sound downstairs | After reserve, enter the CellarHum trigger at the foot of the stairs. The approach uses a positional wet step. The shanty, torch flicker and cellar-hum signal remain tied to entry. |
| A2-B03 · Inspect the last wet print | Follow the wet trail → Inspect the last wet print | After the shanty, the eighth print at the end of the cellar passage has the focus trigger. Interact emits footprints and activates Crane. A torch sweep increases contrast on visible marks. Neither the sweep, the storage tag nor the spare can gates the story. |
| A2-B04 · Listen for a response | Leave the cellar quietly → Return through the side gate → Patrol near the locker | Crane must accept player sound within the effective hearing radius, outside cooldown, with a complete navigation path. Only then does stalker-noise fire. Sight alone, elapsed time and merely reaching the locker do not qualify. Keep walking if clear. Break sight during pursuit. |
| A2-B05 · Watch the shallows, then look away | Scan the shallows → Turn away from the water | An unobstructed sighting can occur earlier. Once B04 is committed and the lamp is failing, out or unlit, a seen figure can move while unseen. Its first actual step emits figure-advanced. The east lookout is a fixed public viewpoint, independent of live actor positions. |
| A2-B06 · Take cover away from the door | Hide in the generator locker / Stay hidden and listen | Subsequent unseen movement takes a figure to the front door. Progress reads the furthest previously observed path step as a fraction of the authored path. FigureAtDoor starts knocking. No manual door closure is required. |
| A2-B07 · Hide without opening the front door | Stay hidden through knocks → Stay hidden until safe | DoorKnocker runs for 25 game seconds unless restored light ends it early. ActTwoKnockingFinished starts a fresh interval in any occupied hiding spot. Stay inside uncaught for its breathInterval (2 s on the generator locker). Exiting resets this interval. Holding breath quiets Daniel and is optional. hide-success hands off to Act 3. |

## Presentation and preservation

- WatchCourse and IslandChart choose destinations, publish contextual hints and show completion notices. Standard and Guided use different stall delays. Immersive keeps the objective strip on request. The minimap uses navigable corners, floor changes and door checks. The Guided world cue also checks line of sight.
- HidingSpot exposes existing timers. HideBreathBar reads the active breath and exit bindings and shows holding or recovery. The noise meter emphasizes accepted player sounds. Pursuit and hiding checks use the existing AI state, including the initially inactive stalker.
- CoastClient sends the live instruction, place and hint in the existing mission field. The Coastguard guide reuses it for Act 2. No AI coordinates or future beat list are transmitted. The operator must still choose to send advice.
- Existing assets, voices, encounter logic, health, inventory, cloud schema, achievements, rankings and assistance accounting remain in place. No production scene edits or standalone build.

## Input verification and footage

The runs used an isolated Unity 6000.6.6f1 Editor copy on Metal. The existing campaign driver used synthetic keyboard and mouse input, menu buttons, the real player controller, focus rays and production mini-game controls. It used scene data to plan walks and aim. No teleport, injected story signal, checkpoint edit or forced beat completion was used. These are automated gameplay checks. A person playing blind still needs to judge whether the clues feel intuitive.

[Uninterrupted offline gameplay](docs/reference-previews/NightWatch/First-Light-to-Storm.mp4) · [Frame-indexed trace](docs/reference-previews/NightWatch/offline.txt)

The fresh offline run completed all six Act 1 beats, including the fuse puzzle, Fuel Flow and separate ignition, then all seven Night Watch beats, then A3-B01. Zero deaths and zero retries. Use the video offsets below. Editor log timestamps use wall time, while the recording uses simulation time.

| Video | Observation |
|---|---|
| 03:04 | [Lantern room and live fuel](docs/reference-previews/NightWatch/Gauge.jpg) |
| 04:14 | Reserve signal, gate and cellar route |
| 04:44 | Early sighting from the east opening near (3, 0.16, −5) |
| 04:53 | Shanty and trail reveal |
| 04:58 | [Flashlight and print inspection](docs/reference-previews/NightWatch/Trail.jpg), then Crane activation |
| 05:05 | A normal walking sound was accepted. The earlier sighting let the unseen figure move almost immediately. |
| 05:06 | Entered generator-locker beneath the stairs |
| 05:17 | [Knocking and breath input](docs/reference-previews/NightWatch/Breath.jpg). Logged breath noise fell from 1.0 to 0.1 while holding. |
| 05:42 | [Fresh two-second cover interval](docs/reference-previews/NightWatch/Interval.jpg) |
| 05:44 | Hide success and the storm handoff |

[Continue, death and Retry](docs/reference-previews/NightWatch/Continue-Retry.mp4) · [Retry trace](docs/reference-previews/NightWatch/retry.txt)

Continue recovered earned B01 and B02 checkpoints in separate runs. In the B02 run the final print worked again. Standing exposed near the locker led to a catch. The Retry button returned Daniel to the lantern room with B02 retained and Crane inactive. The route now guides a restored player down through the gate again. Earlier attempts also found that a straight route across a tower corner can snag. The successful approach went through the keeper’s side gate.

The silent recordings sample the active player camera and HUD every fourth simulation frame at 24 simulation frames per second. The offline video contains 2,081 consecutive samples at 960 × 540, encoded at 6 fps. Sampling skips periods without a player camera during loading. The capture helper renders overlay canvases in camera space, so geometry can briefly mask UI at close range. The retry and offline recordings precede the final linked notices and breath label spacing tweaks.

[Asset checks](docs/reference-previews/NightWatch/asset-check.txt) matched 34 canonical IDs with their assets and verified all seven Night Watch signals and builder texts. [Spring test summary](docs/reference-previews/NightWatch/backend.txt) records 22 passing tests with the isolated H2 test configuration. No full Acts 3–5 playthrough or production database migration was attempted.

## Coastguard and follow-up corrections

The second client was an independent authenticated HTTP operator against a disposable loopback Spring service on port 18997, backed by the test H2 database. Unity authenticated its socket, opened a room, approved the join and published telemetry. The operator read that room and sent the live reserve instruction. Unity displayed it, the driver pressed F7 and the operator observed acknowledgement. H then displayed the [contextual hint](docs/reference-previews/NightWatch/Hint.jpg). The existing service on port 8080 was left running.

The first assisted attempt reached A2-B05 and ended in a catch near the east view. Its [operator trace](docs/reference-previews/NightWatch/firstOperator.txt) includes the final-print instruction and pursuit. Stopping during the catch exposed a teardown exception when the overlay had already lost its canvas. A null guard now protects that path. Compare the radio placement [before](docs/reference-previews/NightWatch/Coastguard-before.jpg) and [after](docs/reference-previews/NightWatch/Coastguard-after.jpg). The revised panel leaves the objective and chart visible. Breath status sits below the radio and the binding label excludes interaction modifiers. Closely spaced hearing and movement notices now share a single message.

[Connected Night Watch footage](docs/reference-previews/NightWatch/Connected-Night-Watch.mp4) · [Input trace](docs/reference-previews/NightWatch/connected.txt) · [Operator telemetry](docs/reference-previews/NightWatch/operator.txt) · [Radio and breathing layout](docs/reference-previews/NightWatch/Connected-cover.jpg)

A second fresh assisted run completed A1-B01 through A3-B01 with zero deaths and retries. Its separate recording covers Act 2 only. The operator observed the transition to Act 3. The dashboard’s actual contextHint function returned matching text for [50 live samples](docs/reference-previews/NightWatch/guide-check.txt) from both runs within the radio limit.

The recording exposed two more issues. Briefly stepping south of the tower could redirect Daniel to the side gate, and a confirmed radio message could leave stale advice over the current task. The final code tests the side of the gate for the return trip and collapses acknowledged advice to a receipt. A final Unity batch compile exited successfully after these two edits. They have not been replayed in a new full run. The capture-time teardown fix also needs a separate repeat of quitting during a catch.

## Remaining checks

- The driver knows the route. Human wayfinding, audio direction, unusual aspect ratios, controller rebinding and all possible alternate entrances remain open. The footage does not verify audio quality.
- The AI can miss a quiet crossing. A stationary player can still be caught while waiting for B04. The objective now suggests continuing a walking patrol when clear. No timer substitutes for a real accepted sound.
- Early sightings can make B04 and B05 arrive almost together. The combined notice covers this case. The shoreline marker is only needed if a sighting is still missing.
- First-person HUD checks used the default guidance setting and the manual hint. Full Guided and Immersive playthroughs and every alternate hiding spot were not tested. A browser UI session was not performed.
- An Editor QuickSearch indexing exception occurred on startup in the disposable copy. It did not prevent Play Mode. The capture cadence is unsuitable for measuring frame performance.
- The legacy signal-injection verifier’s expected objective strings were updated. It was deliberately excluded from gameplay validation. No standalone build, commit or merge was made.
