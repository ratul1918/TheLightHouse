# The LightHouse — Final campaign review, watch revision

**Human approval remains open.** This review supersedes the older results in the appendix. No desktop player was built. The baseline available in Downloads was `Journey-5-Acts.zip`. No separate archive with the suffix `(1)` was present.

## Review method

I inspected the five baseline films, then exercised the production scripts and settings in an isolated Unity 6000.6.6f1 Editor copy with a separate guest identity. The test driver knows the route and solutions. It uses the Input System, physical interaction rays and device controls. It can demonstrate access and timing, but cannot establish what a first-time player understands. Capture uses a fixed 30 Hz gameplay clock, 1280 × 720 camera renders, and Unity’s rendered stereo mix. Disk headroom limited the recording resolution. Encoding and scene loading affect wall time. Film frame rates do not measure rendering performance.

## Findings and implementation

| Act | What I saw and why | Production change |
|---|---|---|
| I | The objective sent Daniel upstairs to fix the circuit, then back downstairs for fuel. Carrying a can also gave pouring priority. | The radio now sends Daniel through the front of the house to the shed. The circuit takes priority on the first watch. Repair, transfer and ignition stay separate. The old route remains available. The ferry view rises for disembarkation before the covered dock handoff. |
| II | The last print was hard to distinguish. The old film stayed on almost the same locker view from about 57 to 135 seconds. Reserve burn, unseen advances and the knocking timer accumulated in sequence. | The last heel is larger and reflects more light. The reserve falls faster only above the weak-light threshold after the inspection. Observed figures advance faster out of sight. Cover frames the view, breath subtly moves it unless motion reduction is enabled, and close breathing uses the acoustic system. The knock phrase lasts at most ten seconds. |
| III | At the catch the camera descended below the head-only clearance test. The full-screen dynamo then hid the tower for much of the storm. | Clearance now includes the torso and legs and checks the camera fall against solid geometry. A low instrument strip keeps the original board and commands. Healthy beam time is 52 seconds. Darkness advance is still required. |
| IV | The route described the wrong landing. Recognition cut almost straight into the next task. | Two-sided lettering on the existing lintels, revised directions above the study, restrained eye and head movement, a pause on the print and a slower return to the room. The family reveal still belongs to the physical photograph. |
| V | A full-panel game covered the intervention. The watch required a long repetitive hold. | The live instrument leaves the view open and a short courtyard camera follows the real Crane during the lure. The watch requires 32 healthy seconds, a physical arrival and 26 seconds of dawn. The farewell uses a shorter pivot and travel-matched steps. The final boarding view steps up before the covered seat transfer. |

The original puzzle models, world reward owners, voices, scene geometry and character meshes remain in use. No new character asset or mesh edit was needed for these changes. Gross crank output is measured in battery equivalents across discharge cycles. The live battery remains bounded to 100 percent. Hold assistance marks the ranked story run as assisted. Online device competitions retain edition 3.0.

## Integration checks

The old minimum times would reject legitimate finishes after shortening the two watches. Story ranking edition 2.3 uses 50 and 56 seconds as server lower bounds in III and V. The earlier 2.1 and 2.2 records stay separately queryable with their original timing checks. Deploy client and server together. This change does not migrate old ranked runs to the new rules.

- All 24 backend tests passed in an isolated Maven project using the production server sources. The test database in that suite is separate from the PostgreSQL run.
- A real loopback Spring service and temporary PostgreSQL cluster handled 522 requests in the ranking and competition script. Median was 7.19 ms and P95 was 28.63 ms. The script exercised 16 boards, ordering, duplicates and difficulty separation, with two client identities. Its ordered beat submissions exercise the server protocol only. They do not count toward gameplay completion.
- The companion client exercised ticket isolation, live vitals, puzzle hints, SOS, reply, resolution, radio deduplication and receipt, competing cloud writers and account access. The first cold-start test timed out racing a duplicate browser ticket against the first connection. The revised test waits for authenticated WATCH_V2 delivery before attempting ticket reuse. On the rerun the server stopped, the port became unavailable, and the restarted process restored the room, save slots, customization, revocation and acknowledgement state.
- The database statistics snapshot included 5 players, 3 saves, 3 ranked runs and 25 result rows. Concurrent worker snapshots include both lighthouse telemetry workers, watch-samples and multiple HTTP executor threads. These tests used protocol clients. A live signed-in Unity and browser playthrough is still outstanding.

## Corrections discovered while playing

- The Act I route driver initially tried to cross a wall. I rerouted the input through the house front door and named that exit in the hint. A later driver attempted a second use while the circuit panel was still releasing focus. It now waits for player control before aiming again.
- The generator locker had a null investigator reference. A missing reference now resolves once on entry in Act II. The view faces the approach, the sides leave room to see Crane, and normal peek and reduced motion remain available. In the revised film look near 01:05 for Crane at the left edge, a loud breath and the meter response. Cover still lasts about 49 seconds on this route. The player can look around and suppress breaths, but some of that time is still spent waiting.
- A separate [storm stress run](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Storm-generator-retries.mp4) ended on the third catch after two normal retries. Direct storm pursuit now winds up for 0.34 seconds, cancelled by breaking contact. This does not replace the block check. The replacement film shows the flooded starter, catch at 01:09, Retry, the first burst, Escape and resuming work. In the power panel, hold support was used. This is not a manual timing score.
- The stair landing view still filled with trim on that catch. A subsequent camera correction swept the impact path against solid props as well as the level, raised the landing height and kept the gaze turning longer. The main Act III recording predates that last adjustment. Do not sign off every stair angle from that film.
- In the family memory the leading arm now settles toward the torso in addition to the head and gaze changes. This is a rig pose adjustment, not new finger geometry.

## Files in this pass

Under `Assets/_Project/Scripts` the affected areas are listed by filename. This workspace already contained other edits.

- AI — `CatchSequence.cs`, `CraneAnimation.cs`, `CraneFinale.cs`, `StalkerAI.cs`. Player — `PlayerHealthState.cs`, `DanielViewmodel.cs`. Interaction — `HidingSpot.cs`.
- Cinematics — `CourtyardIntervention.cs`, `CraneMemory.cs`, `FerryVoyage.cs`, `ShoreStride.cs`. Environment — `StormSettings.cs`, `TowerLettering.cs`.
- Story — `Boatman.cs`, `FamilyPhoto.cs`, `FinaleSettings.cs`, `WetFootprints.cs`. Drowned — `DoorKnocker.cs`, `DrownedManager.cs`. Lamp — `LampController.cs`, `LanternInteract.cs`.
- UI — `ConnectedMenu.cs`, `HideBreathBar.cs`, `IslandChart.cs`, `WatchCourse.cs`. MiniGames — `MiniGameRewards.cs`, `MiniGameScreen.cs`, `WatchInstrument.cs`. Network — `CloudSaveClient.cs`, `RunTracker.cs`. Editor — `CampaignDeviceChecks.cs`.
- Additional changes include the two matching production settings assets, script metadata, `docs/events.md`, `docs/story-beats.md`, server `Boards.java`, `BackendFinalizationIntegrationTest.java`, `coastguard.js`, `coastguard.html`, and `tools/connected/check.py` and `recovery.cjs`. No scene file edits or player save deletions in this pass.

## Player evidence

The main recordings include inputs and ordinary chapter handoffs. Act I was captured from a fresh offline New Game. Acts II–V ran together after Continue using that run’s Act II entry save, with one death and one Retry. This split allowed a second pass on the locker. It is not a single uninterrupted New Game session. Earlier trials that stopped remain documented in the [combined input record](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/checkpoint-inputs.txt).

| Act | Main recording | Checks |
|---|---|---|
| I | [First Light](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Act-1.mp4) · [inputs](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Act-1.txt) | Six beats. Ferry to dock, meal and radio, can before stairs, repair, transfer and separate ignition. The radio-to-ignition interval fell from 110.4 to 65.3 seconds on the recorded routes. |
| II | [Night Watch](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Act-2.mp4) · [inputs](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Act-2.txt) | Seven beats. Restored 65 litres, observed a figure, inspected the last print, made noise, entered cover, held breath and survived the knocks. The film runs 100.73 seconds including the outgoing transition. |
| III | [Storm](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Act-3.mp4) · [inputs](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Act-3.txt) | Eight beats. A separate [darkness replay](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/dark.mp4) continued from A3-B04, left the dynamo idle and triggered A3-B08 with four figures at the door. |
| IV | [Keeper’s Trail](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Act-4.mp4) · [inputs](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Act-4.txt) | Six beats. Investigated pages, radio, tape, ledger, key, locked room, photograph, revelation and last entry. The first recording still shows hands over closed eyes for a few frames. |
| V | [Until Dawn](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Act-5.mp4) · [inputs](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Act-5.txt) | Six beats. Entered the courtyard, powered the lamp, saw Crane move to the lure, reached dawn, approached the dock, watched Crane go into the sea, boarded, read the ledger and returned from credits to the menu. The first intervention angle is dark. |

The [five media checks](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/media.txt) cover complete video decoding and stereo level checks. The longest audio and video duration difference was about 2 milliseconds. These measurements do not certify dialogue intelligibility or lip sync. All 34 beat IDs occurred across the campaign and the optional route, 33 in the main route.

[Shore tracks](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/shore.csv) show 14 distinct initial positions below water, all reaching land and returning below water. No missing sample between the first and last observed frame of any track. The largest root movement in one frame was 0.0691 m or less. That does not measure finger contact, foot sliding, mesh penetration or visibility from every position. The first recording showed most of the retreat happened during the descent.

## Device observations

| Game | Observed campaign outcome |
|---|---|
| Circuit Runner | All three contacts and the exit restored the auxiliary circuit once. |
| Fuel Flow | An open supply leaked, then the repaired connection passed pressure testing. A single 60 L transfer consumed the can. |
| Mechanical Labyrinth | The production campaign uses four reserve wheels and shackle travel. Opening the reserve did not grant supplies automatically. The board version belongs to practice. A later edit keeps the readable physical tag but removes the copied solution from the lock interface. |
| Gear Factory | The empty train stalled. Correct engagement confirmed the canonical flooded starter once. Retry retained its failed state. |
| Power Rush | Partial output survived Escape. Starting again powered both watches. The real crank used hold assistance. Zero manual score is appropriate. The held route did not test full manual endurance. |
| Signal Escape | Off-station confirmation gave no evidence. A stable carrier unlocked the cellar signal once. |
| Lost Memories | Four repaired sections recovered the recording once. The separate STOP control established the recording. |

The six discrete campaign rewards each emitted one commit in the selected run. Power Rush applies work continuously and closed the two watches without an extra discrete inventory reward. See the individual input logs for outcomes. This is not exhaustive failure, retry and cancellation coverage of every possible puzzle state.

## Later replay evidence

- [Stair catch and Retry](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/CatchReplay.mp4) starts at the saved outage. The rear encounter around 47 seconds shows a red fall toward the stair wall, then the ordinary Retry button. The wall fills much of the view and the attacker briefly enters at the edge. This angle still needs owner review. [Input log](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/CatchReplay.txt)
- [Photograph replay](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Portrait.mp4) uses the earned upper-room checkpoint. The hands stay hidden through full closure, the print returns and the inspection releases control. [Input log](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Portrait.txt)
- [Revised finale](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/LastWatch.mp4) runs from the Act V entry save back to the menu with no deaths. A small live view shows the western shallows without taking the movement controls. Local light separates Crane’s silhouette from the courtyard during the intervention around 01:37. The first retreat inset started too early, showing mostly empty water at first. A delayed shot then missed the faster retreat on Continue. The final version waits for an actual figure to enter the frame. [Input log](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/LastWatch.txt)
- The optional cameras use an additional 512 × 200 or 1024 × 400 target only for the brief shot. The moon fill is a local unshadowed light. No scene lighting file or quality preset was changed. The [network evidence](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/connected.txt), [beat index](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/beats.tsv), [device receipts](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/services.txt) and [media inventory](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/clip-checks.txt) accompany the films.

- [Dawn checkpoint replay](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Return.mp4) starts from A5-B03. The fixed delay was replaced by checking when actors actually enter the shoreline view. Look around 00:37 for several figures in the water while Daniel is still upstairs. The same run completed the farewell, ledger and credits. [Input log](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Return.txt)

## Checkpoints and repeatability

[Restoration log](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/restores.txt) and [automated checks](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/checks.txt)

The isolated Editor restored 23 fresh and 23 earlier checkpoint samples. All 179 checks passed. The samples represent the latest saved version of each selected act and checkpoint pair. They exclude the finished ending. All 38 records with an explicit spawn logged 0.000 m and 0.0° differences at the logged precision. The eight chapter entry records have no stored spawn. Their 26.707 m and 180° readings compare the authored entry to an unused zero position and rotation. The test deliberately does not grade those as stored transforms.

The comparisons covered recorded health, meal, required inventory, door states, objective, held tool and stamina where present, storm time, archive state and finale presence. They accepted small runtime ticks in charge and fuel. They do not prove byte-identical saves or exclude additional inventory not in the source. Invalid mixed story flags were rejected, the depleted tank could not ignite, damage released the dynamo, and an active hold could not overwrite its checkpoint. The separate hardening suite included intentional write failure and corrupted-save fallback. No player profile was used for destructive tests.

The guidance fixture traversed 34 cursor states and five completed acts. Movement and AI passed 52 checks. The campaign verifier checked 34 beats, 29 objectives and six transitions. Manual Power Rush checks exercised rest, deliberate success, a wrong stroke, failure after eight bad inputs, assisted score isolation and a clean retry. These fixtures are separate from the filmed playthrough. The adverse-case fixtures can stage actors and equipment and are not proof of unaided player navigation.

The combined fixture passed torch and axe grips, crank interruption and Retry, Act II pursuit during refuelling, the sealed recorder, the reserve and storm/radio restoration. Its partial-fuel case initially failed because I invoked an Act I test after loading Act IV. The independent fresh Act I rerun passed. It checked wrong fuse placement, interrupted pouring, reloading the partial fill, consumption of exactly one can and a separate ignition action. The mechanical fixture uses the physical controls. It is distinct from the normal filmed Fuel Flow run.

## Performance

[Frame samples](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/timing.txt) were taken in the Mac Editor with the existing Mac quality setting, vSync 1 and target 60. Each row uses 450 rendered frames after warmup, with the game camera sent to 1280 × 720 or 1920 × 1080 while the batch host was 640 × 480. Mean FPS is 1000 divided by average frame time. The 1% low uses the average of the slowest five frames. Memory is sampled Editor process residency and managed memory, not total device or GPU footprint.

**Sustained 60 FPS remains unverified.** Act IV at 1080p showed the largest average shortfall. Act V had 14 figures in both samples. The Act III dynamo was open for all 450 device frames at each resolution. These timed samples did not cover a live hunt, a full thermal soak, or the temporary second camera in action. The films include pursuit and camera shots on a fixed simulation clock. The Editor repeatedly reported reduced punctual shadow resolution in its current atlas. These measurements cannot isolate the GPU cost of that warning. No quality reduction was applied to improve results.


| Checkpoint | Height | Mean FPS | 1% low | P95 ms | P99 ms | Worst ms | Editor RSS MiB | Managed MiB | Hunt / device frames |
|---|---|---|---|---|---|---|---|---|---|
 | A1-B03 | 720 | 60.0 | 59.3 | 16.759 | 16.827 | 16.903 | 1084 | 24 | 0 / 0 | 
 | A1-B03 | 1080 | 60.0 | 59.3 | 16.759 | 16.848 | 16.901 | 809 | 24 | 0 / 0 | 
 | A2-B03 | 720 | 60.0 | 52.8 | 16.786 | 16.959 | 21.067 | 606 | 26 | 0 / 0 | 
 | A2-B03 | 1080 | 60.0 | 58.8 | 16.787 | 16.819 | 17.556 | 464 | 24 | 0 / 0 | 
 | A3-B02 | 720 | 59.8 | 43.9 | 16.851 | 17.119 | 42.67 | 474 | 26 | 0 / 0 | 
 | A3-B02 | 1080 | 60.0 | 55.2 | 16.851 | 17.237 | 19.042 | 388 | 24 | 0 / 0 | 
 | A3-B04 | 720 | 60.0 | 55.1 | 16.867 | 17.043 | 21.055 | 444 | 26 | 0 / 450 | 
 | A3-B04 | 1080 | 59.8 | 40.6 | 21.945 | 23.105 | 29.589 | 366 | 26 | 0 / 450 | 
 | A4-B04 | 720 | 60.0 | 46.0 | 16.939 | 21.491 | 22.0 | 483 | 27 | 0 / 0 | 
 | A4-B04 | 1080 | 48.5 | 23.2 | 29.016 | 37.461 | 47.167 | 423 | 25 | 0 / 0 | 
 | A5-B01 | 720 | 60.0 | 44.9 | 17.148 | 21.866 | 22.757 | 454 | 27 | 0 / 0 | 
 | A5-B01 | 1080 | 58.5 | 28.4 | 22.387 | 28.504 | 48.014 | 191 | 26 | 0 / 0 | 

### Fresh Editor repeat

[Repeat timing](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/repeat.txt) and [reloaded state](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/repeat-restores.txt)

The same settings and checkpoints gave 58.2 FPS for IV and 60.0 for V at 1080p. The slower first pass remains material. No bottleneck was isolated to a particular script or GPU pass.

| Checkpoint | Height | Mean FPS | 1% low | P95 ms | P99 ms | Worst ms | Editor RSS MiB | Managed MiB | Hunt / device frames |
|---|---|---|---|---|---|---|---|---|---|
 | A4-B04 | 720 | 60.0 | 57.7 | 16.812 | 16.918 | 18.756 | 744 | 24 | 0 / 0 | 
 | A4-B04 | 1080 | 58.2 | 34.6 | 22.423 | 25.823 | 31.912 | 566 | 25 | 0 / 0 | 
 | A5-B01 | 720 | 60.0 | 56.7 | 16.786 | 17.069 | 18.69 | 494 | 27 | 0 / 0 | 
 | A5-B01 | 1080 | 60.0 | 58.4 | 16.802 | 16.883 | 17.613 | 404 | 25 | 0 / 0 | 

## Focused comparisons

Each pair uses its own gameplay clock. Times differ because the routes and encounters differ. Clips preserve the game audio.

| Sequence | Earlier film | Revised capture |
|---|---|---|
| Act 1 · Ignition | [Before](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Comparisons/1-Ignition-Before.mp4) | [After](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Comparisons/1-Ignition-After.mp4) |
| Act 1 · Landing | [Before](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Comparisons/1-Landing-Before.mp4) | [After](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Comparisons/1-Landing-After.mp4) |
| Act 1 · Route | [Before](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Comparisons/1-Route-Before.mp4) | [After](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Comparisons/1-Route-After.mp4) |
| Act 2 · Locker | [Before](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Comparisons/2-Locker-Before.mp4) | [After](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Comparisons/2-Locker-After.mp4) |
| Act 2 · Trail | [Before](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Comparisons/2-Trail-Before.mp4) | [After](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Comparisons/2-Trail-After.mp4) |
| Act 3 · Catch Retry | [Before](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Comparisons/3-Catch-Retry-Before.mp4) | [After](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Comparisons/3-Catch-Retry-After.mp4) |
| Act 3 · Dynamo | [Before](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Comparisons/3-Dynamo-Before.mp4) | [After](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Comparisons/3-Dynamo-After.mp4) |
| Act 4 · Recognition | [Before](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Comparisons/4-Recognition-Before.mp4) | [After](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Comparisons/4-Recognition-After.mp4) |
| Act 5 · Approach | [Before](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Comparisons/5-Approach-Before.mp4) | [After](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Comparisons/5-Approach-After.mp4) |
| Act 5 · Departure | [Before](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Comparisons/5-Departure-Before.mp4) | [After](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Comparisons/5-Departure-After.mp4) |
| Act 5 · Farewell | [Before](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Comparisons/5-Farewell-Before.mp4) | [After](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Comparisons/5-Farewell-After.mp4) |
| Act 5 · Protection | [Before](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Comparisons/5-Protection-Before.mp4) | [After](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Comparisons/5-Protection-After.mp4) |
| Act 5 · Retreat | [Before](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Comparisons/5-Retreat-Before.mp4) | [After](LIGHTHOUSE_PLAYER_REVIEW/FinalWatch/Comparisons/5-Retreat-After.mp4) |

## Human review still required

- [ ] Play without route knowledge. Check the house exit, lintel visibility, height guidance, reserve lock and last print.
- [ ] Review the ferry transfer, grips on each control, close locker encounter, stair impact, photo reveal and turnaround at the sea at full speed.
- [ ] Check the new shoreline and Crane angles on a dark display. Confirm cutaway timing, absence of distracting occlusion and ability to keep working the crank.
- [ ] Listen for dialogue and Foley overlap on the original mix, including the flooded-generator subtitle during the catch.
- [ ] Try a full manual Power Rush watch, repeated checkpoint interruptions, a signed-in campaign and an operator on a second device. Confirm assisted board separation.
- [ ] Confirm performance on target hardware before desktop release. No build, commit, push or merge was made for this pass.


---

## Historical appendix — earlier player review

The results and links below refer to the previous revision only.

# The LightHouse • Final player experience review

**Owner sign-off is pending.** The campaign runs below use automated keyboard and mouse input through Unity's Input System. This driver knows the layout, objectives, optimal controls and solutions. Its route proves reachability under those conditions. It cannot answer whether a newcomer would independently understand the game.

## Recordings for review

Each film is a contiguous part of one Editor session. Scene activation determines the split. The preceding film includes the outgoing chapter transition. The opening starts at the menu and Act V ends on return to the menu. The input timelines include button presses, interactions, device events and story milestones. Review the [encoded media checks](LIGHTHOUSE_PLAYER_REVIEW/media.txt), [beat times](LIGHTHOUSE_PLAYER_REVIEW/beats.tsv) and [service receipts](LIGHTHOUSE_PLAYER_REVIEW/services.txt).

| Act | Film | Input timeline | What to look for |
|---|---|---|---|
| I | [First Light](LIGHTHOUSE_PLAYER_REVIEW/Act-1.mp4) | [Inputs](LIGHTHOUSE_PLAYER_REVIEW/Act-1.txt) | Ferry gestures, empty exploration view, first climb, spare and cartridge C, copper path, shed fuel, pressure test, valve and ignition |
| II | [Night Watch](LIGHTHOUSE_PLAYER_REVIEW/Act-2.mp4) | [Inputs](LIGHTHOUSE_PLAYER_REVIEW/Act-2.txt) | Footprints, reserve tag and shackle, cover, dimming lamp and knocking |
| III | [The Storm](LIGHTHOUSE_PLAYER_REVIEW/Act-3.mp4) | [Inputs](LIGHTHOUSE_PLAYER_REVIEW/Act-3.txt) | Starter gears, pursuit, dynamo and leaving the handle to hide |
| IV | [The Keeper’s Trail](LIGHTHOUSE_PLAYER_REVIEW/Act-4.mp4) | [Inputs](LIGHTHOUSE_PLAYER_REVIEW/Act-4.txt) | Radio lock, tape seams, ledger, key, recognition and final entry |
| V | [Until Dawn](LIGHTHOUSE_PLAYER_REVIEW/Act-5.mp4) | [Inputs](LIGHTHOUSE_PLAYER_REVIEW/Act-5.txt) | Courtyard, climb, intervention, sunrise, farewell, boat, ledger and credits |

The recorder used a dedicated profile in an isolated copy. It rendered the game camera at 1280 × 720 on a 30 Hz simulation clock with the Unity stereo mixer, converting screen-overlay canvases to camera space during readback. This preserves game time. Video frame rate and simulation timing cannot be used as performance measurements. The route uses in-game controls and automated target selection. No developer grants or beat completion calls were used for the campaign films. Diagnostic fixtures below are separate.

The revised run recorded 33 unique beats in one New Game to credits journey. [Optional darkness replay](LIGHTHOUSE_PLAYER_REVIEW/Optional-darkness.mp4) used normal Continue from an earned storm save and added A3-B08. Together the two routes reached all 34 beats. Both long runs included a catch at the same lower stair after testing the generator. Retry preserved the failed restart and led back to the dynamo. A no-death escape and fresh-player difficulty still need review. Circuit Runner, Fuel Flow, Mechanical Labyrinth, Gear Factory, Signal Escape and Lost Memories each emitted one completed and one reward_committed observation. Power Rush delivered partial work in the storm and closed at dawn without awarding a separate puzzle win. The tests did not exhaustively replay every successful reward.

Useful review points in the revised films include the Act I fuse test at 01:58, Act II cover around 00:57, Act III catch at 01:10 and Retry at 01:12, and Act IV key confirmation near 02:13. The photograph commits at 02:31. In Act V the flood starts at 00:30, intervention at 02:16, dawn at 03:09 and the dock farewell near 03:41. Input timeline prefixes are local to the film. Embedded simulation and real-time values belong to the capture process.

## Changes from the first pass

- The first repair screen still requested a new cartridge after seating it. The fuse title now follows the spare and slot states, then asks for all three contacts and the square terminal. During automatic closure the feedback names the contact being closed. WatchCourse also tells the player to pressure-test the hose before opening the valve.
- In the first Night Watch run the player stayed in the locker for about 37 seconds before A2-B05. The bright beam was preventing movement. The existing reserve indicator now uses the live fuel amount and configured weakening threshold while safely waiting inland. Threats take priority. The timing, hearing rules and fuel economy are unchanged.
- A missing path could hide the floor direction along with the next turn. The chart now derives the destination floor separately. Distance and diamond still require a valid path. During the final climb a closed door and the balcony's horizontal position could incorrectly send Daniel back downstairs. Entrance guidance now checks elevation too.
- In the initial key sequence the unlocked confirmation and Hold to turn key appeared together. The control now clears on the opening frame and releases the hand once. The existing lock owner still handles the action.
- Boatman presentation avoids restarting a seated clip already playing or blending in. Crane's gait ignores residual agent velocity when his root stops. Planted boots blend out at the end of a step for Crane and nearby Drowned. The axe grip retains a stable roll reference if the handle approaches alignment with the forearm. Equipment models, fingers, viewmodel art and gameplay timing were preserved.

## Realism and environment

The first pass showed the seated Boatman, an unobstructed exploration view, the photograph held with both hands and Thomas turning toward the sea. Separate equipment checks covered the hidden idle pose, lens origin, axe attachment and strike. Review [equipment frames](LIGHTHOUSE_PLAYER_REVIEW/grips) separately. Diagnostic stills use their fixture camera and may differ from the campaign footage. The block sample measured 9.2° off the support axis at the left grip. The close-ups cannot rule out all finger intersections. The tests did not establish complete lip sync or contact from every angle.

The [second-run actor trace](LIGHTHOUSE_PLAYER_REVIEW/shore.csv) contains 14 distinct submerged starts. Each root rose from Y -2.96 m to at least Y 0.15 m, and all final samples were at or below Y -2.95 m. The largest movement between adjacent recorded frames was 6.90 cm. No per-actor frame gaps were observed. Travel ranged from 43.6 to 71.1 m. The trace uses the continuous frame number across acts. This tests movement continuity and submersion, not individual toes, mesh intersections or every possible camera angle.

The player is often looking at the dynamo during the intervention. A committed protection beat and the later farewell cannot establish that the protective movement is easy to see. Review visibility before accepting the sequence. The initial scene audit found the cellar warning plaque and distinct stair, room and lantern landmarks. A complete set of readable numbered landing signs was not found. No new sign system or scene edits were introduced. The 25 interior route assertions do not measure sign readability.

## Adverse cases

See [regression output](LIGHTHOUSE_PLAYER_REVIEW/regression.txt), [restore assertions](LIGHTHOUSE_PLAYER_REVIEW/restores.txt) and the film timelines.

- The initial keyboard and mouse run rejected an open fuel line, a wrong lock code, an empty gear train and an off-station receiver. It completed the starter test with a flooded engine, included one real catch, used Retry and continued through credits. Tested cases do not cover every puzzle failure permutation.
- The isolated tests checked an empty tank, damage during the dynamo, catch during an active popup, Retry, refuelling under pressure, and interaction with the sealed recorder. These tests use fixture positions, controlled resource states and a catch event in the popup case. The actual campaign catch is independent evidence.
- All 179 assertions passed across 23 earlier and 23 fresh checkpoint files. Compared saved progress, supplies, health, stamina, equipment, fuel, charge, selected repair and evidence flags, doors and Drowned counts where applicable. Of 46 loads, 38 had saved positions. Eight act starts use authored spawns and have no saved position. Their raw origin differences are excluded from position matching. Slot backup and failed-write checks also passed. Unversioned legacy saves, every partial device state and precise mid-chase resumption remain outside this sample.
- Story contract checks covered 34 IDs, six transitions and 29 objectives. The guidance test checked 34 cursor states. A single route need not fire the optional darkness warning.

## Connected Survival

[Spring Boot tests](LIGHTHOUSE_PLAYER_REVIEW/network/maven.txt) passed 24 tests. [Protocol clients](LIGHTHOUSE_PLAYER_REVIEW/network/network.log) used real loopback REST, WebSockets and isolated PostgreSQL. The run exercised companion approval, assistance, distress, challenge results, duplicate protection and 16 boards. Across 450 requests the median was 5.06 ms and P95 was 20.12 ms. See [worker samples](LIGHTHOUSE_PLAYER_REVIEW/network/workers) and [database estimates](LIGHTHOUSE_PLAYER_REVIEW/network/dbcounts).

The first [recovery attempt](LIGHTHOUSE_PLAYER_REVIEW/network/recovery.log) aborted. The [retry](LIGHTHOUSE_PLAYER_REVIEW/network/retry.log) passed. A [separate restart](LIGHTHOUSE_PLAYER_REVIEW/network/restart.txt) stopped the server, confirmed its port was unavailable, then restored the service with the same database and signing secret. Clients verified revocation, re-login, slot versions, profile, radio and WebSocket room recovery. The offline campaign and server tests ran separately. No signed-in Unity restore from a remote payload or two-human challenge race was demonstrated.

## Editor performance

The Mac quality preset remained in use with VSync 1 and target 60. The host was 640 × 480. Each camera target was 1280 × 720 or 1920 × 1080, with 45 warmup frames and 450 measured intervals. Each row had 450 camera callbacks. The slowest five intervals define the 1% low through the reciprocal of their mean. P95 and P99 use nearest rank. RSS and managed heap are sampled peaks every 45 frames, excluding unmeasured peaks and dedicated GPU accounting. [Raw intervals](LIGHTHOUSE_PLAYER_REVIEW/timing.txt) include GC counts. The last column counts frames in Hunt or Climb and frames with a device open. The 720p pursuit row captured 35 frames of that state while the later 1080p row captured all 450. Compare the rows with that difference in mind.

| Snapshot | Height | FPS | 1% low | P95 ms | P99 ms | Worst ms | RSS MiB | Managed MiB | Hunt / device frames |
|---|---|---|---|---|---|---|---|---|---|
| A1-B03 | 720 | 60.0 | 55.3 | 16.819 | 17.052 | 20.31 | 799 | 24 | 0 / 0 |
| A1-B03 | 1080 | 60.0 | 59.3 | 16.797 | 16.834 | 16.879 | 268 | 24 | 0 / 0 |
| A2-B03 | 720 | 60.0 | 53.2 | 16.84 | 17.024 | 21.081 | 590 | 26 | 0 / 0 |
| A2-B03 | 1080 | 60.0 | 58.6 | 16.834 | 16.923 | 17.201 | 372 | 24 | 0 / 0 |
| A3-B02 | 720 | 59.9 | 50.3 | 16.925 | 17.017 | 31.178 | 484 | 26 | 0 / 0 |
| A3-B02 | 1080 | 60.0 | 54.6 | 16.826 | 17.599 | 19.474 | 326 | 24 | 0 / 0 |
| A3-B04 | 720 | 60.0 | 58.1 | 16.835 | 16.887 | 18.309 | 421 | 26 | 0 / 450 |
| A3-B04 | 1080 | 60.0 | 57.5 | 16.834 | 16.935 | 18.086 | 363 | 26 | 0 / 450 |
| A4-B04 | 720 | 60.0 | 59.0 | 16.83 | 16.919 | 17.0 | 493 | 27 | 0 / 0 |
| A4-B04 | 1080 | 60.0 | 58.3 | 16.858 | 16.995 | 17.328 | 402 | 25 | 0 / 0 |
| A5-B01 | 720 | 60.0 | 58.9 | 16.854 | 16.912 | 17.131 | 451 | 27 | 0 / 0 |
| A5-B01 | 1080 | 60.0 | 59.0 | 16.844 | 16.896 | 17.031 | 377 | 26 | 0 / 0 |
| Pursuit | 720 | 60.0 | 58.3 | 16.837 | 16.954 | 17.457 | 347 | 26 | 35 / 450 |
| Pursuit | 1080 | 59.8 | 44.4 | 16.829 | 17.917 | 38.362 | 267 | 26 | 450 / 450 |

The 1080p pursuit window reached 38.36 ms, with a 44.4 FPS low. The 720p storm window reached 31.18 ms and included one generation-zero collection. Collection timing and CPU/GPU attribution were not isolated. The Editor also logged shadow atlas downscaling. No quality preset was reduced for testing. Both pursuit windows used the working dynamo fixture, including the approach before pursuit. The finale had 14 active figures. Other stations ran during the filmed route without dedicated real-time profiles. This is short-window sampling. Sustained 60 FPS, thermals, full-scene loads and standalone Windows and macOS performance remain unverified.

## Human review checklist

- [ ] Have a new player explain each destination, reason, control and result without prompting. Record wrong floors, missed landmarks, idle waits and any hints given.
- [ ] Observe all seven stations without supplying puzzle solutions. Check how the player responds to a wrong answer, interrupted work and Retry.
- [ ] Review hands and wrists in motion, Boatman conversation, father recognition, protection and shoreline footfalls at normal speed.
- [ ] Check the voice mix, subtitles and transition timing across the five films. Verify signed-in cloud restore on the actual game client.
- [ ] Obtain explicit owner approval before closing human acceptance.

No standalone build, purchase, commit, push or merge was performed.
