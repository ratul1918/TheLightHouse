# The LightHouse dynamic environment polish

## Architecture and morning arrival

The production scenes already contained an atmosphere component, directional light, five URP volumes, the Harrow Sky and Harrow Sea materials, and coastal rain. All five atmosphere components had an empty settings reference. The dusk timer, storm controller and dawn countdown also wrote overlapping scene properties. The scenes now bind the same atmosphere settings asset and each uses one atmosphere controller to apply presentation. The dusk timer still owns the missed-beacon warning, while the finale countdown still owns the threshold that authorizes first light.

Daniel arrives at 06:00 in warm, low-angle light with cool shadows, light coastal fog and low ocean swell. The Boatman still gives the recorded warning to light the beacon before dark. The project brief, Act 1 script, game overview and beat contract reflect the new arrival time. The beat IDs, triggers, dialogue recordings and first-light objectives are retained.

## Story progression and district lighting

| Act | Fictional progression | Presentation |
| --- | --- | --- |
| 1 | 06:00 ferry → 08:30 dock → 12:30 meal → 16:30 radio | Warm horizon, then clearer daylight. Cooler late-afternoon clouds gather over the approach to first light. |
| 2 | 16:30 entry → 18:15 low fuel → 19:30 shanty → 21:30 footprints | Golden-hour shadows give way to blue twilight. Drizzle begins with the footprints and coastal wind and swell increase. |
| 3 | 23:00 storm front → 00:00 generator failure | Dense cloud, cold directional light, peak rainfall, rough swell and the strongest lightning. The existing generator controls electric lights, and the lamp and dynamo control beacon recovery. |
| 4 | 03:00 investigation → 04:42 after Crane's final entry | Residual rain, cool fog and sparse thunder. Existing practical fixtures and a less aggressive night grade keep tools and scene details visible. |
| 5 | 04:42 predawn → 05:39 countdown → 06:00 first light | Heavy predawn cloud and rain ease during the countdown. The sunrise blend begins at A5-B04 and sets the light for the shoreline and ferry. |

Blends run for the configured number of gameplay seconds only after a milestone is authorized. Waiting or exploring can finish a blend but cannot choose the next milestone. The Act 3 rain and wind may vary within 12% of the authored values when a storm message arrives. The network transport and existing offline fallback are retained.

## Sky, rain, wind and thunder

A scene-local instance of the existing Harrow Sky material blends exposure, color, cloud cover, cloud drift, sun glow and lunar visibility. The directional light follows the configured angle. The sky's lightweight noise shader and the scene fog supply most of the outdoor atmosphere. No realtime environment-probe refresh is scheduled.

Coastal Rain uses one player-local emitter with world-space particles and up to 320 live drops. Rain trails shift with wind. The shared room resolver recognizes the dock, cliff path and shoreline as outdoor, and a short-interval upward ray checks for actual overhead shelter. Inside shelter the emitter clears old particles and stops, while the indoor rain loop can continue. Rain density follows the existing low, medium and high quality selectors and the reduced-storm option.

Each flash uses an authored random interval scaled by storm intensity. Thunder is scheduled using the configured strike distance and speed of sound. The soundscape chooses the indoor or outdoor cue on arrival. Act 3 applies the existing noise mask at that point. The reduced-storm option lowers the flash at its source. Storm cloud, sky and light brightness are independent from lamp-health calculations.

## Ocean, flooding and wet surfaces

The existing Harrow Sea shader scales swell, normal chop and shoreline foam with the authored sea state. Wave phase is continuous through the blend. The shader changes water presentation and leaves colliders, navigation and the Act 5 flood surface authority in place.

The existing coastal ground shader receives normalized wetness across the campaign. Compatible dock boards and pilings receive bounded smoothness through renderer property blocks. Original materials, texture imports and character assets are retained. The passes use the existing Crane actor and emission assets. The story does not request a new visual form or combat phase.

## Environmental audio

The existing AudioMixer, room acoustics and cue catalog handle continuous sea, wind, gulls, rain, calm and birds. The atmosphere supplies gain targets and the soundscape updates active loops through the existing fade controls. Interior rooms use a muted sea bed and the interior rain and thunder variants. Existing music, dialogue, footsteps and enemy-noise publishers retain their routing. This phase uses the shipped audio assets.

## URP profiles and quality

The five existing URP volumes crossfade between milestones. Their ACES, white balance and bloom settings are retained. Updated exposure and contrast preserve more of the night midtones, and grain and vignette are lower. Existing bright emitters remain the bloom sources. Low and medium quality reduce the rain budget and turn off nonessential point-light shadows, while retaining directional and selected practical shadows. High quality allows the authored point-light shadows.

## Save, Retry and scene authoring

Scene initialization chooses the act's opening preset before it renders. Continue and Retry resolve the correct milestone from the existing mission flags and the generator state. A restored milestone applies immediately, without replaying its blend or adding a save-data field. Saving during the canonical predawn countdown retains its existing countdown behavior. After first light, a reload opens on the sunrise state.

`ApplyGraphics1` reloads the shared atmosphere and volumes after opening each scene and binds its existing sun, wind, rain and storm components. `ReferenceWeatherAuthoring` authors the emitter at rest. The Act 1 and Act 5 scene builders attach the timer and countdown for gameplay only. The production scene edits are limited to the atmosphere and rain bindings. Scene regeneration was kept separate from the production working tree.

## Rendered Play Mode evidence

Captured using the production scenes and the in-game camera in an isolated Unity project copy. The environment fixture stages some beat inputs to cover each lighting state, while the opening ferry, generator failure, dawn threshold and restored scene entry use their runtime paths. The investigation capture comes from the separate input-driven Act 4 regression.

| Capture | Scene |
| --- | --- |
| [Opening dawn](docs/reference-previews/dynamic-environment/01-opening-dawn.jpg) | New Game ferry entrance |
| [Daylight](docs/reference-previews/dynamic-environment/02-daylight.jpg) | Island approach |
| [Sunset](docs/reference-previews/dynamic-environment/03-sunset.jpg) | Act 2 coast |
| [Night rain](docs/reference-previews/dynamic-environment/04-night-rain.jpg) | First drizzle after the footprints |
| [Midnight storm](docs/reference-previews/dynamic-environment/05-midnight-storm.jpg) | Peak storm during a lightning strike |
| [Generator failure](docs/reference-previews/dynamic-environment/06-generator-failure.jpg) | The existing generator housing after its electrical lights go out |
| [Quiet investigation](docs/reference-previews/dynamic-environment/07-quiet-investigation.jpg) | The *Marguerite* evidence reader in Act 4 |
| [Predawn](docs/reference-previews/dynamic-environment/08-predawn-finale.jpg) | Act 5 courtyard approach |
| [Final sunrise](docs/reference-previews/dynamic-environment/09-final-sunrise.jpg) | Coastal view after A5-B04 |
| [Morning ferry](docs/reference-previews/dynamic-environment/10-morning-ferry.jpg) | Departure after the shoreline farewell |

## Performance and validation

Unity 6000.6.6f1 ran on an Apple M3 with 8 GB of unified memory. The environment fixture uses accelerated time and explicit screenshot renders. Representative standalone FPS, frame pacing and memory profiling remain open.

| Check | Result |
| --- | --- |
| Environmental Play Mode | 38 assertions passed, including 06:00 New Game, phase interpolation, stable exploration weather, the live generator blackout, rain shelter, low and reduced settings, delayed thunder masking, bounded remote tuning, first-light retreat, sunrise reload and morning ferry seating. |
| Scripted campaign regression | 34/34 canonical beats, 29 objectives and six transition checks passed. The death and Retry probe and the epilogue and ending checks passed. |
| Movement and enemy regression | All tests passed. |
| Input-driven mini-games | The failed generator restart, rhythm and accessible crank, and Act 4 investigation through the diary checkpoint passed. |
| Scene regeneration | Main Menu and all five acts rebuilt in the disposable project. The regenerated Act scenes each retained one atmosphere owner with the correct settings, directional light, Dawn volume and rain emitter. |
| Compilation | The Unity runs reported zero C# compiler errors. |

Validation wrote saves to a distinct Unity product profile in the disposable project. Runtime logs are `/tmp/lh-environment-final.log`, `/tmp/lh-environment-regression.log` and `/tmp/lh-environment-minigames.log`. The regeneration log is `/tmp/lh-environment-rebuild.log`.

## Remaining visual work

The daylight pass makes the tower and route easier to see, and it exposes simplified shoreline geometry and a few hard edges in the approach. The generator still uses its existing placeholder housing. Wetness covers the coastal ground and dock. Rain is suppressed in enclosed rooms, including at their windows. The dormant Crane form was reviewed through its bindings. The fixture rendered the ferry departure after the existing farewell. The requested hand-posture report was absent from the workspace, so the review used the current pickup implementation and the existing Daniel integration and mini-game reports.

## Change inventory

- Environmental contracts and handoff in `AGENTS.md`, `docs/chapter1-script.md`, `docs/game-overview.md`, `docs/story-beats.md` and `docs/events.md`.
- Runtime presentation in `AtmosphereController`, `AtmosphereSettings`, `ReferenceRain`, `StormController`, `WetLookController`, `CampaignSoundscape` and `RoomAcousticsZone`.
- Save, gameplay-timer and settings integration in `SaveSystem`, `DuskTimer`, `DawnController`, `GameEvents`, `GameSettingsManager` and `ServerDirectorApplier`.
- Authored rendering in the five Act scenes, the atmosphere settings, five existing URP profiles, Harrow Sky and Harrow Sea.
- Scene generation and QA in `ApplyGraphics1`, `CinematicVolumeSetup`, `ReferenceWeatherAuthoring`, the Act 1 and Act 5 builders, and `EnvironmentCampaignValidation`.
- The working tree contained existing campaign, environment, character and prop changes. This pass updates the listed bindings and components in place.

## Manual verification

1. Start a new test campaign in a separate save profile. Check the ferry view, keep the lantern objective and timer, then play through the dock, meal and radio stages.
2. In Act 2, compare outdoor light before low fuel, after the cellar shanty and after footprint inspection. Hold one milestone briefly to check that the sky does not advance unaided.
3. In Act 3, compare the weather before and after the generator fails. Walk through a doorway, toggle reduced lightning and rain with F8, and Retry the generator checkpoint.
4. In Act 4, check the radio, recorder and evidence in the eased weather. Confirm the early stages of Act 5 stay dark, then sustain the beacon through the canonical dawn authorization.
5. Follow Crane to the shoreline and check the returning ferry and ledger in morning light. Continue from the saved first-light checkpoint and compare the sky.
6. To run the focused environment fixture in batch Play Mode, copy the project, give the copy a distinct Unity product name ending in ` Environment QA`, and invoke `TheLightHouse.Editor.EnvironmentCampaignValidation.Run` with `-batchmode -executeMethod`. The fixture writes a New Game save and captures to `evidence/campaign-environment`.
