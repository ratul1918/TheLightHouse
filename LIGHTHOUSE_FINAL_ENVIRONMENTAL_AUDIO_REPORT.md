# The Lighthouse | Environmental audio and Foley

17 December 2026 · Unity 6000.6.6f1 · Editor review

[Open the listening room](docs/reference-previews/soundscape/index.html) to switch between the old and new mixes at the same playback time. Start with **05** for the pickup change, **08** for the fuse and lock mechanisms and **13** for the complete closing scene. Start at modest volume. The storm and dialogue are substantially louder than the quiet rooms. The last three comparisons contain story spoilers.

The implementation is in the project. Automated gameplay and audio checks passed. **Human headphone approval remains open.** I reviewed captured audio, including the whole ending, through a playback tool. I could not wear headphones or judge the physical stereo image. No player build, commit, push or merge was made.

## What changed

- The dock has a low swell, a second layer of water against posts, sparse hull and rigging movement, and daylight gulls. A first mix masked footsteps, so the exposed coastal layers now run at 65% of their initial pass. The trees, interior sea and window layers have independent levels. The forest sample uses the existing coastal pine stand in Act 2.
- The nearest pine carries canopy sound. Timber strain, falling leaves, branch cracks and distant movement are separated by rests. The keeper’s room lets in a little filtered sea. The tower uses a taller reverb response, local air, occasional metal and ticking, and a mechanism tied to the lit lamp. The cellar uses enclosed reflections, pipe resonance and intermittent drips.
- The original weather clock controls daylight, sea, rain, wind and dawn. Rain is split between exterior, muted interior and nearest glass. Lightning retains its travel delay. Three different thunder excerpts have separate inside and outside treatments. The room at the time of arrival selects the version.
- Ordinary exploration loses the continuous unease layer, routine musical hits, repetitive buoy and bird loops, stove and torch buzz and sustained glass tone. Pressure and pursuit control the score. Only the storm and protective intervention retain short musical accents. Memory, speech, hiding, danger and rest periods reduce competing ambience. Existing speech ducking, user options and snapshots remain active.
- The can combines metal and liquid, keys use a jingle, the axe uses timber and steel, and the photo and diary use paper and leather. The item owner plays contact once. Rebuilding inventory or showing a checkpoint, toast or hover produces no confirmation chime. Journal selections have a paper turn. The door has separate key, travel and seated latch sounds. Hiding, torch and axe transitions use clothing and equipment movement.
- Circuit contacts follow accepted changes. The live relay uses a latch and low impact after a buzzy test layer was rejected. Fuel transfer uses cap, flow and release. Lock rotation uses limited detents, with separate blocked and release sounds. Receiver interference and tape hiss use filtered recordings under the existing signal and transport logic. Dynamo speed controls gear and chain playback. Gear, routing and memory puzzles report physical actions independently of reward logic.
- Eleven surfaces each have two different mono takes for walking, sprinting, crouching, takeoff and landing. Interior wood and dock boards differ. Other banks cover grass, mud, gravel, stone, concrete, metal, wet stone, shallow water and sand. Room, vegetation and wetness refine the audible material on existing surfaces. Short cloth and belt sounds accompany sprint and settling. Walking sounds require grounded motion and player control. Daniel’s authored trailing wet steps on arrival are separate from his own strides. A discontinuous relocation now ends that trail.
- Crane uses alternating weighted impacts, wet drag, cloth and spaced drips. Drowned movement uses local dry and wading contacts, first surface breaks and retreat wash. Contact spacing and shared limits keep fourteen figures from dispatching full-volume effects together. No new AI stimuli, monster calls or story signals were added.

The interaction owner remains responsible for contact. Pickups with a reach animation use its existing commit, doors use travel and closure, and devices use accepted control or transfer state. There is no new finger-level contact solver. The existing meal is an inspection, and the movable shelf already has a reveal action. No separate eating, drinking, cabinet, drawer or battery-use action was found. The meal uses container contact and a battery pickup mapping is available. No extra actions were invented. An existing ambient recording can contain incidental wildlife even when the scheduled gull calls are suppressed.

## Listening comparisons

These are direct listener mixes from the original workspace snapshot and revised project in an isolated Editor copy. Both use the actual Unity scenes, assets, mixer and gameplay code, with a scripted route, staged positions, existing interaction methods, input and story triggers. They are separate sessions. Random cues, weather overlap, source lifetimes and AI motion can differ. The capture clock uses 24 simulation steps per second and preserves the stereo output at 44,100 samples per second. The 24-bit WAVs keep the captured gain. No Foley or dialogue was added in post.

| Take | Before | After | Integrated LUFS before → after | Peak active sources sampled before → after |
| --- | --- | --- | ---: | ---: |
| [01 Dock Ambience](docs/reference-previews/soundscape/index.html#1) | [A](docs/reference-previews/soundscape/01_Dock_Ambience-before.wav) | [B](docs/reference-previews/soundscape/01_Dock_Ambience-after.wav) | -35.54 → -34.96 | 6 → 7 |
| [02 Forest Ambience](docs/reference-previews/soundscape/index.html#2) | [A](docs/reference-previews/soundscape/02_Forest_Ambience-before.wav) | [B](docs/reference-previews/soundscape/02_Forest_Ambience-after.wav) | -33.48 → -38.05 | 8 → 5 |
| [03 House Interior](docs/reference-previews/soundscape/index.html#3) | [A](docs/reference-previews/soundscape/03_House_Interior-before.wav) | [B](docs/reference-previews/soundscape/03_House_Interior-after.wav) | -30.42 → -46.71 | 2 → 2 |
| [04 Lighthouse Atmosphere](docs/reference-previews/soundscape/index.html#4) | [A](docs/reference-previews/soundscape/04_Lighthouse_Atmosphere-before.wav) | [B](docs/reference-previews/soundscape/04_Lighthouse_Atmosphere-after.wav) | -42.89 → -45.74 | 5 → 3 |
| [05 Item Pickups](docs/reference-previews/soundscape/index.html#5) | [A](docs/reference-previews/soundscape/05_Item_Pickups-before.wav) | [B](docs/reference-previews/soundscape/05_Item_Pickups-after.wav) | -35.78 → -35.99 | 20 → 9 |
| [06 Door And Key Interactions](docs/reference-previews/soundscape/index.html#6) | [A](docs/reference-previews/soundscape/06_Door_And_Key_Interactions-before.wav) | [B](docs/reference-previews/soundscape/06_Door_And_Key_Interactions-after.wav) | -34.26 → -32.95 | 13 → 9 |
| [07 Footsteps](docs/reference-previews/soundscape/index.html#7) | [A](docs/reference-previews/soundscape/07_Footsteps-before.wav) | [B](docs/reference-previews/soundscape/07_Footsteps-after.wav) | -32.8 → -33.44 | 9 → 6 |
| [08 MiniGame Sounds](docs/reference-previews/soundscape/index.html#8) | [A](docs/reference-previews/soundscape/08_MiniGame_Sounds-before.wav) | [B](docs/reference-previews/soundscape/08_MiniGame_Sounds-after.wav) | -33.88 → -38.35 | 9 → 5 |
| [09 Rain And Storm](docs/reference-previews/soundscape/index.html#9) | [A](docs/reference-previews/soundscape/09_Rain_And_Storm-before.wav) | [B](docs/reference-previews/soundscape/09_Rain_And_Storm-after.wav) | -30.13 → -29.39 | 15 → 13 |
| [10 Crane Pursuit](docs/reference-previews/soundscape/index.html#10) | [A](docs/reference-previews/soundscape/10_Crane_Pursuit-before.wav) | [B](docs/reference-previews/soundscape/10_Crane_Pursuit-after.wav) | -31.23 → -33.11 | 13 → 8 |
| [11 Drowned Emergence](docs/reference-previews/soundscape/index.html#11) | [A](docs/reference-previews/soundscape/11_Drowned_Emergence-before.wav) | [B](docs/reference-previews/soundscape/11_Drowned_Emergence-after.wav) | -29.5 → -32.56 | 20 → 12 |
| [12 Final Water Retreat](docs/reference-previews/soundscape/index.html#12) | [A](docs/reference-previews/soundscape/12_Final_Water_Retreat-before.wav) | [B](docs/reference-previews/soundscape/12_Final_Water_Retreat-after.wav) | -29.58 → -35.45 | 24 → 14 |
| [13 Complete Emotional Ending](docs/reference-previews/soundscape/index.html#13) | [A](docs/reference-previews/soundscape/13_Complete_Emotional_Ending-before.wav) | [B](docs/reference-previews/soundscape/13_Complete_Emotional_Ending-after.wav) | -28.57 → -29.29 | 15 → 9 |

Take 08 joins seven seconds at the Act 1 panel to six seconds at the Act 2 lock. A 20 ms fade on each side of that single edit prevents a click. The baseline panel was repeated directly after the dock handoff to capture all controls. Its scripted relocation also triggered six old trailing steps. In the revised route the panel follows the keeper’s room. The controls occur on the same frames. This pair illustrates the devices in context and cannot isolate the level change of the relay alone. Take 05 moves the listener between the can and key. Take 10 uses the footprints encounter and moving Crane. Take 13 starts at the shoreline trigger, includes the departure and ledger, then runs into the quiet credits.

[Measured loudness and sample peaks](docs/reference-previews/soundscape/measurements.csv) · [Capture events and voice frames](docs/reference-previews/soundscape/captures.txt) · [Scene sources and listeners](docs/reference-previews/soundscape/scene-audit.csv) · [Selected regression output](docs/reference-previews/soundscape/regression.txt)

Additional real-time Play Mode listener checks captured the [morning ferry](docs/reference-previews/soundscape/live/01-morning-ferry.wav), [generator restart in the storm](docs/reference-previews/soundscape/live/02-storm-and-generator.wav) and [Marta’s tape](docs/reference-previews/soundscape/live/03-investigation-tape.wav).

### Listening findings

- In 03 the earlier mix requested the same wood groan three times in 17 seconds. The new take has one joist event. Check that the much quieter bed still reads as an occupied room at low listening levels.
- In 05 the can and key each used to trigger a simultaneous notification. Frames 22 and 96 now each have exactly one physical request. In 06 the key begins at frame 16, the door travels at 32, closes at 94 and latches at 113.
- In 08 the final switch at 5.5 seconds ends in a short mechanical throw. In 09 the storm remains slightly louder overall than the original. The intent is to keep its weight without a high continuous tone.
- In 13 Daniel, the hum, Crane’s final line and the Boatman start at frames 23, 84, 201 and 390 in both takes. Their end frames also match. The last part of the Boatman’s line sounds more distant and muffled in both versions. It no longer competes with the earlier repeated bird calls. Check intelligibility on the target headset.
- No exported pair reached full scale. The largest new sample peak was −10.79 dBFS. The values are gated integrated LUFS and sample peaks of short scenes, not true-peak certification or targets for every location. A quieter value alone cannot establish improvement.

## Assets, routing and preservation

[222 delivered cues](tools/audio/island/DELIVERY.csv) comprise 135 replacements retaining existing GUIDs and 87 additions. All 110 footstep files have distinct hashes. There are 189 preloaded short PCM files, 13 compressed in memory and 20 streams in this bank. The 22 loops use tail-to-head blends. The largest wrap step relative to that clip’s 99.9th percentile internal sample change was 0.57. This tests gross waveform discontinuity. Long-session listening is still needed for repetition and codec seams.

[Masters and rebuild instructions](tools/audio/island/README.md) · [Source hashes and offsets](tools/audio/island/SOURCES.csv) · [Credits and licences](CREDITS.md#harrow-rock-sound-effects-and-field-recordings) · [Sound list](docs/audio/sound-list.md) · [Asset inventory](docs/audio/AUDIO_ASSET_INVENTORY.csv) · [Dialogue register](docs/audio/DIALOGUE_MASTER.csv) · [Event map](docs/audio/AUDIO_EVENT_MAP.md)

The retained material comprises 12 unprocessed FLAC excerpts and four original archives. The coastal wash is adapted from recorded river waves. Distant movement, leaves, radio interference and some surface variants are designed layers from recordings. Source precision is limited by each original file. Existing SFX/Devices, SFX/Items, SFX/Footsteps, SFX/UI and other serialized paths remain in place. New banks use the existing Audio tree. The mixer, dialogue source takes, phoneme timings, scenes, animation assets, lighting, weather progression, rewards, save schema and network/backend code were left intact.

The six project scene files contain 64 source components and one listener in each scene. No clipless source is set to play on awake. The menu camera has an assigned start clip. Scene sources get their bus at runtime. Routing uses the ten existing groups Master, Voice, Radio, Thomas Crane, The Drowned, Body, SFX, UI, Ambience and Music. Active-source samples once per simulated second found no unrouted playback, untracked spatial playback or wrong active listener count in the revised takes. Sampling can miss very short events.

Spatial audio retains a 32-source pool limit and reserves eight slots from background demand. The foreground dialogue system remains separate. Threat effects take precedence over ordinary interactions, then UI, ambience and score. Ordinary distant world transients are culled beyond 32 metres, with exemptions for protected cues and slams. The nearest twelve spatial emitters receive periodic occlusion checks through doors, wood, stone and floors. Reassigning a pooled emitter clears its old obstruction. Active loop levels ramp, and close repeated events share cooldowns. The busiest sampled comparison dropped from 24 to 14 playing sources. This is a sampled count across all emitters, not a guaranteed maximum.

## Validation

- Campaign verification passed 34 story beats and six transitions. All 51 movement and AI assertions passed, including hearing, investigation and Drowned observation. The original surface noise calculation and emitter call remain ahead of the audible stride gate.
- All 13 live mini-game and interaction cases passed through credits. The run included fuel and fuse, reserve lock, axe and torch, generator, rhythm and assisted crank, finale dynamo, radio, master routing, pursuit and Retry, refuelling under pursuit, weak beacon, photograph framing and investigation. Additional live prop checks passed for axe pickup, equipment, blocking, swing stamina, holster and crank grip.
- Opening voyage, pause, dock transfer, hold-to-skip, Continue and customization checks passed. Crane’s 77 encounter assertions passed across normal and supernatural forms, saves, protection, the kneel, sinking, retirement of all fourteen Drowned and completed-ending Continue.
- The Editor validated 257 catalog slots, 249 direct bindings, 55 pairs of contacts, import settings, mixer groups and snapshots, closed-door and vertical filtering, movement noise, voice resources and device playback. The imported clip object estimate was 7.34 MiB. This excludes streaming buffers and live DSP. The production fixture passed all 26 assertions. The inventory found 367 audio files including seven legacy files above −0.10 dBFS (six switch copies and the old foghorn). No bank delivery approaches that threshold. The 75 dialogue and caption rows have no missing spoken binding. All 65 voice assets resolve. SHA-256 comparisons matched 357 existing voice, resource, line, metadata and timing files.
- Unity’s Editor search index logged an ArgumentOutOfRangeException during isolated startup on both versions. It originated in SearchDatabase. The fixtures completed with successful exit codes. No standalone builds were produced or measured.

### Frame pacing

Apple M3, 8 GB, arm64 Metal, Unity Editor batch mode, existing Mac quality preset. The same Act 5 pressure and retreat fixture rendered Daniel’s camera to the indicated target for about a minute per pass. All fourteen figures were present and retired at dawn. This real-time run was separate from AudioRenderer recording. The isolated project requested stereo 48 kHz and a 512-sample buffer for both versions. The production audio settings were untouched. The recording device actually delivered 44.1 kHz. Output device ID 71 was already selected and remained selected after recording.

| Resolution | Mix | Frames | Mean FPS | Median ms | P95 ms | P99 ms | 1% low FPS | Worst ms | Gen 0 collections |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 1280 × 720 | Before | 3576 | 60.00 | 16.68 | 16.83 | 16.97 | 54.31 | 23.41 | 2 |
| 1280 × 720 | After | 3575 | 60.00 | 16.67 | 16.82 | 16.94 | 55.35 | 26.14 | 2 |
| 1920 × 1080 | Before | 3575 | 59.97 | 16.68 | 16.80 | 16.89 | 53.30 | 31.56 | 2 |
| 1920 × 1080 | After | 3575 | 60.00 | 16.67 | 16.79 | 16.91 | 56.47 | 20.56 | 2 |

Both final runs averaged 60 FPS. P99 stayed close to the baseline. The worst 720p frame rose from 23.41 to 26.14 ms. A preliminary 1080p pass during development also recorded a 44.26 ms outlier. The final 1080p maximum was 20.56 ms. This variation warrants repeat testing. The regression extract labels preliminary measurements as `aftertide` and the completed mix as `finaltide`.

The 1% low is the reciprocal of the mean duration of the slowest 1% of frames. The target is 16.67 ms. Editor samples cannot certify sustained 60 FPS or establish an audio-only CPU cost. Standalone hardware, DSP CPU, streaming buffer memory, GPU timings, GC pause durations and thermal soak are unverified.

## Human acceptance still required

- [ ] Play all five acts on headphones, checking dock and pine separation, room transitions, vertical direction, closed doors and hiding. Test at normal and low volume.
- [ ] Stay in the keeper’s room, cellar and storm for several minutes. Check for loop seams, tonal fatigue, excessive silence and distracting incidental repeats.
- [ ] Check each material against the hand or foot in motion, including interrupted pickups, crouch, stopping, stairs, shallow water, axe, torch, pages and repeated device errors.
- [ ] Confirm that enemies can be located with eyes closed, that investigation difficulty feels unchanged, and that the retreat does not mask Daniel or Crane.
- [ ] Review the Boatman’s final phrase, the lullaby tail and emotional quiet through credits. Repeat with Night listening, dialogue and music sliders, and an ordinary stereo speaker pair.
