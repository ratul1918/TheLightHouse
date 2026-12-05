# Phase 8C native frame stability

## Test conditions

The reference machine is an 8 GB MacBook Air M3 (Mac15,12) running macOS 27.0.1 on AC power. The campaign and endurance runs use Unity 6000.6.6f1, an ARM64 Metal player, 1280 × 720 output, Low, VSync off and the 60 FPS application cap. The Low preset retains its existing 0.75 internal scale ceiling. Development-player captures provide call stacks. The separate nondevelopment player provides acceptance timings. [Phase 8B baseline](LIGHTHOUSE_PHASE8B_FINAL_PERFORMANCE_ACCEPTANCE_REPORT.md)

Frame intervals use Unity's monotonic real-time clock. FPS is frame count divided by elapsed wall time. P95 and P99 are nearest-rank percentiles. The 1% low is 1,000 divided by the mean duration of the slowest ceiling(1% × frame count) frames. Inclusive results retain startup, transitions and all outliers. Steady gameplay includes every interval in an act after one continuous second with the loading overlay hidden. The interval crossing an activation or an overlay edge resets that second. Cinematics, hiding, AI, UI, saves and catches remain eligible. The Phase 8B overlay flag refreshed once per second, so its steady comparison has lower boundary precision. [Analysis script](docs/reference-previews/phase8c-frame-stability/harness/frame-summary.py) · [Recomputed baseline](docs/reference-previews/phase8c-frame-stability/baseline/summary.csv)

## What owned the stalls

| Phase 8B interval | Development-player reproduction | Change |
| --- | --- | --- |
| First Main Menu frame, 852.35 ms | The 1,529 ms development frame included 590.2 ms in a single UGUI `Font.CacheFontForText` sample. The profiler's own screenshot request added 598.9 ms to this capture. | Disabled best-fit searches on the studio introduction's two fixed labels. The canvas already scales both labels with the viewport. |
| Act 1 entry, 240.99 ms | The initial player-camera frame took 1,916.6 ms. Approximately 1,664 ms ran in `Shader.CreateGPUProgram` under the Metal draw path and 148.7 ms in asset integration. A later draw used another 723.8 ms in program creation. The following soundscape update also spent 156.2 ms in `SoundManager.LoadFMODSound`. | Switched the 120-second stereo ocean bed from synchronous decompress-on-load to background streaming. Preserved its mix and source audio. The installed Command Line Tools lack Apple's Metal compiler and metallib utilities. |
| Act 2 encounter, 399.04 ms | The largest reproduced frame took 511.6 ms. `HideBreathBar.OnGUI` consumed 488.9 ms, including 481.8 ms in IMGUI text mesh generation. macOS stack samples show TextCore enumerating system fonts on this path. Two independent QA continuation frames consumed 132–135 ms around diagnostic searches of every hiding place. | Reused the scene's canvas and bundled Inter font for the breath instructions. The retained label updates on visibility or a displayed percentage change. Removed the driver's two unused all-hiding-place route surveys and cached the driver’s player lookup across frames. |

The original captures have delayed CPU/GPU times and lack call stacks. These attributions describe reproduced frames at the matching events. Development shader compilation, profiler screenshots and OS sampling add overhead. The measurements do not assign unobserved milliseconds to individual operations in the historical release frames. [Startup frame trees](docs/reference-previews/phase8c-frame-stability/profiler/startup-slow-frames.tsv) · [Act 2 frame trees](docs/reference-previews/phase8c-frame-stability/profiler/act2-slow-frames.tsv) · [Act 2 process samples](docs/reference-previews/phase8c-frame-stability/profiler/act2-process-sample.txt.gz)

## Navigation and rendering

Each of Acts 3, 4 and 5 contains one NavMeshAgent, on the active root `Stalker` at (−7, 0, 7). Its original enabled flag allowed native registration during scene deserialization. The earlier trace records a failed registration in each act followed by the same agent on the mesh one frame later. The baked surface registers in `NavMeshSurface.OnEnable` at execution order −102. These three scenes and their shared builder now serialize the agent disabled and opt into binding in Crane's `Awake`, after registration. Act 2 retains its authored sampled spawn. Checkpoint hydration and farewell retirement retain their existing ownership.

All four selectable pipelines disable screen-space and data-driven lens flares. The default volume has depth of field off, Panini distance zero and screen-space flare intensity zero. None of the five campaign volumes overrides these features. The stripped Gaussian and Bokeh depth-of-field, Panini and two lens-flare passes correspond to those settings. Bloom, vignette, white balance, grading, grain and tonemapping remain authored. [Preset and volume audit](docs/reference-previews/phase8c-frame-stability/render-passes.txt)

## Medium SSAO comparison

Each order ran in its own foreground player. Both orders used 1280 × 720 output, 0.90 scale, uncapped rendering, the same scripted camera sweep, two seconds of warm-up after applying the variant and twelve seconds of sampling per scene. Act 3 also received its eight-second storm startup. Stock uses full-resolution SSAO. The comparison changes only the renderer feature's `Downsample` setting. All host samples across both orders had the game frontmost with the console unlocked and display awake.

| Order | Act | Stock P95 / 1% low | Half-resolution P95 / 1% low | Stock / half GPU mean |
| --- | --- | ---: | ---: | ---: |
| Stock first | 3 | 3.71 ms / 183.10 FPS | 4.50 ms / 190.06 FPS | 3.89 / 3.35 ms |
| Stock first | 5 | 4.40 ms / 105.55 FPS | 4.72 ms / 165.61 FPS | 3.75 / 3.53 ms |
| Half first | 3 | 10.36 ms / 77.32 FPS | 9.14 ms / 50.65 FPS | 5.40 / 4.91 ms |
| Half first | 5 | 10.27 ms / 55.12 FPS | 9.77 ms / 75.73 FPS | 5.14 / 5.00 ms |

Half-resolution SSAO reduced mean submitted GPU time in every pairing. P95 favored the first variant in each order, and Act 3’s slowest one percent changed direction between orders. The stock Medium setting remains appropriate as an optional visual tier. These short, staged sweeps do not qualify sustained Medium campaign performance. [Stock-first raw and summary](docs/reference-previews/phase8c-frame-stability/medium-default,ssao-half/) · [Half-first raw and summary](docs/reference-previews/phase8c-frame-stability/medium-ssao-half,default/)

## Attempts retained outside acceptance

- The initial endurance attempt completed the connected pursuit with 15.06 m of separation. Its Act 5 driver walked from the restored lantern checkpoint back to the completed courtyard trigger, reached the dynamo with the lamp empty and died. All 65 macOS samples had valid desktop conditions. The 199.3-second session was too short for endurance. The revised route resumes the active hold objective, verifies fourteen active figures and checks that the actual crank responds to input. [Trace and events](docs/reference-previews/phase8c-frame-stability/endurance/)
- A New Game launch stopped at its fresh-profile precondition. The next reference build used a distinct product identity and logged the persistent path, presence of the save service and absence of save files before clicking New Game. [Precondition failure](docs/reference-previews/phase8c-frame-stability/campaign/)
- The next full-campaign attempt reached Act 2 and entered the generator locker. The player exited before the knock finished and Crane caught him. The driver submitted no exit command during that wait. macOS later reported loss of foreground. The source of the exit input is unverified. That attempt is excluded from full-campaign acceptance. The final driver isolates the virtual keyboard and mouse inside the disposable player, can press the ordinary checkpoint Retry button on a real catch, and spreads its own stance searches over frames. All game-state decisions remain with the production systems. [Attempt and host samples](docs/reference-previews/phase8c-frame-stability/campaign-reference/)
