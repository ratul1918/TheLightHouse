# The LightHouse · Facial rig and body performance

[Review six before-and-after pairs](docs/reference-previews/performance-acting/index.html) · [Unity checks](docs/reference-previews/performance-acting/validation.txt) · [Waveform matches](docs/reference-previews/performance-acting/synchronization.csv) · [Media checks](docs/reference-previews/performance-acting/streams.csv)

The left half shows the previous performance. The right half shows the revision. Both standalone views retain their own Unity stereo mix. Comparisons play only the revised mix so dialogue is audible once. The review page preserves the playhead when switching views.

| Act | Comparison | Review point |
| --- | --- | --- |
| 1 | [Boatman](docs/reference-previews/performance-acting/01-Boatman-compare.mp4) | Lip seal on “lamp” around 7.9 s, warning lean and off-centre blink |
| 2 | [Pursuit](docs/reference-previews/performance-acting/02-Pursuit-compare.mp4) | Torso acceleration and Daniel's hand settling |
| 3 | [Transformation](docs/reference-previews/performance-acting/03-Transformation-compare.mp4) | Stride, posture and head dip across the change |
| 4 | [Memory](docs/reference-previews/performance-acting/04-Crane-memory-compare.mp4) | Human Crane bends toward the child while Daniel speaks |
| 5 | [Intervention](docs/reference-previews/performance-acting/05-Intervention-compare.mp4) | Crane's turn and protective run |
| 5 | [Farewell](docs/reference-previews/performance-acting/06-Crane-farewell-compare.mp4) | Kneel correction, closed-mouth hum and the start of “Time” at 7.25 s |

## What changed

I used [Sculta at bdf8553](https://github.com/wrong-nebula/sculta/tree/bdf85539a2b458ba50e2acd92ec8a15d3bbc048b) to generate and manifold-check two fitted control surfaces. Sculta's [format matrix](https://github.com/wrong-nebula/sculta/blob/bdf85539a2b458ba50e2acd92ec8a15d3bbc048b/docs/reference/language-and-formats.md) explains the limitations of its skeletal round trip. I bound the geometry to the original skins in Unity at import. No Blender step, external runtime, replacement character, new audio source or copied game asset is involved.

Each of the four skins gets 454 additional vertices in the existing material slot. The eight independent controls drive opening, rounding, lateral stretch, pressed lips, lower-lip bite, brow lift and two lids. The Boatman retains FerrySeat. Human and supernatural Crane use the same channels, including the distant supernatural mesh. Sculta source and the offline [alignment script](tools/actor-performance/align.py) live in [tools/actor-performance](tools/actor-performance). The runtime uses the [baked phonemes](Assets/_Project/Resources/ActorPhones.txt) for seven catalog entries. PocketSphinx used a transcript-constrained word pass and a second phone alignment pass over the actual recordings. Neighboring mouth poses blend across phoneme boundaries. The subtitle queue supplies playback time, pause, pitch and cancellation. The hum holds a closed lip pose.

The body layers add seated counterbalance, asymmetrical shoulder motion, acceleration and turn response, a child-height memory lean, support through the kneel, and lag on Daniel's free arms. Drowned turn and transfer weight during authorized motion. Gameplay positions, input, AI decisions, observation rules, checkpoint data, original clips, FBX sources, scenes and lighting remain unchanged. The existing restrained first-person horror direction informed the adjustments.

## Evidence and limits

- Unity 6000.6.6f1, macOS Editor, Metal. The capture fixture staged the encounters in a disposable copy. Face shots use a tighter inspection lens and hide the arm overlay for that view. The live AI and starting animation phase vary between runs. The rail obscures part of Crane's descent. The black interval during the kneel is Daniel's blink.
- All 18 MP4s decoded. Individual clips are 1280 × 720 and comparisons are 2560 × 720, all 24 fps with 44.1 kHz stereo. The maximum audio/video duration difference was 10 ms. Six voice cues matched in each of the two versions within 20.3 ms of their events. This measures recording sync. Phoneme boundaries, especially the sung vowels, remain estimates.
- Campaign validation passed 34 beats, six transitions and movement/AI checks. The 77 Crane checks, skip, Continue and customization checks passed. The original Shallows test chose an arbitrary finale actor and failed on a side route. It now independently verifies side pressure on figure 13 and door pressure on figure 10. Both passed along with gaze, diversion, repel and dawn. The final kneel adjustment was captured through farewell completion and the campaign and movement checks were rerun. The separate 77-check run preceded that adjustment.
- The existing Unity Editor Search indexing exception recurred at startup. The fixtures reached their pass markers. No standalone build or release benchmark was run.
- This is a surface-based facial rig. Teeth, tongue, a full oral cavity, independent eyeball rotation and facial motion capture remain outside the current rig. Inspect the contact edges, eyelid coverage, gait and singing by eye and ear before final art approval. No claim of human approval or identical movement to a commercial reference is made.

## Reproduction

From the project root, run `sh tools/actor-performance/geometry.sh /path/to/sculta` with Node and the pinned Sculta checkout. The exported templates are already included. Regenerate timing only when recordings change, using `python tools/actor-performance/align.py` with PocketSphinx 5.1.1 and FFmpeg installed. In a separate project copy with a product name ending in ` Subjective QA`, invoke `TheLightHouse.Editor.SubjectivePlayMode.Run` with `ACTOR_LENS=1` and `CINEMA_PASS=opening` or `CINEMA_PASS=takes`. The fixture starts a new QA save. Normal gameplay does not use the inspection lens.
