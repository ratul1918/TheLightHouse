# The LightHouse supernatural campaign activation

December 2, 2026. Unity 6000.6.6f1, local production worktree. The shared Crane profile now enables the approved **A3-B04** reveal. A3-B04 also persists as an Act 3 mission checkpoint. The campaign retains its 90-second storm and 75-second finale healthy-beacon requirements.

## Production trigger and implementation

Act 1 retains its dormant source actor and Act 2 presents normal Crane. Generator failure commits A3-B02. The existing A3-B04 condition then requires a Drowned advance while the lamp is failing or extinguished. The existing reveal plays the positional broken lullaby, briefly emits local mist and selects the supernatural renderer and Animator on the same gameplay actor. The applied form switches Crane's breathing to the existing processed loop. The default settings keep the momentary ice-blue eye flare. Reduced Flashing suppresses the flare and cuts the mist from 12 particles to four. The live transition preserves player control and runs even when Crane is off-camera.

Continue restores the failed generator and normal Crane from A3-B02. A3-B04 uses the authored Act 3 entry stance, restores the supernatural form from the committed flag, and remeasures the 90 seconds of healthy light. Later snapshots carry the flag through the photograph, protective intervention and farewell. Older saves without the flag restore normal Crane. [Story beats](docs/story-beats.md) · [Event and save contracts](docs/events.md)

## Visual and animation review

The existing dark coat-and-skin material uses smoothness 0.42, up from 0.36. The Unity asset authoring command uses the same value. The new finish produces a narrow highlight along the shoulders and coat folds. The base eye emission, weather lighting, both Humanoid rigs, 17,450- and 8,799-triangle LODs and shared animation clips were reused.

The rendered Act 3 comparison shows a distinct silhouette. Under authored blackout lighting, the eyes and edge silhouette remain visible from the staged courtyard camera, while the coat front drops close to black. Full-speed foot contact, root travel, shoulder and finger weighting, coat clippings across locomotion, and close-range flashlight and beacon passes still need broader review.

- [Act 3 normal Crane, comparison lighting](docs/reference-previews/crane-activation/01-act3-normal.png)
- [Act 3 supernatural Crane, comparison lighting](docs/reference-previews/crane-activation/02-act3-supernatural.png)
- [Act 3 supernatural Crane in authored blackout lighting](docs/reference-previews/crane-activation/03-act3-blackout.png)

## Pursuit and defensive combat

The final focused fixture passed 72 checks in Play Mode on the regenerated scenes. The actor began as normal Crane with one AI and one NavMeshAgent. At the closed and unlocked Act 3 balcony door, supernatural Crane accepted a staged sound, opened the door through the existing AI and walked to the opposite side. The probe staged his starting stance near the landing. In the staged hit check, Crane accepted a heavy hit in supernatural form, retained its stagger across a form swap and recovered through the existing timer. The Act 2 pickup already persisted in inventory, but Act 3 lacked the player equipment components. Act 3 now binds the existing equipment, camera, held prefab and combat on the player, using the same 2 toggle and G shove as Act 2. There is still one world pickup in Act 2. A separate courtyard Play Mode probe exercised both forms on the same gameplay actor. It used the existing equip, holster and right-mouse block inputs. The existing block absorbed a test hit and spent stamina. The probe started the existing attack coroutines from a staged stance and observed the real collision queries. Solid cover intercepted the swing. Light attack, heavy attack and shove spent stamina and durability, applied the correct stagger cue, and let Crane recover alive. Live defensive input under pursuit, escape after stagger and continuous player-led pursuit through storage and the lower stairs remain open.

## Act 3 survival, Act 4 protection and Act 5 finale

The focused fixture observed generator failure through the generator's own logic, then staged the darkness event to check the approved reveal, one positional hum across duplicate messages, the darkness save and the disabled configuration. It loaded Act 4 in supernatural form and staged the photograph during an active hunt. The authoritative state ended the hunt and suppressed hostile catch while the visual remained supernatural. In Act 5, the fixture restored supernatural Crane and found all 14 Drowned. A staged intervention beat started the protective route, and the existing agent moved and published the lure. The staged dawn cue then released the agent to the shoreline sequence. The authored shoreline trigger requested the farewell, moved the actor to the water pose and retired him after the final audio. All 14 Drowned retreated.

A completed-save restore previously stopped the finale agent while its actor could still appear. Restore now deactivates Crane at A5-B06. An independent run used the real completed campaign save with the normal Continue path and confirmed the Ending state with Crane already inactive. The earlier A5-B04 save restores the shoreline sequence and supernatural form.

## Finale hold-to-crank timing

The previous 1.8-second assertion sampled charge after releasing Interact and waiting another 70 milliseconds. The finale drain is 0.045 charge per game second. The accessibility gesture first waits for the crank's 0.27-second tap window, then the dynamo accelerates at 0.45 per second. At the authored 0.16 charge gain rate, those values predict closely balanced gain and drain over the old sample window when starting at rest. The released interval itself consumes about 0.00315 charge, before any extra frame. The fixture now starts the same 1.8-second measurement after the crank receives Interact, confirms the input remains held and compares charge at the last held sample. It logs the released sample and largest frame step for diagnosis. Production charge, drain, stamina and input handling use the existing values.

Three targeted Play Mode runs on separate campaign saves passed. The third held sample rose from 0.32867 to 0.33120 in 1.800 seconds. Charge then fell to 0.32845 by the old post-release sample point, reproducing the old assertion's failure in a run where the accepted hold had recharged the lamp. The largest measured frame step was 12 milliseconds in that run.

## Audio

The focused checks confirmed one positional reveal cue, the switch to processed breathing, a switch back to human breathing, and cleared mist on restoration. SpatialAudio continues to replace the outgoing owned loop. Runtime trigger and routing checks cover the clips as Unity assets. Subjective listening for reveal, pursuit and farewell balance remains open.

## Continuous campaign and regressions

A fresh isolated profile reached the credits in one Unity Play Mode session. The driver used the normal menu controls and Unity Input System events for travel, equipment, reading and interaction. It used a real Act 3 Retry and Main Menu Continue during Acts 2 and 4. The storm-to-credits route did not inject story signals, warp the player or change the story timers. The run began before the Act 3 axe binding and completed-save retirement fixes. Those follow-up changes have separate checkpoint and authoring checks. [Campaign input trace](docs/reference-previews/crane-activation/campaign-trace.txt)

| Segment | Input-driven result |
| --- | --- |
| Act 3 | Generator failure at 369.5 game seconds. Live Crane caught Daniel near the generator. Retry resumed the failure checkpoint. Darkness committed naturally at 413.3 seconds and switched to supernatural Crane. Real rhythm strokes, stored charge and hiding sustained the storm. The game advanced to Act 4. |
| Act 4 | Read both logbook clues, worked the radio and cellar recorder, opened the ledger, unlocked Crane's quarters and inspected the family photograph. A4-B05 committed at 621.5 seconds. Continue restored protection and the supernatural form. Reading the diary advanced to Act 5. |
| Act 5 | Restored supernatural Crane. The first finale intervention began at 783.8 seconds. Crane reached his protective destination and the intervention committed at 791.7 seconds. The game authorized dawn at 836.7 seconds after the healthy-beacon and protective gates. The shoreline farewell committed at 886.0 seconds, and the ferry ledger and credits committed at 899.5 seconds. |
| Ending save | The saved mission was Act 5 at A5-B06 and carried A3-B04 along with the photograph and dawn flags. The run recorded exactly one Act 3 reveal hum. |

### Rendered continuation

The graphics-enabled run loaded the actual A5-B04 save from the input run through Main Menu Continue and reached the credits again. The first-person camera used authored lighting. The pier stance puts Crane at a distance, so these frames document composition and timing. [Approach into the shoreline sequence](docs/reference-previews/crane-activation/07-live-shoreline.png) · [Farewell in progress](docs/reference-previews/crane-activation/08-live-farewell.png)

### Automated regression

| Check | Result |
| --- | --- |
| Scene regeneration | Main Menu and all five acts regenerated in an isolated project. The Act 3 player uses the new binding generated by the existing gameplay prop pass. |
| Scripted campaign | 34 of 34 canonical story beats, 29 objectives, six transitions, death and Retry, and the ending and epilogue passed on the regenerated scenes. |
| Movement, interior routes and saves | 51 of 51 movement and AI checks, 25 of 25 interior route checks and save hardening passed. |
| Atmosphere | All 44 assertions passed on the regenerated scenes, including blackout, rain shelter, thunder masking, dawn, retreat and ferry boarding. |
| Focused Crane | 72 checks passed on the regenerated scenes. The fixture verified Continue from before and after darkness, after the photograph, after dawn, and after the completed ending. It also covered the disabled profile, two routed breaths, one active Animator, balcony traversal, stagger continuity, lure, kneel and retirement. |
| Defensive courtyard probe | 34 staged combat and equipment checks passed across the two forms. |
| Input-driven interactions | The first broad run passed 12 of 13 cases. The axe pickup probe sampled before the hand finished its authored retraction. The probe now checks inventory and world pickup immediately, then observes the hand until its configured retraction deadline. The separate graphics-enabled retest passed. The corrected broad suite then passed all 13 cases in one run. |

### Remaining verification

Close-up animation deformation remains open across locomotion, defense and the shoreline. The regenerated-scene graphics probe stalled in Unity's shader compiler at the first new close-up. The rendered courtyard comparisons and real dawn continuation are retained above. Headless checks can observe animation state, but visual contact and water intersection still require the rendered review. Subjective listening remains open.

## Modified files

- Production profile and default in `Crane Form Settings.asset` and `CraneFormSettings.cs`.
- Stable darkness checkpoint and retirement on completed-save restore in `SaveSystem.cs`.
- Act 3 axe equipment binding in `Act3.unity` and `GameplayPropScenePass.cs`, with coverage in `GameplayPropValidation.cs`.
- Coat finish in `Boss Coat and Skin.mat` and `CraneBossAssets.cs`.
- Editor checks in `CraneEncounterValidation.cs` and `MiniGameValidation.cs`.
- Event and story contracts, master handoff, prior encounter report and the Unity evidence above.

## Manual verification

Start from a clean profile. Reach Act 3 normally and confirm that the restart fails, the generator-failure checkpoint has normal Crane, and the appearance changes only once after a Drowned advance in darkness. Visit the pause menu and Continue after darkness. Check for the supernatural form, a failed generator and absence of a second reveal. Compare the normal and Reduced Flashing options with separate saves so each can observe the live cue.

Use the fire axe and nearby hiding spots while testing the generator, storage, stairs and lantern routes. Bank 90 healthy seconds using rhythm or accessible cranking, read the Act 4 evidence and inspect the family photograph. Continue from that checkpoint, then read the diary. During Act 5, count 14 Drowned, watch for Crane's intervention, maintain 75 healthy seconds, and Continue after dawn. Walk to the shoreline, observe the kneel and sinking, board the ferry and close the ledger to view the credits.
