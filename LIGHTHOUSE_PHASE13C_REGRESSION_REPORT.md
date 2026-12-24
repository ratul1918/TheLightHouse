# Phase 13C • Verification record

**Ready for personal visual review. Release acceptance remains open.** [Viewer](LIGHTHOUSE_PHASE13C_GALLERY/index.html) · [Campaign](LIGHTHOUSE_PHASE13C_GALLERY/Journey.mp4) · [Selected test output](LIGHTHOUSE_PHASE13C_GALLERY/evidence/checks.txt) · [Video inventory](LIGHTHOUSE_PHASE13C_GALLERY/evidence/videos.csv)

Unity 6000.6.6f1, URP 17.6.0, Mac Editor, isolated project and QA save identity. Batch Play Mode with audio off. No standalone build, source scene changes, remote publication or changes to quality presets. Baseline is the working 13B project. Tests used tools in the disposable project to stage saves, inject controls, measure and capture. No test hooks were installed in the player.

| Check | Observed result |
|---|---|
| Campaign contract | 34 beats, 6 transitions, 29 objectives, death/retry and epilogue checks passed. Watch course checked 34 cursor states and five completions. |
| Continuous offline route | 11,375 captured frames, 947.9 seconds of simulated playback, 32 distinct beat events, zero catches requiring retry. Reached the final ledger, credits and main menu. Optional failed generator restart A3-B05 and courtyard saturation A3-B08 were absent from this film. |
| Devices | The route logged actual circuit, fuel, padlock, radio and tape rewards and held Power Rush during storm and dawn. The optional Gear Factory route was not played. No new exhaustive failure, duplicate reward or cancellation matrix. |
| Movement | 25 interior routes, 52 movement and AI assertions and zero reported movement suite failures. Both forms passed the staged guard fixture, including approach, stamina, release, recovery and the unguarded catch. |
| Weather | 46 environment checks passed. Includes rain exclusion, lower quality and reduced effects, storm authority, beacon independence, lightning and thunder delay, remote weather bounds, 14 finale figures, sunrise, ferry availability and dawn reload. |
| Save recovery | All three local slot, corruption, fallback and failed-write checks passed. Opening, dock, tower, storm, flooded finale and dawn samples were exercised. Post-spawn position deltas were 0 m, yaw deltas 0°, and recorded doors matched. Opening has no saved spawn. Its offset from the placeholder position is expected. A second slot restored a lit torch, 55 HP, inventory and yaw after mutation. |
| Audio and services | Structural audio suite passed. No audible output. No live server, separate operator, PostgreSQL, cloud transfer or reconnect test during 13C. Local cloud-merge logic and bounded weather inputs are limited checks. Prior [13B evidence](LIGHTHOUSE_ASSET_REGRESSION_REPORT.md) remains separate. |

## Failures and corrections

The first environment run stopped because a reflection helper supplied one argument to the updated two-argument DawnController.Restore. The [Editor test](Assets/_Project/Scripts/Editor/EnvironmentCampaignValidation.cs) now supplies the saved seconds explicitly. The complete rerun passed. The first offline input run exhausted Circuit Runner attempts using a standalone helper. The second used the project's existing Editor adaptation in tools/connected/qa/stage.py, reached all four nodes and completed the campaign. No changes to puzzle difficulty or rewards.

Unity logged a SearchDatabase enumeration exception during Editor startup and shadow atlas pressure warnings. Save fault-injection checks generated expected read/write exceptions. The SearchDatabase issue also occurred on the baseline. It remains unresolved. Treat the Editor log as noisy even where fixtures passed.

## Preliminary frame timing

[Initial samples](LIGHTHOUSE_PHASE13C_GALLERY/evidence/timing.csv) · [Final storm repeat](LIGHTHOUSE_PHASE13C_GALLERY/evidence/storm-repeat.csv) · [Sea meshes](LIGHTHOUSE_PHASE13C_GALLERY/evidence/sea.tsv)

Each row uses 30 warm-up frames and 150 intervals with the player camera targeting 1920 × 1080 in the batch Editor. Fixed simulation step 1/24 s. Wall time is measured between successive frame callbacks, separately from JPEG encoding. Numbers below are milliseconds, nearest-rank percentiles. Draws are the median recorded count. MiB is peak Unity allocated memory in the window, excluding other processes and driver allocations.

| Scene and pass | Wall P50 | P95 | P99 | Max | Main thread P50 / P95 / P99 | Draws | MiB |
|---|---:|---:|---:|---:|---|---:|---:|
| Dock before | 16.46 | 16.60 | 16.64 | 17.11 | 16.70 / 16.70 / 16.71 | 2941 | 562 |
| Dock after | 16.48 | 16.57 | 16.63 | 16.79 | 16.70 / 16.70 / 16.71 | 2941 | 560 |
| Storm before | 16.48 | 16.64 | 17.71 | 19.09 | 16.70 / 16.70 / 16.70 | 1074 | 582 |
| Storm first pass | 16.50 | 16.60 | 16.79 | 16.80 | 16.70 / 16.70 / 16.71 | 1074 | 581 |
| Storm repeat before | 16.49 | 16.62 | 16.80 | 18.29 | 16.70 / 16.70 / 16.71 | 1074 | 580 |
| Storm final contrast | 16.45 | 16.64 | 17.19 | 17.23 | 16.70 / 16.71 / 16.73 | 1074 | 580 |

The final storm P99 **exceeds the 16.67 ms budget** and measured 0.39 ms slower than its paired baseline. Both storm comparisons are too short to establish a persistent change. Main-thread counters include pacing waits. Callback rates near 60 Hz do not establish sustained rendered frame rate.

GPU timestamps were sparse. Dock returned four positive samples in each pass, ranging from 29.20 to 37.55 ms before and 43.70 to 45.44 ms after. Storm returned five positive samples per pass, 33.72–44.63 and 41.63–44.79 ms initially, then 43.32–57.41 and 23.84–35.14 ms on repeat. Zeros are missing values. There is no defensible GPU percentile or speedup claim. Hardware, thermal, GC, 1% lows, Windows and standalone qualification remain open.

## Motion evidence and residual risk

[Motion scan](LIGHTHOUSE_PHASE13C_GALLERY/evidence/motion.csv) compares adjacent decoded frames at 128 × 72 in 8-bit luma. The near-still column counts consecutive differences below 0.1. Small values are expected in calm water, menus, fades and distant shots. The scan only locates changes. Visual checks sampled sequences and individual transitions, including the farewell occlusion. No continuous human review or listening approval is implied.

The continuous film and initial fixtures precede the final storm contrast and blink corrections. Follow-up Play Mode captures tested the revised storm, restored finale, flashlight draw, water emergence and dock sequence. The final 34-beat, interior, movement, save and audio structure suites passed again after these two visual adjustments. The full input replay was not repeated after them. Preview lightning can be intense. The axe and act card partly cover the first-person approach, so the gallery provides a separate observer camera. Detailed issues remain in the [animation](LIGHTHOUSE_PHASE13C_ANIMATION_REPORT.md), [weather](LIGHTHOUSE_PHASE13C_WATER_WEATHER_REPORT.md) and [cinematic](LIGHTHOUSE_PHASE13C_CINEMATIC_REPORT.md) reports. [Asset manifest](LIGHTHOUSE_PHASE13C_FREE_ASSET_MANIFEST.md).

The final viewer loaded all 44 comparison choices in muted Chrome, including 22 native clip pairs and 22 campaign entry points. Play/pause was sampled on a short probe and the campaign. The 46 stills are native 1920 × 1080. Both full films and 44 short videos decoded in the motion scan. The largest adjacent change in the 183-frame farewell moved from frame 58 before to frame 6 after, during the intended entry transition. This supports the visual observation that the later blink is less disruptive.
