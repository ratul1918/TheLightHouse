# The LightHouse · Final cinematic polish

17 December 2026 · Unity 6000.6.6f1 · macOS Editor · Metal · Apple M3, 8 GB

**[Screen the ten clips with frame stepping](docs/reference-previews/cinematic-polish/index.html)** · [Validation log](docs/reference-previews/cinematic-polish/validation.txt) · [Audio measurements](docs/reference-previews/cinematic-polish/voice-audit.csv) · [Stream checks](docs/reference-previews/cinematic-polish/media-validation.csv)

**Automated campaign and cinematic checks passed. Human visual and listening approval remains open.** The two largest art gaps are the unverified childhood photograph and the lack of articulated lips and eyelids. There are spoilers through the final ledger.

## Watch the performances

Each MP4 contains 1280 × 720 H.264 video at 24 fps and the game's stereo 44.1 kHz mixer output encoded as AAC. The clips use Daniel's in-game camera. Detail stills use a narrower lens where indicated.

| Clip | Seconds | What to inspect |
| --- | ---: | --- |
| [01 Opening Boat](docs/reference-previews/cinematic-polish/01_Opening_Boat.mp4) | 48.00 | [Face and lantern](docs/reference-previews/cinematic-polish/boat-face.jpg) and [warning](docs/reference-previews/cinematic-polish/boat-warning.jpg), 20° inspection views. [Daniel's reply](docs/reference-previews/cinematic-polish/bandage.jpg) |
| [02 Island Arrival](docs/reference-previews/cinematic-polish/02_Island_Arrival.mp4) | 12.50 | The end of the same crossing from 38.5 s through [playable dock](docs/reference-previews/cinematic-polish/arrival.jpg) |
| [03 First Ignition](docs/reference-previews/cinematic-polish/03_First_Ignition.mp4) | 5.21 | [Right arm and lamp](docs/reference-previews/cinematic-polish/ignition.jpg) after actual repair, fuel and switch input |
| [04 Crane First Encounter](docs/reference-previews/cinematic-polish/04_Crane_First_Encounter.mp4) | 6.00 | [Human Crane](docs/reference-previews/cinematic-polish/presence.jpg) approaching a retreating player |
| [05 Supernatural Transformation](docs/reference-previews/cinematic-polish/05_Supernatural_Transformation.mp4) | 5.75 | [Approach](docs/reference-previews/cinematic-polish/before-mist.jpg), [concealment](docs/reference-previews/cinematic-polish/mist.jpg) and [changed form](docs/reference-previews/cinematic-polish/after-mist.jpg). Step through 1.6–2.2 s |
| [06 Family Photograph](docs/reference-previews/cinematic-polish/06_Family_Photograph.mp4) | 16.00 | [Physical frame](docs/reference-previews/cinematic-polish/photograph.jpg) and [30° inspection view](docs/reference-previews/cinematic-polish/print-detail.jpg) |
| [07 Father Recognition](docs/reference-previews/cinematic-polish/07_Father_Recognition.mp4) | 16.46 | Same Act 4 performance from 5.625 s through [the memory](docs/reference-previews/cinematic-polish/recognition.jpg) and Daniel's explanation |
| [08 Protective Intervention](docs/reference-previews/cinematic-polish/08_Protective_Intervention.mp4) | 8.25 | [Crane crosses the courtyard](docs/reference-previews/cinematic-polish/intervention.jpg) and completes the lure. The building briefly obscures him |
| [09 Final Farewell](docs/reference-previews/cinematic-polish/09_Final_Farewell.mp4) | 14.38 | [Kneel at 26°](docs/reference-previews/cinematic-polish/shore-kneel.jpg), hum, last line, [water entry](docs/reference-previews/cinematic-polish/sinking.jpg) and silence |
| [10 Departure](docs/reference-previews/cinematic-polish/10_Departure.mp4) | 23.71 | Boarding line, blink, [look back](docs/reference-previews/cinematic-polish/departure.jpg), ledger and credits |

## Before and after

I reviewed the [previous report](LIGHTHOUSE_CINEMATIC_STORYTELLING_REPORT.md), [original evidence](docs/reference-previews/subjective/) and complete [opening](docs/reference-previews/subjective/arrival.mp4) before editing. I checked the opening at playback speed and sampled the rendered sequences, including adjacent frames at eye closures and the form change. The old opening was silent. Its audio cannot serve as a listening baseline.

| Earlier evidence | Change visible or audible in this pass |
| --- | --- |
| [Boatman before](docs/reference-previews/cinematic-polish/boat-face-before.jpg) had only the seated coat corrective | [Speaking close-up](docs/reference-previews/cinematic-polish/boat-face.jpg). Two lower-face correctives, restrained gaze, nods and chest motion. Speech amplitude reached 0.988 on a 0–1 scale |
| [Both hands lifted](docs/reference-previews/subjective/06-answer.jpg) | [One hand answers](docs/reference-previews/cinematic-polish/bandage.jpg). The other drops toward the lap. Lower seated eye, damped hull movement and a delayed island glance keep the warning in view |
| [First light](docs/reference-previews/subjective/first-light-hands.jpg) | [New reach](docs/reference-previews/cinematic-polish/ignition.jpg). A remote early commit cannot make Daniel reach for an absent lamp. The nearby follow-through checks camera clearance |
| [Previous switch](docs/reference-previews/subjective/13-mist.jpg) | [New motion](docs/reference-previews/cinematic-polish/05_Supernatural_Transformation.mp4). Crane dips his head under the existing mist, carries the animation phase and recovers his gaze on the same agent |
| [Earlier print](docs/reference-previews/subjective/15-family.jpg) and [memory](docs/reference-previews/subjective/16-memory.jpg) | [Revised study](docs/reference-previews/cinematic-polish/photograph.jpg) settles in Daniel's hands, then a blink leads to human Crane at child height. Breath and head motion support the recognition. The relationship first becomes explicit in Act 4 |
| [Earlier shore](docs/reference-previews/subjective/19-farewell.jpg) | [Revised farewell](docs/reference-previews/cinematic-polish/09_Final_Farewell.mp4). Crane pauses before kneeling, waits through the hum and sinks during the final vocal. The storm's 0.65 pitch previously persisted into dawn. The 4.60 s hum now plays at source speed. The last line is followed by a quiet hold |
| [Earlier departure](docs/reference-previews/subjective/22-departure.jpg) | [Boarding](docs/reference-previews/cinematic-polish/10_Departure.mp4) moves the passenger during eye closure. The ledger still owns the final transition |

## Rig, likeness and contact limits

- **Boatman.** The importer checks the source path, skin name, 9,368 vertices and FerrySeat before adding SpeechOpen and SpeechRound. Original FBX files, weights, rig and clips are untouched. The active voice source drives smoothed energy and high-frequency response. This gives rhythmic motion through a continuous beard surface. It cannot produce phoneme-specific closures, teeth or independent blinking. The lantern remains socketed and a bounded arm correction braces the other hand toward the stowed oar outside pointing. There is no working tiller. The grip is approximate.
- **Daniel.** The first-person model has 8,079 arm vertices and no face. The 25,321-vertex keeper model has head and eye bones without a weighted jaw or lid controls. Blinks are first-person eyelids. No detached talking head was added.
- **Thomas.** The human skin and both supernatural LODs have a head bone without an authored mouth, jaw or eyelid rig. Eye direction comes from head aim. His hum and last line have no independently animated lips. The existing planted-foot solver, kneeling clip and dock support remain active. The rail and Daniel's hand can obscure the lower pose. Small toe, finger, coat and wrist intersections remain possible. There is no per-finger contact proof.
- **Required art.** Provide separated lips and eyelids, mouth interior, weighted jaw or validated expression shapes across LODs, and corrective poses before final facial approval. I inspected the Unity FBX imports, source files and Blender authoring scripts. A compatible live Blender session was unavailable. No destructive re-rig was attempted.
- **Family print.** [Provenance](docs/qa/CHARACTER_IMAGE_PROVENANCE.md) marks the [existing developer-supplied print](Assets/_Project/Resources/Interface/Crane_Daniel_Photo.png) as temporary. No approved childhood replacement was available. The print depicts a keeper holding a child. Facial identity and exact ages remain unverified. The original material, journal image and A4-B05 protection gate are preserved.

## Voice and capture audit

The [cue sheet](docs/audio/CINEMATIC_VOICE_RECORDING_SCRIPT.md) and [per-line measurements](docs/reference-previews/cinematic-polish/voice-audit.csv) cover 12 cues. All 12 have existing audio. No missing cinematic recording was identified. The existing synthesized cast remains in use. The shoreline uses the Resources farewell take. The generator sound caption and the silent human memory call for no extra actor line.

I matched each source waveform against the recorded stereo downmix and compared the best match with its subtitle queue event. All 12 onsets fell within 21 ms of their events, below the 41.7 ms video frame interval. Timings in the CSV refer to untrimmed takes. The normal subtitle tail is about a quarter second. The Boatman's exchange starts at about 8.45, 14.40, 31.42 and 35.57 seconds. No extra voice player was introduced. The queue retains the existing 4 dB environmental duck, 150 ms attack and 550 ms release.

After pitch correction, the [first mix](docs/reference-previews/cinematic-polish/before-voice-radius.csv) still lost the shoreline and boarding voices with distance. Increasing the close-range radius on the existing spatial sources raised normalized waveform correlation from 0.348 to 0.923 for the hum, 0.119 to 0.677 for the last line and 0.223 to 0.717 for departure. These values describe source presence in the mix. Intelligibility, voice identity by ear, emotional timing and ambience continuity need a listening pass. All ten exports decoded with non-silent stereo and a maximum audio/video stream length difference of 10 ms.

**Capture method.** These are fixed-step Unity Editor Play Mode recordings. AudioRenderer and camera samples share the simulation clock. The recorder maps overlay UI into the render target and draws the arm layer in the base pass during blinks. HUD composition and arm depth during eye closure can differ from the normal Game view. No replacement soundtrack, generated stills or external performance footage were used.

The opening and ignition use campaign entry and interaction fixtures. Later shots use staged player positions, a scripted gaze and retreat, and seeded story prerequisites. The transformation fixture raises A3-B04 in view. The photograph fixture restores the investigation up to A4-B04. The finale fixture starts the intervention, advances to dawn outside the clip and closes the ledger after inspection. The connected pursuit was tested separately. The ten clips do not represent one continuous unassisted playthrough.

## Regression and performance

All tests ran in disposable project copies with separate save locations. [Selected log lines](docs/reference-previews/cinematic-polish/validation.txt) include the original and revised rig inventories.

| Check | Automated result |
| --- | --- |
| Campaign, movement and AI | Passed 34 beats, six transitions and movement/AI checks before the pass, after regeneration and again on the updated scripts |
| Scene generation | Main menu and five acts regenerated in a copy. Camera and story owners, ferry, Crane forms, physical print and ending passed |
| Pause, skip and Continue | Voyage froze and resumed. Held skip returned to the original dock spawn. Reduced motion, customization, difficulty and missing-clip fallback passed |
| Ignition | Arrival through first light passed with a single A1-B06 commit |
| [Act 3 connected pursuit](docs/reference-previews/cinematic-polish/act3-pursuit.csv) | Continued from A3-B02. 140.63 simulated seconds, zero deaths or retries, 15.19 m separation at success. Editor adaptation of the archived route used physical validation input and called Continue directly |
| Photograph and ending | Cancel, retry, skip, camera restoration, protection, shoreline skip, boarding skip and ledger close passed |
| Crane encounter | 77 checks passed, including silent checkpoint restores, one active animator, fourteen Drowned, protective lure, kneel on deck, camera above water, final position and Continue after retirement |

Unity Editor Search raised an index exception during startup in several QA sessions. The stack points into SearchDatabase enumeration. The affected fixtures continued and reached their pass markers. This remains an Editor issue to investigate.

### Editor frame pacing

Live crossing on the existing **Mac** profile. Each target had 360 confirmed renders after warm-up. Times are Editor wall-clock intervals. Capture and encoding were excluded.

| Target | Mean fps | Median ms | P95 ms | P99 ms | Worst ms | Slowest 1% fps¹ | GC collections | Texture counter |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 1280 × 720 | 60.00 | 16.67 | 16.76 | 16.85 | 16.92 | 59.25 | 0 | 57.2 MiB |
| 1920 × 1080 | 59.92 | 16.67 | 16.77 | 16.81 | 25.51 | 52.62 | 0 | 68.7 MiB |

¹ Reciprocal of the mean of the four slowest frames. Texture.currentTextureMemory is a sample at the end of each window. The windows cover successive parts of the crossing. The 1080p outlier exceeded 16.67 ms. No sustained, thermal, per-platform, CPU/GPU breakdown or standalone qualification is implied.

No production scenes, layout, PBR assets, lighting, weather, game rules, mini-game implementations, quality profiles, save schema, backend, networking or threading code were changed. Scene regeneration stayed in a disposable copy. No standalone builds or Git publication operations were performed.

## Human acceptance · pending

- [ ] Watch the complete crossing at normal speed. Check gaze, speech, pointing, lantern, oar, lap, shoreline motion and dock transfer.
- [ ] Step through ignition and the mist change. Check shoulders, feet, wrists, sleeves, torch and hand depth.
- [ ] Confirm the father and child against approved identity and age references before approving the print.
- [ ] Review the memory cut and protection timing. Check that the family relationship is first revealed in Act 4.
- [ ] Listen on speakers and headphones for the warning, radio, memory, storm hum, sung line, ambience and departure. Check subtitles, silence and any repeated sound.
- [ ] Check the kneel, coat, rail, water entry, boarding and ledger at normal speed and one frame at a time.
- [ ] Repeat in the normal Game view with player-controlled look, reduced motion and representative customization. Leave release acceptance open until separately authorized standalone testing.
