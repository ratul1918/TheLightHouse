# The LightHouse · Boatman and Thomas Crane

[Open the comparison player](docs/reference-previews/facial-detail/index.html) · [Test log excerpts](docs/reference-previews/facial-detail/validation.txt) · [Voice matches](docs/reference-previews/facial-detail/synchronization.csv) · [Stream measurements](docs/reference-previews/facial-detail/streams.csv)

The previous performance is on the left and the revision on the right. The player also offers individual takes, frame stepping, phoneme markers and facial weights. The shore clip contains ending spoilers.

| Unity Play Mode capture | Before | After | What to look for |
|---|---|---|---|
| [Boatman](docs/reference-previews/facial-detail/01-Boatman-compare.mp4) | [Original](docs/reference-previews/facial-detail/01-Boatman-before.mp4) | [Revised](docs/reference-previews/facial-detail/01-Boatman-after.mp4) | Tongue on “three” near 2.08 s, open vowel near 2.79 s, lip seal on “lamp” at 7.92 s, blink at 8.88 s |
| [Thomas in the memory](docs/reference-previews/facial-detail/02-Crane-memory-compare.mp4) | [Original](docs/reference-previews/facial-detail/02-Crane-memory-before.mp4) | [Revised](docs/reference-previews/facial-detail/02-Crane-memory-after.mp4) | Eye line toward the child as Daniel speaks. The original light leaves one eye in deep shadow. |
| [Thomas at the shore](docs/reference-previews/facial-detail/03-Crane-farewell-compare.mp4) | [Original](docs/reference-previews/facial-detail/03-Crane-farewell-before.mp4) | [Revised](docs/reference-previews/facial-detail/03-Crane-farewell-after.mp4) | The hum stays closed. “Time” begins at 7.25 s. Watch the tongue lift, the open vowel and the seal at 7.96 s. The rail briefly obscures the mouth. |

## Rig and animation

[Sculta revision bdf8553](https://github.com/wrong-nebula/sculta/tree/bdf85539a2b458ba50e2acd92ec8a15d3bbc048b) generated the beveled crowns, tongue, eye surfaces, iris and catchlight. Sculta's strict evaluator reported watertight geometry for all seven source solids, including the previous lids and aperture. Unity fits the details at import, preserving the original bone weights on existing vertices, bind poses, animation controller, clips and Boatman seat correction. The new geometry shares existing materials and texture atlases. There are no extra runtime renderers, audio sources, or gameplay events. No Blender, scene edits, source FBX edits, builds or changes to quality settings.

| Skin | Previous vertices | Revised vertices | Revised blendshapes | Bones |
|---|---:|---:|---:|---:|
| Boatman | 9,822 | 11,736 | 21 | 23 |
| Human Thomas | 15,709 | 17,623 | 20 | 52 |
| Supernatural Thomas LOD0 | 22,296 | 23,874 | 20 | 52 |
| Supernatural Thomas LOD1 | 13,441 | 15,019 | 20 | 52 |

The source heads have sealed, textured mouths. This rig uses six upper and six lower visible crowns and a deformable tongue fitted to the moving aperture. It does not model molars, gums or a deep oral cavity. Each eye has its own horizontal and vertical controls driven from a separate eye position in head space. Iris and pupil surfaces move over the original sockets. Crane retains the luminous eye material. The rig is designed for the existing first-person cameras. Very oblique views and extreme close-ups can expose surface edges, especially around the lids and lips.

The performance reads the existing aligned phonemes and playback time. Tongue lift and extension, incisor exposure, lip press and a glide within longer diphthongs are coordinated with the jaw. Articulation leads the sound by 18 ms. Blinks retract the eye surfaces. Reduced motion suppresses incidental gaze shifts. Silent lines do not drive speech.

## Evidence and limits

Both passes used Unity 6000.6.6f1 on Metal in an isolated Editor project. Each individual clip is 1280 × 720 at 24 fps with its own Unity stereo mix. Both passes used the same tighter inspection lens and frame ranges. Comparisons retain both images at full height and play the revised mix once. They are separately simulated takes. The camera returns to the normal view near the end of the farewell.

The audio device reported 16 kHz. A requested 44.1 kHz reset left that report unchanged. The rendered stereo samples matched the recorded words and frame counts at **8 kHz**. The previews use that measured rate, resampled to 48 kHz for AAC playback. High frequencies are limited. No original audio assets changed. All nine files decoded successfully. Waveform correlation against six original recordings in each edit placed the cues within 0–25 ms of their logged times. This measures recorded audio alignment. It cannot certify every visible phoneme.

The campaign passed all 34 beats and six transitions. Movement and AI, pause, dock handoff, skip, Continue, customization and all 77 Crane encounter checks passed. The 42 recorded-control and media checks also passed.

The Editor also logged an indexing exception in UnityEditor.Search.SearchDatabase during startup on both passes. The affected runs continued to capture or exercise gameplay. This is Editor evidence only. No standalone performance or human approval is claimed.

## Repeatable checks

- Regenerate at the project root with `sh tools/actor-performance/geometry.sh /path/to/sculta`. The generated OBJ text files are included. Changes to the fitting code require an importer version bump.
- In an isolated project with a product name ending in ` Subjective QA`, run `TheLightHouse.Editor.SubjectivePlayMode.Run` with `ACTOR_LENS=1`, `ACTOR_DETAIL=1` and each of `CINEMA_PASS=opening`, `takesPhoto` and `takesEnd`. Frame numbers in the CSVs use the full take. The clips begin at frames 174, 168 and 0 respectively.
- Run `python3 tools/actor-performance/check_faces.py` to validate the supplied traces, timing and stream summaries. It checks left and right eye excursions, lid closure, identical LOD values, lip seals and selected phonemes. The log also includes the separate campaign, movement, skip, voyage and encounter fixtures.

## Human acceptance remains open

- [ ] Check eye contact, lid coverage and gaze shifts at normal speed.
- [ ] Review tooth exposure, lip seals and tongue timing against both voices.
- [ ] Check the memory in its original shadows and the glowing eyes during the farewell.
- [ ] Review the final mix on a full-bandwidth device and judge the performance from the normal gameplay camera.
