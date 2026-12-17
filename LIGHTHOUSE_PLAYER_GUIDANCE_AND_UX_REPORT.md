# The LightHouse · Player guidance and UX

## Final connected run

**Automated campaign pass. Human acceptance and sustained 60 FPS remain open.** [Watch the continuous session](docs/reference-previews/guidance/through.mp4) · [Read the input and event trace](docs/reference-previews/guidance/validation/through.txt) · [Download frame data](docs/reference-previews/guidance/validation/through.csv.gz)

New Game → all five acts → credits → main menu in 1,118.6 seconds of Editor time. The run recorded 34 distinct canonical IDs and all seven production mini-games. It used real movement, interactions, device controls and menu input in one Play Mode session. No objective was forced and no reward was injected. The test switched the guidance preference to Guided at the dock. The recording contains 2,151 time-stamped samples over 18 minutes 33 seconds. See the capture limitations below.

There were two deaths, one during the storm and one near Crane’s room. Both recovered through the normal Retry button. The pulse and ledger events each occurred again after rolling back to their respective checkpoints. The six one-time device types each recorded one reward commit. Power Rush recorded five sessions with delivered charge, including interrupted attempts and the finale. It is repeatable by design. The log distinguishes partial charge followed by cancellation from a completed puzzle.

| Milestone | Approximate video time |
|---|---|
| Ferry and landing | 00:10–01:03 |
| First watch and low reserve | 04:21 |
| Storm and generator | 06:00–07:06 |
| Storm clears | 10:06 |
| Recording and ledger | 11:52 |
| Photograph and final entry | 14:20 |
| Flooded courtyard | 14:45 |
| Dawn and pier | 17:29 |
| Final ledger closes | 18:28 |

[Campaign stills](docs/reference-previews/guidance/campaign/) include the [lamp](docs/reference-previews/guidance/campaign/lamp-service.jpg), [fuel pickup](docs/reference-previews/guidance/campaign/fuel-acquired.jpg), [lantern cabinet](docs/reference-previews/guidance/campaign/act3-upper-cabinet.jpg), [photograph sequence](docs/reference-previews/guidance/campaign/real-act4-photo.jpg) and [credits](docs/reference-previews/guidance/campaign/real-act5-credits.jpg).

## How the watch works

Standard is the default for a new profile and older settings without a guidance value. Cycle Guidance in Gameplay settings. The existing mini-map and assistance switches remain independent. Guided adds a sight-checked approach diamond, a focus caption and earlier contextual help. Immersive keeps the course in the journal and the expanded chart, with the task available on demand. Controls → Show hint defaults to H. The task card and hiding instructions read the player's bindings.

The HUD, journal, result card and chart read the same watch. `StoryDirector.NextBeat` exposes the ordered cursor without advancing it. The storm end condition is stored among optional signals, so after A3-B04 the watch checks for the actual A3-B09 flag. `WatchCourse` checks live lamp, circuit, can, receiver, shelf, key and door state. `StormEndCondition.Progress` and `FinaleDirector.HoldProgress` expose actual accumulated work. A partial pour, early pickup or restored cartridge can change the next instruction without completing a story beat. The HUD counter tracks canonical steps within the act, with percentage during timed holds.

`IslandChart` refreshes on story, objectives, inventory, lamp, hiding, stalker, door and respawn events. A slow refresh covers equipment changes between signals. There is no new mission save or network message. `CourseRoute` caches a navigation path and a nonallocating corner buffer. The chart shows a near turn or entrance, while metres measure straight-line range to the equipment. A floor arrow compares the goal and player elevations. A missing complete route suppresses the route cue. The world marker also needs a clear view. A map can indicate the next turn without placing a marker through intervening geometry. These checks depend on authored navigation, collision and room data.

The watch log separates open work, completed beats, visited locations, inventory and evidence. It reads committed flags and current discoveries. No list of future revelations is presented. During a hunt the watch drops the story target for survival guidance. No enemy position is plotted.

## Route and dependency audit

This section contains spoilers. Rows follow the ordered story gates unless a branch is stated. The middle column gives the route, prerequisite and input. The last column gives the blocker or recovery. Success changes the state described and opens the next row unless otherwise noted. Scene and item names here refer to the authored campaign, not practice.

| Beat | Route and required action | Success and next state | Blocker or recovery |
|---|---|---|---|
| A1-B01 | New Game → opening ferry | Crossing begins | Wait for the intro handoff |
| A1-B02 | Remain on the ferry through the warning and landing | Dock handoff and movement | Wait until control returns |
| A1-B03 | Walk up the pier and open the tower front door or keeper gate | Tower entered, meal available | The cottage door alone does not count |
| A1-B04 | Enter the keeper’s house and examine the warm meal | Greeting plays and radio accepts input | The radio is quiet before inspection |
| A1-B05 | Operate the radio after the meal | First-light service objective | Hearing Marta alone does not count |
| A1-B06 | Keeper gate → tower spiral → lamp. Repair at the lamp, visit the boat shed via its left door for the can, return to connect the line, then ignite | FuelLit before dusk → night | Early cans can pour first. Check real circuit state and tank level. A pour alone does not ignite. Retry after the deadline |
| A2-B01 | Watch the operating lamp until low reserve | Cellar investigation | No extra switch required |
| A2-B02 | Descend from the keeper’s house through the cellar door to the shanty | Prints appear | Cross the actual sound zone |
| A2-B03 | Follow the wet trail and focus the last print | Crane activates | Earlier prints are scenery |
| A2-B04 | Move through the passage toward the stairs | Crane hears reachable noise | Sound without a traversable route may be ignored. Avoid direct contact |
| A2-B05 | Watch the water from the yard or window and look away | An observed figure advances | An earlier observation may already be queued. Continuous staring prevents advance |
| A2-B06 | Withdraw toward the generator locker and keep the front door shut | A figure reaches the door and knocks | Wait under cover. Do not approach the knocking |
| A2-B07 | Remain hidden through the knocks and a fresh breathing interval | Successful hide → storm | Leaving early breaks the interval. Use the displayed breath control |
| A3-B01 | Return to the lantern level as the storm starts | Weather pressure begins | The scene handoff may already place Daniel upstairs |
| A3-B02 | Wait for the authored failure | Generator disabled and crank available | Starter unavailable before failure |
| A3-B03 | At the lantern dynamo, produce a real stroke | Charge and noise begin | An empty run produces no charge |
| A3-B04 | Stay near the crank, watch the windows during a weak-light advance | Darkness checkpoint → sustained charge | Permanent high charge can delay this cue. Avoid an exposed wait |
| A3-B05 | Optional after B02. Descend to the generator and test the gear train | Flooding confirmed, return to the crank | A correct assembly cannot drain the generator |
| A3-B06 | Optional after B03. Listen from the stairs or upper landing | Climb pause warning | Depends on Crane’s route. No need to provoke a chase |
| A3-B07 | Optional after B03. Maintain high charge | Beacon pulse | Low charge delays a pulse |
| A3-B08 | Optional after B04. Observe the courtyard under pressure | Arrival threshold warning | Depends on figure movement. Do not seek them out |
| A3-B09 | After B04 sustain healthy charge at the dynamo, using the lantern cabinet for cover | Storm eases → investigation | Weak light stops accumulation. B05–B08 are not gates |
| A4-B01 | Search the keeper’s room window bench and read the Marguerite page | Wreck history | Opening unrelated pages does not advance the story |
| A4-B02 | Read the lighthouse page in the storeroom | Cellar lock released | Read B01 first |
| A4-B03 | Trace the receiver signal, descend the cellar stairs, inspect shelving, reconstruct the tape, listen and press Stop | Recording entered into evidence | Earlier tuning can be retained. Playback alone is insufficient |
| A4-B04 | Read the harbor ledger beside the transmitter | Daniel’s entry and key access | Identify the recording first |
| A4-B05 | Yard → boat shed for the key → first tower landing. Unlock and open Crane’s room, inspect the photograph | Relationship revealed and diary unsealed | Skip pickup if already held or unlocked. A turned key is not the photo |
| A4-B06 | Read Crane’s final entry inside the room | Bargain revealed → finale | Requires the photograph |
| A5-B01 | Descend to the courtyard trigger | Flood and hold begin | Crossing the doorway alone may miss the volume |
| A5-B02 | Return to the lantern dynamo and accumulate 75 seconds of healthy light | Protective intervention | Weak light pauses progress. Prolonged darkness with figures at the door can trigger a catch |
| A5-B03 | Keep the light healthy while Crane reaches his lure point | Protective lure → dawn countdown | No player interaction with Crane required |
| A5-B04 | Hold through the first-light threshold | Retreat and escape route | Wait for dawn before leaving |
| A5-B05 | Descend through the yard and walk down the pier through the dock trigger | Farewell completes and boat opens | Wait through the lullaby |
| A5-B06 | Board the morning boat, read and close the last ledger | Ending and credits | Boarding alone leaves the reader open |

## Visual checks

| Input or state | 1280 × 720 | 1920 × 1080 |
|---|---|---|
| Standard dock objective | [Dock](docs/reference-previews/guidance/course720/standard.jpg) | [Dock](docs/reference-previews/guidance/course1080/standard.jpg) |
| Tower exit and completed step | [Approach](docs/reference-previews/guidance/course720/approach.jpg) | [Approach](docs/reference-previews/guidance/course1080/approach.jpg) |
| Expanded chart | [Map](docs/reference-previews/guidance/course720/map.jpg) | [Map](docs/reference-previews/guidance/course1080/map.jpg) |
| Immersive | [Minimal HUD](docs/reference-previews/guidance/course720/immersive.jpg) | [Minimal HUD](docs/reference-previews/guidance/course1080/immersive.jpg) |
| Show Hint in Immersive | [On demand](docs/reference-previews/guidance/course720/on-demand.jpg) | [On demand](docs/reference-previews/guidance/course1080/on-demand.jpg) |
| Journal | [Watch log](docs/reference-previews/guidance/course720/log.jpg) | [Watch log](docs/reference-previews/guidance/course1080/log.jpg) |
| Earned history | [History](docs/reference-previews/guidance/course720/history.jpg) | [History](docs/reference-previews/guidance/course1080/history.jpg) |

Compare the [original tower handoff](docs/reference-previews/guidance/before/tower.jpg) to the [new handoff](docs/reference-previews/guidance/course720/approach.jpg). The earlier caption gave one sentence. The new card identifies the act, step, task, destination and hint binding. The watch log confirms the tower door was opened. The comparisons use the same milestone, with some variation in hand pose and timing. Additional captures show the [original radio objective](docs/reference-previews/guidance/before/radio.jpg), [updated radio objective](docs/reference-previews/guidance/after720/radio.jpg), [can pickup](docs/reference-previews/guidance/after720/fuel-acquired.jpg) and [fuel connection](docs/reference-previews/guidance/after720/fuel-ready.jpg).

## Mini-game feedback and reward boundaries

The instrument header carries the service purpose. The current objective, live progress, control strip and equipment readings remain device-specific. Success comes from the existing committed transaction. Recoverable mistakes stay on the board. A failed attempt shows the reason and Retry. A cancelled attempt closes the station. Charge or liquid already delivered is accounted for separately, and the death UI can identify an interrupted service. Feedback never grants an item, emits a second completion or changes the existing server outcome vocabulary.

| Practice result | Input and feedback | Actual effect in campaign |
|---|---|---|
| [Circuit Runner](docs/reference-previews/guidance/games/circuit-runner-result.jpg) | Collect spare, light three rings, reach terminal. Missing cartridge blocks start | Fitted cartridge and switches restore the circuit |
| [Fuel Flow](docs/reference-previews/guidance/games/fuel-flow-result.jpg) | Seal pipe outlets, pressure-test and pour. [Leak feedback](docs/reference-previews/guidance/games/fuel-flow-leak.jpg) | Actual litres delivered, remaining can retained until empty. Ignition stays separate |
| [Gear Factory](docs/reference-previews/guidance/games/gear-factory-result.jpg) | Bridge both shafts and test. An empty train stalls | Confirms the flooded starter. Does not restore electrical power |
| [Power Rush](docs/reference-previews/guidance/games/power-rush-result.jpg) | Time directional strokes or hold Assist. [No charge failure](docs/reference-previews/guidance/games/power-rush-failure.jpg) | Actual charge, stamina cost and noise during work |
| [Signal Escape](docs/reference-previews/guidance/games/signal-escape-result.jpg) | Collect three signals and cross three relays | Receiver locks on. Next clue depends on pages already read |
| [Mechanical Labyrinth](docs/reference-previews/guidance/games/mechanical-labyrinth-result.jpg) | Read the storage tag, set combination, tilt through three catches and exit | Reserve opens. Pick up supplies separately |
| [Lost Memories](docs/reference-previews/guidance/games/lost-memories-result.jpg) | Join fragments, play the full line, then Stop | Recorded line becomes evidence and the ledger is available |

The seven practice checks used input through the menu and station screens. The harness verified seven single commits, zero commits for cancelled attempts, no story or checkpoint advancement and unchanged save hashes. These are isolated practice transactions. Campaign progression is evaluated separately.

## Validation evidence

I used isolated Unity 6000.6.6f1 Editor Play Mode projects, Metal, the Mac quality preset, a 60 FPS cap, and disposable offline slots. The campaign fixture steers using the Input System and the existing navigation mesh, reads world state to choose inputs, and uses actual button clicks and interactions. It knows the route. It cannot measure a new player's comprehension. The separate edit-mode cursor test deliberately restores flags. Its results are excluded from gameplay evidence.

- [Cursor checks](docs/reference-previews/guidance/validation/watch.txt) passed 34 restored positions, five completed-act clears, settings round trips, legacy settings and a hint override. Run the batch-only method `TheLightHouse.Editor.WatchCourseValidation.Run` in an isolated Editor session.
- [Release regression](docs/reference-previews/guidance/validation/regression.txt) passed all nine existing groups including the campaign verifier, movement and AI, saves, props, routes, audio and settings. No standalone player was generated.
- [Practice input checks](docs/reference-previews/guidance/validation/games2.txt) covered all seven stations at 1920 × 1080. [Station recovery](docs/reference-previews/guidance/validation/recovery.txt) passed fuse and partial fuel restoration, reserve lock, starter and radio reload, and live catch with the device open followed by Retry.
- [Gameplay settings](docs/reference-previews/guidance/settings1.jpg) cycled through all three levels by mouse and verified each stored preference. The [menu test](docs/reference-previews/guidance/validation/menu.txt) found the Show Hint row. The [720p](docs/reference-previews/guidance/validation/nav1280.txt) and [1080p](docs/reference-previews/guidance/validation/nav1920.txt) dock checks exercised map, hints, history and the first door. The final chart captures include the explicit CanvasRenderer fix. Earlier recordings can lack those symbols.
- The startup log included an Editor QuickSearch indexing exception in multiple runs. The reported passes require explicit test completion. A separate disposable copy lost its package manifest, which caused compilation to stop before gameplay. The copy was resynced from the project. No production package or scene edits were needed.

### Earlier attempts and capture limitations

These are silent, timestamped gameplay samples at 768 × 432, roughly two source frames per second, encoded into H.264 with repeated frames for playback. They are suitable for following state changes. They do not establish full-motion smoothness. The Editor capture helper renders overlay canvases through a camera, so hands or props can obscure some labels in the recordings and practice stills. Use the separate full-resolution screenshots for typography.

1. [720p test recording](docs/reference-previews/guidance/after.mp4) and [input log](docs/reference-previews/guidance/validation/after.txt). The unarmed route reproduced the [baseline](docs/reference-previews/guidance/validation/before.txt) Act 3 catches and two successful checkpoint retries before the driver exhausted its retry allowance.
2. [1920 × 1080 session through A4-B03](docs/reference-previews/guidance/guided.mp4) and [event log](docs/reference-previews/guidance/validation/guided.txt). The player picked up the axe, tested the flooded generator, hid in the upper cabinet, died once, used Retry and cleared the storm. The driver asserted that the ledger had opened immediately after a 0.14 second tap. That assertion preceded the 0.24 second reach. The campaign retained its earned recording checkpoint.
3. On [restart](docs/reference-previews/guidance/validation/continue.txt), Continue remained disabled after selecting guest play. The main menu now checks the newly selected profile's slot before setting focus. [Continue and finale](docs/reference-previews/guidance/restored.mp4) and [recovery log](docs/reference-previews/guidance/validation/restored.txt) show that same valid Act 4 slot loading. After allowing the reach to finish, the ledger opened, the key and photograph worked, and the player completed the diary, flood, hold, dawn, farewell, departure, final ledger and return to the main menu with zero further deaths. These two sessions together recorded all 34 distinct beat IDs. A3-B07 recurred after Retry.
4. A [fresh 720p attempt](docs/reference-previews/guidance/validation/connected.txt) stalled near the tower exit while approaching the optional generator. The input driver was then given a more explicit route via the center of the front door. No doors, collision geometry, enemy settings or reward conditions were changed to make the run pass.

5. The [next attempt](docs/reference-previews/guidance/validation/voyage.txt) uncovered a test driver error. After an Act 4 death it trusted the historical ledger event and tried to collect a key before rereading the ledger. The driver now uses the restored director in Act 4. The [subsequent attempt](docs/reference-previews/guidance/validation/watchrun.txt) reached the finale but held Interact while the dynamo was still on its Start screen. The staged input helper now verifies Playing after the click and retries the click only while Ready. The final run above exercised the corrected checks. A redundant Hold prefix was also removed from the live binding label. [Final regression results](docs/reference-previews/guidance/validation/finalcheck.txt) cover the production code after that text fix.

[First light](docs/reference-previews/guidance/finale/real-act5-first-light.jpg) · [Shoreline](docs/reference-previews/guidance/finale/real-act5-shoreline.jpg) · [Ledger](docs/reference-previews/guidance/finale/real-act5-ledger.jpg) · [Credits](docs/reference-previews/guidance/finale/real-act5-credits.jpg)

## Frame timing

These ten-second stationary dock samples used the same graphics quality and no movie capture. The tests used sequential modes and shared the computer with other Editor activity. They are not controlled estimates of the cost of each mode. [Raw frames and filtered test logs](docs/reference-previews/guidance/validation/) include mode CSVs numbered 0 (Standard), 1 (Guided) and 2 (Immersive). FPS is 1000 divided by mean wall time. Other columns use milliseconds.

| Resolution | Guidance | Frames | Mean FPS | Median | P95 | P99 | Worst |
|---|---|---:|---:|---:|---:|---:|---:|
| 1280 × 720 | Standard | 595 | 59.4 | 17.05 | 23.54 | 25.87 | 39.37 |
| 1280 × 720 | Guided | 599 | 59.9 | 16.69 | 20.78 | 22.79 | 43.37 |
| 1280 × 720 | Immersive | 593 | 59.3 | 16.65 | 22.09 | 30.03 | 38.23 |
| 1920 × 1080 | Standard | 387 | 38.7 | 25.67 | 44.67 | 65.74 | 77.75 |
| 1920 × 1080 | Guided | 574 | 57.3 | 16.67 | 26.25 | 31.80 | 34.02 |
| 1920 × 1080 | Immersive | 592 | 59.2 | 17.74 | 22.78 | 27.52 | 31.08 |

The 60 FPS target remains open. During the recorded 1080p run, mean FPS by act was 45.7, 49.7, 48.8, 52.2 and 51.9. These figures include the cost of synchronous recording. The 720p samples averaged close to 60 FPS but their P95 exceeded 16.67 ms. The 1080p Standard sample was substantially slower. The longer recordings include synchronous camera rendering, readback, JPEG encoding and simultaneous Editor workloads. Comparing those directly to the original run would confound capture overhead with gameplay cost. No preset changes or standalone performance claims were made.

| 720p session or 1080p practice | Frames | Mean FPS | Median | P95 | P99 | Worst | Over 16.67 ms |
|---|---:|---:|---:|---:|---:|---:|---:|
| before Act1 | 9687 | 56.5 | 16.67 | 17.77 | 21.39 | 6076.17 | 49.6% |
| before Act2 | 9618 | 59.5 | 16.68 | 18.81 | 22.38 | 112.67 | 51.0% |
| before Act3 | 4365 | 58.7 | 16.77 | 21.48 | 23.92 | 906.65 | 53.5% |
| after Act1 | 8781 | 52.2 | 16.92 | 30.43 | 68.68 | 307.86 | 57.8% |
| after Act2 | 8220 | 50.3 | 17.56 | 33.11 | 67.93 | 463.64 | 61.7% |
| after Act3 | 3835 | 53.0 | 16.92 | 31.68 | 59.50 | 92.18 | 53.1% |
| games Fuse | 668 | 55.1 | 17.23 | 26.08 | 39.48 | 115.09 | 55.1% |
| games Fuel | 399 | 52.4 | 16.75 | 25.33 | 93.81 | 455.74 | 51.1% |
| games Generator | 380 | 55.4 | 16.73 | 24.74 | 31.90 | 161.22 | 50.3% |
| games Dynamo | 191 | 52.1 | 16.80 | 26.93 | 93.78 | 182.29 | 50.3% |
| games Radio | 1357 | 58.5 | 16.86 | 23.64 | 28.39 | 140.47 | 53.4% |
| games Padlock | 539 | 55.2 | 16.90 | 25.21 | 36.85 | 417.56 | 53.1% |
| games Tape | 554 | 57.9 | 17.37 | 26.39 | 30.37 | 142.90 | 57.9% |

The before and after rows include non-loading campaign samples until the third Act 3 catch. The practice rows include retries, UI transitions and evidence capture. Fuel Flow's observed worst frame warrants a separate profile with recording disabled. This pass changed feedback and navigation, not simulation quality.

## Human acceptance still required

No independent first-time tester was available. The automated driver uses known targets and does not prove unaided navigation. The following checks remain open.

- [ ] Start without a walkthrough. Locate the tower, cottage meal, radio, lamp and shed. Confirm early fuel pickup and partial transfer make sense.
- [ ] Use every station. Explain the difference between a failed pressure test, cancellation, partial credit, interruption and a committed reward.
- [ ] Rebind Show Hint, Interact and Hold Breath. Test both the HUD and hiding prompts after a restart.
- [ ] Check turns and door approaches on every floor, including a closed keeper gate and the optional generator detour. Verify no marker points through a locked door or reveals an unseen threat.
- [ ] Compare all three guidance levels during fog, rain, flashlight use, pursuit, subtitles and reading. Check the text at both resolutions.
- [ ] Discover the family connection only at the photograph. Reach the pier and close the final ledger without coaching.
- [ ] Repeat timings on an otherwise idle machine. Measure sustained rendering and memory on release hardware in a later standalone acceptance phase.
