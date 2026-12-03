# The LightHouse — Phase 8B performance and native player acceptance

## Reference setup

The reference device is an 8 GB MacBook Air M3 (Mac15,12), on AC power, running macOS 27.0.1 and Unity 6000.6.6f1. Revision `57311b31c` is the production baseline for this pass. Tests run in disposable projects with an arm64 Metal player, Frame Timing Stats and a gated QA input driver. The timed campaign uses a confirmed 1280 × 720 output, Low, VSync off and a 60 FPS application cap. The stock game retains hardware-aware display defaults and all four manually selectable tiers. [Phase 8 baseline](LIGHTHOUSE_PHASE8_PERFORMANCE_OPTIMIZATION_REPORT.md) · [Native evidence](docs/reference-previews/phase8b-final-performance/README.md)

## Implementation changes

The reusable macOS launcher now uses a process-scoped sleep assertion and can record foreground, console lock and display state independently of Unity. The native campaign summarizer keeps every recorded frame and reports load-overlay groups separately. The input driver, renderer feature toggles and extra probes live in disposable QA builds. The measured renderer and stall evidence did not justify production gameplay or graphics changes. [macOS launcher](tools/performance/run-player.sh) · [Campaign summarizer](tools/performance/summarize-campaign.py) · [Disposable harness](docs/reference-previews/phase8b-final-performance/harness/README.md)

## Foreground measurement

The launcher uses scoped `caffeinate -di` and samples macOS console lock, display sleep and process RSS. The foreground probe compares the actual player PID against AppKit’s frontmost application. Unity’s focus bit is also recorded per frame. Early in the first native campaign Unity reported focus while Chrome was frontmost. Bringing the player forward restored roughly 17 ms frame intervals in the observed window. The complete campaign trace retains the affected startup data.

The earlier Phase 8 20-minute locked run remains diagnostic history. A valid endurance result needs the game frontmost with the console unlocked and the display awake. Application focus alone can miss this distinction.

The Phase 8B checkpoint endurance attempt lost macOS foreground to ChatGPT within its first minute. It also stopped on a stair waypoint before the pursuit began. The sampled display stayed awake and the console stayed unlocked. The developer asked to continue the other checks with foreground acceptance open. [Compromised run and desktop samples](docs/reference-previews/phase8b-final-performance/endurance/)

## Native campaign attempt

The first native New Game run reached the Act 5 protective intervention and registered **29 beats** in **718.6 seconds**. It recorded one death and zero retries. The input trace shows repeated sub-frame crank presses and releases, followed by the harness targeting the lantern cabinet with Interact. Daniel remained in the cabinet while the beacon drained and was caught. The repeat driver holds and releases the real crank with separate charge thresholds and reacquires its focus before a hold. This is a change to test input.

| Act | Average FPS | P95 ms | P99 ms | 1% low FPS | Intervals over 50 ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| 1 | 38.09 | 66.815 | 81.256 | 5.50 | 548 |
| 2 | 59.24 | 17.521 | 18.285 | 30.42 | 6 |
| 3 | 59.36 | 17.721 | 18.592 | 40.42 | 1 |
| 4 | 59.40 | 17.612 | 18.986 | 37.27 | 3 |
| 5 | 59.64 | 17.655 | 18.358 | 47.27 | 0 |

The table includes startup, loading and focus-affected intervals. In Acts 2–5 most frames stayed near the cap, but their overall 1% lows remained below 50 FPS. Peak sampled native RSS was 457.4 MiB. The Unity per-act sample peaked at 407.3 MiB allocated and 555.8 MiB reserved. The operating system was already using swap at startup. These figures describe the measured campaign segment. Thermal stability remains open. [Normal-input trace](docs/reference-previews/phase8b-final-performance/campaign/events.txt) · [Per-act timing and counters](docs/reference-previews/phase8b-final-performance/campaign/summary.csv)

The corrected input fixture continued from the earned A5-B01 checkpoint and reached the final ledger, credits and Main Menu in **247.9 seconds**, with **zero deaths or retries**. Fourteen Drowned were active at the protective-intervention beat. All 80 macOS samples showed the game frontmost with the display awake and console unlocked. Act 5 averaged **59.54 FPS**, with **17.62 ms P95**, **18.29 ms P99** and a **42.20 FPS 1% low**. Two intervals exceeded 100 ms. This pass captured four stills, so its timing provides checkpoint coverage rather than a clean performance qualification. [Ending input and actor trace](docs/reference-previews/phase8b-final-performance/ending/events.txt) · [Timing](docs/reference-previews/phase8b-final-performance/ending/summary.csv) · [Ledger](docs/reference-previews/phase8b-final-performance/ending/real-act5-ledger.jpg) · [Credits](docs/reference-previews/phase8b-final-performance/ending/real-act5-credits.jpg)

The native connected pursuit passed from the previously earned armed A3-B02 checkpoint. Daniel traversed the lower storage stairs, courtyard and lantern level, drew Crane upstairs with the dynamo, exited the cabinet and escaped down the stairs. The run took **143.1 seconds** and ended **15.19 metres** from Crane with zero deaths or retries. All 47 macOS samples showed the game frontmost and unlocked with the display awake. Act 3 averaged **59.35 FPS**, **17.65 ms P95**, **18.85 ms P99** and a **39.21 FPS 1% low**, including still capture and two intervals over 100 ms. [Pursuit input trace](docs/reference-previews/phase8b-final-performance/pursuit/events.txt) · [Pursuit timing](docs/reference-previews/phase8b-final-performance/pursuit/summary.csv)

### Complete native New Game retest

The corrected native Low run reached the ledger, credits and Main Menu in **782.6 seconds** using Unity Input System keyboard and mouse events. It passed with **zero deaths and zero retries**, recorded **32 naturally triggered beats**, and measured **14 active Drowned** at A5-B02. The scripted fixture separately verified A3-B05, the failed generator restart, and A3-B08, the courtyard filling condition. No still or video capture ran during this retest. All **250 macOS samples** showed the game frontmost with the display awake and console unlocked. The sampled duration is about 13 minutes.

| Act | Average FPS | Median ms | P95 ms | P99 ms | 1% low FPS | Over 33.3 / 50 / 100 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 59.37 | 16.697 | 17.564 | 18.668 | 38.34 | 6 / 2 / 1 |
| 2 | 58.95 | 16.778 | 17.824 | 19.528 | 35.92 | 4 / 3 / 3 |
| 3 | 59.44 | 16.717 | 17.708 | 18.651 | 47.77 | 2 / 0 / 0 |
| 4 | 59.67 | 16.681 | 17.490 | 18.210 | 46.81 | 5 / 1 / 0 |
| 5 | 59.65 | 16.681 | 17.589 | 18.154 | 48.58 | 4 / 2 / 0 |

The early, middle and late windows averaged **58.97, 59.59 and 59.67 FPS**. Their 1% lows were **31.30, 47.26 and 49.02 FPS**. Five intervals over 100 ms occurred in the first window, including the 852.35 ms Main Menu interval. None exceeded 100 ms after 300 seconds. In the middle and late windows mean submitted GPU time was 5.70 and 5.40 ms. Those timing counters can lag the sampled wall-clock frame. Peak sampled RSS was **511.1 MiB**, and the measured Unity reserve stayed around **553.8 MiB** through the acts. macOS reported no thermal warning. Occupied swap fell from **4,664.0 to 4,093.7 MiB**. This shows how the player behaved during the observed campaign. Low’s 1% lows missed the 50 FPS target, and the longer endurance gate remains open. [Complete native input trace](docs/reference-previews/phase8b-final-performance/full-retest/events.txt) · [Frame, load and memory summary](docs/reference-previews/phase8b-final-performance/full-retest/summary.csv) · [macOS samples](docs/reference-previews/phase8b-final-performance/full-retest/host-process.csv)

## Cold and warm Metal builds

The warm Phase 8B arm64 test player built in **51.975 seconds** and its output was **229.0 MiB**. The Lit ForwardLit fragment pass retained **704 Metal variants**, all served from the local cache in **0.44 seconds**, with zero compilations. This run includes the native QA driver and compared a warmed project. The published Phase 8 figures of 17.3 seconds and 704 retained variants remain the earlier measurements. [Warm compiler extract](docs/reference-previews/phase8b-final-performance/warm-metal-build.txt)

The cold build used a disposable clone with an empty project ShaderCache, no prior player data cache and Accelerator transfers off. The original Library and caches stayed in place. The native arm64 Metal build succeeded in **1,296.415 seconds (21 min 36 s)** at **229.0 MiB**. URP Lit ForwardLit fragment compilation reported **1,158.23 seconds**, **704 compiled variants** and **zero local or remote hits**. A separate progress timer in Unity’s log showed advancing counts throughout. The host showed four shader compiler processes, up to **571.8 MiB combined sampled RSS** for the compiler processes, **6,687 MiB** peak sampled occupied swap, and a minimum **20%** free-memory indicator. No sampled thermal warning was reported. This establishes present cold compilation cost on the reference host. [Cold compiler log](docs/reference-previews/phase8b-final-performance/cold-metal-build.txt) · [Host pressure](docs/reference-previews/phase8b-final-performance/cold-host.txt) · [Compiler process samples](docs/reference-previews/phase8b-final-performance/cold-procs.csv)

The cold-built app launched outside the Editor on Apple M3 Metal, rendered the 1280 × 720 Main Menu sample and exited normally. The separate 782.6-second campaign used the warm build with the native QA fixture. [Cold-built launch trace](docs/reference-previews/phase8b-final-performance/cold-launch/runtime.txt)

## Startup warnings and stalls

- URP’s `PostProcessUtils` warning named `DepthOfFieldGaussianPostProcessPass`, `DepthOfFieldBokehPostProcessPass`, `PaniniProjectionPostProcessPass`, `LensFlareScreenSpacePostProcessPass` and `LensFlareDataDrivenPostProcessPass`. Each reported its shader as unsupported or stripped. The default volume uses depth-of-field mode Off and Panini distance zero. The production beacon uses separate cone and sprite shaders. The native opening and ending rendered successfully in the tested configurations, and the original warning text is retained. [Native warning log](docs/reference-previews/phase8b-final-performance/full-retest/events.txt) · [Phase 8 shader audit](docs/performance/SHADER_VARIANT_AUDIT.md)
- The native log reproduced `Failed to create agent because there is no valid NavMesh` during Acts 3, 4 and 5 activation. In the Act 3 checkpoint replay, the Stalker agent was enabled and bound to the NavMesh on the next observed frame. Unity’s generic warning lacks the agent identity. The native pursuit and finale completed, and the diagnostic remains visible. [Native activation trace](docs/reference-previews/phase8b-final-performance/endurance/events.txt)
- The native startup trace contains a 2,381.79 ms Main Menu interval and Act 1 loading intervals of 3,057.80 ms and 934.21 ms. The trace groups frames by the loading overlay’s sampled state. One sample per second labels overlay state, so adjacent windows can include transition boundary frames. Native shader first-use, asset activation, GC and driver attribution require markers in a separate diagnostic run. The initial foreground condition also complicates comparison with the earlier Editor outliers.
- In the complete retest, the largest intervals were 852.35 ms in Main Menu, 240.99 ms during the Act 1 transition, and 399.04 ms near Act 2’s pursuit and first Drowned advance. The delayed timing samples reported 875.86 ms main and 2.99 ms GPU for the menu outlier, and 399.00 ms main and 6.48 ms GPU for the Act 2 outlier. The sampled GC collection count advanced at four post-menu frames over 100 ms. The initial Main Menu outlier had a steady collection count in the available samples. This puts the large outliers on the CPU side of the frame and gives a correlation for follow-up. Subsystem markers are still needed to separate asset activation, Resources work, save serialization, GC, and graphics-driver synchronization. [Retest frame trace](docs/reference-previews/phase8b-final-performance/full-retest/frames.csv.gz)

## Medium feature isolation

The native 720p Metal diagnostic rendered moving Act 3 and Act 5 exterior cameras with the production Medium settings and then five temporary variants. It varied one of internal scale, shadow distance, SSAO, camera post-processing or the sea renderer at a time. The Act 5 fixture had fourteen active Drowned throughout. This fixture stages each scene for rendering analysis. Normal gameplay validation uses the input-driven trace.

Disabling SSAO reduced submitted draw counts from roughly 3,741–3,890 to 2,718–2,722 in the storm and from 3,173–3,217 to 2,290–2,299 in the finale. Lowering shadow distance also reduced storm draw counts. Several capture windows lost foreground. An Act 5 stock screenshot shows the pause overlay, so the wall-time differences cannot isolate the earlier Medium P95 tails. The slower 0.80-scale windows also show why resolution alone does not explain the tail. Keep Medium's authored SSAO and lighting while the matched comparison remains open. Low remains the M3 8 GB performance test tier. [All variants and submitted timing](docs/reference-previews/phase8b-final-performance/medium-isolation/summary.csv) · [Desktop state](docs/reference-previews/phase8b-final-performance/medium-isolation/host-process.csv)

A second, foreground-only Act 5 test kept SSAO on and temporarily enabled the pass’s downsample setting. The retained stock and downsample windows measured 4.90 and 4.45 ms P95, with mean GPU timing of 3.65 and 3.54 ms. The diagnostic reused filenames during its two passes. Only the last matched pair has intact timing. This small point comparison is useful for follow-up but does not establish a sustained performance benefit or justify changing the shipped Medium renderer. [Per-stage timing](docs/reference-previews/phase8b-final-performance/medium-half/summary.csv)

The cold-built player repeated the comparison with distinct filenames. All 30 desktop samples reported the player foreground, display awake and console unlocked. Uncapped stock windows measured 3.61–4.86 ms P95. The first downsample windows measured 4.78 ms in the storm and 7.22 ms in the finale. The later windows reached 35.14 and 34.79 ms P95 with both main-thread and GPU times rising. The harness ran stock first, so condition order is confounded with the slowdown. No macOS thermal warning was recorded. These tests expose the cost of SSAO draw submissions and a separate runtime tail. They leave the original gameplay tail unattributed. No preset changes shipped. [Repeated stages](docs/reference-previews/phase8b-final-performance/medium-half-repeat/summary.csv) · [Desktop state](docs/reference-previews/phase8b-final-performance/medium-half-repeat/host-process.csv)

The native stills record the Medium scene framing in two renderer configurations. Separate native checkpoint stills show the dawn exterior, Crane’s farewell, the physical ledger and the credits. These are rendered evidence for review. Motion, likeness, mix and pacing remain human acceptance items. [Stock Medium finale](docs/reference-previews/phase8b-final-performance/medium-half-repeat/Mac-Act5-round-01.jpg) · [Downsampled SSAO finale](docs/reference-previews/phase8b-final-performance/medium-half-repeat/Mac-Act5-round-01-ssao-half.jpg) · [Farewell](docs/reference-previews/phase8b-final-performance/ending/real-act5-shoreline.jpg)

## Runtime residency, audio and networking

The nondevelopment player exposed Audio Used Memory, Audio Reserved Memory and aggregate video memory in the recorder catalog. It exposed no Audio Profiler category or DSP CPU marker. These counters cannot isolate the WebSocket dispatch path or show a connected performance delta. Phase 8’s local PostgreSQL, WebSocket and interruption results remain the functional baseline. [Available native counters](docs/reference-previews/phase8b-final-performance/medium-isolation/profiler-counters.txt)

In a separate Low residency sample, the runtime object-size API estimated 42.64 MB of loaded texture objects in both scenes, 25.85 MB of mesh objects in the storm and 26.24 MB in the finale. Repeated Medium stages measured 66.02–68.56 MB of texture objects and reproduced the same mesh sizes. Reserved Unity memory was 587.04 MB throughout eight Medium stages. The longer native campaign’s reserve stayed near 553.8 MiB through the acts. The runtime object estimates exclude unreported driver allocations. The Medium diagnostic held the audio recorder across frames and produced one zero-valued sample per window. With zero reported clip objects as well, audio residency remains unverified. Native online timing and dispatch cost are open pending a suitable authenticated HTTPS/WSS service and usable timing markers. [Low residency](docs/reference-previews/phase8b-final-performance/residency/runtime.txt) · [Repeated Medium residency](docs/reference-previews/phase8b-final-performance/medium-half-repeat/runtime.txt)

## Matched Editor rerun

The earlier regression was retested in two isolated Unity projects with the same moving-camera harness, a **2560 × 1398** camera target, VSync off and two consecutive 10-second windows per workload. The baseline used `71268324e` and the optimized project used `57311b31c`. Low ran at 0.75 in both. Medium used 1.00 before and 0.90 after. The test order was baseline first. Differences in host state and shader history remain possible.

| Workload | Baseline FPS | Optimized FPS | Baseline P95 ms | Optimized P95 ms |
| --- | ---: | ---: | ---: | ---: |
| Low Act 3 | 43.54–60.70 | 95.69–97.18 | 29.38–36.23 | 13.63–21.70 |
| Low Act 5 | 41.06–70.93 | 83.07–98.29 | 24.51–43.33 | 18.49–24.23 |
| Medium Act 3 | 45.99–47.74 | 52.48–54.25 | 31.27–31.99 | 28.14–31.73 |
| Medium Act 5 | 47.86–49.97 | 53.87–57.19 | 26.12–27.09 | 24.69–31.51 |

The optimized Low runs reduced mean submitted GPU time to 7.66–8.01 ms in the storm and 9.25–10.33 ms in the finale. They improved throughput and P95 in these repeats. Optimized Act 5 Low P99 nevertheless reached 66.08 ms, and Medium Act 5 P99 reached 57.04 ms. The earlier multi-second Menu and Act 1 intervals did not recur in these windows. The evidence supports a condition-dependent Editor result and identifies a remaining tail. It cannot identify the earlier cold stall solely as shader compilation, loading or host contention. [Baseline Editor timings](docs/reference-previews/phase8b-final-performance/editor-baseline/summary.csv) · [Optimized Editor timings](docs/reference-previews/phase8b-final-performance/editor-optimized/summary.csv)

## Regression

The Phase 8B desktop fixture passed all nine groups. It rechecked all 34 canonical beats, 29 objectives, six transitions, 51 movement and AI assertions, 25 navigation routes, save hardening, voice and spatial audio, and controls/settings. The focused native input changes live only in the disposable harness. [Desktop release regression](docs/reference-previews/phase8b-final-performance/regression/desktop.txt)

Unity Editor’s Quick Search indexer raised an out-of-range exception during several disposable batch startups. The affected Play Mode fixtures continued to their pass markers. [Editor stack extract](docs/reference-previews/phase8b-final-performance/regression/editor-indexing-warning.txt)

| Focused suite | Result |
| --- | --- |
| Atmosphere | [44 assertions passed](docs/reference-previews/phase8b-final-performance/regression/atmosphere.txt). |
| Crane | [77 assertions passed](docs/reference-previews/phase8b-final-performance/regression/crane.txt). |
| Raw axe and guard | Passed in both Crane forms. [46 light checks](docs/reference-previews/phase8b-final-performance/regression/raw-light.txt) · [46 heavy checks](docs/reference-previews/phase8b-final-performance/regression/raw-heavy.txt) · [44 shove checks](docs/reference-previews/phase8b-final-performance/regression/raw-shove.txt) |
| Staged defense | [34 assertions passed](docs/reference-previews/phase8b-final-performance/regression/staged-defense.txt). |
| Gameplay, settings and cinematic UI | [50 assertions passed](docs/reference-previews/phase8b-final-performance/regression/ui.txt), including 47 existing checks and three Auto and High checks. |
| Pointer input | [75 assertions passed](docs/reference-previews/phase8b-final-performance/regression/pointer.txt). |
| Physical interactions | [13 scenarios passed](docs/reference-previews/phase8b-final-performance/regression/physical.txt), including investigation through credits. |
| Scene regeneration, saves and audio | All nine desktop release groups passed again after the six campaign scenes were regenerated in a disposable copy. [Regeneration](docs/reference-previews/phase8b-final-performance/regression/regeneration.txt) · [Post-regeneration checks](docs/reference-previews/phase8b-final-performance/regression/regenerated-desktop.txt) |
| Spring Boot and data stores | 10 tests passed against each database, covering cloud saves, independent sockets, session revocation and telemetry concurrency. [H2](docs/reference-previews/phase8b-final-performance/regression/backend-h2.txt) · [PostgreSQL 16.15](docs/reference-previews/phase8b-final-performance/regression/backend-postgres-maven.txt) |

## Acceptance gates

Use Low at 1280 × 720 and the normal 60 FPS cap for the 8 GB M3 reference qualification. Players can keep Auto for desktop-native selection or choose Medium, High or Ultra manually. The timing fixtures use forced resolution for reproducibility.

| Gate | Status |
| --- | --- |
| Native arm64 Metal build and launch | Warm and cold builds both launched on the reference Mac at 1280 × 720. |
| Foreground endurance and stable frame tails | Open. The observed endurance attempt lost macOS foreground and ended early. |
| Complete native campaign and pursuit | Passed at 782.6 and 143.1 seconds respectively, with zero deaths or retries in both successful runs. |
| Medium attribution and visual difference | SSAO is a measurable draw-submission cost. The P95 cause and sustained Medium qualification remain open. The authored Medium settings are preserved. |
| Matched Editor regression | Low throughput and P95 improved in the paired rerun. Editor tails and exact historical stall attribution remain open. |
| Cold Metal compiler | Completed and launched successfully. The cold toolchain still takes about 21 min 36 s on the reference host. |
| Canonical story and focused regressions | Passed, including all 34 story beats, the 13 physical scenarios, live combat, settings rollback, saves and post-regeneration validation. |
| Load and first-use timing | Startup, transition and Act 2 spikes measured. Specific loading, GC, shader or driver attribution remains open. |
| Audio DSP, online and offline dispatch, residency | Texture and mesh residency measured. Audio residency and DSP cost, native online versus offline, and message dispatch cost remain open. |
| Low 1% frame tail | Open. The passing campaign’s per-act 1% lows were below 50 FPS. |
| Human visuals, audio and pacing | Open for a designated reviewer. |
| Windows DX11 | Requires a native run on Windows hardware. |
