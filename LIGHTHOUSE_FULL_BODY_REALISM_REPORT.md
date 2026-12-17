# The LightHouse — full-body movement and physical animation

[Open the 15 interactive comparisons with audio](docs/reference-previews/full-body/index.html) · [Editor evidence](docs/reference-previews/full-body/validation.txt) · [Rig and clip inventory](docs/reference-previews/full-body/body-assets.txt)

**Status, 17 December 2026.** Implemented in the Unity working copy. Human visual and listening approval remains open. The timing results cover short Editor runs. No standalone builds, source scene changes, commits, merges or pushes were made.

## Motion review

Select Before, After or Compare. The left half is the previous game and the right half is the revision. Compare plays the revised recording once, so voices and ambience never double. Each separate view plays its own mix. Seek markers, slow motion and frame stepping are available. Later scenes reveal the ending.

| Direct comparison | What to inspect |
|---|---|
| [01 Walking](docs/reference-previews/full-body/01_Daniel_Walking-compare.mp4) | Dock start, counter-swing and stopping at 4 m/s walking speed |
| [02 Running](docs/reference-previews/full-body/02_Daniel_Running-compare.mp4) | 7 m/s sprint, raised wrists and recovery |
| [03 Looking down](docs/reference-previews/full-body/03_Daniel_Looking_Down-compare.mp4) | Jacket edge, bandaged hands, trousers and boots |
| [04 Stairs](docs/reference-previews/full-body/04_Daniel_Stairs-compare.mp4) | Descending to the cellar and landing |
| [05 Door](docs/reference-previews/full-body/05_Daniel_Door_Interaction-compare.mp4) | Keeper house leaf, approach and release |
| [06 Item](docs/reference-previews/full-body/06_Daniel_Item_Interaction-compare.mp4) | Fuel pickup and finger closure |
| [07 Hiding](docs/reference-previews/full-body/07_Daniel_Hiding-compare.mp4) | Coal bin entry and compact resting hands |
| [08 Photograph](docs/reference-previews/full-body/08_Daniel_Photograph-compare.mp4) | Daniel lifting the print and hesitating |
| [09 Boatman](docs/reference-previews/full-body/09_Boatman_Conversation-compare.mp4) | Full 48-second crossing and handoff in a 51-second take |
| [10 Thomas](docs/reference-previews/full-body/10_Thomas_Normal_Movement-compare.mp4) | Act 2 footprints encounter, approach and upper-body lead |
| [11 Transformation](docs/reference-previews/full-body/11_Thomas_Supernatural_Movement-compare.mp4) | Act 3 form change, delayed turns and heavier carriage |
| [12 Drowned](docs/reference-previews/full-body/12_Drowned_Group_Movement-compare.mp4) | Dawn retreat with fourteen actors in the scene |
| [13 Recognition](docs/reference-previews/full-body/13_Father_Recognition-compare.mp4) | Thomas releasing shoulder tension while Daniel speaks |
| [14 Farewell](docs/reference-previews/full-body/14_Final_Farewell-compare.mp4) | Approach, lullaby, Daniel's reach and Thomas's last line |
| [15 Kneeling and sinking](docs/reference-previews/full-body/15_Kneeling_And_Sinking-compare.mp4) | Continuous excerpt from the farewell including the descent |

### Capture conditions

The Editor ran the original and revised game scripts in an isolated project with separate saves. These are real game-camera recordings with staged starting positions and story flags. The first seven use controlled Act 2 movement or interactions through Unity's Input System. The door, stair and hiding baselines were re-recorded at the final test positions after the first setup missed the targets. Both walks and both runs ended at the same respective coordinates. Door opening, pickup and hiding succeeded on both passes.

The cinematic fixtures advance to the relevant beat and use the game's camera, actors and sound. The Act 3 follow shot stages the transformation. Clips 08 and 13 split one photograph take at frame 168. Clip 15 uses frames 77–330 of 14. Layout, quality, weather systems and audio assets were unchanged. Individual AI paths and ambient sounds can differ. Final edits to the ground mask cache, held-action release and meal inspection were made after filming. None of the paired contacts demonstrates eating or a sustained crank hold.

[Stream measurements](docs/reference-previews/full-body/streams.csv) · [Voice alignment](docs/reference-previews/full-body/synchronization.csv) · [42 facial and media checks](docs/reference-previews/full-body/facial-checks.txt)

- Each view is H.264 at 1280 × 720 and 24 fps. The paired files are 2560 × 720. All 45 decoded through FFmpeg and loaded in local Chrome. The page retained playback time when switching views.
- The [previous Sculta pass](LIGHTHOUSE_SCULTA_FACIAL_DETAIL_REPORT.md) measured 8 kHz of effective stereo samples despite a 16 kHz device report. Here the output device and Unity reported 44.1 kHz. AudioRenderer delivered 2,248,704 stereo sample frames over 1,224 video frames on the revised crossing, 9 ms short of 51 seconds. The largest absolute raw take drift was under 19 ms. This pass used fresh 44.1 kHz stereo game audio encoded to AAC at 44.1 kHz. The earlier low-rate recordings were never upsampled for these clips. The earlier device mismatch's exact cause remains unknown.
- Waveform matching against six original cues across the three edits yielded 18 matches within one frame, with a maximum absolute offset of 20.29 ms. This measures those six events. Vocal clarity and emotional timing still need listening review.
- Run `python3 tools/actor-performance/check_body.py` from the repository root to validate file membership, paired frame counts and stream manifests, then rerun the original facial checks against the gameplay traces. It uses the stored measurements. It does not re-encode or decode videos.

## Audit and animation changes

The review covered the existing Sculta, actor performance, cinematic polish, storytelling, first-person, Boatman, Shallows, Crane and interaction reports, the imported character assets and the active animation, IK, gameplay and cinematic owners. The inventory lists 38 FBX files, 26 standalone clips and four controllers, including source variants and embedded animations. The project already has Humanoid retargeting, Playables and its own limb solver. No Animation Rigging package, external character assets or copied reference-game motion were added. The references informed first-person weight, urgency, interaction timing, stealth and emotional restraint.

### Daniel

- **Missing body.** Gameplay previously showed the separate arms. The new `KeeperStride` asset uses DanielKeeper's 67-bone Humanoid mesh, original bind poses, UVs and clothing maps. The Editor bake removes head, arm and exposed skin triangles and recesses the high jacket edge. It keeps 6,828 triangles including both boots and all trousers. Unused source vertices remain in the mesh. Rebuild using **TheLightHouse → Art → Bake first person body**. The menu model, FBX imports and 41-bone Generic bandaged arm rig remain intact.
- **Clothing and camera.** `KeeperBody` uses the current KeeperProfile tints for the jacket, sweater, trousers and boots. It renders below a 28° downward view during ordinary gameplay. The body yields to hiding, catches and cinematic camera ownership. The original hand textures and sleeve rig remain visible independently. The controller owns translation, collision and camera input. Animation root motion is off.
- **Locomotion.** A manually evaluated mixer retargets the keeper idle, Boatman_Walk (2.50 s) and Run (0.70 s). Distance advances stride phase. Speed blends the poses. Crouch depth, lateral bias, bounded hip lag, chest inclination and foot lift adjust for movement direction, starts, braking and turns. Each grounded step probes the surface, anchors the supporting boot in world space and solves the thigh and shin with the existing two-bone solver. The toes align toward travel and the sole follows the slope. Backward, diagonal, strafe and stair movement use directional placement over forward clips. Dedicated directional cycles remain desirable.
- **Rigid hands.** `DanielViewmodel.Presence` runs through the existing wrist and finger controller. Free hands counter-swing with stride, ease out when stopped, retract near surfaces and settle into a compact pose in cover. Breathing, recovery, curl and a protective left arm use stamina, Hunt, hiding-spot checks, injury and bleeding. Reduced motion suppresses extra sway and breathing motion. Empty hands settle out of the level view at rest. No new gameplay meter or input smoothing was introduced.
- **Contact and recovery.** The existing FPV reach, pickup, door, switch, radio, crank, repair, inspect and hide poses retain their gameplay owners. Added anticipation, contact weighting, release and recovery. The door target follows the moving leaf. The existing keyway, equipment grips, fuel and fuse anchors, radio, tape controls and dynamo still drive hand placement where available. Held actions ease out on release. Reading retains the reader UI. The photograph and farewell use separate finger and reach timing. No animation event grants inventory, repeats an interaction or decides a mini-game.
- **Scope.** MealTable has a warm-meal inspection story cue, now using item inspection. I found no independent drawer-opening, food pickup or eat transaction to attach dedicated gestures to. Hiding still uses the existing immediate viewpoint transfer. The added hand pose cannot supply a continuous full-body entry and exit on its own.

### Boatman, Thomas and the Drowned

| Observed problem | Implemented response | Existing animation retained |
|---|---|---|
| The seated Boatman's body repeated conversational poses independently of the crossing. | Seated balance now tracks hull pitch and roll. Speech aperture changes shoulder and chest effort, with slower relaxation between phrases. Island glances, a timed nod and a forward weight shift accent the warning. The existing oar brace solves after torso motion. | SittingIdle, SittingTalking, Pointing, Waving and the original seated shape and hand target |
| Thomas turned as a rigid unit and lacked weight during braking. | Human Thomas leads the turn with the head and sternum, responds to path direction, shifts weight according to boot height and settles after deceleration. The contact solver supports the stance foot. | Existing Crane locomotion, search and hit states, agent movement and foot planting |
| The transformed actor needed a different movement identity without a discontinuity. | Delayed torso turns, a gradual asymmetric lean, reduced still breath and a restrained opposing head response blend onto the actor. Form changes retain one Animator, one navigation owner and both supernatural skins. | Existing transformation, Horror Idle, Horror Walk, Horror Run and encounter timing |
| Groups shared the same visible walk and turn beats. | Stable per-figure phases, idle cadence, shoulder preference and attention vary the near pose. Walking and retreat have distinct offsets. Observation still freezes movement and the existing submerge owns the end. Distant actors receive no added limb IK. | Shallows Idle, Walk, Retreat Walk and Shallows_Submerge, both 34-bone LODs and existing culling |
| Recognition and farewell shifted abruptly between gestures. | Thomas eases his chest up and relaxes his shoulders at different rates during recognition. The farewell softens the wrist transition into the existing palm-to-coat solve. Daniel hesitates, reaches and lowers his hands. Pausing suspends the adjustment. | The existing 0.833 s Farewell Kneel excerpt, deck contact, sink trajectory, lullaby and actor retirement |

**New authored motion** consists of runtime pose curves, contact phases, gaze accents, stride blending and additive corrections. No new capture library, bespoke skeletal clips, replacement controllers or facial rebinds were created. The new work uses the existing animator outputs. The [presentation contract](docs/events.md) describes when Daniel's empty hands and body may appear. No changes were made to scene files, environment, lighting, movement speeds, resource costs, save format, navigation rules, backend, networking or threading.

**Sculta preservation.** The Boatman still has 21 shapes including FerrySeat. Thomas retains 20 on the human mesh and 20 on each supernatural LOD. All 42 existing checks passed with new [opening](docs/reference-previews/full-body/opening-controls.csv), [recognition](docs/reference-previews/full-body/memory-controls.csv) and [shore](docs/reference-previews/full-body/shore-controls.csv) traces. These include eye, blink, tongue, dental, lip closure and speaker gating checks. Daniel's recognition line does not drive Thomas's mouth.

## Automated validation

All Unity checks ran in a separate Editor project with the working scripts and assets. The scene generator wrote only to that copy. See the [selected log lines](docs/reference-previews/full-body/validation.txt).

| Test | Result and coverage |
|---|---|
| Story, movement and AI | 34 beats, six transitions and the movement and AI checks passed before and after regenerating all five acts. This is fixture coverage, not a complete uninterrupted playthrough. |
| Crane | 77 encounter checks passed, including transformation, photograph protection and its restored checkpoint, intervention, fourteen Drowned, dawn, retirement and completed-ending Continue. |
| Interiors | 25 traversal routes passed. |
| Connected Act 3 | Passed from the archived A3-B02 save after regeneration, 141.93 simulated seconds, zero deaths or retries and 15.30 m final separation. The Editor adaptation of the existing route called Continue and used Input System movement with physical interaction validation through the cellar, generator, climb, dynamo, lantern cabinet and exit. [Frame log](docs/reference-previews/full-body/act3-pursuit.csv) |
| Opening and saves | Passage, pause, reduced motion, hold-to-skip, dock checkpoint, original spawn, customization, difficulty and Continue bypass passed. |
| Physical props | The initial fixed 50-frame crank test failed to detect motion. The Editor test now measures peak shaft movement over a timed hold to account for the assist delay and rotation. The rerun measured 58.3° over 1.20 s. Gauge and beacon blackout passed. The separate live fuse, fuel, rhythm and assisted-crank suite passed. Gameplay logic was unchanged. |

Unity's SearchDatabase indexer logged an ArgumentOutOfRangeException on startup in multiple baseline and revised sessions. The affected sessions continued. This Editor issue remains open.

## Frame timing

Apple M3, 8 GB, Unity 6000.6.6f1, Metal, unchanged Mac quality. Each window used the live game camera, a render target at the listed resolution, 45 warm-up frames and 360 measured renders. The 1% low uses the mean time of the four slowest frames. Timings are wall-clock milliseconds, with before → after in each cell.

| Window | Mean fps | Median ms | P95 ms | P99 ms | 1% low fps | Worst ms |
|---|---:|---:|---:|---:|---:|---:|
| Ferry 1280 × 720 | 60.00 → 60.00 | 16.67 → 16.66 | 16.76 → 16.78 | 16.82 → 16.87 | 59.43 → 59.26 | 16.83 → 16.88 |
| Ferry 1920 × 1080 | 59.98 → 59.94 | 16.66 → 16.67 | 16.77 → 16.77 | 16.87 → 16.79 | 57.72 → 54.38 | 18.63 → 23.17 |
| Act 5 courtyard 1280 × 720 | 60.01 → 60.00 | 16.66 → 16.67 | 16.78 → 16.75 | 16.83 → 16.86 | 59.36 → 59.03 | 16.90 → 17.17 |
| Act 5 courtyard 1920 × 1080 | 60.00 → 60.00 | 16.66 → 16.68 | 16.77 → 16.82 | 16.81 → 16.88 | 58.30 → 59.03 | 17.82 → 17.07 |

Both courtyard runs had fourteen Drowned. The 1080p ferry recorded a **23.17 ms spike** and a lower 1% low. No cause was isolated. All eight windows recorded zero generation-zero collections. Texture.currentTextureMemory was unchanged at 59,956,056 and 72,015,120 bytes on the ferry and 87,398,663 bytes at both courtyard resolutions. This counter excludes mesh and other non-texture costs.

The short runs track the 60 fps target on average. They do not guarantee a 16.67 ms frame budget. They do not isolate the cost of looking down at the new mesh, separate CPU and GPU work or cover sustained heat and standalone frame pacing.

## Remaining visual limitations and missing animation inventory

Inspection of the recorded views exposed a large opening in the first jacket bake. Tucking the upper edge reduced it. At maximum downward pitch a small gap can still reveal deck between coat edges. The two rigs meet visually at the sleeves. They do not share a continuous shoulder mesh. A long reach can stretch the sleeve or clip an edge. All 32 left and right dynamo contact samples passed the existing Act 3 and Act 5 tolerances. The largest measured gap was **0.025 m**. The tests measure grip anchors, not individual fingertips.

Rapid pivots, cross-steps, uneven stairs and abrupt reversals can still release a planted foot early. The horizon-to-body visibility boundary and crouch need review at multiple FOVs. A wall briefly limits the Act 3 view. The retreat begins in low light, with some of the fourteen figures outside the camera. The dock rail obscures part of the kneel and waterline. The current clips cannot prove perfect knee, finger or water contact from every angle.

These are **suggested new source clips** for the remaining gaps. Durations are authoring targets. They have not been imported.

| Character | Required motion | Purpose | Target duration | Compatible rig |
|---|---|---|---|---|
| Daniel | Backward, lateral and diagonal cycles at standing and crouch heights | Replace the forward gait base during changes of direction | 0.75–1.25 s per loop | DanielKeeper Humanoid, in place, foot contact markers |
| Daniel | Left and right starts, stops and 45°/90° pivots | Replant the outside foot on sharp turns | 0.3–0.65 s per transition | DanielKeeper Humanoid |
| Daniel | Stair ascent, descent and step-down landing | Match knee flexion and toe clearance to different risers | 0.7–1.1 s per stride | DanielKeeper Humanoid with adjustable foot targets |
| Daniel | Shoulder brace, tuck into cover and release | Keep the sleeve and torso together through cover transfer | 0.45–0.8 s each | Paired 41-bone Generic arms and 67-bone Humanoid body |
| Daniel | Near and far two-hand reach, key pinch, page turn and latch pull | Reduce wrist extension and improve finger contact at varied anchor heights | 0.35–1.2 s each | Existing Generic FPV rig with independent wrist and finger curves |
| Daniel | Drawer slide, food lift and bite, if given corresponding interactions | Match object travel and hand-to-mouth contact without creating inventory events | 0.6–1.0 s slide, 1.5–2.5 s bite | Generic FPV arms with authored prop grips |
| Boatman | Seated brace change and single-handed island glance | Reduce reliance on repeated seated speech poses while keeping control contact | 1.4–2.5 s | Boatman Humanoid, hand constraint, retain FerrySeat |
| Thomas | Tired stop, searching pivot and recognition release | Place feet through a hesitant turn and sustain the recognition pause | 0.7–1.8 s each | Shared 52-bone Humanoid mapping, face excluded |
| Thomas | Asymmetric supernatural plant and delayed recovery | Give both LODs a heavier landing and less regular starts | 1.0–1.5 s | Existing supernatural Humanoid, in place |
| Thomas | Controlled two-knee descent and supported final reach | Replace the short collapse-derived excerpt and hold contact before sinking | 2.0–3.0 s plus hold | Crane Humanoid, knee and wrist markers, sink owned by the ending |
| Shallows | Varied emergence, staggered turn and retreat starts | Break up repeated silhouettes at the waterline | 1.2–2.0 s each | 34-bone Shallows Humanoid with both LODs |

## Human acceptance checklist

- [ ] Check downward and peripheral views in each clothing color, crouch, torch, sprint and reduced-motion mode. Look for coat gaps, floating sleeve ends or visible mesh cutoffs.
- [ ] Walk backward, strafe diagonally, pivot, stop and reverse on dock boards, stairs and slopes. Watch each sole through contact and lift.
- [ ] Inspect door opening and closing, key turn, pickup, diary, photograph, radio, tape, fuel cap, pouring, fuse, switches, beacon, crank and cover at near and far reach. Check recovery on cancellation and interruption.
- [ ] Compare calm, injured, exhausted, pursuit and hiding hand tension. Check the camera remains responsive with accessibility settings.
- [ ] Watch the crossing in real time. Listen through the warning and dock transfer, then step through the brace, gaze changes, blinks and lip closures.
- [ ] Review both Crane forms and the transformation, the photograph pause, protective intervention, kneeling knees, palm, coat, waterline and final lowering. Listen for the lullaby, farewell timing and silence.
- [ ] Inspect the full Drowned group from multiple angles for repeated poses, unintended movement under observation and retreat synchronization.
- [ ] Repeat long gameplay frame-time and memory tests on target hardware before release acceptance.

Automated checks are complete for the listed fixtures. Human sign-off and standalone qualification remain open.
